// ============================================================================
// AchievementNotifierTests — 成就通知器测试
// ============================================================================

using NUnit.Framework;
using LastMetro.UI;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class AchievementNotifierTests
    {
        private float _time;
        private AchievementNotifier _notifier;

        [SetUp]
        public void SetUp()
        {
            _time = 100f;
            _notifier = new AchievementNotifier(() => _time);
        }

        private AchievementDefinition CreateDef(string id, int points = 10)
        {
            return new AchievementDefinition(id)
            {
                NameKey = $"name_{id}",
                DescriptionKey = $"desc_{id}",
                IconId = $"icon_{id}",
                PointValue = points,
                Condition = AchievementCondition.Flag("f")
            };
        }

        [Test]
        public void Enqueue_ShowsImmediately()
        {
            _notifier.Enqueue(CreateDef("a1"));
            Assert.IsNotNull(_notifier.CurrentNotification);
            Assert.AreEqual("a1", _notifier.CurrentNotification.Value.AchievementId);
        }

        [Test]
        public void Enqueue_FiresShownEvent()
        {
            string shownId = null;
            _notifier.OnNotificationShown += n => shownId = n.AchievementId;
            _notifier.Enqueue(CreateDef("a1"));
            Assert.AreEqual("a1", shownId);
        }

        [Test]
        public void Enqueue_Second_Queues()
        {
            _notifier.Enqueue(CreateDef("a1"));
            _notifier.Enqueue(CreateDef("a2"));
            Assert.AreEqual(1, _notifier.QueueCount);
        }

        [Test]
        public void Enqueue_Second_FiresQueuedEvent()
        {
            string queuedId = null;
            _notifier.OnNotificationQueued += n => queuedId = n.AchievementId;
            _notifier.Enqueue(CreateDef("a1"));
            _notifier.Enqueue(CreateDef("a2"));
            Assert.AreEqual("a2", queuedId);
        }

        [Test]
        public void Enqueue_Disabled_DoesNothing()
        {
            _notifier.Disabled = true;
            _notifier.Enqueue(CreateDef("a1"));
            Assert.IsNull(_notifier.CurrentNotification);
        }

        [Test]
        public void DismissCurrent_ClearsCurrent()
        {
            _notifier.Enqueue(CreateDef("a1"));
            _notifier.DismissCurrent();
            Assert.IsNull(_notifier.CurrentNotification);
        }

        [Test]
        public void DismissCurrent_FiresDismissedEvent()
        {
            string dismissedId = null;
            _notifier.OnNotificationDismissed += n => dismissedId = n.AchievementId;
            _notifier.Enqueue(CreateDef("a1"));
            _notifier.DismissCurrent();
            Assert.AreEqual("a1", dismissedId);
        }

        [Test]
        public void DismissCurrent_NoCurrent_ReturnsFalse()
        {
            Assert.IsFalse(_notifier.DismissCurrent());
        }

        [Test]
        public void DismissCurrent_ShowsNextFromQueue()
        {
            _notifier.Enqueue(CreateDef("a1"));
            _notifier.Enqueue(CreateDef("a2"));
            _notifier.DismissCurrent();
            Assert.AreEqual("a2", _notifier.CurrentNotification.Value.AchievementId);
        }

        [Test]
        public void DismissCurrent_FiresShownForNext()
        {
            string shownId = null;
            _notifier.OnNotificationShown += n => shownId = n.AchievementId;
            _notifier.Enqueue(CreateDef("a1"));
            _notifier.Enqueue(CreateDef("a2"));
            _notifier.DismissCurrent();
            Assert.AreEqual("a2", shownId);
        }

        [Test]
        public void Tick_ExpiresCurrent()
        {
            _notifier.Enqueue(CreateDef("a1"));
            _time += 5f;
            _notifier.Tick(1f);
            Assert.IsNull(_notifier.CurrentNotification);
        }

        [Test]
        public void Tick_NotYet_DoesNotExpire()
        {
            _notifier.Enqueue(CreateDef("a1"));
            _time += 2f;
            _notifier.Tick(1f);
            Assert.IsNotNull(_notifier.CurrentNotification);
        }

        [Test]
        public void Tick_Expiry_ShowsNext()
        {
            _notifier.Enqueue(CreateDef("a1"));
            _notifier.Enqueue(CreateDef("a2"));
            _time += 5f;
            _notifier.Tick(1f);
            Assert.AreEqual("a2", _notifier.CurrentNotification.Value.AchievementId);
        }

        [Test]
        public void SkipAll_ClearsQueueAndCurrent()
        {
            _notifier.Enqueue(CreateDef("a1"));
            _notifier.Enqueue(CreateDef("a2"));
            _notifier.Enqueue(CreateDef("a3"));
            _notifier.SkipAll();
            Assert.IsNull(_notifier.CurrentNotification);
            Assert.AreEqual(0, _notifier.QueueCount);
        }

        [Test]
        public void SkipAll_FiresDismissedForCurrent()
        {
            string dismissedId = null;
            _notifier.OnNotificationDismissed += n => dismissedId = n.AchievementId;
            _notifier.Enqueue(CreateDef("a1"));
            _notifier.SkipAll();
            Assert.AreEqual("a1", dismissedId);
        }

        [Test]
        public void HasPending_TrueWhenCurrent()
        {
            _notifier.Enqueue(CreateDef("a1"));
            Assert.IsTrue(_notifier.HasPending);
        }

        [Test]
        public void HasPending_TrueWhenQueued()
        {
            _notifier.Enqueue(CreateDef("a1"));
            _notifier.Enqueue(CreateDef("a2"));
            _notifier.DismissCurrent();
            Assert.IsTrue(_notifier.HasPending);
        }

        [Test]
        public void HasPending_FalseWhenEmpty()
        {
            Assert.IsFalse(_notifier.HasPending);
        }

        [Test]
        public void GetRemainingTime_ReturnsCorrectValue()
        {
            _notifier.DisplayDuration = 5f;
            _notifier.Enqueue(CreateDef("a1"));
            _time += 2f;
            Assert.AreEqual(3f, _notifier.GetRemainingTime(), 0.1f);
        }

        [Test]
        public void GetRemainingTime_NoCurrent_ReturnsZero()
        {
            Assert.AreEqual(0f, _notifier.GetRemainingTime());
        }

        [Test]
        public void DisplayDuration_MinimumIsOne()
        {
            _notifier.DisplayDuration = 0.5f;
            Assert.AreEqual(1f, _notifier.DisplayDuration);
        }

        [Test]
        public void AttachTo_AutoEnqueues()
        {
            var manager = new AchievementManager(() => _time);
            manager.Register(CreateDef("a1"));
            _notifier.AttachTo(manager);
            manager.Unlock("a1");
            Assert.IsNotNull(_notifier.CurrentNotification);
            Assert.AreEqual("a1", _notifier.CurrentNotification.Value.AchievementId);
        }

        [Test]
        public void DetachFrom_StopsAutoEnqueue()
        {
            var manager = new AchievementManager(() => _time);
            manager.Register(CreateDef("a1"));
            _notifier.AttachTo(manager);
            _notifier.DetachFrom(manager);
            manager.Unlock("a1");
            Assert.IsNull(_notifier.CurrentNotification);
        }

        [Test]
        public void Notification_HasCorrectData()
        {
            var def = CreateDef("a1", 25);
            _notifier.Enqueue(def);
            var n = _notifier.CurrentNotification.Value;
            Assert.AreEqual("a1", n.AchievementId);
            Assert.AreEqual("name_a1", n.NameKey);
            Assert.AreEqual("icon_a1", n.IconId);
            Assert.AreEqual(25, n.PointValue);
        }
    }
}
