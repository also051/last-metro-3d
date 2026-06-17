// ============================================================================
// HintSystemTests — 提示系统测试
// ============================================================================

using NUnit.Framework;
using LastMetro.UI;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class HintSystemTests
    {
        private float _time;
        private HintSystem _hints;

        [SetUp]
        public void SetUp()
        {
            _time = 100f;
            _hints = new HintSystem(() => _time);
        }

        private HintDefinition CreateHint(string id, float duration = 5f, float cooldown = 30f, int maxShows = 3)
        {
            return new HintDefinition(id)
            {
                TextKey = $"hint_{id}",
                DisplayDuration = duration,
                Cooldown = cooldown,
                MaxShowCount = maxShows
            };
        }

        // ---- 注册 ----

        [Test]
        public void Register_CanShow()
        {
            _hints.Register(CreateHint("h1"));
            Assert.IsTrue(_hints.TryShow("h1"));
        }

        [Test]
        public void Register_Unknown_ReturnsFalse()
        {
            Assert.IsFalse(_hints.TryShow("unknown"));
        }

        [Test]
        public void Unregister_RemovesHint()
        {
            _hints.Register(CreateHint("h1"));
            _hints.Unregister("h1");
            Assert.IsFalse(_hints.TryShow("h1"));
        }

        [Test]
        public void RegisterAll_RegistersMultiple()
        {
            _hints.RegisterAll(new[] { CreateHint("h1"), CreateHint("h2") });
            Assert.IsTrue(_hints.TryShow("h1"));
        }

        // ---- 显示 ----

        [Test]
        public void TryShow_SetsActiveHint()
        {
            _hints.Register(CreateHint("h1"));
            _hints.TryShow("h1");
            Assert.AreEqual("h1", _hints.ActiveHintId);
        }

        [Test]
        public void TryShow_FiresEvent()
        {
            string shownId = null;
            _hints.OnHintShown += def => shownId = def.Id;
            _hints.Register(CreateHint("h1"));
            _hints.TryShow("h1");
            Assert.AreEqual("h1", shownId);
        }

        [Test]
        public void TryShow_FiresActiveHintChanged()
        {
            string changedId = "not_called";
            _hints.OnActiveHintChanged += id => changedId = id;
            _hints.Register(CreateHint("h1"));
            _hints.TryShow("h1");
            Assert.AreEqual("h1", changedId);
        }

        [Test]
        public void TryShow_Disabled_ReturnsFalse()
        {
            _hints.Disabled = true;
            _hints.Register(CreateHint("h1"));
            Assert.IsFalse(_hints.TryShow("h1"));
        }

        [Test]
        public void TryShow_RecordsShownHistory()
        {
            _hints.Register(CreateHint("h1"));
            _hints.TryShow("h1");
            Assert.IsTrue(_hints.HasBeenShown("h1"));
        }

        // ---- 冷却 ----

        [Test]
        public void TryShow_Cooldown_BlocksRepeat()
        {
            _hints.Register(CreateHint("h1", 5f, 30f));
            _hints.TryShow("h1");
            _hints.DismissActive();
            _time = 110f; // 10s elapsed, cooldown is 30s
            Assert.IsFalse(_hints.TryShow("h1"));
        }

        [Test]
        public void TryShow_CooldownExpired_Allows()
        {
            _hints.Register(CreateHint("h1", 5f, 30f));
            _hints.TryShow("h1");
            _hints.DismissActive();
            _time = 131f; // 31s elapsed
            Assert.IsTrue(_hints.TryShow("h1"));
        }

        // ---- 最大次数 ----

        [Test]
        public void TryShow_MaxShowCount_Blocks()
        {
            _hints.Register(CreateHint("h1", 1f, 0.1f, 2));
            _hints.TryShow("h1");
            _hints.DismissActive();
            _time = 101f;
            _hints.TryShow("h1");
            _hints.DismissActive();
            _time = 102f;
            Assert.IsFalse(_hints.TryShow("h1"));
        }

        [Test]
        public void TryShow_ZeroMaxShows_Unlimited()
        {
            _hints.Register(CreateHint("h1", 1f, 0f, 0));
            for (int i = 0; i < 10; i++)
            {
                _hints.TryShow("h1");
                _hints.DismissActive();
                _time += 1f;
            }
            Assert.IsTrue(_hints.TryShow("h1"));
        }

        // ---- 优先级 ----

        [Test]
        public void TryShow_HigherPriority_ReplacesLower()
        {
            _hints.Register(CreateHint("low"));
            _hints.Register(new HintDefinition("high")
            {
                TextKey = "high",
                DisplayDuration = 5f,
                Cooldown = 0f,
                MaxShowCount = 0,
                Priority = HintPriority.Critical
            });
            _hints.TryShow("low");
            _hints.TryShow("high");
            Assert.AreEqual("high", _hints.ActiveHintId);
        }

        [Test]
        public void TryShow_LowerPriority_DoesNotReplace()
        {
            _hints.Register(new HintDefinition("high")
            {
                TextKey = "high",
                DisplayDuration = 5f,
                Cooldown = 0f,
                MaxShowCount = 0,
                Priority = HintPriority.Critical
            });
            _hints.Register(CreateHint("low"));
            _hints.TryShow("high");
            _hints.TryShow("low");
            Assert.AreEqual("high", _hints.ActiveHintId);
        }

        // ---- 关闭 ----

        [Test]
        public void DismissActive_ClearsActive()
        {
            _hints.Register(CreateHint("h1"));
            _hints.TryShow("h1");
            _hints.DismissActive();
            Assert.IsNull(_hints.ActiveHintId);
        }

        [Test]
        public void DismissActive_FiresEvent()
        {
            string dismissedId = null;
            _hints.OnHintDismissed += def => dismissedId = def.Id;
            _hints.Register(CreateHint("h1"));
            _hints.TryShow("h1");
            _hints.DismissActive();
            Assert.AreEqual("h1", dismissedId);
        }

        [Test]
        public void DismissActive_NoActive_ReturnsFalse()
        {
            Assert.IsFalse(_hints.DismissActive());
        }

        // ---- 过期 ----

        [Test]
        public void Tick_ExpiresHint()
        {
            _hints.Register(CreateHint("h1", 5f));
            _hints.TryShow("h1");
            _time += 6f;
            _hints.Tick(1f);
            Assert.IsNull(_hints.ActiveHintId);
        }

        [Test]
        public void Tick_NotYet_DoesNotExpire()
        {
            _hints.Register(CreateHint("h1", 10f));
            _hints.TryShow("h1");
            _time += 5f;
            _hints.Tick(1f);
            Assert.AreEqual("h1", _hints.ActiveHintId);
        }

        [Test]
        public void Tick_ExpiryFiresEvent()
        {
            string expiredId = null;
            _hints.OnHintExpired += def => expiredId = def.Id;
            _hints.Register(CreateHint("h1", 3f));
            _hints.TryShow("h1");
            _time += 4f;
            _hints.Tick(1f);
            Assert.AreEqual("h1", expiredId);
        }

        // ---- 触发 ----

        [Test]
        public void NotifyAction_TriggersMatchingHint()
        {
            _hints.Register(new HintDefinition("h1")
            {
                TextKey = "hint",
                TriggerAction = "jump",
                Cooldown = 0f,
                MaxShowCount = 0
            });
            _hints.NotifyAction("jump");
            Assert.AreEqual("h1", _hints.ActiveHintId);
        }

        [Test]
        public void NotifyRoomEntered_TriggersMatchingHint()
        {
            _hints.Register(new HintDefinition("h1")
            {
                TextKey = "hint",
                TriggerRoom = "room_1",
                Cooldown = 0f,
                MaxShowCount = 0
            });
            _hints.NotifyRoomEntered("room_1");
            Assert.AreEqual("h1", _hints.ActiveHintId);
        }

        // ---- 查询 ----

        [Test]
        public void GetHintState_Pending()
        {
            _hints.Register(CreateHint("h1"));
            Assert.AreEqual(HintState.Pending, _hints.GetHintState("h1"));
        }

        [Test]
        public void GetHintState_Showing()
        {
            _hints.Register(CreateHint("h1"));
            _hints.TryShow("h1");
            Assert.AreEqual(HintState.Showing, _hints.GetHintState("h1"));
        }

        [Test]
        public void GetHintState_Dismissed()
        {
            _hints.Register(CreateHint("h1"));
            _hints.TryShow("h1");
            _hints.DismissActive();
            Assert.AreEqual(HintState.Dismissed, _hints.GetHintState("h1"));
        }

        [Test]
        public void GetRemainingTime_ReturnsCorrectValue()
        {
            _hints.Register(CreateHint("h1", 10f));
            _hints.TryShow("h1");
            _time += 3f;
            Assert.AreEqual(7f, _hints.GetRemainingTime(), 0.1f);
        }

        [Test]
        public void GetRemainingTime_NoActive_ReturnsZero()
        {
            Assert.AreEqual(0f, _hints.GetRemainingTime());
        }

        [Test]
        public void HasBeenShown_NeverShown_ReturnsFalse()
        {
            _hints.Register(CreateHint("h1"));
            Assert.IsFalse(_hints.HasBeenShown("h1"));
        }

        // ---- 重置 ----

        [Test]
        public void ResetAll_ClearsEverything()
        {
            _hints.Register(CreateHint("h1"));
            _hints.TryShow("h1");
            _hints.ResetAll();
            Assert.IsFalse(_hints.HasBeenShown("h1"));
            Assert.IsNull(_hints.ActiveHintId);
        }

        [Test]
        public void Reset_ClearsSingleHint()
        {
            _hints.Register(CreateHint("h1"));
            _hints.TryShow("h1");
            _hints.Reset("h1");
            Assert.IsFalse(_hints.HasBeenShown("h1"));
        }

        // ---- 前置条件 ----

        [Test]
        public void Prerequisites_BlocksHint()
        {
            _hints.Register(CreateHint("h1"));
            _hints.Register(new HintDefinition("h2")
            {
                TextKey = "h2",
                Prerequisites = new[] { "h1" },
                Cooldown = 0f,
                MaxShowCount = 0
            });
            Assert.IsFalse(_hints.TryShow("h2"));
        }

        [Test]
        public void Prerequisites_Met_AllowsHint()
        {
            _hints.Register(CreateHint("h1"));
            _hints.Register(new HintDefinition("h2")
            {
                TextKey = "h2",
                Prerequisites = new[] { "h1" },
                Cooldown = 0f,
                MaxShowCount = 0
            });
            _hints.TryShow("h1");
            _hints.DismissActive();
            Assert.IsTrue(_hints.TryShow("h2"));
        }
    }
}
