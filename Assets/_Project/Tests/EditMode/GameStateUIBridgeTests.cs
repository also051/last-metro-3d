// ============================================================================
// GameStateUIBridgeTests.cs — Last Metro Tests
// ============================================================================
// Tests for GameStateUIBridge — game state to UI integration.
// ============================================================================

using NUnit.Framework;
using LastMetro.Audio;
using LastMetro.Core;
using LastMetro.Events;
using LastMetro.Events.Audio;
using LastMetro.Events.Entity;
using LastMetro.Foundation;
using LastMetro.Station;
using LastMetro.UI;

namespace LastMetro.Tests
{
    [TestFixture]
    public class GameStateUIBridgeTests
    {
        private HUDController _hudController;
        private UIManager _uiManager;
        private GameStateUIBridge _bridge;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _hudController = new HUDController();
            _uiManager = new UIManager();
            _bridge = new GameStateUIBridge(_hudController, _uiManager);
            _bridge.Initialize();
        }

        // ── Initialization ────────────────────────────────────────────

        [Test]
        public void Initialize_SetsInitialized()
        {
            Assert.IsNotNull(_bridge.HudController);
            Assert.IsNotNull(_bridge.UIManager);
        }

        [Test]
        public void Initialize_DoubleCall_NoOp()
        {
            _bridge.Initialize(); // Should not throw
            Assert.IsNotNull(_bridge.HudController);
        }

        // ── Run phase transitions ─────────────────────────────────────

        [Test]
        public void RunPhase_Playing_SwitchesToInGame()
        {
            EventBus.Publish(new RunPhaseChangedEvent(RunPhase.Loading, RunPhase.Playing, 0));
            Assert.AreEqual(UIState.InGame, _uiManager.CurrentState);
        }

        [Test]
        public void RunPhase_Summary_SwitchesToSummary()
        {
            EventBus.Publish(new RunPhaseChangedEvent(RunPhase.Playing, RunPhase.Summary, 0));
            Assert.AreEqual(UIState.Summary, _uiManager.CurrentState);
        }

        [Test]
        public void RunPhase_Playing_ResetsHUD()
        {
            // Set some HUD data
            _hudController.SetScore(100);
            _hudController.ShowAnomalyHint("test");

            EventBus.Publish(new RunPhaseChangedEvent(RunPhase.Loading, RunPhase.Playing, 0));

            Assert.AreEqual(0, _hudController.Data.Score);
            Assert.IsFalse(_hudController.Data.AnomalyHintVisible);
        }

        // ── Score changes ─────────────────────────────────────────────

        [Test]
        public void ScoreChanged_UpdatesHUD()
        {
            EventBus.Publish(new RunScoreChangedEvent(0, 500, "test"));
            Assert.AreEqual(500, _hudController.Data.Score);
        }

        // ── Floor changes ─────────────────────────────────────────────

        [Test]
        public void FloorChanged_UpdatesHUD()
        {
            EventBus.Publish(new FloorChangedEvent(0, 3));
            Assert.AreEqual(3, _hudController.Data.FloorIndex);
            Assert.AreEqual("B4", _hudController.Data.FloorName);
        }

        // ── Sanity changes ────────────────────────────────────────────

        [Test]
        public void SanityChanged_UpdatesHUD()
        {
            EventBus.Publish(new SanityChangedEvent(1, 100f, 50f, -50f, SanitySource.EntityProximity));
            Assert.AreEqual(50f, _hudController.Data.SanityCurrent, 0.01f);
        }

        [Test]
        public void SanityChanged_SetsTierName()
        {
            EventBus.Publish(new SanityChangedEvent(1, 100f, 45f, -55f, SanitySource.EntityProximity));
            Assert.AreEqual("恐慌", _hudController.Data.SanityTier);
        }

        // ── Anomaly state changes ─────────────────────────────────────

        [Test]
        public void AnomalyActivated_ShowsHint()
        {
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                0, AnomalyType.Visual, AnomalySeverity.Moderate,
                AnomalyInstanceState.Dormant, AnomalyInstanceState.Active, 0));

            Assert.IsTrue(_hudController.Data.AnomalyHintVisible);
            Assert.IsTrue(_hudController.Data.AnomalyHintText.Contains("视觉异常"));
        }

        [Test]
        public void AnomalyDetected_ShowsDetectedHint()
        {
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                0, AnomalyType.Audio, AnomalySeverity.Moderate,
                AnomalyInstanceState.Active, AnomalyInstanceState.Detected, 0));

            Assert.IsTrue(_hudController.Data.AnomalyHintVisible);
            Assert.IsTrue(_hudController.Data.AnomalyHintText.Contains("已发现"));
        }

        [Test]
        public void AnomalyResolved_HidesHint()
        {
            // First show hint
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                0, AnomalyType.Visual, AnomalySeverity.Moderate,
                AnomalyInstanceState.Dormant, AnomalyInstanceState.Active, 0));

            // Then resolve
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                0, AnomalyType.Visual, AnomalySeverity.Moderate,
                AnomalyInstanceState.Active, AnomalyInstanceState.Resolved, 0));

            Assert.IsFalse(_hudController.Data.AnomalyHintVisible);
        }

        // ── Puzzle state changes ──────────────────────────────────────

        [Test]
        public void PuzzleAvailable_ShowsProgress()
        {
            EventBus.Publish(new PuzzleStateChangedEvent(
                0, PuzzleType.CodeLock, PuzzleState.Inactive, PuzzleState.Available, 0));

            Assert.IsTrue(_hudController.Data.PuzzleProgressVisible);
        }

        [Test]
        public void PuzzleProgress_UpdatesHUD()
        {
            EventBus.Publish(new PuzzleProgressEvent(0, 1, 0.75f));
            Assert.AreEqual(0.75f, _hudController.Data.PuzzleProgress, 0.01f);
        }

        [Test]
        public void PuzzleSolved_HidesProgress()
        {
            EventBus.Publish(new PuzzleStateChangedEvent(
                0, PuzzleType.CodeLock, PuzzleState.InProgress, PuzzleState.Solved, 0));

            Assert.IsFalse(_hudController.Data.PuzzleProgressVisible);
        }

        // ── Entity proximity ──────────────────────────────────────────

        [Test]
        public void EntityAttack_ShowsWarning()
        {
            EventBus.Publish(new EntityNearPlayerEvent(1, EntityType.Watcher, 3f, true));

            Assert.IsTrue(_hudController.Data.EntityWarningVisible);
            Assert.IsTrue(_hudController.Data.EntityWarningText.Contains("攻击"));
        }

        [Test]
        public void EntityNear_ShowsWarning()
        {
            EventBus.Publish(new EntityNearPlayerEvent(1, EntityType.Watcher, 5f, false));

            Assert.IsTrue(_hudController.Data.EntityWarningVisible);
            Assert.IsTrue(_hudController.Data.EntityWarningText.Contains("不对劲"));
        }

        [Test]
        public void EntityFar_HidesWarning()
        {
            // First show warning
            EventBus.Publish(new EntityNearPlayerEvent(1, EntityType.Watcher, 5f, false));

            // Then far away
            EventBus.Publish(new EntityNearPlayerEvent(1, EntityType.Watcher, 25f, false));

            Assert.IsFalse(_hudController.Data.EntityWarningVisible);
        }

        // ── Manual updates ────────────────────────────────────────────

        [Test]
        public void UpdateTimer_IncrementsTime()
        {
            _bridge.UpdateTimer(1.5f);
            Assert.AreEqual(1.5f, _hudController.Data.ElapsedTime, 0.01f);
        }

        [Test]
        public void SetPlayerCount_UpdatesHUD()
        {
            _bridge.SetPlayerCount(4, 3);
            Assert.AreEqual(4, _hudController.Data.PlayerCount);
            Assert.AreEqual(3, _hudController.Data.AlivePlayerCount);
        }

        // ── HUD dirty tracking ────────────────────────────────────────

        [Test]
        public void HUDUpdatedEvent_Published_OnScoreChange()
        {
            HUDUpdatedEvent received = default;
            EventBus.Subscribe<HUDUpdatedEvent>(evt => received = evt);

            EventBus.Publish(new RunScoreChangedEvent(0, 100, "test"));

            Assert.AreEqual(100, received.Data.Score);
        }

        [Test]
        public void HUDUpdatedEvent_Published_OnSanityChange()
        {
            HUDUpdatedEvent received = default;
            EventBus.Subscribe<HUDUpdatedEvent>(evt => received = evt);

            EventBus.Publish(new SanityChangedEvent(1, 100f, 75f, -25f, SanitySource.Anomaly));

            Assert.AreEqual(75f, received.Data.SanityCurrent, 0.01f);
        }

        // ── Anomaly hint text ─────────────────────────────────────────

        [Test]
        public void AnomalyHint_Visual_Type()
        {
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                0, AnomalyType.Visual, AnomalySeverity.Moderate,
                AnomalyInstanceState.Dormant, AnomalyInstanceState.Active, 0));
            Assert.IsTrue(_hudController.Data.AnomalyHintText.Contains("视觉"));
        }

        [Test]
        public void AnomalyHint_Audio_Type()
        {
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                0, AnomalyType.Audio, AnomalySeverity.Moderate,
                AnomalyInstanceState.Dormant, AnomalyInstanceState.Active, 0));
            Assert.IsTrue(_hudController.Data.AnomalyHintText.Contains("声音"));
        }

        [Test]
        public void AnomalyHint_Spatial_Type()
        {
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                0, AnomalyType.Spatial, AnomalySeverity.Moderate,
                AnomalyInstanceState.Dormant, AnomalyInstanceState.Active, 0));
            Assert.IsTrue(_hudController.Data.AnomalyHintText.Contains("空间"));
        }

        [Test]
        public void AnomalyHint_Entity_Type()
        {
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                0, AnomalyType.Entity, AnomalySeverity.Moderate,
                AnomalyInstanceState.Dormant, AnomalyInstanceState.Active, 0));
            Assert.IsTrue(_hudController.Data.AnomalyHintText.Contains("实体"));
        }
    }
}
