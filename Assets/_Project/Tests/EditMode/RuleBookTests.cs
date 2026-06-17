// ============================================================================
// RuleBookTests.cs — Last Metro Tests
// ============================================================================
// Tests for RuleBook (rule template management + generation) and
// RuleViolationTracker (violation history + escalation).
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using LastMetro.Station;

namespace LastMetro.Tests
{
    [TestFixture]
    public class RuleBookTests
    {
        private RuleBook _book;

        [SetUp]
        public void SetUp()
        {
            _book = new RuleBook(seed: 42);
        }

        // ── Template management ───────────────────────────────────────

        [Test]
        public void AddTemplate_RegistersTemplate()
        {
            _book.AddTemplate(CreateTemplate("t1"));
            Assert.AreEqual(1, _book.TemplateCount);
        }

        [Test]
        public void AddTemplate_DuplicateId_Ignored()
        {
            _book.AddTemplate(CreateTemplate("t1"));
            _book.AddTemplate(CreateTemplate("t1"));
            Assert.AreEqual(1, _book.TemplateCount);
        }

        [Test]
        public void AddTemplate_NullId_Ignored()
        {
            _book.AddTemplate(new RuleTemplate { templateId = null });
            Assert.AreEqual(0, _book.TemplateCount);
        }

        [Test]
        public void AddTemplates_Batch_Works()
        {
            var templates = new List<RuleTemplate>
            {
                CreateTemplate("t1"),
                CreateTemplate("t2"),
                CreateTemplate("t3")
            };
            _book.AddTemplates(templates);
            Assert.AreEqual(3, _book.TemplateCount);
        }

        [Test]
        public void GetTemplate_Exists_ReturnsTemplate()
        {
            _book.AddTemplate(CreateTemplate("t1"));
            Assert.IsNotNull(_book.GetTemplate("t1"));
        }

        [Test]
        public void GetTemplate_NotExists_ReturnsNull()
        {
            Assert.IsNull(_book.GetTemplate("nonexistent"));
        }

        [Test]
        public void GetAllTemplates_ReturnsAll()
        {
            _book.AddTemplate(CreateTemplate("t1"));
            _book.AddTemplate(CreateTemplate("t2"));
            Assert.AreEqual(2, _book.GetAllTemplates().Count);
        }

        // ── Rule generation ───────────────────────────────────────────

        [Test]
        public void GenerateRules_ReturnsApplicableRules()
        {
            _book.AddTemplate(CreateTemplate("t1", stationType: StationType.Transfer));
            _book.AddTemplate(CreateTemplate("t2", stationType: StationType.Terminal));

            var rules = _book.GenerateRules(StationType.Transfer, 1, 5);
            Assert.AreEqual(1, rules.Count);
            Assert.AreEqual("Rule t1", rules[0].ruleName);
        }

        [Test]
        public void GenerateRules_RespectsFloorRange()
        {
            var template = CreateTemplate("t1");
            template.minFloor = 3;
            template.maxFloor = 5;
            _book.AddTemplate(template);

            Assert.AreEqual(0, _book.GenerateRules(StationType.Transfer, 1, 5).Count);
            Assert.AreEqual(0, _book.GenerateRules(StationType.Transfer, 6, 5).Count);
            Assert.AreEqual(1, _book.GenerateRules(StationType.Transfer, 4, 5).Count);
        }

        [Test]
        public void GenerateRules_LimitedByCount()
        {
            for (int i = 0; i < 10; i++)
                _book.AddTemplate(CreateTemplate($"t{i}"));

            var rules = _book.GenerateRules(StationType.Transfer, 1, 3);
            Assert.AreEqual(3, rules.Count);
        }

        [Test]
        public void GenerateRules_LimitedByAvailable()
        {
            _book.AddTemplate(CreateTemplate("t1"));
            _book.AddTemplate(CreateTemplate("t2"));

            var rules = _book.GenerateRules(StationType.Transfer, 1, 5);
            Assert.AreEqual(2, rules.Count);
        }

        [Test]
        public void GenerateRules_EmptyBook_ReturnsEmpty()
        {
            var rules = _book.GenerateRules(StationType.Transfer, 1, 5);
            Assert.AreEqual(0, rules.Count);
        }

        [Test]
        public void GenerateRules_AssignsUniqueIds()
        {
            _book.AddTemplate(CreateTemplate("t1"));
            _book.AddTemplate(CreateTemplate("t2"));

            var rules = _book.GenerateRules(StationType.Transfer, 1, 5);
            var ids = rules.Select(r => r.ruleId).Distinct().Count();
            Assert.AreEqual(rules.Count, ids);
        }

        // ── Global rules ──────────────────────────────────────────────

        [Test]
        public void GenerateGlobalRules_OnlyGlobalTemplates()
        {
            _book.AddTemplate(CreateTemplate("t1", isGlobal: true));
            _book.AddTemplate(CreateTemplate("t2", isGlobal: false));

            var rules = _book.GenerateGlobalRules(StationType.Transfer, 1, 5);
            Assert.AreEqual(1, rules.Count);
            Assert.AreEqual(RuleContext.Always, rules[0].context);
        }

        // ── Room rules ────────────────────────────────────────────────

        [Test]
        public void GenerateRoomRules_FiltersByRoomType()
        {
            var t1 = CreateTemplate("t1");
            t1.context = RuleContext.InRoom;
            t1.roomTypes = new List<RoomType> { RoomType.Platform };
            _book.AddTemplate(t1);

            var t2 = CreateTemplate("t2");
            t2.context = RuleContext.InRoom;
            t2.roomTypes = new List<RoomType> { RoomType.Corridor };
            _book.AddTemplate(t2);

            var rules = _book.GenerateRoomRules(StationType.Transfer, 1, RoomType.Platform, 5);
            Assert.AreEqual(1, rules.Count);
        }

        // ── Query ─────────────────────────────────────────────────────

        [Test]
        public void GetApplicableTemplates_FiltersCorrectly()
        {
            _book.AddTemplate(CreateTemplate("t1", stationType: StationType.Transfer));
            _book.AddTemplate(CreateTemplate("t2", stationType: StationType.Terminal));

            var applicable = _book.GetApplicableTemplates(StationType.Transfer, 1).ToList();
            Assert.AreEqual(1, applicable.Count);
        }

        [Test]
        public void GetTemplatesByConsequence_FiltersCorrectly()
        {
            var t1 = CreateTemplate("t1");
            t1.consequence = RuleConsequence.SanityDrain;
            var t2 = CreateTemplate("t2");
            t2.consequence = RuleConsequence.SpawnEntity;
            _book.AddTemplate(t1);
            _book.AddTemplate(t2);

            var drains = _book.GetTemplatesByConsequence(RuleConsequence.SanityDrain).ToList();
            Assert.AreEqual(1, drains.Count);
        }

        [Test]
        public void GetTemplatesBySeverity_FiltersCorrectly()
        {
            var t1 = CreateTemplate("t1");
            t1.severity = RuleSeverity.High;
            var t2 = CreateTemplate("t2");
            t2.severity = RuleSeverity.Low;
            _book.AddTemplate(t1);
            _book.AddTemplate(t2);

            var high = _book.GetTemplatesBySeverity(RuleSeverity.High).ToList();
            Assert.AreEqual(1, high.Count);
        }

        // ── Template applicability ────────────────────────────────────

        [Test]
        public void Template_IsApplicable_StationTypeMatch()
        {
            var t = CreateTemplate("t1", stationType: StationType.Transfer);
            Assert.IsTrue(t.IsApplicable(StationType.Transfer, 1));
            Assert.IsFalse(t.IsApplicable(StationType.Terminal, 1));
        }

        [Test]
        public void Template_IsApplicable_EmptyStationTypes_MatchesAll()
        {
            var t = CreateTemplate("t1");
            t.stationTypes = new List<StationType>();
            Assert.IsTrue(t.IsApplicable(StationType.Transfer, 1));
            Assert.IsTrue(t.IsApplicable(StationType.Terminal, 1));
        }

        [Test]
        public void Template_IsApplicable_FloorRange()
        {
            var t = CreateTemplate("t1");
            t.minFloor = 3;
            t.maxFloor = 7;
            Assert.IsFalse(t.IsApplicable(StationType.Transfer, 2));
            Assert.IsTrue(t.IsApplicable(StationType.Transfer, 5));
            Assert.IsFalse(t.IsApplicable(StationType.Transfer, 8));
        }

        // ── ToRuleDefinition ──────────────────────────────────────────

        [Test]
        public void ToRuleDefinition_CopiesAllFields()
        {
            var t = new RuleTemplate
            {
                templateId = "t1",
                ruleName = "Test Rule",
                description = "A test rule",
                context = RuleContext.InRoom,
                consequence = RuleConsequence.SanityDrain,
                severity = RuleSeverity.High,
                roomTypes = new List<RoomType> { RoomType.Platform },
                cooldown = 5f,
                isGlobal = false
            };

            var def = t.ToRuleDefinition("r1");

            Assert.AreEqual("r1", def.ruleId);
            Assert.AreEqual("Test Rule", def.ruleName);
            Assert.AreEqual("A test rule", def.description);
            Assert.AreEqual(RuleContext.InRoom, def.context);
            Assert.AreEqual(RuleConsequence.SanityDrain, def.consequence);
            Assert.AreEqual(RuleSeverity.High, def.severity);
            Assert.AreEqual(5f, def.cooldown);
        }

        [Test]
        public void ToRuleDefinition_GlobalTemplate_UsesAlwaysContext()
        {
            var t = CreateTemplate("t1", isGlobal: true);
            t.context = RuleContext.InRoom; // Ignored because isGlobal

            var def = t.ToRuleDefinition("r1");
            Assert.AreEqual(RuleContext.Always, def.context);
        }

        // ── Helpers ───────────────────────────────────────────────────

        private RuleTemplate CreateTemplate(string id,
            StationType stationType = StationType.Transfer,
            bool isGlobal = false)
        {
            return new RuleTemplate
            {
                templateId = id,
                ruleName = $"Rule {id}",
                description = $"Test rule {id}",
                stationTypes = new List<StationType> { stationType },
                roomTypes = new List<RoomType> { RoomType.Platform },
                context = isGlobal ? RuleContext.Always : RuleContext.InRoom,
                consequence = RuleConsequence.SanityDrain,
                severity = RuleSeverity.Medium,
                minFloor = 0,
                maxFloor = 99,
                weight = 1f,
                cooldown = 2f,
                isGlobal = isGlobal
            };
        }
    }

    // ====================================================================
    // RuleViolationTracker tests
    // ====================================================================

    [TestFixture]
    public class RuleViolationTrackerTests
    {
        private RuleViolationTracker _tracker;

        [SetUp]
        public void SetUp()
        {
            _tracker = new RuleViolationTracker();
        }

        [Test]
        public void RecordViolation_IncrementsCount()
        {
            _tracker.RecordViolation(1, "r1", RuleConsequence.SanityDrain,
                RuleSeverity.Medium, 0f, 0);
            Assert.AreEqual(1, _tracker.GetViolationCount(1));
        }

        [Test]
        public void RecordViolation_MultiplePlayers_TrackedSeparately()
        {
            _tracker.RecordViolation(1, "r1", RuleConsequence.SanityDrain,
                RuleSeverity.Medium, 0f, 0);
            _tracker.RecordViolation(2, "r1", RuleConsequence.SanityDrain,
                RuleSeverity.Medium, 0f, 0);

            Assert.AreEqual(1, _tracker.GetViolationCount(1));
            Assert.AreEqual(1, _tracker.GetViolationCount(2));
        }

        [Test]
        public void GetViolations_ReturnsHistory()
        {
            _tracker.RecordViolation(1, "r1", RuleConsequence.SanityDrain,
                RuleSeverity.Medium, 0f, 0);
            _tracker.RecordViolation(1, "r2", RuleConsequence.SpawnEntity,
                RuleSeverity.High, 1f, 1);

            var violations = _tracker.GetViolations(1);
            Assert.AreEqual(2, violations.Count);
            Assert.AreEqual("r1", violations[0].RuleId);
            Assert.AreEqual("r2", violations[1].RuleId);
        }

        [Test]
        public void GetViolations_UnknownPlayer_ReturnsEmpty()
        {
            var violations = _tracker.GetViolations(99);
            Assert.AreEqual(0, violations.Count);
        }

        [Test]
        public void GetViolationCountForRule_CountsCorrectly()
        {
            _tracker.RecordViolation(1, "r1", RuleConsequence.SanityDrain,
                RuleSeverity.Medium, 0f, 0);
            _tracker.RecordViolation(1, "r1", RuleConsequence.SanityDrain,
                RuleSeverity.Medium, 1f, 0);
            _tracker.RecordViolation(1, "r2", RuleConsequence.SpawnEntity,
                RuleSeverity.High, 2f, 0);

            Assert.AreEqual(2, _tracker.GetViolationCountForRule(1, "r1"));
            Assert.AreEqual(1, _tracker.GetViolationCountForRule(1, "r2"));
        }

        [Test]
        public void GetLastViolation_ReturnsLatest()
        {
            _tracker.RecordViolation(1, "r1", RuleConsequence.SanityDrain,
                RuleSeverity.Medium, 0f, 0);
            _tracker.RecordViolation(1, "r2", RuleConsequence.SpawnEntity,
                RuleSeverity.High, 1f, 1);

            var last = _tracker.GetLastViolation(1);
            Assert.IsNotNull(last);
            Assert.AreEqual("r2", last.Value.RuleId);
        }

        [Test]
        public void GetLastViolation_NoHistory_ReturnsNull()
        {
            Assert.IsNull(_tracker.GetLastViolation(99));
        }

        [Test]
        public void GetEscalationMultiplier_BaseIsOne()
        {
            Assert.AreEqual(1f, _tracker.GetEscalationMultiplier(1), 0.01f);
        }

        [Test]
        public void GetEscalationMultiplier_IncreasesWithViolations()
        {
            for (int i = 0; i < 6; i++)
                _tracker.RecordViolation(1, $"r{i}", RuleConsequence.SanityDrain,
                    RuleSeverity.Medium, i, 0);

            // 6 violations → 2 groups of 3 → 1 + 2*0.25 = 1.5
            Assert.AreEqual(1.5f, _tracker.GetEscalationMultiplier(1), 0.01f);
        }

        [Test]
        public void IsRepeatOffender_BelowThreshold_ReturnsFalse()
        {
            _tracker.RecordViolation(1, "r1", RuleConsequence.SanityDrain,
                RuleSeverity.Medium, 0f, 0);
            Assert.IsFalse(_tracker.IsRepeatOffender(1, "r1", threshold: 3));
        }

        [Test]
        public void IsRepeatOffender_AtThreshold_ReturnsTrue()
        {
            for (int i = 0; i < 3; i++)
                _tracker.RecordViolation(1, "r1", RuleConsequence.SanityDrain,
                    RuleSeverity.Medium, i, 0);

            Assert.IsTrue(_tracker.IsRepeatOffender(1, "r1", threshold: 3));
        }

        [Test]
        public void GetStats_ReturnsCorrectBreakdown()
        {
            _tracker.RecordViolation(1, "r1", RuleConsequence.SanityDrain,
                RuleSeverity.Medium, 0f, 0);
            _tracker.RecordViolation(1, "r2", RuleConsequence.SanityDrain,
                RuleSeverity.High, 1f, 0);
            _tracker.RecordViolation(1, "r3", RuleConsequence.SpawnEntity,
                RuleSeverity.Medium, 2f, 0);

            var stats = _tracker.GetStats(1);
            Assert.AreEqual(3, stats.TotalViolations);
            Assert.AreEqual(2, stats.ByConsequence[RuleConsequence.SanityDrain]);
            Assert.AreEqual(1, stats.ByConsequence[RuleConsequence.SpawnEntity]);
            Assert.AreEqual(2, stats.BySeverity[RuleSeverity.Medium]);
            Assert.AreEqual(1, stats.BySeverity[RuleSeverity.High]);
        }

        [Test]
        public void Clear_RemovesPlayerHistory()
        {
            _tracker.RecordViolation(1, "r1", RuleConsequence.SanityDrain,
                RuleSeverity.Medium, 0f, 0);
            _tracker.Clear(1);
            Assert.AreEqual(0, _tracker.GetViolationCount(1));
        }

        [Test]
        public void ClearAll_RemovesAllHistory()
        {
            _tracker.RecordViolation(1, "r1", RuleConsequence.SanityDrain,
                RuleSeverity.Medium, 0f, 0);
            _tracker.RecordViolation(2, "r2", RuleConsequence.SpawnEntity,
                RuleSeverity.High, 1f, 0);
            _tracker.ClearAll();

            Assert.AreEqual(0, _tracker.GetViolationCount(1));
            Assert.AreEqual(0, _tracker.GetViolationCount(2));
        }
    }
}
