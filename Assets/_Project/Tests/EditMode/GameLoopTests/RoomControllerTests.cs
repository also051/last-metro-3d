// ============================================================================
// RoomControllerTests.cs — Last Metro Tests
// ============================================================================
// Tests for RoomController: room lifecycle, exploration progress,
// anomaly integration, and state queries.
// ============================================================================

using System;
using NUnit.Framework;
using LastMetro.Audio;
using LastMetro.Core;
using LastMetro.Events.Audio;
using LastMetro.Station;
using LastMetro.Tests.EditMode.AudioTests;

namespace LastMetro.Tests.EditMode.GameLoopTests
{
    [TestFixture]
    public class RoomControllerTests
    {
        private MockAudioAdapter _audio;
        private MapDataManager _mapData;
        private AnomalyDetector _detector;
        private TerrorDirector _terror;
        private RoomController _roomCtrl;
        private float _mockTime;

        [SetUp]
        public void SetUp()
        {
            _audio = new MockAudioAdapter();
            var ambient = new AmbientManager(_audio);
            _mockTime = 100f;
            _mapData = new MapDataManager();
            _mapData.InitializeFromData(CreateLinearLayout(5));
            _detector = new AnomalyDetector(() => _mockTime);
            _terror = new TerrorDirector(_audio, ambient, () => _mockTime);
            _roomCtrl = new RoomController(_mapData, _detector, _terror, () => _mockTime);
        }

        // ── Enter room ───────────────────────────────────────────────

        [Test]
        public void EnterRoom_SetsCurrentRoom()
        {
            _roomCtrl.EnterRoom(0);
            Assert.AreEqual(0, _roomCtrl.CurrentRoom);
        }

        [Test]
        public void EnterRoom_ReturnsState()
        {
            var state = _roomCtrl.EnterRoom(1, hasAnomaly: true, anomalyId: 10);
            Assert.IsNotNull(state);
            Assert.AreEqual(1, state.RoomIndex);
            Assert.IsTrue(state.HasAnomaly);
            Assert.AreEqual(10, state.AnomalyId);
        }

        [Test]
        public void EnterRoom_RegistersAnomaly()
        {
            _roomCtrl.EnterRoom(1, hasAnomaly: true, anomalyId: 10);
            Assert.AreEqual(1, _detector.ActiveDetectionCount);
        }

        [Test]
        public void EnterRoom_AnomalyRoom_SetsTerror()
        {
            _roomCtrl.EnterRoom(1, hasAnomaly: true, anomalyId: 10);
            Assert.AreEqual(10f, _terror.GetContribution(TerrorSource.Darkness), 0.01f);
        }

        [Test]
        public void EnterRoom_NormalRoom_NoTerror()
        {
            _roomCtrl.EnterRoom(1);
            Assert.AreEqual(0f, _terror.GetContribution(TerrorSource.Darkness), 0.01f);
        }

        [Test]
        public void EnterRoom_LeavesPreviousRoom()
        {
            _roomCtrl.EnterRoom(0);
            _roomCtrl.EnterRoom(1);
            Assert.AreEqual(1, _roomCtrl.CurrentRoom);
        }

        // ── Leave room ───────────────────────────────────────────────

        [Test]
        public void LeaveRoom_ClearsCurrentRoom()
        {
            _roomCtrl.EnterRoom(1);
            _roomCtrl.LeaveRoom();
            Assert.AreEqual(-1, _roomCtrl.CurrentRoom);
        }

        [Test]
        public void LeaveRoom_ClearsAnomalyTerror()
        {
            _roomCtrl.EnterRoom(1, hasAnomaly: true, anomalyId: 10);
            _roomCtrl.LeaveRoom();
            Assert.AreEqual(0f, _terror.GetContribution(TerrorSource.Darkness), 0.01f);
        }

        [Test]
        public void LeaveRoom_NoRoom_DoesNotCrash()
        {
            _roomCtrl.LeaveRoom(); // No-op
        }

        // ── Exploration ──────────────────────────────────────────────

        [Test]
        public void Exploration_InitiallyZero()
        {
            _roomCtrl.EnterRoom(0);
            var state = _roomCtrl.CurrentRoomState;
            Assert.AreEqual(0f, state.ExplorationProgress, 0.01f);
        }

        [Test]
        public void TickExploration_IncreasesProgress()
        {
            _roomCtrl.EnterRoom(0);
            _mockTime += 2f;
            _roomCtrl.TickExploration();
            var state = _roomCtrl.CurrentRoomState;
            Assert.Greater(state.ExplorationProgress, 0f);
        }

        [Test]
        public void TickExploration_FullyExplored()
        {
            _roomCtrl.EnterRoom(0);
            _mockTime += 15f; // Enough to reach 100%
            _roomCtrl.TickExploration();
            var state = _roomCtrl.CurrentRoomState;
            Assert.IsTrue(state.IsFullyExplored);
        }

        [Test]
        public void TickExploration_NoRoom_DoesNotCrash()
        {
            _roomCtrl.TickExploration(); // No-op
        }

        // ── Queries ──────────────────────────────────────────────────

        [Test]
        public void GetRoomState_VisitedRoom_ReturnsState()
        {
            _roomCtrl.EnterRoom(2);
            Assert.IsNotNull(_roomCtrl.GetRoomState(2));
        }

        [Test]
        public void GetRoomState_Unvisited_ReturnsNull()
        {
            Assert.IsNull(_roomCtrl.GetRoomState(3));
        }

        [Test]
        public void HasVisitedRoom_TracksCorrectly()
        {
            Assert.IsFalse(_roomCtrl.HasVisitedRoom(0));
            _roomCtrl.EnterRoom(0);
            Assert.IsTrue(_roomCtrl.HasVisitedRoom(0));
        }

        [Test]
        public void VisitedRoomCount_TracksCorrectly()
        {
            Assert.AreEqual(0, _roomCtrl.VisitedRoomCount);
            _roomCtrl.EnterRoom(0);
            _roomCtrl.EnterRoom(1);
            Assert.AreEqual(2, _roomCtrl.VisitedRoomCount);
        }

        [Test]
        public void FullyExploredCount_TracksCorrectly()
        {
            _roomCtrl.EnterRoom(0);
            _mockTime += 15f;
            _roomCtrl.TickExploration();
            Assert.AreEqual(1, _roomCtrl.FullyExploredCount);
        }

        // ── Reset ────────────────────────────────────────────────────

        [Test]
        public void Reset_ClearsAll()
        {
            _roomCtrl.EnterRoom(0);
            _roomCtrl.EnterRoom(1);
            _roomCtrl.Reset();
            Assert.AreEqual(0, _roomCtrl.VisitedRoomCount);
            Assert.AreEqual(-1, _roomCtrl.CurrentRoom);
        }

        // ── Helpers ──────────────────────────────────────────────────

        private static System.Collections.Generic.List<(string, System.Collections.Generic.List<int>)> CreateLinearLayout(int n)
        {
            var data = new System.Collections.Generic.List<(string, System.Collections.Generic.List<int>)>();
            for (int i = 0; i < n; i++)
            {
                var connections = new System.Collections.Generic.List<int>();
                if (i > 0) connections.Add(i - 1);
                if (i < n - 1) connections.Add(i + 1);
                data.Add(("Corridor", connections));
            }
            return data;
        }
    }
}
