// ============================================================================
// ShopManagerTests — 商店管理器测试
// ============================================================================

using NUnit.Framework;
using LastMetro.Player;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class ShopManagerTests
    {
        private float _time;
        private EconomyManager _economy;
        private ShopManager _shop;

        [SetUp]
        public void SetUp()
        {
            _time = 100f;
            _economy = new EconomyManager(() => _time);
            _shop = new ShopManager(_economy, () => _time);
            _economy.SetBalance(CurrencyType.Coins, 1000);
        }

        private ShopDefinition CreateShop(string id = "shop1")
        {
            var shop = new ShopDefinition(id) { NameKey = "shop", PriceMultiplier = 1f };
            shop.Inventory.Add(new ShopItem
            {
                ItemId = "potion",
                NameKey = "potion",
                BuyPrice = 50,
                SellPriceRatio = 50,
                Currency = CurrencyType.Coins,
                Stock = 10,
                MaxStock = 10
            });
            shop.Inventory.Add(new ShopItem
            {
                ItemId = "sword",
                NameKey = "sword",
                BuyPrice = 200,
                SellPriceRatio = 40,
                Currency = CurrencyType.Coins,
                Stock = 3,
                MaxStock = 3
            });
            return shop;
        }

        // ---- 注册 ----

        [Test]
        public void RegisterShop_CanQuery()
        {
            _shop.RegisterShop(CreateShop());
            Assert.IsNotNull(_shop.GetShop("shop1"));
        }

        [Test]
        public void RegisterShop_Unknown_ReturnsNull()
        {
            Assert.IsNull(_shop.GetShop("unknown"));
        }

        [Test]
        public void UnregisterShop_Removes()
        {
            _shop.RegisterShop(CreateShop());
            Assert.IsTrue(_shop.UnregisterShop("shop1"));
            Assert.IsNull(_shop.GetShop("shop1"));
        }

        // ---- 购买 ----

        [Test]
        public void Buy_Success_DeductsCurrency()
        {
            _shop.RegisterShop(CreateShop());
            _shop.Buy("shop1", "potion");
            Assert.AreEqual(950, _economy.GetBalance(CurrencyType.Coins));
        }

        [Test]
        public void Buy_Success_DecreasesStock()
        {
            _shop.RegisterShop(CreateShop());
            _shop.Buy("shop1", "potion");
            var item = _shop.GetItem("shop1", "potion");
            Assert.AreEqual(9, item.Value.Stock);
        }

        [Test]
        public void Buy_Success_FiresEvent()
        {
            string boughtId = null;
            _shop.OnItemPurchased += (_, item, _) => boughtId = item.ItemId;
            _shop.RegisterShop(CreateShop());
            _shop.Buy("shop1", "potion");
            Assert.AreEqual("potion", boughtId);
        }

        [Test]
        public void Buy_MultipleQuantity_Works()
        {
            _shop.RegisterShop(CreateShop());
            _shop.Buy("shop1", "potion", 3);
            Assert.AreEqual(850, _economy.GetBalance(CurrencyType.Coins));
            Assert.AreEqual(7, _shop.GetItem("shop1", "potion").Value.Stock);
        }

        [Test]
        public void Buy_InsufficientFunds_ReturnsFail()
        {
            _shop.RegisterShop(CreateShop());
            _economy.SetBalance(CurrencyType.Coins, 10);
            var result = _shop.Buy("shop1", "sword");
            Assert.AreEqual(TransactionResult.InsufficientFunds, result);
        }

        [Test]
        public void Buy_OutOfStock_ReturnsFail()
        {
            _shop.RegisterShop(CreateShop());
            _shop.SetStock("shop1", "potion", 0);
            var result = _shop.Buy("shop1", "potion");
            Assert.AreEqual(TransactionResult.OutOfStock, result);
        }

        [Test]
        public void Buy_InvalidQuantity_ReturnsFail()
        {
            _shop.RegisterShop(CreateShop());
            Assert.AreEqual(TransactionResult.InvalidQuantity, _shop.Buy("shop1", "potion", 0));
        }

        [Test]
        public void Buy_UnknownShop_ReturnsFail()
        {
            Assert.AreEqual(TransactionResult.ItemNotFound, _shop.Buy("unknown", "potion"));
        }

        [Test]
        public void Buy_UnknownItem_ReturnsFail()
        {
            _shop.RegisterShop(CreateShop());
            Assert.AreEqual(TransactionResult.ItemNotFound, _shop.Buy("shop1", "nonexistent"));
        }

        [Test]
        public void Buy_UniqueItem_CannotBuyTwice()
        {
            var shop = CreateShop();
            shop.Inventory[0] = new ShopItem
            {
                ItemId = "special",
                BuyPrice = 100,
                SellPriceRatio = 50,
                Currency = CurrencyType.Coins,
                Stock = -1, // unlimited
                IsUnique = true
            };
            _shop.RegisterShop(shop);
            Assert.AreEqual(TransactionResult.Success, _shop.Buy("shop1", "special"));
            Assert.AreEqual(TransactionResult.OutOfStock, _shop.Buy("shop1", "special"));
        }

        // ---- 出售 ----

        [Test]
        public void Sell_Success_AddsCurrency()
        {
            _shop.RegisterShop(CreateShop());
            _shop.Sell("shop1", "potion");
            Assert.AreEqual(1025, _economy.GetBalance(CurrencyType.Coins)); // 1000 + 50*50%
        }

        [Test]
        public void Sell_Success_IncreasesStock()
        {
            _shop.RegisterShop(CreateShop());
            _shop.Sell("shop1", "potion");
            Assert.AreEqual(11, _shop.GetItem("shop1", "potion").Value.Stock);
        }

        [Test]
        public void Sell_FiresEvent()
        {
            string soldId = null;
            _shop.OnItemSold += (_, item, _) => soldId = item.ItemId;
            _shop.RegisterShop(CreateShop());
            _shop.Sell("shop1", "potion");
            Assert.AreEqual("potion", soldId);
        }

        // ---- 刷新 ----

        [Test]
        public void RefreshShop_RestoresStock()
        {
            _shop.RegisterShop(CreateShop());
            _shop.Buy("shop1", "potion", 5);
            _shop.RefreshShop("shop1", new System.Random(42), 0);
            Assert.AreEqual(10, _shop.GetItem("shop1", "potion").Value.Stock);
        }

        [Test]
        public void RefreshShop_FiresEvent()
        {
            string refreshedId = null;
            _shop.OnShopRefreshed += id => refreshedId = id;
            _shop.RegisterShop(CreateShop());
            _shop.RefreshShop("shop1", new System.Random(42), 0);
            Assert.AreEqual("shop1", refreshedId);
        }

        [Test]
        public void RefreshShop_ClearsUniquePurchases()
        {
            var shop = CreateShop();
            shop.Inventory.Add(new ShopItem
            {
                ItemId = "unique_item",
                BuyPrice = 100,
                SellPriceRatio = 50,
                Currency = CurrencyType.Coins,
                Stock = -1,
                IsUnique = true
            });
            _shop.RegisterShop(shop);
            _shop.Buy("shop1", "unique_item");
            _shop.RefreshShop("shop1", new System.Random(42), 0);
            Assert.AreEqual(TransactionResult.Success, _shop.Buy("shop1", "unique_item"));
        }

        // ---- 价格 ----

        [Test]
        public void Buy_PriceMultiplier_AffectsPrice()
        {
            var shop = CreateShop();
            shop.PriceMultiplier = 2f;
            _shop.RegisterShop(shop);
            _shop.Buy("shop1", "potion");
            Assert.AreEqual(900, _economy.GetBalance(CurrencyType.Coins)); // 1000 - 50*2
        }

        [Test]
        public void Buy_WithDiscount_AppliesDiscount()
        {
            _economy.AddDiscount(new Discount
            {
                Id = "d1",
                ItemId = "potion",
                Multiplier = 0.5f,
                ExpiryTime = 999f
            });
            _shop.RegisterShop(CreateShop());
            _shop.Buy("shop1", "potion");
            Assert.AreEqual(975, _economy.GetBalance(CurrencyType.Coins)); // 1000 - 25
        }

        // ---- 查询 ----

        [Test]
        public void GetAvailableItems_FiltersByFloor()
        {
            var shop = CreateShop();
            shop.Inventory.Add(new ShopItem
            {
                ItemId = "late_item",
                BuyPrice = 500,
                MinFloor = 5,
                MaxFloor = 10,
                Stock = 1
            });
            _shop.RegisterShop(shop);
            var items = _shop.GetAvailableItems("shop1", 0);
            Assert.AreEqual(2, items.Count); // potion + sword, not late_item
        }

        [Test]
        public void GetAvailableItems_ExcludesOutOfStock()
        {
            _shop.RegisterShop(CreateShop());
            _shop.SetStock("shop1", "potion", 0);
            var items = _shop.GetAvailableItems("shop1", 0);
            Assert.AreEqual(1, items.Count); // only sword
        }

        [Test]
        public void GetAllShops_ReturnsAll()
        {
            _shop.RegisterShop(CreateShop("s1"));
            _shop.RegisterShop(CreateShop("s2"));
            Assert.AreEqual(2, _shop.GetAllShops().Count);
        }

        [Test]
        public void SetStock_UpdatesStock()
        {
            _shop.RegisterShop(CreateShop());
            _shop.SetStock("shop1", "potion", 99);
            Assert.AreEqual(99, _shop.GetItem("shop1", "potion").Value.Stock);
        }

        [Test]
        public void AddItem_AddsToShop()
        {
            _shop.RegisterShop(CreateShop());
            _shop.AddItem("shop1", new ShopItem { ItemId = "new_item", BuyPrice = 10 });
            Assert.IsNotNull(_shop.GetItem("shop1", "new_item"));
        }

        [Test]
        public void RemoveItem_RemovesFromShop()
        {
            _shop.RegisterShop(CreateShop());
            Assert.IsTrue(_shop.RemoveItem("shop1", "potion"));
            Assert.IsNull(_shop.GetItem("shop1", "potion"));
        }
    }
}
