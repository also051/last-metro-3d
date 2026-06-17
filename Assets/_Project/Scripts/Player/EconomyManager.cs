// ============================================================================
// EconomyManager — 经济系统管理器
// 货币管理、交易、折扣、经济平衡
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Foundation;

namespace LastMetro.Player
{
    /// <summary>货币类型</summary>
    public enum CurrencyType
    {
        Coins,      // 普通货币
        Tokens,     // 代币（高级货币）
        Tickets     // 票据（特殊货币）
    }

    /// <summary>交易结果</summary>
    public enum TransactionResult
    {
        Success,
        InsufficientFunds,
        ItemNotFound,
        OutOfStock,
        InvalidQuantity,
        ShopClosed,
        DiscountExpired
    }

    /// <summary>交易记录</summary>
    public struct TransactionRecord
    {
        public string ItemId;
        public int Quantity;
        public int UnitPrice;
        public int TotalPrice;
        public CurrencyType Currency;
        public bool IsBuy; // true=购买, false=出售
        public float Timestamp;
    }

    /// <summary>折扣</summary>
    public struct Discount
    {
        public string Id;
        public string ItemId;       // null=全局折扣
        public float Multiplier;    // 0.8 = 8折
        public float ExpiryTime;
        public int MaxUses;
        public int UsedCount;

        public bool IsExpired(float currentTime) => currentTime >= ExpiryTime;
        public bool IsMaxedOut => MaxUses > 0 && UsedCount >= MaxUses;
    }

    /// <summary>经济管理器</summary>
    public sealed class EconomyManager
    {
        private readonly Dictionary<CurrencyType, long> _balances = new Dictionary<CurrencyType, long>();
        private readonly List<TransactionRecord> _history = new List<TransactionRecord>();
        private readonly List<Discount> _activeDiscounts = new List<Discount>();
        private readonly Func<float> _getTime;

        public event Action<CurrencyType, long, long> OnBalanceChanged; // type, old, new
        public event Action<TransactionRecord> OnTransactionCompleted;
        public event Action<Discount> OnDiscountApplied;
        public event Action<Discount> OnDiscountExpired;

        public EconomyManager(Func<float> getTime)
        {
            _getTime = getTime ?? throw new ArgumentNullException(nameof(getTime));
        }

        // ---- 货币管理 ----

        /// <summary>获取余额</summary>
        public long GetBalance(CurrencyType type)
        {
            return _balances.TryGetValue(type, out var balance) ? balance : 0;
        }

        /// <summary>设置余额</summary>
        public void SetBalance(CurrencyType type, long amount)
        {
            long old = GetBalance(type);
            _balances[type] = Math.Max(0, amount);
            OnBalanceChanged?.Invoke(type, old, _balances[type]);
        }

        /// <summary>增加货币</summary>
        public void AddCurrency(CurrencyType type, long amount)
        {
            if (amount <= 0) return;
            long old = GetBalance(type);
            _balances[type] = old + amount;
            OnBalanceChanged?.Invoke(type, old, _balances[type]);
        }

        /// <summary>扣除货币</summary>
        public bool SpendCurrency(CurrencyType type, long amount)
        {
            if (amount <= 0) return false;
            long current = GetBalance(type);
            if (current < amount) return false;

            _balances[type] = current - amount;
            OnBalanceChanged?.Invoke(type, current, _balances[type]);
            return true;
        }

        /// <summary>检查是否有足够货币</summary>
        public bool CanAfford(CurrencyType type, long amount)
        {
            return GetBalance(type) >= amount;
        }

        // ---- 折扣 ----

        /// <summary>添加折扣</summary>
        public void AddDiscount(Discount discount)
        {
            _activeDiscounts.Add(discount);
        }

        /// <summary>移除折扣</summary>
        public bool RemoveDiscount(string discountId)
        {
            return _activeDiscounts.RemoveAll(d => d.Id == discountId) > 0;
        }

        /// <summary>获取物品的有效折扣倍率</summary>
        public float GetEffectiveDiscount(string itemId)
        {
            float bestMultiplier = 1f;
            float now = _getTime();

            for (int i = _activeDiscounts.Count - 1; i >= 0; i--)
            {
                var d = _activeDiscounts[i];
                if (d.IsExpired(now) || d.IsMaxedOut)
                {
                    if (d.IsExpired(now))
                        OnDiscountExpired?.Invoke(d);
                    _activeDiscounts.RemoveAt(i);
                    continue;
                }

                if (d.ItemId == null || d.ItemId == itemId)
                {
                    if (d.Multiplier < bestMultiplier)
                        bestMultiplier = d.Multiplier;
                }
            }

            return bestMultiplier;
        }

        /// <summary>应用折扣到价格</summary>
        public int ApplyDiscount(string itemId, int basePrice)
        {
            float multiplier = GetEffectiveDiscount(itemId);
            return (int)Math.Round(basePrice * multiplier);
        }

        /// <summary>使用折扣</summary>
        public void UseDiscount(string discountId)
        {
            for (int i = 0; i < _activeDiscounts.Count; i++)
            {
                if (_activeDiscounts[i].Id == discountId)
                {
                    var d = _activeDiscounts[i];
                    d.UsedCount++;
                    _activeDiscounts[i] = d;
                    OnDiscountApplied?.Invoke(d);
                    return;
                }
            }
        }

        /// <summary>获取活跃折扣列表</summary>
        public IReadOnlyList<Discount> GetActiveDiscounts() => _activeDiscounts;

        // ---- 交易历史 ----

        /// <summary>记录交易</summary>
        public void RecordTransaction(TransactionRecord record)
        {
            record.Timestamp = _getTime();
            _history.Add(record);
            OnTransactionCompleted?.Invoke(record);
        }

        /// <summary>获取交易历史</summary>
        public IReadOnlyList<TransactionRecord> GetHistory() => _history;

        /// <summary>获取指定物品的交易历史</summary>
        public List<TransactionRecord> GetItemHistory(string itemId)
        {
            var result = new List<TransactionRecord>();
            for (int i = 0; i < _history.Count; i++)
            {
                if (_history[i].ItemId == itemId)
                    result.Add(_history[i]);
            }
            return result;
        }

        /// <summary>获取总消费</summary>
        public long GetTotalSpent(CurrencyType currency)
        {
            long total = 0;
            for (int i = 0; i < _history.Count; i++)
            {
                if (_history[i].IsBuy && _history[i].Currency == currency)
                    total += _history[i].TotalPrice;
            }
            return total;
        }

        /// <summary>获取总收入</summary>
        public long GetTotalEarned(CurrencyType currency)
        {
            long total = 0;
            for (int i = 0; i < _history.Count; i++)
            {
                if (!_history[i].IsBuy && _history[i].Currency == currency)
                    total += _history[i].TotalPrice;
            }
            return total;
        }

        /// <summary>清除历史</summary>
        public void ClearHistory()
        {
            _history.Clear();
        }

        // ---- 重置 ----

        /// <summary>重置所有余额</summary>
        public void ResetAll()
        {
            _balances.Clear();
            _activeDiscounts.Clear();
            _history.Clear();
        }
    }
}
