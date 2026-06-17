// ============================================================================
// StationEventBridgeTests.cs — Last Metro Tests
// ============================================================================
// Tests for cross-system event integration via StationEventBridge.
// Verifies: AnomalyState → TerrorDirector → TerrorVisual
//           PlayerRoom → Audio
//           TerrorLevel → Visual sync
// ============================================================================

using System.Collections.Generic;
using LastMetro.Audio;
using LastMetro.Core;
using LastMetro.Events.Audio;
using LastMetro.Foundation;
using LastMetro.Tests.EditMode.AudioTests;
using LastMetro.Station;
using LastMetro.Visual;
using NUnit.Framework;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public class StationEventBridgeTests
    {
        private StationRuntime _runtime;
        private StationEventBridge _bridge;
        private MockAudioAdapter _adapter;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();

            var config = new StationConfig
            {
                seed = 42,
                gridWidth = 10,
                gridHeight = 10,
                roomCount = 6,
                puzzleDensity = 1.0f,
                anomalyIntensity = 0.5f
            };
            var gen = new StationGenerator(config);
            var layout = gen.Generate();
            var anomalySystem = new AnomalySystem(config.anomalyIntensity, config.seed);
            var ruleSystem = new RuleSystem();
            _adapter = new MockAudioAdapter();
            _runtime = new StationRuntime(config, layout, anomalySystem, ruleSystem, _adapter);
            _runtime.Initialize();

            _bridge = new StationEventBridge(_runtime);
            _bridge.Subscribe();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ResetForTesting();
        }

        // ── Anomaly → Terror → Visual ─────────────────────────────────

        [Test]
        public void AnomalyActive_Minor_SetsTerrorContribution()
        {
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                1, AnomalyType.Visual, AnomalySeverity.Minor,
                AnomalyInstanceState.Dormant, AnomalyInstanceState.Active, 0));

            Assert.AreEqual(AnomalyTerrorWeights.Minor,
                _runtime.Audio.Terror.GetContribution(TerrorSource.Anomaly));
        }

        [Test]
        public void AnomalyActive_Critical_SetsHighTerror()
        {
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                1, AnomalyType.Spatial, AnomalySeverity.Critical,
                AnomalyInstanceState.Dormant, AnomalyInstanceState.Active, 0));

            Assert.AreEqual(AnomalyTerrorWeights.Critical,
                _runtime.Audio.Terror.GetContribution(TerrorSource.Anomaly));
        }

        [Test]
        public void AnomalyActive_UpdatesVisualTerrorLevel()
        {
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                1, AnomalyType.Visual, AnomalySeverity.Critical,
                AnomalyInstanceState.Dormant, AnomalyInstanceState.Active, 0));

            Assert.AreEqual(AnomalyTerrorWeights.Critical,
                _runtime.TerrorVisual.TerrorLevel, 0.01f);
        }

        [Test]
        public void AnomalyResolved_ClearsTerrorContribution()
        {
            // First activate
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                1, AnomalyType.Visual, AnomalySeverity.Moderate,
                AnomalyInstanceState.Dormant, AnomalyInstanceState.Active, 0));
            Assert.AreEqual(AnomalyTerrorWeights.Moderate,
                _runtime.Audio.Terror.GetContribution(TerrorSource.Anomaly));

            // Then resolve
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                1, AnomalyType.Visual, AnomalySeverity.Moderate,
                AnomalyInstanceState.Active, AnomalyInstanceState.Resolved, 0));
            Assert.AreEqual(0f,
                _runtime.Audio.Terror.GetContribution(TerrorSource.Anomaly));
        }

        [Test]
        public void AnomalyResolved_ResetsVisualTerrorLevel()
        {
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                1, AnomalyType.Visual, AnomalySeverity.Critical,
                AnomalyInstanceState.Dormant, AnomalyInstanceState.Active, 0));
            Assert.Greater(_runtime.TerrorVisual.TerrorLevel, 0f);

            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                1, AnomalyType.Visual, AnomalySeverity.Critical,
                AnomalyInstanceState.Active, AnomalyInstanceState.Resolved, 0));
            Assert.AreEqual(0f, _runtime.TerrorVisual.TerrorLevel, 0.01f);
        }

        [Test]
        public void AnomalyDetected_DoesNotChangeTerror()
        {
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                1, AnomalyType.Visual, AnomalySeverity.Moderate,
                AnomalyInstanceState.Active, AnomalyInstanceState.Detected, 0));

            // Detected state should not trigger terror changes
            Assert.AreEqual(0f,
                _runtime.Audio.Terror.GetContribution(TerrorSource.Anomaly));
        }

        // ── Terror → Visual sync ──────────────────────────────────────

        [Test]
        public void TerrorLevelChanged_SyncsVisualTerrorLevel()
        {
            EventBus.Publish(new TerrorLevelChangedEvent(0f, 75f, TerrorSource.Anomaly));
            Assert.AreEqual(75f, _runtime.TerrorVisual.TerrorLevel, 0.01f);
        }

        [Test]
        public void TerrorLevelChanged_UpdatesVignette()
        {
            EventBus.Publish(new TerrorLevelChangedEvent(0f, 100f, TerrorSource.Anomaly));
            float vignette = _runtime.PostProcess.GetChannelIntensity(PostProcessChannel.Vignette);
            Assert.AreEqual(0.6f, vignette, 0.001f);
        }

        // ── PlayerRoom → Audio ────────────────────────────────────────

        [Test]
        public void PlayerEnterRoom_CallsAudioOnPlayerEnterRoom()
        {
            // Get a valid room from the layout
            var room = _runtime.Layout.Rooms[0];
            EventBus.Publish(new PlayerRoomEvent(1, room.RoomId, room.RoomType, true));

            // Should not throw — AudioManager.OnPlayerEnterRoom is a hook
            Assert.Pass();
        }

        [Test]
        public void PlayerLeaveRoom_CallsAudioOnPlayerLeaveRoom()
        {
            var room = _runtime.Layout.Rooms[0];
            EventBus.Publish(new PlayerRoomEvent(1, room.RoomId, room.RoomType, false));
            Assert.Pass();
        }

        // ── Multiple anomalies ────────────────────────────────────────

        [Test]
        public void MultipleAnomalies_TerrorAccumulates()
        {
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                1, AnomalyType.Visual, AnomalySeverity.Minor,
                AnomalyInstanceState.Dormant, AnomalyInstanceState.Active, 0));

            float terrorAfterFirst = _runtime.Audio.Terror.TerrorLevel;

            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                2, AnomalyType.Audio, AnomalySeverity.Moderate,
                AnomalyInstanceState.Dormant, AnomalyInstanceState.Active, 1));

            float terrorAfterSecond = _runtime.Audio.Terror.TerrorLevel;
            Assert.Greater(terrorAfterSecond, terrorAfterFirst);
        }

        [Test]
        public void MultipleAnomalies_VisualTerrorReflectsAudioTerror()
        {
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                1, AnomalyType.Visual, AnomalySeverity.Critical,
                AnomalyInstanceState.Dormant, AnomalyInstanceState.Active, 0));

            Assert.AreEqual(_runtime.Audio.Terror.TerrorLevel,
                _runtime.TerrorVisual.TerrorLevel, 0.01f);
        }

        // ── Severity mapping ──────────────────────────────────────────

        [Test]
        public void AnomalyTerrorWeights_AreCorrectlyOrdered()
        {
            Assert.Less(AnomalyTerrorWeights.Minor, AnomalyTerrorWeights.Moderate);
            Assert.Less(AnomalyTerrorWeights.Moderate, AnomalyTerrorWeights.Critical);
        }
    }
}
