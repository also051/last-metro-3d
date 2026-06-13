// ============================================================================
// AnomalySystemTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for AnomalySystem anomaly lifecycle management.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using LastMetro.Station;
using LastMetro.Events;
using LastMetro.Events.Entity;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class AnomalySystemTests
    {
        private AnomalySystem _system;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _system = new AnomalySystem(0.5f, seed: 42);
        }

        // ----------------------------------------------------------------
        // TC-01: InjectAnomaly creates anomaly
        // ----------------------------------------------------------------

        [Test]
        public void InjectAnomaly_CreatesAnomaly()
        {
            var a = _system.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);

            Assert.IsNotNull(a);
            Assert.AreEqual(AnomalyType.Visual, a.Type);
            Assert.AreEqual(AnomalySeverity.Minor, a.Severity);
            Assert.AreEqual(0, a.RoomId);
            Assert.AreEqual(AnomalyInstanceState.Dormant, a.State);
        }

        // ----------------------------------------------------------------
        // TC-02: Anomaly IDs are sequential
        // ----------------------------------------------------------------

        [Test]
        public void AnomalyIds_AreSequential()
        {
            var a0 = _system.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);
            var a1 = _system.InjectAnomaly(AnomalyType.Audio, AnomalySeverity.Moderate, 1);

            Assert.AreEqual(0, a0.AnomalyId);
            Assert.AreEqual(1, a1.AnomalyId);
        }

        // ----------------------------------------------------------------
        // TC-03: GetAnomaly returns correct anomaly
        // ----------------------------------------------------------------

        [Test]
        public void GetAnomaly_ReturnsCorrectAnomaly()
        {
            var injected = _system.InjectAnomaly(AnomalyType.Spatial, AnomalySeverity.Critical, 3);
            var found = _system.GetAnomaly(injected.AnomalyId);

            Assert.AreSame(injected, found);
        }

        [Test]
        public void GetAnomaly_NotFound_ReturnsNull()
        {
            Assert.IsNull(_system.GetAnomaly(999));
        }

        // ----------------------------------------------------------------
        // TC-04: Activate transitions Dormant → Active
        // ----------------------------------------------------------------

        [Test]
        public void Activate_DormantToActive()
        {
            var a = _system.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);
            Assert.IsTrue(_system.Activate(a.AnomalyId));
            Assert.AreEqual(AnomalyInstanceState.Active, a.State);
        }

        // ----------------------------------------------------------------
        // TC-05: Activate publishes event
        // ----------------------------------------------------------------

        [Test]
        public void Activate_PublishesStateChangedEvent()
        {
            AnomalyInstanceStateChangedEvent received = default;
            EventBus.Subscribe<AnomalyInstanceStateChangedEvent>(evt => received = evt);

            var a = _system.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);
            _system.Activate(a.AnomalyId);

            Assert.AreEqual(a.AnomalyId, received.AnomalyId);
            Assert.AreEqual(AnomalyType.Visual, received.Type);
            Assert.AreEqual(AnomalyInstanceState.Dormant, received.OldState);
            Assert.AreEqual(AnomalyInstanceState.Active, received.NewState);
        }

        // ----------------------------------------------------------------
        // TC-06: Detect transitions Active → Detected
        // ----------------------------------------------------------------

        [Test]
        public void Detect_ActiveToDetected()
        {
            var a = _system.InjectAnomaly(AnomalyType.Audio, AnomalySeverity.Moderate, 1);
            _system.Activate(a.AnomalyId);

            Assert.IsTrue(_system.Detect(a.AnomalyId));
            Assert.AreEqual(AnomalyInstanceState.Detected, a.State);
        }

        // ----------------------------------------------------------------
        // TC-07: Cannot detect from Dormant
        // ----------------------------------------------------------------

        [Test]
        public void Detect_FromDormant_Fails()
        {
            var a = _system.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);
            Assert.IsFalse(_system.Detect(a.AnomalyId));
            Assert.AreEqual(AnomalyInstanceState.Dormant, a.State);
        }

        // ----------------------------------------------------------------
        // TC-08: Resolve from Detected
        // ----------------------------------------------------------------

        [Test]
        public void Resolve_FromDetected_Succeeds()
        {
            var a = _system.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);
            _system.Activate(a.AnomalyId);
            _system.Detect(a.AnomalyId);

            Assert.IsTrue(_system.Resolve(a.AnomalyId, playerActorId: 1));
            Assert.AreEqual(AnomalyInstanceState.Resolved, a.State);
        }

        // ----------------------------------------------------------------
        // TC-09: Resolve from Active (direct resolution without detect)
        // ----------------------------------------------------------------

        [Test]
        public void Resolve_FromActive_Succeeds()
        {
            var a = _system.InjectAnomaly(AnomalyType.Entity, AnomalySeverity.Critical, 2);
            _system.Activate(a.AnomalyId);

            Assert.IsTrue(_system.Resolve(a.AnomalyId, playerActorId: 1));
            Assert.AreEqual(AnomalyInstanceState.Resolved, a.State);
        }

        // ----------------------------------------------------------------
        // TC-10: Cannot resolve from Dormant
        // ----------------------------------------------------------------

        [Test]
        public void Resolve_FromDormant_Fails()
        {
            var a = _system.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);
            Assert.IsFalse(_system.Resolve(a.AnomalyId, playerActorId: 1));
        }

        // ----------------------------------------------------------------
        // TC-11: Cannot resolve already resolved
        // ----------------------------------------------------------------

        [Test]
        public void Resolve_AlreadyResolved_Fails()
        {
            var a = _system.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);
            _system.Activate(a.AnomalyId);
            _system.Resolve(a.AnomalyId, 1);

            Assert.IsFalse(_system.Resolve(a.AnomalyId, 1));
        }

        // ----------------------------------------------------------------
        // TC-12: Resolve publishes both state change and interaction events
        // ----------------------------------------------------------------

        [Test]
        public void Resolve_PublishesBothEvents()
        {
            AnomalyInstanceStateChangedEvent stateEvt = default;
            AnomalyInteractionEvent interactEvt = default;
            EventBus.Subscribe<AnomalyInstanceStateChangedEvent>(evt => stateEvt = evt);
            EventBus.Subscribe<AnomalyInteractionEvent>(evt => interactEvt = evt);

            var a = _system.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);
            _system.Activate(a.AnomalyId);
            _system.Resolve(a.AnomalyId, playerActorId: 5);

            Assert.AreEqual(AnomalyInstanceState.Resolved, stateEvt.NewState);
            Assert.AreEqual(5, interactEvt.PlayerActorId);
            Assert.IsTrue(interactEvt.WasCorrect);
        }

        // ----------------------------------------------------------------
        // TC-13: ReportIncorrect publishes incorrect interaction event
        // ----------------------------------------------------------------

        [Test]
        public void ReportIncorrect_PublishesEvent()
        {
            AnomalyInteractionEvent received = default;
            EventBus.Subscribe<AnomalyInteractionEvent>(evt => received = evt);

            var a = _system.InjectAnomaly(AnomalyType.Audio, AnomalySeverity.Moderate, 1);
            _system.Activate(a.AnomalyId);
            _system.ReportIncorrect(a.AnomalyId, playerActorId: 3);

            Assert.AreEqual(a.AnomalyId, received.AnomalyId);
            Assert.AreEqual(3, received.PlayerActorId);
            Assert.IsFalse(received.WasCorrect);
        }

        // ----------------------------------------------------------------
        // TC-14: ReportIncorrect from Dormant fails
        // ----------------------------------------------------------------

        [Test]
        public void ReportIncorrect_FromDormant_Fails()
        {
            var a = _system.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);
            Assert.IsFalse(_system.ReportIncorrect(a.AnomalyId, 1));
        }

        // ----------------------------------------------------------------
        // TC-15: ActivateInRoom activates all dormant anomalies in room
        // ----------------------------------------------------------------

        [Test]
        public void ActivateInRoom_ActivatesAllDormant()
        {
            _system.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);
            _system.InjectAnomaly(AnomalyType.Audio, AnomalySeverity.Moderate, 0);
            _system.InjectAnomaly(AnomalyType.Spatial, AnomalySeverity.Critical, 1); // different room

            var activated = _system.ActivateInRoom(0);

            Assert.AreEqual(2, activated.Count);
            Assert.IsTrue(activated.All(a => a.State == AnomalyInstanceState.Active));
        }

        // ----------------------------------------------------------------
        // TC-16: ActivateInRoom skips non-dormant
        // ----------------------------------------------------------------

        [Test]
        public void ActivateInRoom_SkipsNonDormant()
        {
            var a = _system.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);
            _system.Activate(a.AnomalyId); // already active

            var activated = _system.ActivateInRoom(0);
            Assert.AreEqual(0, activated.Count);
        }

        // ----------------------------------------------------------------
        // TC-17: GetByState filters correctly
        // ----------------------------------------------------------------

        [Test]
        public void GetByState_FiltersCorrectly()
        {
            _system.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);
            var active = _system.InjectAnomaly(AnomalyType.Audio, AnomalySeverity.Moderate, 1);
            _system.Activate(active.AnomalyId);

            Assert.AreEqual(1, _system.GetByState(AnomalyInstanceState.Dormant).Count());
            Assert.AreEqual(1, _system.GetByState(AnomalyInstanceState.Active).Count());
            Assert.AreEqual(0, _system.GetByState(AnomalyInstanceState.Resolved).Count());
        }

        // ----------------------------------------------------------------
        // TC-18: GetByRoom filters correctly
        // ----------------------------------------------------------------

        [Test]
        public void GetByRoom_FiltersCorrectly()
        {
            _system.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);
            _system.InjectAnomaly(AnomalyType.Audio, AnomalySeverity.Moderate, 0);
            _system.InjectAnomaly(AnomalyType.Spatial, AnomalySeverity.Critical, 1);

            Assert.AreEqual(2, _system.GetByRoom(0).Count());
            Assert.AreEqual(1, _system.GetByRoom(1).Count());
            Assert.AreEqual(0, _system.GetByRoom(99).Count());
        }

        // ----------------------------------------------------------------
        // TC-19: ActiveCount excludes resolved
        // ----------------------------------------------------------------

        [Test]
        public void ActiveCount_ExcludesResolved()
        {
            var a1 = _system.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);
            var a2 = _system.InjectAnomaly(AnomalyType.Audio, AnomalySeverity.Moderate, 1);
            _system.Activate(a1.AnomalyId);
            _system.Activate(a2.AnomalyId);
            _system.Resolve(a1.AnomalyId, 1);

            Assert.AreEqual(1, _system.ActiveCount);
        }

        // ----------------------------------------------------------------
        // TC-20: InjectForLayout scales with intensity
        // ----------------------------------------------------------------

        [Test]
        public void InjectForLayout_ScalesWithIntensity()
        {
            var layout = CreateTestLayout();

            var lowSystem = new AnomalySystem(0.1f, seed: 42);
            var highSystem = new AnomalySystem(1.0f, seed: 42);

            var lowAnomalies = lowSystem.InjectForLayout(layout);
            var highAnomalies = highSystem.InjectForLayout(layout);

            Assert.LessOrEqual(lowAnomalies.Count, highAnomalies.Count,
                "Higher intensity should produce at least as many anomalies");
        }

        // ----------------------------------------------------------------
        // TC-21: InjectForLayout with zero intensity produces nothing
        // ----------------------------------------------------------------

        [Test]
        public void InjectForLayout_ZeroIntensity_ProducesNothing()
        {
            var layout = CreateTestLayout();
            var zeroSystem = new AnomalySystem(0f, seed: 42);
            var anomalies = zeroSystem.InjectForLayout(layout);

            Assert.AreEqual(0, anomalies.Count);
        }

        // ----------------------------------------------------------------
        // TC-22: InjectForLayout skips exit rooms
        // ----------------------------------------------------------------

        [Test]
        public void InjectForLayout_SkipsExitRooms()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Exit, Vector2Int.zero, new Vector2Int(3, 3)));
            layout.AddRoom(new StationRoom(1, RoomType.Exit, new Vector2Int(5, 0), new Vector2Int(3, 3)));
            layout.AddRoom(new StationRoom(2, RoomType.Exit, new Vector2Int(0, 5), new Vector2Int(3, 3)));
            layout.ConnectRooms(0, 1);
            layout.ConnectRooms(1, 2);

            var system = new AnomalySystem(1.0f, seed: 42);
            var anomalies = system.InjectForLayout(layout);

            // All rooms are exits — should get 0 anomalies
            Assert.AreEqual(0, anomalies.Count);
        }

        // ----------------------------------------------------------------
        // TC-23: AnomalyType enum values
        // ----------------------------------------------------------------

        [Test]
        public void AnomalyType_HasExpectedValues()
        {
            Assert.AreEqual(4, System.Enum.GetValues(typeof(AnomalyType)).Length);
        }

        // ----------------------------------------------------------------
        // TC-24: AnomalySeverity enum values
        // ----------------------------------------------------------------

        [Test]
        public void AnomalySeverity_HasExpectedValues()
        {
            Assert.AreEqual(3, System.Enum.GetValues(typeof(AnomalySeverity)).Length);
        }

        // ----------------------------------------------------------------
        // TC-25: AnomalyInstanceState enum values
        // ----------------------------------------------------------------

        [Test]
        public void AnomalyInstanceState_HasExpectedValues()
        {
            Assert.AreEqual(4, System.Enum.GetValues(typeof(AnomalyInstanceState)).Length);
        }

        // ----------------------------------------------------------------
        // Helper: create a test layout
        // ----------------------------------------------------------------

        private StationLayout CreateTestLayout()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(5, 5)));
            layout.AddRoom(new StationRoom(1, RoomType.Corridor, new Vector2Int(6, 0), new Vector2Int(3, 3)));
            layout.AddRoom(new StationRoom(2, RoomType.Service, new Vector2Int(0, 6), new Vector2Int(3, 3)));
            layout.AddRoom(new StationRoom(3, RoomType.Exit, new Vector2Int(10, 10), new Vector2Int(3, 3)));
            layout.ConnectRooms(0, 1);
            layout.ConnectRooms(0, 2);
            layout.ConnectRooms(1, 3);
            return layout;
        }
    }
}
