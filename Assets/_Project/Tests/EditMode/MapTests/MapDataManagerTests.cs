// ============================================================================
// MapDataManagerTests.cs — Last Metro Tests
// ============================================================================
// Tests for MapDataManager: initialization, movement, exploration,
// visibility, pathfinding, and room queries.
// ============================================================================

using System;
using System.Collections.Generic;
using NUnit.Framework;
using LastMetro.Station;

namespace LastMetro.Tests.EditMode.MapTests
{
    [TestFixture]
    public class MapDataManagerTests
    {
        private MapDataManager _map;

        [SetUp]
        public void SetUp()
        {
            _map = new MapDataManager();
        }

        // ── Initialization ───────────────────────────────────────────

        [Test]
        public void Initialize_NullLayout_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _map.Initialize((StationLayout)null));
        }

        [Test]
        public void InitializeFromData_SetsUpRooms()
        {
            _map.InitializeFromData(CreateLinearLayout(5));
            Assert.AreEqual(5, _map.TotalRooms);
        }

        [Test]
        public void InitializeFromData_AllRoomsUnknown()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(MapRoomState.Unknown, _map.GetRoom(i).State);
        }

        [Test]
        public void CurrentRoom_MinusOneInitially()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            Assert.AreEqual(-1, _map.CurrentRoom);
        }

        // ── Room access ──────────────────────────────────────────────

        [Test]
        public void GetRoom_ValidIndex_ReturnsRoom()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            Assert.IsNotNull(_map.GetRoom(0));
            Assert.AreEqual("Platform", _map.GetRoom(0).RoomType);
        }

        [Test]
        public void GetRoom_InvalidIndex_ReturnsNull()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            Assert.IsNull(_map.GetRoom(-1));
            Assert.IsNull(_map.GetRoom(3));
        }

        [Test]
        public void GetAllRooms_ReturnsAll()
        {
            _map.InitializeFromData(CreateLinearLayout(4));
            Assert.AreEqual(4, _map.GetAllRooms().Count);
        }

        // ── Player movement ──────────────────────────────────────────

        [Test]
        public void MoveToRoom_SetsCurrentRoom()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            _map.MoveToRoom(1);
            Assert.AreEqual(1, _map.CurrentRoom);
        }

        [Test]
        public void MoveToRoom_MarksExplored()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            _map.MoveToRoom(0);
            Assert.AreEqual(MapRoomState.Explored, _map.GetRoom(0).State);
        }

        [Test]
        public void MoveToRoom_DiscoversNeighbors()
        {
            // Linear: 0-1-2
            _map.InitializeFromData(CreateLinearLayout(3));
            _map.MoveToRoom(1);
            Assert.AreEqual(MapRoomState.Discovered, _map.GetRoom(0).State);
            Assert.AreEqual(MapRoomState.Discovered, _map.GetRoom(2).State);
        }

        [Test]
        public void MoveToRoom_InvalidIndex_Throws()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            Assert.Throws<ArgumentOutOfRangeException>(() => _map.MoveToRoom(-1));
        }

        [Test]
        public void MoveToRoom_MultipleTimes_UpdatesCorrectly()
        {
            _map.InitializeFromData(CreateLinearLayout(4));
            _map.MoveToRoom(0);
            _map.MoveToRoom(1);
            _map.MoveToRoom(2);

            Assert.AreEqual(2, _map.CurrentRoom);
            Assert.AreEqual(MapRoomState.Explored, _map.GetRoom(0).State);
            Assert.AreEqual(MapRoomState.Explored, _map.GetRoom(1).State);
            Assert.AreEqual(MapRoomState.Explored, _map.GetRoom(2).State);
        }

        // ── Exploration count ────────────────────────────────────────

        [Test]
        public void ExploredCount_TracksCorrectly()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            Assert.AreEqual(0, _map.ExploredCount);

            _map.MoveToRoom(0);
            Assert.AreEqual(1, _map.ExploredCount);

            _map.MoveToRoom(1);
            Assert.AreEqual(2, _map.ExploredCount);
        }

        [Test]
        public void DiscoveredCount_IncludesDiscovered()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            _map.MoveToRoom(1);
            // Room 1 explored, Room 0 and 2 discovered
            Assert.AreEqual(1, _map.ExploredCount);
            Assert.AreEqual(3, _map.DiscoveredCount);
        }

        // ── Visibility ───────────────────────────────────────────────

        [Test]
        public void GetVisibleRooms_IncludesCurrentAndNeighbors()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            _map.MoveToRoom(1);
            var visible = _map.GetVisibleRooms();
            Assert.Contains(0, visible);
            Assert.Contains(1, visible);
            Assert.Contains(2, visible);
        }

        [Test]
        public void GetVisibleRooms_AtEdge_FewerRooms()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            _map.MoveToRoom(0);
            var visible = _map.GetVisibleRooms();
            Assert.Contains(0, visible);
            Assert.Contains(1, visible);
            Assert.AreEqual(2, visible.Count);
        }

        [Test]
        public void UpdateVisibility_SetsVisibleState()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            _map.MoveToRoom(1);
            _map.UpdateVisibility();

            Assert.AreEqual(MapRoomState.Visible, _map.GetRoom(0).State);
            Assert.AreEqual(MapRoomState.Visible, _map.GetRoom(1).State);
            Assert.AreEqual(MapRoomState.Visible, _map.GetRoom(2).State);
        }

        // ── Pathfinding (BFS) ────────────────────────────────────────

        [Test]
        public void FindPath_AdjacentRooms_ReturnsDirect()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            var path = _map.FindPath(0, 1);
            Assert.AreEqual(2, path.Count);
            Assert.AreEqual(0, path[0]);
            Assert.AreEqual(1, path[1]);
        }

        [Test]
        public void FindPath_MultipleHops_ReturnsShortest()
        {
            _map.InitializeFromData(CreateLinearLayout(5));
            var path = _map.FindPath(0, 4);
            Assert.AreEqual(5, path.Count);
            Assert.AreEqual(0, path[0]);
            Assert.AreEqual(4, path[4]);
        }

        [Test]
        public void FindPath_SameRoom_ReturnsSingle()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            var path = _map.FindPath(1, 1);
            Assert.AreEqual(1, path.Count);
            Assert.AreEqual(1, path[0]);
        }

        [Test]
        public void FindPath_DisconnectedRooms_ReturnsEmpty()
        {
            // Two disconnected components: 0-1 and 2-3
            var data = new List<(string, List<int>)>
            {
                ("Platform", new List<int> { 1 }),
                ("Corridor", new List<int> { 0 }),
                ("Service", new List<int> { 3 }),
                ("Exit", new List<int> { 2 })
            };
            _map.InitializeFromData(data);

            var path = _map.FindPath(0, 3);
            Assert.AreEqual(0, path.Count);
        }

        [Test]
        public void FindPath_InvalidIndices_ReturnsEmpty()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            Assert.AreEqual(0, _map.FindPath(-1, 1).Count);
            Assert.AreEqual(0, _map.FindPath(0, 5).Count);
        }

        [Test]
        public void GetDistance_Adjacent_Returns1()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            Assert.AreEqual(1, _map.GetDistance(0, 1));
        }

        [Test]
        public void GetDistance_Far_ReturnsHops()
        {
            _map.InitializeFromData(CreateLinearLayout(5));
            Assert.AreEqual(4, _map.GetDistance(0, 4));
        }

        [Test]
        public void GetDistance_SameRoom_Returns0()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            Assert.AreEqual(0, _map.GetDistance(1, 1));
        }

        [Test]
        public void GetDistance_Disconnected_ReturnsMinus1()
        {
            var data = new List<(string, List<int>)>
            {
                ("Platform", new List<int> { 1 }),
                ("Corridor", new List<int> { 0 }),
                ("Service", new List<int> { 3 }),
                ("Exit", new List<int> { 2 })
            };
            _map.InitializeFromData(data);
            Assert.AreEqual(-1, _map.GetDistance(0, 3));
        }

        // ── Room metadata ────────────────────────────────────────────

        [Test]
        public void SetRoomAnomaly_UpdatesRoom()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            _map.SetRoomAnomaly(1, true);
            Assert.IsTrue(_map.GetRoom(1).HasAnomaly);
        }

        [Test]
        public void SetRoomEntity_UpdatesRoom()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            _map.SetRoomEntity(2, true);
            Assert.IsTrue(_map.GetRoom(2).HasEntity);
        }

        [Test]
        public void FindRoomsByType_ReturnsMatching()
        {
            _map.InitializeFromData(CreateLinearLayout(5));
            var corridors = _map.FindRoomsByType("Corridor");
            // Rooms 1,2,3 are Corridor in a linear layout
            Assert.AreEqual(3, corridors.Count);
        }

        [Test]
        public void FindNearestRoomOfType_ReturnsClosest()
        {
            _map.InitializeFromData(CreateLinearLayout(5));
            _map.MoveToRoom(2);
            // Exit is at index 4
            int nearest = _map.FindNearestRoomOfType("Exit");
            Assert.AreEqual(4, nearest);
        }

        [Test]
        public void FindNearestRoomOfType_NotFound_ReturnsMinus1()
        {
            _map.InitializeFromData(CreateLinearLayout(3));
            _map.MoveToRoom(0);
            Assert.AreEqual(-1, _map.FindNearestRoomOfType("Nonexistent"));
        }

        // ── Helpers ──────────────────────────────────────────────────

        /// <summary>
        /// Create a linear layout: 0-1-2-...-(n-1)
        /// First room = Platform, last = Exit, middle = Corridor
        /// </summary>
        private static List<(string roomType, List<int> connections)> CreateLinearLayout(int n)
        {
            var data = new List<(string, List<int>)>();
            for (int i = 0; i < n; i++)
            {
                var connections = new List<int>();
                if (i > 0) connections.Add(i - 1);
                if (i < n - 1) connections.Add(i + 1);

                string type = i == 0 ? "Platform" : i == n - 1 ? "Exit" : "Corridor";
                data.Add((type, connections));
            }
            return data;
        }
    }
}
