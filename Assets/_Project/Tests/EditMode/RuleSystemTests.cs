// ============================================================================
// RuleSystemTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for RuleSystem 规则怪谈 engine.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using LastMetro.Station;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class RuleSystemTests
    {
        private RuleSystem _rules;
        private float _mockTime;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _mockTime = 0f;
            _rules = new RuleSystem(() => _mockTime);
        }

        // ----------------------------------------------------------------
        // TC-01: AddRule registers a rule
        // ----------------------------------------------------------------

        [Test]
        public void AddRule_RegistersRule()
        {
            var rule = CreateRule("r1", RuleContext.Always);
            _rules.AddRule(rule);

            Assert.AreEqual(1, _rules.RuleCount);
            Assert.AreSame(rule, _rules.GetRule("r1"));
        }

        // ----------------------------------------------------------------
        // TC-02: AddRule duplicate ID ignored
        // ----------------------------------------------------------------

        [Test]
        public void AddRule_DuplicateId_Ignored()
        {
            _rules.AddRule(CreateRule("r1", RuleContext.Always));
            _rules.AddRule(CreateRule("r1", RuleContext.InRoom));

            Assert.AreEqual(1, _rules.RuleCount);
        }

        // ----------------------------------------------------------------
        // TC-03: AddRule null/empty ID ignored
        // ----------------------------------------------------------------

        [Test]
        public void AddRule_NullId_Ignored()
        {
            _rules.AddRule(new RuleDefinition { ruleId = null });
            Assert.AreEqual(0, _rules.RuleCount);
        }

        [Test]
        public void AddRule_EmptyId_Ignored()
        {
            _rules.AddRule(new RuleDefinition { ruleId = "" });
            Assert.AreEqual(0, _rules.RuleCount);
        }

        // ----------------------------------------------------------------
        // TC-04: Always rules are active immediately
        // ----------------------------------------------------------------

        [Test]
        public void AlwaysRule_IsActiveImmediately()
        {
            _rules.AddRule(CreateRule("r1", RuleContext.Always));
            Assert.IsTrue(_rules.IsRuleActive("r1"));
        }

        // ----------------------------------------------------------------
        // TC-05: InRoom rules are inactive until activated
        // ----------------------------------------------------------------

        [Test]
        public void InRoomRule_InactiveByDefault()
        {
            var rule = CreateRule("r1", RuleContext.InRoom);
            rule.targetRoomTypes.Add(RoomType.Platform);
            _rules.AddRule(rule);

            Assert.IsFalse(_rules.IsRuleActive("r1"));
        }

        // ----------------------------------------------------------------
        // TC-06: ActivateRulesForContext activates matching rules
        // ----------------------------------------------------------------

        [Test]
        public void ActivateRulesForContext_ActivatesMatching()
        {
            _rules.AddRule(CreateRule("r1", RuleContext.Always));
            _rules.AddRule(CreateRule("r2", RuleContext.DuringAnomaly));
            _rules.AddRule(CreateRule("r3", RuleContext.DuringAnomaly));

            _rules.ActivateRulesForContext(RuleContext.DuringAnomaly);

            Assert.IsTrue(_rules.IsRuleActive("r1"));  // Always stays active
            Assert.IsTrue(_rules.IsRuleActive("r2"));
            Assert.IsTrue(_rules.IsRuleActive("r3"));
        }

        // ----------------------------------------------------------------
        // TC-07: DeactivateRulesForContext deactivates matching
        // ----------------------------------------------------------------

        [Test]
        public void DeactivateRulesForContext_DeactivatesMatching()
        {
            _rules.AddRule(CreateRule("r1", RuleContext.DuringAnomaly));
            _rules.ActivateRulesForContext(RuleContext.DuringAnomaly);

            _rules.DeactivateRulesForContext(RuleContext.DuringAnomaly);

            Assert.IsFalse(_rules.IsRuleActive("r1"));
        }

        // ----------------------------------------------------------------
        // TC-08: ActivateRulesForRoomType activates matching
        // ----------------------------------------------------------------

        [Test]
        public void ActivateRulesForRoomType_ActivatesMatching()
        {
            var rule = CreateRule("r1", RuleContext.InRoom);
            rule.targetRoomTypes.Add(RoomType.Platform);
            _rules.AddRule(rule);

            _rules.ActivateRulesForRoomType(RoomType.Platform);

            Assert.IsTrue(_rules.IsRuleActive("r1"));
        }

        [Test]
        public void ActivateRulesForRoomType_DoesNotActivateNonMatching()
        {
            var rule = CreateRule("r1", RuleContext.InRoom);
            rule.targetRoomTypes.Add(RoomType.Platform);
            _rules.AddRule(rule);

            _rules.ActivateRulesForRoomType(RoomType.Service);

            Assert.IsFalse(_rules.IsRuleActive("r1"));
        }

        // ----------------------------------------------------------------
        // TC-09: DeactivateRoomRules deactivates all InRoom rules
        // ----------------------------------------------------------------

        [Test]
        public void DeactivateRoomRules_DeactivatesAll()
        {
            var r1 = CreateRule("r1", RuleContext.InRoom);
            r1.targetRoomTypes.Add(RoomType.Platform);
            var r2 = CreateRule("r2", RuleContext.InRoom);
            r2.targetRoomTypes.Add(RoomType.Corridor);
            _rules.AddRule(r1);
            _rules.AddRule(r2);

            _rules.ActivateRulesForRoomType(RoomType.Platform);
            _rules.ActivateRulesForRoomType(RoomType.Corridor);

            _rules.DeactivateRoomRules();

            Assert.IsFalse(_rules.IsRuleActive("r1"));
            Assert.IsFalse(_rules.IsRuleActive("r2"));
        }

        // ----------------------------------------------------------------
        // TC-10: ReportViolation publishes event
        // ----------------------------------------------------------------

        [Test]
        public void ReportViolation_PublishesEvent()
        {
            RuleViolationEvent received = default;
            EventBus.Subscribe<RuleViolationEvent>(evt => received = evt);

            _rules.AddRule(CreateRule("r1", RuleContext.Always));
            _rules.ReportViolation("r1", playerActorId: 1, roomId: 0);

            Assert.AreEqual("r1", received.RuleId);
            Assert.AreEqual(RuleConsequence.SanityDrain, received.Consequence);
            Assert.AreEqual(1, received.PlayerActorId);
        }

        // ----------------------------------------------------------------
        // TC-11: ReportViolation on inactive rule is ignored
        // ----------------------------------------------------------------

        [Test]
        public void ReportViolation_InactiveRule_Ignored()
        {
            RuleViolationEvent received = default;
            EventBus.Subscribe<RuleViolationEvent>(evt => received = evt);

            var rule = CreateRule("r1", RuleContext.InRoom);
            rule.targetRoomTypes.Add(RoomType.Platform);
            _rules.AddRule(rule);

            _rules.ReportViolation("r1", 1, 0);

            Assert.AreEqual(default(RuleViolationEvent), received);
        }

        // ----------------------------------------------------------------
        // TC-12: ReportViolation respects cooldown
        // ----------------------------------------------------------------

        [Test]
        public void ReportViolation_Cooldown_BlocksDuplicates()
        {
            int callCount = 0;
            EventBus.Subscribe<RuleViolationEvent>(evt => callCount++);

            var rule = CreateRule("r1", RuleContext.Always);
            rule.cooldown = 5.0f;
            _rules.AddRule(rule);

            _rules.ReportViolation("r1", 1, 0); // t=0
            _mockTime = 2f;
            _rules.ReportViolation("r1", 1, 0); // t=2, within cooldown
            _mockTime = 6f;
            _rules.ReportViolation("r1", 1, 0); // t=6, past cooldown

            Assert.AreEqual(2, callCount);
        }

        // ----------------------------------------------------------------
        // TC-13: ReportViolation with null rule returns false
        // ----------------------------------------------------------------

        [Test]
        public void ReportViolation_NullRule_ReturnsFalse()
        {
            Assert.IsFalse(_rules.ReportViolation("nonexistent", 1, 0));
        }

        // ----------------------------------------------------------------
        // TC-14: GetActiveRulesForRoom
        // ----------------------------------------------------------------

        [Test]
        public void GetActiveRulesForRoom_ReturnsMatching()
        {
            _rules.AddRule(CreateRule("global", RuleContext.Always));

            var roomRule = CreateRule("platform", RuleContext.InRoom);
            roomRule.targetRoomTypes.Add(RoomType.Platform);
            _rules.AddRule(roomRule);

            _rules.ActivateRulesForRoomType(RoomType.Platform);

            var active = _rules.GetActiveRulesForRoom(RoomType.Platform).ToList();
            Assert.AreEqual(2, active.Count);
        }

        // ----------------------------------------------------------------
        // TC-15: GetRulesByConsequence
        // ----------------------------------------------------------------

        [Test]
        public void GetRulesByConsequence_FiltersCorrectly()
        {
            var r1 = CreateRule("r1", RuleContext.Always);
            r1.consequence = RuleConsequence.SanityDrain;
            var r2 = CreateRule("r2", RuleContext.Always);
            r2.consequence = RuleConsequence.SpawnEntity;
            var r3 = CreateRule("r3", RuleContext.Always);
            r3.consequence = RuleConsequence.SanityDrain;

            _rules.AddRule(r1);
            _rules.AddRule(r2);
            _rules.AddRule(r3);

            var drains = _rules.GetRulesByConsequence(RuleConsequence.SanityDrain).ToList();
            Assert.AreEqual(2, drains.Count);
        }

        // ----------------------------------------------------------------
        // TC-16: RuleActivationEvent published on state change
        // ----------------------------------------------------------------

        [Test]
        public void ActivateRules_PublishesActivationEvent()
        {
            RuleActivationEvent received = default;
            EventBus.Subscribe<RuleActivationEvent>(evt => received = evt);

            var rule = CreateRule("r1", RuleContext.DuringAnomaly);
            _rules.AddRule(rule);

            _rules.ActivateRulesForContext(RuleContext.DuringAnomaly);

            Assert.AreEqual("r1", received.RuleId);
            Assert.IsTrue(received.IsActive);
        }

        // ----------------------------------------------------------------
        // TC-17: ValidateRule — valid rule
        // ----------------------------------------------------------------

        [Test]
        public void ValidateRule_ValidRule_NoIssues()
        {
            var rule = CreateRule("r1", RuleContext.Always);
            var issues = RuleSystem.ValidateRule(rule);
            Assert.AreEqual(0, issues.Count);
        }

        [Test]
        public void ValidateRule_NullRule_ReturnsIssue()
        {
            var issues = RuleSystem.ValidateRule(null);
            Assert.That(issues, Has.Some.Contains("规则为空"));
        }

        [Test]
        public void ValidateRule_EmptyId_ReturnsIssue()
        {
            var rule = new RuleDefinition { ruleId = "", ruleName = "test" };
            var issues = RuleSystem.ValidateRule(rule);
            Assert.That(issues, Has.Some.Contains("规则ID不能为空"));
        }

        [Test]
        public void ValidateRule_EmptyName_ReturnsIssue()
        {
            var rule = new RuleDefinition { ruleId = "r1", ruleName = "" };
            var issues = RuleSystem.ValidateRule(rule);
            Assert.That(issues, Has.Some.Contains("规则名称不能为空"));
        }

        [Test]
        public void ValidateRule_InRoomNoTargetTypes_ReturnsIssue()
        {
            var rule = CreateRule("r1", RuleContext.InRoom);
            rule.targetRoomTypes.Clear();
            var issues = RuleSystem.ValidateRule(rule);
            Assert.That(issues, Has.Some.Contains("至少一个房间类型"));
        }

        [Test]
        public void ValidateRule_NegativeCooldown_ReturnsIssue()
        {
            var rule = CreateRule("r1", RuleContext.Always);
            rule.cooldown = -1f;
            var issues = RuleSystem.ValidateRule(rule);
            Assert.That(issues, Has.Some.Contains("冷却时间"));
        }

        // ----------------------------------------------------------------
        // TC-18: RuleContext enum values
        // ----------------------------------------------------------------

        [Test]
        public void RuleContext_HasExpectedValues()
        {
            Assert.AreEqual(5, System.Enum.GetValues(typeof(RuleContext)).Length);
        }

        // ----------------------------------------------------------------
        // TC-19: RuleConsequence enum values
        // ----------------------------------------------------------------

        [Test]
        public void RuleConsequence_HasExpectedValues()
        {
            Assert.AreEqual(5, System.Enum.GetValues(typeof(RuleConsequence)).Length);
        }

        // ----------------------------------------------------------------
        // TC-20: RuleSeverity enum values
        // ----------------------------------------------------------------

        [Test]
        public void RuleSeverity_HasExpectedValues()
        {
            Assert.AreEqual(3, System.Enum.GetValues(typeof(RuleSeverity)).Length);
        }

        // ----------------------------------------------------------------
        // Helper
        // ----------------------------------------------------------------

        private RuleDefinition CreateRule(string id, RuleContext context)
        {
            return new RuleDefinition
            {
                ruleId = id,
                ruleName = $"Rule {id}",
                description = "Test rule",
                context = context,
                consequence = RuleConsequence.SanityDrain,
                severity = RuleSeverity.Medium,
                targetRoomTypes = new List<RoomType> { RoomType.Platform },
                cooldown = 1.0f
            };
        }
    }
}
