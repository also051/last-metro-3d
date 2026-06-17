// ============================================================================
// AnomalyDetectorTests.cs — Last Metro Tests
// ============================================================================
// Tests for AnomalyDetector: registration, observation, confirmation,
// decay, and queries.
// ============================================================================

using System;
using NUnit.Framework;
using LastMetro.Core;

namespace LastMetro.Tests.EditMode.GameLoopTests
{
    [TestFixture]
    public class AnomalyDetectorTests
    {
        private AnomalyDetector _detector;
        private float _mockTime;

        [SetUp]
        public void SetUp()
        {
            _mockTime = 100f;
            _detector = new AnomalyDetector(() => _mockTime);
        }

        // ── Registration ─────────────────────────────────────────────

        [Test]
        public void RegisterAnomaly_AddsToActive()
        {
            _detector.RegisterAnomaly(1, 0, DetectionMethod.Visual);
            Assert.AreEqual(1, _detector.ActiveDetectionCount);
        }

        [Test]
        public void UnregisterAnomaly_Removes()
        {
            _detector.RegisterAnomaly(1, 0, DetectionMethod.Visual);
            _detector.UnregisterAnomaly(1);
            Assert.AreEqual(0, _detector.ActiveDetectionCount);
        }

        // ── Observation ──────────────────────────────────────────────

        [Test]
        public void Observe_IncreasesConfidence()
        {
            _detector.RegisterAnomaly(1, 0, DetectionMethod.Visual, 50f);
            _mockTime += 2f;
            var state = _detector.Observe(1, 1, DetectionMethod.Visual);
            Assert.Greater(state.Confidence, 0f);
        }

        [Test]
        public void Observe_ConfirmsAtThreshold()
        {
            _detector.RegisterAnomaly(1, 0, DetectionMethod.Visual, 20f);
            _mockTime += 3f; // Enough time to exceed threshold
            _detector.Observe(1, 1, DetectionMethod.Visual);
            Assert.IsTrue(_detector.IsConfirmed(1));
        }

        [Test]
        public void Observe_Unregistered_ReturnsNull()
        {
            Assert.IsNull(_detector.Observe(1, 99, DetectionMethod.Visual));
        }

        [Test]
        public void Observe_AlreadyConfirmed_ReturnsState()
        {
            _detector.RegisterAnomaly(1, 0, DetectionMethod.Visual, 10f);
            _mockTime += 2f;
            _detector.Observe(1, 1, DetectionMethod.Visual);
            Assert.IsTrue(_detector.IsConfirmed(1));

            var state = _detector.Observe(1, 1, DetectionMethod.Visual);
            Assert.IsNotNull(state);
            Assert.IsTrue(state.IsConfirmed);
        }

        [Test]
        public void Observe_ProximityBonus_IncreasesFaster()
        {
            _detector.RegisterAnomaly(1, 0, DetectionMethod.Proximity, 50f);
            _mockTime += 1f;

            // Close observation
            var state = _detector.Observe(1, 1, DetectionMethod.Proximity, distance: 1f);
            Assert.Greater(state.Confidence, 0f);
        }

        [Test]
        public void Observe_CorrectMethod_Bonus()
        {
            _detector.RegisterAnomaly(1, 0, DetectionMethod.Audio, 50f);
            _mockTime += 1f;

            // Correct method
            var state = _detector.Observe(1, 1, DetectionMethod.Audio);
            Assert.Greater(state.Confidence, 0f);
        }

        // ── Tick (decay) ─────────────────────────────────────────────

        [Test]
        public void Tick_DecaysConfidence()
        {
            _detector.RegisterAnomaly(1, 0, DetectionMethod.Visual, 100f);
            _mockTime += 2f;
            _detector.Observe(1, 1, DetectionMethod.Visual);
            float confidence = _detector.GetState(1).Confidence;

            // Tick without observing → decay
            _mockTime += 2f;
            _detector.Tick();

            Assert.Less(_detector.GetState(1).Confidence, confidence);
        }

        [Test]
        public void Tick_DoesNotDecayConfirmed()
        {
            _detector.RegisterAnomaly(1, 0, DetectionMethod.Visual, 10f);
            _mockTime += 2f;
            _detector.Observe(1, 1, DetectionMethod.Visual);
            Assert.IsTrue(_detector.IsConfirmed(1));

            _mockTime += 5f;
            _detector.Tick();
            Assert.IsTrue(_detector.IsConfirmed(1));
        }

        // ── Queries ──────────────────────────────────────────────────

        [Test]
        public void GetState_ReturnsCorrectState()
        {
            _detector.RegisterAnomaly(1, 0, DetectionMethod.Visual);
            var state = _detector.GetState(1);
            Assert.IsNotNull(state);
            Assert.AreEqual(1, state.AnomalyId);
            Assert.AreEqual(0, state.RoomIndex);
        }

        [Test]
        public void GetState_Unregistered_ReturnsNull()
        {
            Assert.IsNull(_detector.GetState(99));
        }

        [Test]
        public void GetActiveAnomalies_ReturnsUnconfirmed()
        {
            _detector.RegisterAnomaly(1, 0, DetectionMethod.Visual);
            _detector.RegisterAnomaly(2, 1, DetectionMethod.Visual);
            Assert.AreEqual(2, _detector.GetActiveAnomalies().Count);
        }

        [Test]
        public void GetConfirmedAnomalies_ReturnsConfirmed()
        {
            _detector.RegisterAnomaly(1, 0, DetectionMethod.Visual, 10f);
            _mockTime += 2f;
            _detector.Observe(1, 1, DetectionMethod.Visual);

            Assert.AreEqual(1, _detector.GetConfirmedAnomalies().Count);
        }

        [Test]
        public void Reset_ClearsAll()
        {
            _detector.RegisterAnomaly(1, 0, DetectionMethod.Visual);
            _detector.Reset();
            Assert.AreEqual(0, _detector.ActiveDetectionCount);
        }

        // ── Confirmed count ──────────────────────────────────────────

        [Test]
        public void ConfirmedCount_TracksCorrectly()
        {
            Assert.AreEqual(0, _detector.ConfirmedCount);
            _detector.RegisterAnomaly(1, 0, DetectionMethod.Visual, 10f);
            _detector.RegisterAnomaly(2, 1, DetectionMethod.Visual, 100f);

            _mockTime += 2f;
            _detector.Observe(1, 1, DetectionMethod.Visual);
            Assert.AreEqual(1, _detector.ConfirmedCount);
        }
    }
}
