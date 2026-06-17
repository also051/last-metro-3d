// ============================================================================
// GameplayControllerTests.cs — Last Metro Tests
// ============================================================================
// Tests for GameplayController: actions, cooldowns, and side effects.
// ============================================================================

using System;
using NUnit.Framework;
using LastMetro.Audio;
using LastMetro.Core;
using LastMetro.Player;
using LastMetro.Tests.EditMode.AudioTests;

namespace LastMetro.Tests.EditMode.GameLoopTests
{
    [TestFixture]
    public class GameplayControllerTests
    {
        private MockAudioAdapter _audio;
        private RunManager _runManager;
        private InventoryManager _inventory;
        private SanitySystem _sanity;
        private TerrorDirector _terror;
        private GameplayController _ctrl;
        private float _mockTime;
        private MockItemProvider _items;
        private MockItemUseHandler _useHandler;

        [SetUp]
        public void SetUp()
        {
            _audio = new MockAudioAdapter();
            var ambient = new AmbientManager(_audio);
            _runManager = new RunManager();
            _items = new MockItemProvider();
            _items.RegisterDefaults();
            _useHandler = new MockItemUseHandler();
            _inventory = new InventoryManager(8, _items, _useHandler, () => _mockTime);
            _sanity = new SanitySystem(1, () => _mockTime);
            _terror = new TerrorDirector(_audio, ambient, () => _mockTime);
            _mockTime = 100f;
            _ctrl = new GameplayController(1, _runManager, _inventory, _sanity, _terror, () => _mockTime);
            _runManager.StartRun();
            _runManager.BeginPlaying();
            _ctrl.SetCurrentRoom(0);
        }

        // ── Initial state ────────────────────────────────────────────

        [Test]
        public void Initial_CurrentRoom_IsSetBySetUp()
        {
            Assert.AreEqual(0, _ctrl.CurrentRoomIndex);
        }

        [Test]
        public void Initial_IsInteracting_False()
        {
            Assert.IsFalse(_ctrl.IsInteracting);
        }

        // ── Interact ─────────────────────────────────────────────────

        [Test]
        public void Interact_CooldownActive_ReturnsCooldown()
        {
            _ctrl.Interact(1, "puzzle");
            Assert.AreEqual(ActionResult.CooldownActive, _ctrl.Interact(2, "puzzle"));
        }

        [Test]
        public void Interact_CooldownExpires_AllowsAction()
        {
            _ctrl.Interact(1, "puzzle");
            _mockTime += 0.6f;
            Assert.AreEqual(ActionResult.Success, _ctrl.Interact(2, "puzzle"));
        }

        // ── UseItem ──────────────────────────────────────────────────

        [Test]
        public void UseItem_EmptySlot_ReturnsNoTarget()
        {
            Assert.AreEqual(ActionResult.NoTarget, _ctrl.UseItem(0));
        }

        [Test]
        public void UseItem_ValidItem_ReturnsSuccess()
        {
            _inventory.AddItem("battery");
            Assert.AreEqual(ActionResult.Success, _ctrl.UseItem(0));
        }

        [Test]
        public void UseItem_InvalidSlot_ReturnsNoTarget()
        {
            Assert.AreEqual(ActionResult.NoTarget, _ctrl.UseItem(-1));
            Assert.AreEqual(ActionResult.NoTarget, _ctrl.UseItem(8));
        }

        [Test]
        public void UseItem_CooldownActive()
        {
            _inventory.AddItem("battery");
            _inventory.AddItem("battery");
            _ctrl.UseItem(0);
            Assert.AreEqual(ActionResult.CooldownActive, _ctrl.UseItem(0));
        }

        // ── DetectAnomaly ────────────────────────────────────────────

        [Test]
        public void DetectAnomaly_Success()
        {
            Assert.AreEqual(ActionResult.Success, _ctrl.DetectAnomaly(1, "visual"));
        }

        [Test]
        public void DetectAnomaly_IncrementsStats()
        {
            _ctrl.DetectAnomaly(1);
            Assert.AreEqual(1, _runManager.Data.AnomaliesDetected);
        }

        [Test]
        public void DetectAnomaly_CooldownActive()
        {
            _ctrl.DetectAnomaly(1);
            Assert.AreEqual(ActionResult.CooldownActive, _ctrl.DetectAnomaly(2));
        }

        [Test]
        public void DetectAnomaly_CooldownExpires()
        {
            _ctrl.DetectAnomaly(1);
            _mockTime += 1.1f;
            Assert.AreEqual(ActionResult.Success, _ctrl.DetectAnomaly(2));
        }

        // ── ReportRuleViolation ──────────────────────────────────────

        [Test]
        public void ReportRuleViolation_Success()
        {
            Assert.AreEqual(ActionResult.Success,
                _ctrl.ReportRuleViolation("rule_1", "flicker", 0.5f));
        }

        // ── Cooldown queries ─────────────────────────────────────────

        [Test]
        public void CanAct_TrueWhenReady()
        {
            Assert.IsTrue(_ctrl.CanAct("interact"));
        }

        [Test]
        public void CanAct_FalseWhenOnCooldown()
        {
            _ctrl.Interact(1, "test");
            Assert.IsFalse(_ctrl.CanAct("interact"));
        }

        [Test]
        public void GetCooldown_ReturnsRemainingTime()
        {
            _ctrl.Interact(1, "test");
            float cd = _ctrl.GetCooldown("interact");
            Assert.Greater(cd, 0f);
            Assert.LessOrEqual(cd, 0.5f);
        }

        [Test]
        public void GetCooldown_ZeroWhenReady()
        {
            Assert.AreEqual(0f, _ctrl.GetCooldown("interact"));
        }

        // ── Helpers ──────────────────────────────────────────────────

        private class MockItemProvider : IItemProvider
        {
            public System.Collections.Generic.Dictionary<string, ItemDefinition> Items = new();
            public ItemDefinition GetItem(string id) => Items.TryGetValue(id, out var d) ? d : null;
            public bool HasItem(string id) => Items.ContainsKey(id);
            public void Register(string id, bool usable = true, int maxUses = 1, int maxStack = 10)
            {
                Items[id] = new ItemDefinition { ItemId = id, IsUsable = usable, MaxUses = maxUses, MaxStackSize = maxStack };
            }
            public void RegisterDefaults()
            {
                Register("battery");
                Register("medicine");
            }
        }

        private class MockItemUseHandler : IItemUseHandler
        {
            public bool ExecuteUse(string effectId, int actorId) => false;
        }
    }
}
