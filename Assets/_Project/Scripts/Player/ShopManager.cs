// ============================================================================
// ShopManager — 商店管理器
// 商品库存、买卖交易、商店刷新、定价
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Foundation;

namespace LastMetro.Player
{
    /// <summary>商品定义</summary>
    public struct ShopItem
    {
        public string ItemId;
        public string NameKey;       // 本地化键
        public int BuyPrice;
        public int SellPriceRatio;   // 出售价格比例 (0-100, 百分比)
        public CurrencyType Currency;
        public int Stock;            // 当前库存, -1=无限
        public int MaxStock;         // 最大库存
        public int MinFloor;         // 最低出现楼层
        public int MaxFloor;         // 最高出现楼层
        public float Weight;         // 出现权重
        public bool IsUnique;        // 是否唯一（只能购买一次）

        public bool IsUnlimited => Stock < 0;
        public bool IsInStock => IsUnlimited || Stock > 0;
        public int SellPrice => BuyPrice * SellPriceRatio / 100;
    }

    /// <summary>商店类型</summary>
    public enum ShopType
    {
        General,    // 综合商店
        Medical,    // 医疗用品
        Tool,       // 工具装备
        Rare        // 稀有物品
    }

    /// <summary>商店定义</summary>
    public sealed class ShopDefinition
    {
        public string Id;
        public string NameKey;
        public ShopType Type;
        public List<ShopItem> Inventory;
        public int RefreshFloorInterval; // 每N层刷新一次
        public float PriceMultiplier;    // 价格倍率

        public ShopDefinition(string id)
        {
            Id = id;
            Inventory = new List<ShopItem>();
            RefreshFloorInterval = 1;
            PriceMultiplier = 1f;
        }
    }

    /// <summary>商店管理器</summary>
    public sealed class ShopManager
    {
        private readonly Dictionary<string, ShopDefinition> _shops = new Dictionary<string, ShopDefinition>();
        private readonly Dictionary<string, HashSet<string>> _purchasedUniques = new Dictionary<string, HashSet<string>>();
        private readonly EconomyManager _economy;
        private readonly Func<float> _getTime;

        public event Action<string, ShopItem, int> OnItemPurchased;   // shopId, item, quantity
        public event Action<string, ShopItem, int> OnItemSold;        // shopId, item, quantity
        public event Action<string> OnShopRefreshed;
        public event Action<TransactionResult> OnTransactionFailed;

        public ShopManager(EconomyManager economy, Func<float> getTime)
        {
            _economy = economy ?? throw new ArgumentNullException(nameof(economy));
            _getTime = getTime ?? throw new ArgumentNullException(nameof(getTime));
        }

        // ---- 商店管理 ----

        /// <summary>注册商店</summary>
        public void RegisterShop(ShopDefinition shop)
        {
            if (shop == null) return;
            _shops[shop.Id] = shop;
            _purchasedUniques[shop.Id] = new HashSet<string>();
        }

        /// <summary>移除商店</summary>
        public bool UnregisterShop(string shopId)
        {
            _purchasedUniques.Remove(shopId);
            return _shops.Remove(shopId);
        }

        /// <summary>获取商店</summary>
        public ShopDefinition GetShop(string shopId)
        {
            return _shops.TryGetValue(shopId, out var shop) ? shop : null;
        }

        /// <summary>获取所有商店</summary>
        public IReadOnlyDictionary<string, ShopDefinition> GetAllShops() => _shops;

        // ---- 交易 ----

        /// <summary>购买物品</summary>
        public TransactionResult Buy(string shopId, string itemId, int quantity = 1)
        {
            if (quantity <= 0) return TransactionResult.InvalidQuantity;

            if (!_shops.TryGetValue(shopId, out var shop))
                return TransactionResult.ItemNotFound;

            int itemIndex = FindItemIndex(shop, itemId);
            if (itemIndex < 0) return TransactionResult.ItemNotFound;

            var item = shop.Inventory[itemIndex];

            // 检查库存
            if (!item.IsUnlimited && item.Stock < quantity)
                return TransactionResult.OutOfStock;

            // 检查唯一性
            if (item.IsUnique && _purchasedUniques.ContainsKey(shopId) && _purchasedUniques[shopId].Contains(itemId))
                return TransactionResult.OutOfStock;

            // 计算价格（含折扣和商店倍率）
            int basePrice = (int)(item.BuyPrice * shop.PriceMultiplier);
            int unitPrice = _economy.ApplyDiscount(itemId, basePrice);
            int totalPrice = unitPrice * quantity;

            // 检查货币
            if (!_economy.CanAfford(item.Currency, totalPrice))
                return TransactionResult.InsufficientFunds;

            // 执行交易
            _economy.SpendCurrency(item.Currency, totalPrice);

            // 更新库存
            if (!item.IsUnlimited)
            {
                item.Stock -= quantity;
                shop.Inventory[itemIndex] = item;
            }

            // 记录唯一购买
            if (item.IsUnique)
                _purchasedUniques[shopId].Add(itemId);

            // 使用折扣
            _economy.UseDiscount(itemId);

            // 记录交易
            _economy.RecordTransaction(new TransactionRecord
            {
                ItemId = itemId,
                Quantity = quantity,
                UnitPrice = unitPrice,
                TotalPrice = totalPrice,
                Currency = item.Currency,
                IsBuy = true
            });

            OnItemPurchased?.Invoke(shopId, item, quantity);
            return TransactionResult.Success;
        }

        /// <summary>出售物品</summary>
        public TransactionResult Sell(string shopId, string itemId, int quantity = 1)
        {
            if (quantity <= 0) return TransactionResult.InvalidQuantity;

            if (!_shops.TryGetValue(shopId, out var shop))
                return TransactionResult.ItemNotFound;

            int itemIndex = FindItemIndex(shop, itemId);
            if (itemIndex < 0) return TransactionResult.ItemNotFound;

            var item = shop.Inventory[itemIndex];
            int unitPrice = item.SellPrice;
            int totalPrice = unitPrice * quantity;

            // 增加货币
            _economy.AddCurrency(item.Currency, totalPrice);

            // 恢复库存
            if (!item.IsUnlimited)
            {
                item.Stock += quantity;
                shop.Inventory[itemIndex] = item;
            }

            // 记录交易
            _economy.RecordTransaction(new TransactionRecord
            {
                ItemId = itemId,
                Quantity = quantity,
                UnitPrice = unitPrice,
                TotalPrice = totalPrice,
                Currency = item.Currency,
                IsBuy = false
            });

            OnItemSold?.Invoke(shopId, item, quantity);
            return TransactionResult.Success;
        }

        // ---- 库存管理 ----

        /// <summary>刷新商店库存</summary>
        public void RefreshShop(string shopId, System.Random rng, int currentFloor)
        {
            if (!_shops.TryGetValue(shopId, out var shop)) return;

            for (int i = 0; i < shop.Inventory.Count; i++)
            {
                var item = shop.Inventory[i];
                if (item.IsUnlimited) continue;

                // 按楼层过滤
                if (currentFloor < item.MinFloor || currentFloor > item.MaxFloor)
                {
                    item.Stock = 0;
                }
                else
                {
                    item.Stock = item.MaxStock;
                }
                shop.Inventory[i] = item;
            }

            // 清除唯一购买记录
            if (_purchasedUniques.ContainsKey(shopId))
                _purchasedUniques[shopId].Clear();

            OnShopRefreshed?.Invoke(shopId);
        }

        /// <summary>添加商品到商店</summary>
        public void AddItem(string shopId, ShopItem item)
        {
            if (_shops.TryGetValue(shopId, out var shop))
                shop.Inventory.Add(item);
        }

        /// <summary>移除商品</summary>
        public bool RemoveItem(string shopId, string itemId)
        {
            if (!_shops.TryGetValue(shopId, out var shop)) return false;
            return shop.Inventory.RemoveAll(i => i.ItemId == itemId) > 0;
        }

        /// <summary>更新商品库存</summary>
        public void SetStock(string shopId, string itemId, int stock)
        {
            if (!_shops.TryGetValue(shopId, out var shop)) return;
            for (int i = 0; i < shop.Inventory.Count; i++)
            {
                if (shop.Inventory[i].ItemId == itemId)
                {
                    var item = shop.Inventory[i];
                    item.Stock = stock;
                    shop.Inventory[i] = item;
                    return;
                }
            }
        }

        // ---- 查询 ----

        /// <summary>获取可购买物品列表</summary>
        public List<ShopItem> GetAvailableItems(string shopId, int currentFloor)
        {
            var result = new List<ShopItem>();
            if (!_shops.TryGetValue(shopId, out var shop)) return result;

            for (int i = 0; i < shop.Inventory.Count; i++)
            {
                var item = shop.Inventory[i];
                if (!item.IsInStock) continue;
                if (currentFloor < item.MinFloor || currentFloor > item.MaxFloor) continue;
                result.Add(item);
            }
            return result;
        }

        /// <summary>获取物品信息</summary>
        public ShopItem? GetItem(string shopId, string itemId)
        {
            if (!_shops.TryGetValue(shopId, out var shop)) return null;
            int index = FindItemIndex(shop, itemId);
            return index >= 0 ? shop.Inventory[index] : (ShopItem?)null;
        }

        // ---- 内部 ----

        private int FindItemIndex(ShopDefinition shop, string itemId)
        {
            for (int i = 0; i < shop.Inventory.Count; i++)
            {
                if (shop.Inventory[i].ItemId == itemId)
                    return i;
            }
            return -1;
        }
    }
}
