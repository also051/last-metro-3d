// ============================================================================
// SubtitleManagerTests — 字幕管理器测试
// ============================================================================

using NUnit.Framework;
using System.Collections.Generic;
using LastMetro.UI;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class SubtitleManagerTests
    {
        private float _time;
        private SubtitleManager _manager;

        [SetUp]
        public void SetUp()
        {
            _time = 0f;
            _manager = new SubtitleManager(() => _time);
        }

        [Test]
        public void Add_ReturnsUniqueId()
        {
            int id1 = _manager.Add("A", "text1", 1f);
            int id2 = _manager.Add("B", "text2", 1f);
            Assert.AreNotEqual(id1, id2);
        }

        [Test]
        public void Add_IncreasesActiveCount()
        {
            _manager.Add("A", "text", 1f);
            Assert.AreEqual(1, _manager.ActiveSubtitles.Count);
        }

        [Test]
        public void Add_Disabled_ReturnsNegativeOne()
        {
            _manager.Enabled = false;
            int id = _manager.Add("A", "text", 1f);
            Assert.AreEqual(-1, id);
        }

        [Test]
        public void Add_EmptyText_ReturnsNegativeOne()
        {
            int id = _manager.Add("A", "", 1f);
            Assert.AreEqual(-1, id);
        }

        [Test]
        public void Add_NullText_ReturnsNegativeOne()
        {
            int id = _manager.Add("A", null, 1f);
            Assert.AreEqual(-1, id);
        }

        [Test]
        public void Add_DurationClampedToMinimum()
        {
            int id = _manager.Add("A", "text", 0.1f);
            var entry = _manager.ActiveSubtitles[0];
            Assert.AreEqual(0.5f, entry.Duration);
        }

        [Test]
        public void Add_ExceedsMaxActive_Queues()
        {
            _manager.MaxActive = 2;
            _manager.Add("A", "t1", 1f);
            _manager.Add("B", "t2", 1f);
            _manager.Add("C", "t3", 1f); // queued
            Assert.AreEqual(2, _manager.ActiveSubtitles.Count);
        }

        [Test]
        public void Add_ExceedsMaxActive_ReplacesLowerPriority()
        {
            _manager.MaxActive = 1;
            _manager.Add("A", "low", 1f, SubtitlePriority.Low);
            _manager.Add("B", "high", 1f, SubtitlePriority.High);
            Assert.AreEqual(1, _manager.ActiveSubtitles.Count);
            Assert.AreEqual("high", _manager.ActiveSubtitles[0].Text);
        }

        [Test]
        public void Remove_ExistingId_ReturnsTrue()
        {
            int id = _manager.Add("A", "text", 1f);
            Assert.IsTrue(_manager.Remove(id));
            Assert.AreEqual(0, _manager.ActiveSubtitles.Count);
        }

        [Test]
        public void Remove_NonExistingId_ReturnsFalse()
        {
            Assert.IsFalse(_manager.Remove(999));
        }

        [Test]
        public void ClearAll_RemovesAll()
        {
            _manager.Add("A", "t1", 1f);
            _manager.Add("B", "t2", 1f);
            _manager.ClearAll();
            Assert.AreEqual(0, _manager.ActiveSubtitles.Count);
        }

        [Test]
        public void Tick_ExpiredSubtitlesRemoved()
        {
            _manager.Add("A", "text", 1f);
            _manager.Tick(1.5f);
            Assert.AreEqual(0, _manager.ActiveSubtitles.Count);
        }

        [Test]
        public void Tick_PartialElapsed_KeepsSubtitle()
        {
            _manager.Add("A", "text", 2f);
            _manager.Tick(1f);
            Assert.AreEqual(1, _manager.ActiveSubtitles.Count);
        }

        [Test]
        public void Tick_Disabled_DoesNothing()
        {
            _manager.Add("A", "text", 1f);
            _manager.Enabled = false;
            _manager.Tick(2f);
            // disabled clears all, so count is 0 from the disable
            Assert.AreEqual(0, _manager.ActiveSubtitles.Count);
        }

        [Test]
        public void Tick_QueueProcessed_WhenSlotFrees()
        {
            _manager.MaxActive = 1;
            _manager.Add("A", "first", 1f);
            _manager.Add("B", "second", 2f); // queued
            _manager.Tick(1.5f); // first expires
            Assert.AreEqual(1, _manager.ActiveSubtitles.Count);
            Assert.AreEqual("second", _manager.ActiveSubtitles[0].Text);
        }

        [Test]
        public void OnSubtitlesChanged_Fired()
        {
            bool fired = false;
            _manager.OnSubtitlesChanged += _ => fired = true;
            _manager.Add("A", "text", 1f);
            Assert.IsTrue(fired);
        }

        [Test]
        public void OnEnabledChanged_Fired()
        {
            bool fired = false;
            _manager.OnEnabledChanged += v => fired = true;
            _manager.Enabled = false;
            Assert.IsTrue(fired);
        }

        [Test]
        public void MaxActive_MinimumIsOne()
        {
            _manager.MaxActive = 0;
            Assert.AreEqual(1, _manager.MaxActive);
        }

        [Test]
        public void Style_Set_FiresEvent()
        {
            SubtitleStyle? received = null;
            _manager.OnStyleChanged += s => received = s;
            var style = SubtitleStyle.Default;
            style.FontSize = 32f;
            _manager.Style = style;
            Assert.IsNotNull(received);
            Assert.AreEqual(32f, received.Value.FontSize);
        }

        [Test]
        public void PriorityOrdering_HigherKeepsWhenFull()
        {
            _manager.MaxActive = 1;
            _manager.Add("A", "critical", 1f, SubtitlePriority.Critical);
            _manager.Add("B", "normal", 1f, SubtitlePriority.Normal);
            Assert.AreEqual("critical", _manager.ActiveSubtitles[0].Text);
        }
    }
}
