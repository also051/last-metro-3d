// ============================================================================
// StatisticsAggregatorTests — 统计聚合器测试
// ============================================================================

using NUnit.Framework;
using LastMetro.Core;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class StatisticsAggregatorTests
    {
        private float _time;
        private StatisticsAggregator _stats;

        [SetUp]
        public void SetUp()
        {
            _time = 100f;
            _stats = new StatisticsAggregator(() => _time);
        }

        // ---- 计数器 ----

        [Test]
        public void Increment_IncreasesCount()
        {
            _stats.Increment("kills");
            _stats.Increment("kills");
            Assert.AreEqual(2, _stats.GetCounter("kills"));
        }

        [Test]
        public void Increment_ByAmount()
        {
            _stats.Increment("score", 100);
            Assert.AreEqual(100, _stats.GetCounter("score"));
        }

        [Test]
        public void Increment_DefaultAmount_IsOne()
        {
            _stats.Increment("x");
            Assert.AreEqual(1, _stats.GetCounter("x"));
        }

        [Test]
        public void SetCounter_SetsValue()
        {
            _stats.SetCounter("hp", 100);
            Assert.AreEqual(100, _stats.GetCounter("hp"));
        }

        [Test]
        public void SetCounter_TracksDelta()
        {
            _stats.SetCounter("hp", 100);
            _stats.SetCounter("hp", 80);
            var entry = _stats.GetStat("hp").Value;
            Assert.AreEqual(80, entry.Count);
            Assert.AreEqual(-20, entry.LastValue);
        }

        // ---- 仪表 ----

        [Test]
        public void SetGauge_SetsValue()
        {
            _stats.SetGauge("fps", 60.5);
            Assert.AreEqual(60.5, _stats.GetStat("fps").Value.LastValue);
        }

        [Test]
        public void SetGauge_TracksMinMax()
        {
            _stats.SetGauge("fps", 30);
            _stats.SetGauge("fps", 60);
            _stats.SetGauge("fps", 45);
            Assert.AreEqual(30, _stats.GetMin("fps"));
            Assert.AreEqual(60, _stats.GetMax("fps"));
        }

        [Test]
        public void SetGauge_TracksAverage()
        {
            _stats.SetGauge("fps", 30);
            _stats.SetGauge("fps", 60);
            Assert.AreEqual(45, _stats.GetAverage("fps"), 0.01);
        }

        // ---- 计时器 ----

        [Test]
        public void RecordTiming_RecordsValue()
        {
            _stats.RecordTiming("load_time", 1500);
            Assert.AreEqual(1, _stats.GetStat("load_time").Value.Count);
        }

        [Test]
        public void RecordTiming_TracksMinMax()
        {
            _stats.RecordTiming("frame", 16);
            _stats.RecordTiming("frame", 33);
            _stats.RecordTiming("frame", 8);
            Assert.AreEqual(8, _stats.GetMin("frame"));
            Assert.AreEqual(33, _stats.GetMax("frame"));
        }

        [Test]
        public void RecordTiming_TracksAverage()
        {
            _stats.RecordTiming("frame", 16);
            _stats.RecordTiming("frame", 20);
            Assert.AreEqual(18, _stats.GetAverage("frame"), 0.01);
        }

        // ---- 分布 ----

        [Test]
        public void RecordValue_RecordsValue()
        {
            _stats.RecordValue("distance", 100);
            Assert.AreEqual(1, _stats.GetStat("distance").Value.Count);
        }

        [Test]
        public void RecordValue_TracksSum()
        {
            _stats.RecordValue("distance", 100);
            _stats.RecordValue("distance", 200);
            Assert.AreEqual(300, _stats.GetStat("distance").Value.Sum);
        }

        // ---- 查询 ----

        [Test]
        public void GetStat_NonExisting_ReturnsNull()
        {
            Assert.IsNull(_stats.GetStat("unknown"));
        }

        [Test]
        public void GetCounter_NonExisting_ReturnsZero()
        {
            Assert.AreEqual(0, _stats.GetCounter("unknown"));
        }

        [Test]
        public void GetAverage_NonExisting_ReturnsZero()
        {
            Assert.AreEqual(0, _stats.GetAverage("unknown"));
        }

        [Test]
        public void GetMax_NonExisting_ReturnsMinValue()
        {
            Assert.AreEqual(double.MinValue, _stats.GetMax("unknown"));
        }

        [Test]
        public void GetMin_NonExisting_ReturnsMaxValue()
        {
            Assert.AreEqual(double.MaxValue, _stats.GetMin("unknown"));
        }

        [Test]
        public void GetAllKeys_ReturnsAllKeys()
        {
            _stats.Increment("a");
            _stats.Increment("b");
            var keys = _stats.GetAllKeys();
            Assert.AreEqual(2, keys.Count);
            Assert.IsTrue(keys.Contains("a"));
            Assert.IsTrue(keys.Contains("b"));
        }

        [Test]
        public void StatCount_ReturnsCorrectCount()
        {
            _stats.Increment("a");
            _stats.Increment("b");
            _stats.Increment("a"); // duplicate
            Assert.AreEqual(2, _stats.StatCount);
        }

        [Test]
        public void TotalEvents_Increments()
        {
            _stats.Increment("a");
            _stats.SetGauge("b", 5);
            _stats.RecordTiming("c", 10);
            Assert.AreEqual(3, _stats.TotalEvents);
        }

        [Test]
        public void OnStatUpdated_Fires()
        {
            string firedKey = null;
            _stats.OnStatUpdated += (k, _) => firedKey = k;
            _stats.Increment("kills");
            Assert.AreEqual("kills", firedKey);
        }

        [Test]
        public void GetByPrefix_FiltersCorrectly()
        {
            _stats.Increment("player.kills");
            _stats.Increment("player.deaths");
            _stats.Increment("enemy.kills");
            var filtered = _stats.GetByPrefix("player.");
            Assert.AreEqual(2, filtered.Count);
        }

        [Test]
        public void GetByPrefix_Empty_ReturnsEmpty()
        {
            _stats.Increment("x");
            Assert.AreEqual(0, _stats.GetByPrefix("none.").Count);
        }

        // ---- 快照 ----

        [Test]
        public void GetSnapshot_CapturesState()
        {
            _stats.Increment("a");
            _stats.SetGauge("b", 5);
            var snapshot = _stats.GetSnapshot();
            Assert.AreEqual(2, snapshot.Entries.Count);
            Assert.AreEqual(2, snapshot.TotalEvents);
        }

        [Test]
        public void GetSnapshot_IndependentCopy()
        {
            _stats.Increment("a");
            var snapshot = _stats.GetSnapshot();
            _stats.Increment("a");
            Assert.AreEqual(1, snapshot.Entries["a"].Count); // 不变
            Assert.AreEqual(2, _stats.GetCounter("a"));      // 已更新
        }

        // ---- 管理 ----

        [Test]
        public void Reset_RemovesKey()
        {
            _stats.Increment("a");
            _stats.Reset("a");
            Assert.IsNull(_stats.GetStat("a"));
        }

        [Test]
        public void ResetAll_ClearsEverything()
        {
            _stats.Increment("a");
            _stats.Increment("b");
            _stats.ResetAll();
            Assert.AreEqual(0, _stats.StatCount);
            Assert.AreEqual(0, _stats.TotalEvents);
        }

        [Test]
        public void Export_CapturesData()
        {
            _stats.Increment("a");
            var exported = _stats.Export();
            Assert.AreEqual(1, exported["a"].Count);
        }

        [Test]
        public void Import_RestoresData()
        {
            _stats.Increment("a");
            var exported = _stats.Export();
            _stats.ResetAll();
            _stats.Import(exported);
            Assert.AreEqual(1, _stats.GetCounter("a"));
        }

        [Test]
        public void Import_Null_DoesNothing()
        {
            _stats.Import(null);
            Assert.AreEqual(0, _stats.StatCount);
        }

        [Test]
        public void Entry_Average_WhenZeroCount()
        {
            var entry = new StatEntry { Count = 0, Sum = 100 };
            Assert.AreEqual(0, entry.Average);
        }
    }
}
