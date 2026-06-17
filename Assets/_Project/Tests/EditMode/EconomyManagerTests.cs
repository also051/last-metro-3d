// ============================================================================
// EconomyManagerTests — 经济管理器测试
// ============================================================================

using NUnit.Framework;
using LastMetro.Player;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class EconomyManagerTests
    {
        private float _time;
        private EconomyManager _economy;

        [SetUp]
        public void SetUp()
        {
            _time = 100f;
            _economy = new EconomyManager(() => _time);
        }

        // ---- 货币 ----

        [Test]
        public void GetBalance_DefaultIsZero()
        {
            Assert.AreEqual(0, _economy.GetBalance(CurrencyType.Coins));
        }

        [Test]
        public void SetBalance_StoresValue()
        {
            _economy.SetBalance(CurrencyType.Coins, 500);
            Assert.AreEqual(500, _economy.GetBalance(CurrencyType.Coins));
        }

        [Test]
        public void SetBalance_FiresEvent()
        {
            long? oldVal = null, newVal = null;
            _economy.OnBalanceChanged += (_, o, n) => { oldVal = o; newVal = n; };
            _economy.SetBalance(CurrencyType.Coins, 500);
            Assert.AreEqual(0, oldVal);
            Assert.AreEqual(500, newVal);
        }

        [Test]
        public void SetBalance_Negative_ClampedToZero()
        {
            _economy.SetBalance(CurrencyType.Coins, -100);
            Assert.AreEqual(0, _economy.GetBalance(CurrencyType.Coins));
        }

        [Test]
        public void AddCurrency_IncreasesBalance()
        {
            _economy.SetBalance(CurrencyType.Coins, 100);
            _economy.AddCurrency(CurrencyType.Coins, 50);
            Assert.AreEqual(150, _economy.GetBalance(CurrencyType.Coins));
        }

        [Test]
        public void AddCurrency_Negative_DoesNothing()
        {
            _economy.SetBalance(CurrencyType.Coins, 100);
            _economy.AddCurrency(CurrencyType.Coins, -50);
            Assert.AreEqual(100, _economy.GetBalance(CurrencyType.Coins));
        }

        [Test]
        public void SpendCurrency_DecreasesBalance()
        {
            _economy.SetBalance(CurrencyType.Coins, 100);
            Assert.IsTrue(_economy.SpendCurrency(CurrencyType.Coins, 30));
            Assert.AreEqual(70, _economy.GetBalance(CurrencyType.Coins));
        }

        [Test]
        public void SpendCurrency_Insufficient_ReturnsFalse()
        {
            _economy.SetBalance(CurrencyType.Coins, 100);
            Assert.IsFalse(_economy.SpendCurrency(CurrencyType.Coins, 200));
            Assert.AreEqual(100, _economy.GetBalance(CurrencyType.Coins));
        }

        [Test]
        public void SpendCurrency_Negative_ReturnsFalse()
        {
            _economy.SetBalance(CurrencyType.Coins, 100);
            Assert.IsFalse(_economy.SpendCurrency(CurrencyType.Coins, -10));
        }

        [Test]
        public void CanAfford_WhenEnough_ReturnsTrue()
        {
            _economy.SetBalance(CurrencyType.Coins, 100);
            Assert.IsTrue(_economy.CanAfford(CurrencyType.Coins, 100));
        }

        [Test]
        public void CanAfford_WhenNotEnough_ReturnsFalse()
        {
            _economy.SetBalance(CurrencyType.Coins, 50);
            Assert.IsFalse(_economy.CanAfford(CurrencyType.Coins, 100));
        }

        [Test]
        public void MultipleCurrencies_Independent()
        {
            _economy.SetBalance(CurrencyType.Coins, 100);
            _economy.SetBalance(CurrencyType.Tokens, 50);
            _economy.SpendCurrency(CurrencyType.Coins, 30);
            Assert.AreEqual(70, _economy.GetBalance(CurrencyType.Coins));
            Assert.AreEqual(50, _economy.GetBalance(CurrencyType.Tokens));
        }

        // ---- 折扣 ----

        [Test]
        public void ApplyDiscount_NoDiscount_ReturnsOriginal()
        {
            Assert.AreEqual(100, _economy.ApplyDiscount("item1", 100));
        }

        [Test]
        public void ApplyDiscount_GlobalDiscount_Applies()
        {
            _economy.AddDiscount(new Discount
            {
                Id = "d1",
                ItemId = null,
                Multiplier = 0.8f,
                ExpiryTime = 999f
            });
            Assert.AreEqual(80, _economy.ApplyDiscount("item1", 100));
        }

        [Test]
        public void ApplyDiscount_ItemSpecific_AppliesOnlyToItem()
        {
            _economy.AddDiscount(new Discount
            {
                Id = "d1",
                ItemId = "item1",
                Multiplier = 0.5f,
                ExpiryTime = 999f
            });
            Assert.AreEqual(50, _economy.ApplyDiscount("item1", 100));
            Assert.AreEqual(100, _economy.ApplyDiscount("item2", 100));
        }

        [Test]
        public void ApplyDiscount_Expired_DoesNotApply()
        {
            _economy.AddDiscount(new Discount
            {
                Id = "d1",
                ItemId = null,
                Multiplier = 0.5f,
                ExpiryTime = 50f
            });
            _time = 100f;
            Assert.AreEqual(100, _economy.ApplyDiscount("item1", 100));
        }

        [Test]
        public void ApplyDiscount_BestDiscount_Selected()
        {
            _economy.AddDiscount(new Discount { Id = "d1", ItemId = null, Multiplier = 0.9f, ExpiryTime = 999f });
            _economy.AddDiscount(new Discount { Id = "d2", ItemId = null, Multiplier = 0.5f, ExpiryTime = 999f });
            Assert.AreEqual(50, _economy.ApplyDiscount("item1", 100));
        }

        [Test]
        public void RemoveDiscount_RemovesDiscount()
        {
            _economy.AddDiscount(new Discount { Id = "d1", ItemId = null, Multiplier = 0.5f, ExpiryTime = 999f });
            _economy.RemoveDiscount("d1");
            Assert.AreEqual(100, _economy.ApplyDiscount("item1", 100));
        }

        [Test]
        public void UseDiscount_IncrementsUseCount()
        {
            _economy.AddDiscount(new Discount { Id = "d1", ItemId = null, Multiplier = 0.8f, ExpiryTime = 999f, MaxUses = 2 });
            _economy.UseDiscount("d1");
            Assert.AreEqual(1, _economy.GetActiveDiscounts()[0].UsedCount);
        }

        [Test]
        public void Discount_MaxedOut_DoesNotApply()
        {
            _economy.AddDiscount(new Discount { Id = "d1", ItemId = null, Multiplier = 0.5f, ExpiryTime = 999f, MaxUses = 1 });
            _economy.UseDiscount("d1");
            Assert.AreEqual(100, _economy.ApplyDiscount("item1", 100));
        }

        // ---- 交易历史 ----

        [Test]
        public void RecordTransaction_AddsToHistory()
        {
            _economy.RecordTransaction(new TransactionRecord { ItemId = "sword", Quantity = 1, TotalPrice = 100 });
            Assert.AreEqual(1, _economy.GetHistory().Count);
        }

        [Test]
        public void RecordTransaction_FiresEvent()
        {
            bool fired = false;
            _economy.OnTransactionCompleted += _ => fired = true;
            _economy.RecordTransaction(new TransactionRecord { ItemId = "x" });
            Assert.IsTrue(fired);
        }

        [Test]
        public void GetItemHistory_FiltersCorrectly()
        {
            _economy.RecordTransaction(new TransactionRecord { ItemId = "sword" });
            _economy.RecordTransaction(new TransactionRecord { ItemId = "shield" });
            _economy.RecordTransaction(new TransactionRecord { ItemId = "sword" });
            Assert.AreEqual(2, _economy.GetItemHistory("sword").Count);
        }

        [Test]
        public void GetTotalSpent_SumsBuys()
        {
            _economy.RecordTransaction(new TransactionRecord { IsBuy = true, Currency = CurrencyType.Coins, TotalPrice = 100 });
            _economy.RecordTransaction(new TransactionRecord { IsBuy = true, Currency = CurrencyType.Coins, TotalPrice = 200 });
            _economy.RecordTransaction(new TransactionRecord { IsBuy = false, Currency = CurrencyType.Coins, TotalPrice = 50 });
            Assert.AreEqual(300, _economy.GetTotalSpent(CurrencyType.Coins));
        }

        [Test]
        public void GetTotalEarned_SumsSells()
        {
            _economy.RecordTransaction(new TransactionRecord { IsBuy = false, Currency = CurrencyType.Coins, TotalPrice = 50 });
            _economy.RecordTransaction(new TransactionRecord { IsBuy = true, Currency = CurrencyType.Coins, TotalPrice = 100 });
            Assert.AreEqual(50, _economy.GetTotalEarned(CurrencyType.Coins));
        }

        [Test]
        public void ClearHistory_RemovesAll()
        {
            _economy.RecordTransaction(new TransactionRecord { ItemId = "x" });
            _economy.ClearHistory();
            Assert.AreEqual(0, _economy.GetHistory().Count);
        }

        // ---- 重置 ----

        [Test]
        public void ResetAll_ClearsEverything()
        {
            _economy.SetBalance(CurrencyType.Coins, 100);
            _economy.AddDiscount(new Discount { Id = "d1" });
            _economy.RecordTransaction(new TransactionRecord { ItemId = "x" });
            _economy.ResetAll();
            Assert.AreEqual(0, _economy.GetBalance(CurrencyType.Coins));
            Assert.AreEqual(0, _economy.GetActiveDiscounts().Count);
            Assert.AreEqual(0, _economy.GetHistory().Count);
        }
    }
}
