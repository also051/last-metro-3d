// ============================================================================
// AchievementManagerTests — 成就管理器测试
// ============================================================================

using NUnit.Framework;
using System.Collections.Generic;
using LastMetro.UI;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class AchievementManagerTests
    {
        private float _time;
        private AchievementManager _manager;

        [SetUp]
        public void SetUp()
        {
            _time = 100f;
            _manager = new AchievementManager(() => _time);
        }

        private AchievementDefinition CreateAchievement(string id, AchievementCondition condition, int points = 10)
        {
            return new AchievementDefinition(id)
            {
                NameKey = $"name_{id}",
                DescriptionKey = $"desc_{id}",
                Condition = condition,
                PointValue = points
            };
        }

        // ---- 注册 ----

        [Test]
        public void Register_CanQuery()
        {
            var def = CreateAchievement("a1", AchievementCondition.Counter("kills", 10));
            _manager.Register(def);
            Assert.IsNotNull(_manager.GetDefinition("a1"));
        }

        [Test]
        public void Register_Unknown_ReturnsNull()
        {
            Assert.IsNull(_manager.GetDefinition("unknown"));
        }

        [Test]
        public void RegisterAll_RegistersMultiple()
        {
            _manager.RegisterAll(new[]
            {
                CreateAchievement("a1", AchievementCondition.Counter("k", 1)),
                CreateAchievement("a2", AchievementCondition.Counter("k", 2))
            });
            Assert.AreEqual(2, _manager.GetAllDefinitions().Count);
        }

        [Test]
        public void Unregister_RemovesAchievement()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Counter("k", 1)));
            _manager.Unregister("a1");
            Assert.IsNull(_manager.GetDefinition("a1"));
        }

        // ---- 统计 ----

        [Test]
        public void SetStat_StoresValue()
        {
            _manager.SetStat("kills", 42);
            Assert.AreEqual(42, _manager.GetStat("kills"));
        }

        [Test]
        public void SetStat_FiresEvent()
        {
            string firedKey = null;
            _manager.OnStatChanged += (k, _) => firedKey = k;
            _manager.SetStat("kills", 10);
            Assert.AreEqual("kills", firedKey);
        }

        [Test]
        public void IncrementStat_Increases()
        {
            _manager.SetStat("kills", 5);
            _manager.IncrementStat("kills", 3);
            Assert.AreEqual(8, _manager.GetStat("kills"));
        }

        [Test]
        public void IncrementStat_DefaultIncrement_IsOne()
        {
            _manager.IncrementStat("kills");
            Assert.AreEqual(1, _manager.GetStat("kills"));
        }

        [Test]
        public void SetFlag_SetsToOne()
        {
            _manager.SetFlag("first_blood");
            Assert.AreEqual(1, _manager.GetStat("first_blood"));
        }

        [Test]
        public void SetFlag_False_SetsToZero()
        {
            _manager.SetFlag("first_blood", true);
            _manager.SetFlag("first_blood", false);
            Assert.AreEqual(0, _manager.GetStat("first_blood"));
        }

        [Test]
        public void GetStat_DefaultIsZero()
        {
            Assert.AreEqual(0, _manager.GetStat("nonexistent"));
        }

        [Test]
        public void SetStat_Disabled_DoesNothing()
        {
            _manager.Disabled = true;
            _manager.SetStat("kills", 10);
            Assert.AreEqual(0, _manager.GetStat("kills"));
        }

        [Test]
        public void IncrementStat_Disabled_DoesNothing()
        {
            _manager.Disabled = true;
            _manager.IncrementStat("kills");
            Assert.AreEqual(0, _manager.GetStat("kills"));
        }

        // ---- 解锁 ----

        [Test]
        public void Unlock_SetsState()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Counter("k", 10)));
            _manager.Unlock("a1");
            Assert.AreEqual(AchievementState.Unlocked, _manager.GetState("a1"));
        }

        [Test]
        public void Unlock_FiresEvent()
        {
            string unlockedId = null;
            _manager.OnAchievementUnlocked += def => unlockedId = def.Id;
            _manager.Register(CreateAchievement("a1", AchievementCondition.Counter("k", 10)));
            _manager.Unlock("a1");
            Assert.AreEqual("a1", unlockedId);
        }

        [Test]
        public void Unlock_AlreadyUnlocked_ReturnsFalse()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Counter("k", 10)));
            _manager.Unlock("a1");
            Assert.IsFalse(_manager.Unlock("a1"));
        }

        [Test]
        public void Unlock_Unknown_ReturnsFalse()
        {
            Assert.IsFalse(_manager.Unlock("unknown"));
        }

        [Test]
        public void Unlock_Disabled_ReturnsFalse()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Counter("k", 10)));
            _manager.Disabled = true;
            Assert.IsFalse(_manager.Unlock("a1"));
        }

        [Test]
        public void Unlock_RecordsUnlockOrder()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Counter("k", 10)));
            _manager.Register(CreateAchievement("a2", AchievementCondition.Counter("k", 20)));
            _manager.Unlock("a2");
            _manager.Unlock("a1");
            var order = _manager.UnlockOrder;
            Assert.AreEqual("a2", new List<string>(order)[0]);
            Assert.AreEqual("a1", new List<string>(order)[1]);
        }

        // ---- 奖励 ----

        [Test]
        public void ClaimReward_ChangesState()
        {
            var def = CreateAchievement("a1", AchievementCondition.Counter("k", 10));
            def.RewardId = "sword_skin";
            _manager.Register(def);
            _manager.Unlock("a1");
            Assert.IsTrue(_manager.ClaimReward("a1"));
            Assert.AreEqual(AchievementState.Rewarded, _manager.GetState("a1"));
        }

        [Test]
        public void ClaimReward_NotUnlocked_ReturnsFalse()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Counter("k", 10)));
            Assert.IsFalse(_manager.ClaimReward("a1"));
        }

        [Test]
        public void ClaimReward_AlreadyRewarded_ReturnsFalse()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Counter("k", 10)));
            _manager.Unlock("a1");
            _manager.ClaimReward("a1");
            Assert.IsFalse(_manager.ClaimReward("a1"));
        }

        // ---- 条件评估 ----

        [Test]
        public void CounterCondition_AutoUnlocks()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Counter("kills", 5)));
            for (int i = 0; i < 5; i++)
                _manager.IncrementStat("kills");
            Assert.IsTrue(_manager.IsUnlocked("a1"));
        }

        [Test]
        public void CounterCondition_PartialProgress()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Counter("kills", 10)));
            _manager.SetStat("kills", 3);
            Assert.AreEqual(0.3f, _manager.GetProgress("a1"), 0.01f);
        }

        [Test]
        public void CounterCondition_NotMet_StaysLocked()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Counter("kills", 10)));
            _manager.SetStat("kills", 5);
            Assert.AreEqual(AchievementState.Locked, _manager.GetState("a1"));
        }

        [Test]
        public void FlagCondition_AutoUnlocks()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Flag("first_blood")));
            _manager.SetFlag("first_blood");
            Assert.IsTrue(_manager.IsUnlocked("a1"));
        }

        [Test]
        public void StatisticCondition_AutoUnlocks()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Statistic("score", 1000)));
            _manager.SetStat("score", 1000);
            Assert.IsTrue(_manager.IsUnlocked("a1"));
        }

        [Test]
        public void CompositeCondition_AND_AllMet()
        {
            _manager.Register(CreateAchievement("sub1", AchievementCondition.Flag("flag1")));
            _manager.Register(CreateAchievement("sub2", AchievementCondition.Flag("flag2")));
            _manager.Register(CreateAchievement("main", AchievementCondition.Composite("sub1", "sub2")));

            _manager.SetFlag("flag1");
            Assert.IsFalse(_manager.IsUnlocked("main"));
            _manager.SetFlag("flag2");
            Assert.IsTrue(_manager.IsUnlocked("main"));
        }

        [Test]
        public void AnyCondition_OR_OneMet()
        {
            _manager.Register(CreateAchievement("sub1", AchievementCondition.Flag("flag1")));
            _manager.Register(CreateAchievement("sub2", AchievementCondition.Flag("flag2")));
            _manager.Register(CreateAchievement("main", AchievementCondition.Any("sub1", "sub2")));

            _manager.SetFlag("flag1");
            Assert.IsTrue(_manager.IsUnlocked("main"));
        }

        [Test]
        public void ProgressChanged_FiresOnStatUpdate()
        {
            float? lastProgress = null;
            _manager.OnProgressChanged += (_, p) => lastProgress = p;
            _manager.Register(CreateAchievement("a1", AchievementCondition.Counter("kills", 10)));
            _manager.SetStat("kills", 5);
            Assert.AreEqual(0.5f, lastProgress);
        }

        // ---- 查询 ----

        [Test]
        public void IsUnlocked_DefaultIsFalse()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Counter("k", 10)));
            Assert.IsFalse(_manager.IsUnlocked("a1"));
        }

        [Test]
        public void IsUnlocked_Unknown_ReturnsFalse()
        {
            Assert.IsFalse(_manager.IsUnlocked("unknown"));
        }

        [Test]
        public void GetState_DefaultIsLocked()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Counter("k", 10)));
            Assert.AreEqual(AchievementState.Locked, _manager.GetState("a1"));
        }

        [Test]
        public void GetProgress_DefaultIsZero()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Counter("k", 10)));
            Assert.AreEqual(0f, _manager.GetProgress("a1"));
        }

        [Test]
        public void GetRuntime_ReturnsData()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Counter("k", 10)));
            _manager.SetStat("k", 5);
            var rt = _manager.GetRuntime("a1");
            Assert.AreEqual(5, rt.CurrentValue);
        }

        [Test]
        public void GetStats_ReturnsCorrectValues()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Flag("f1"), 10));
            _manager.Register(CreateAchievement("a2", AchievementCondition.Flag("f2"), 20));
            _manager.SetFlag("f1");
            var stats = _manager.GetStats();
            Assert.AreEqual(2, stats.TotalAchievements);
            Assert.AreEqual(1, stats.UnlockedCount);
            Assert.AreEqual(30, stats.TotalPoints);
            Assert.AreEqual(10, stats.EarnedPoints);
            Assert.AreEqual(0.5f, stats.CompletionRatio, 0.01f);
        }

        [Test]
        public void GetStats_Empty_ReturnsZero()
        {
            var stats = _manager.GetStats();
            Assert.AreEqual(0, stats.TotalAchievements);
            Assert.AreEqual(0f, stats.CompletionRatio);
        }

        [Test]
        public void GetByCategory_FiltersCorrectly()
        {
            var a1 = CreateAchievement("a1", AchievementCondition.Flag("f1"));
            a1.Category = AchievementCategory.Exploration;
            var a2 = CreateAchievement("a2", AchievementCondition.Flag("f2"));
            a2.Category = AchievementCategory.Combat;
            _manager.Register(a1);
            _manager.Register(a2);
            Assert.AreEqual(1, _manager.GetByCategory(AchievementCategory.Exploration).Count);
        }

        [Test]
        public void GetUnlockedIds_ReturnsUnlocked()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Flag("f1")));
            _manager.Register(CreateAchievement("a2", AchievementCondition.Flag("f2")));
            _manager.SetFlag("f1");
            var ids = _manager.GetUnlockedIds();
            Assert.AreEqual(1, ids.Count);
            Assert.IsTrue(ids.Contains("a1"));
        }

        // ---- 导出/导入 ----

        [Test]
        public void ExportProgress_CapturesState()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Flag("f1")));
            _manager.SetFlag("f1");
            var exported = _manager.ExportProgress();
            Assert.IsTrue(exported.ContainsKey("a1"));
            Assert.AreEqual(AchievementState.Unlocked, exported["a1"].State);
        }

        [Test]
        public void ImportProgress_RestoresState()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Flag("f1")));
            var data = new Dictionary<string, AchievementRuntime>
            {
                ["a1"] = new AchievementRuntime("a1")
                {
                    State = AchievementState.Unlocked,
                    Progress = 1f,
                    UnlockTime = 50f
                }
            };
            _manager.ImportProgress(data);
            Assert.IsTrue(_manager.IsUnlocked("a1"));
            CollectionAssert.Contains(new System.Collections.Generic.List<string>(_manager.UnlockOrder), "a1");
        }

        [Test]
        public void ImportProgress_Null_DoesNothing()
        {
            _manager.Register(CreateAchievement("a1", AchievementCondition.Flag("f1")));
            _manager.ImportProgress(null);
            Assert.IsFalse(_manager.IsUnlocked("a1"));
        }
    }
}
