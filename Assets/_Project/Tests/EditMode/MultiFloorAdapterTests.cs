// ============================================================================
// MultiFloorAdapterTests — 多楼层适配器测试
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using LastMetro.Station;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class MultiFloorAdapterTests
    {
        private RoomTemplateRegistry _registry;
        private FloorGenerator _generator;

        [SetUp]
        public void SetUp()
        {
            _registry = new RoomTemplateRegistry();
            _registry.Register(new RoomTemplate("corridor") { Type = RoomType.Corridor, Weight = 1f });
            _registry.Register(new RoomTemplate("platform") { Type = RoomType.Platform, Weight = 1f });
            _registry.Register(new RoomTemplate("exit") { Type = RoomType.Exit, Weight = 1f });
            _registry.Register(new RoomTemplate("service") { Type = RoomType.Service, Weight = 1f });
            _generator = new FloorGenerator(_registry);
        }

        private MultiFloorLayout GenerateLayout(int seed = 42, int floors = 2)
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = seed;
            config.FloorCount = floors;
            config.RoomsPerFloorMin = 4;
            config.RoomsPerFloorMax = 6;
            return _generator.Generate(config);
        }

        // ----------------------------------------------------------------
        // TC-01: ToStationLayout preserves all rooms
        // ----------------------------------------------------------------

        [Test]
        public void ToStationLayout_PreservesAllRooms()
        {
            var multiFloor = GenerateLayout();
            var layout = MultiFloorAdapter.ToStationLayout(multiFloor);

            Assert.AreEqual(multiFloor.TotalRoomCount, layout.RoomCount);
        }

        // ----------------------------------------------------------------
        // TC-02: ToStationLayout preserves room types
        // ----------------------------------------------------------------

        [Test]
        public void ToStationLayout_PreservesRoomTypes()
        {
            var multiFloor = GenerateLayout();
            var layout = MultiFloorAdapter.ToStationLayout(multiFloor);

            for (int f = 0; f < multiFloor.Floors.Count; f++)
            {
                var floor = multiFloor.Floors[f];
                for (int i = 0; i < floor.Rooms.Count; i++)
                {
                    var room = layout.GetRoom(floor.Rooms[i].Id);
                    Assert.IsNotNull(room, $"Room {floor.Rooms[i].Id} not found");
                    Assert.AreEqual(floor.Rooms[i].Type, room.RoomType);
                }
            }
        }

        // ----------------------------------------------------------------
        // TC-03: ToStationLayout preserves connections
        // ----------------------------------------------------------------

        [Test]
        public void ToStationLayout_PreservesConnections()
        {
            var multiFloor = GenerateLayout();
            var layout = MultiFloorAdapter.ToStationLayout(multiFloor);

            // Check that each room's connections are preserved
            for (int f = 0; f < multiFloor.Floors.Count; f++)
            {
                var floor = multiFloor.Floors[f];
                for (int i = 0; i < floor.Rooms.Count; i++)
                {
                    var roomInstance = floor.Rooms[i];
                    var stationRoom = layout.GetRoom(roomInstance.Id);
                    Assert.IsNotNull(stationRoom);

                    // Each connected room should be in the station room's connections
                    for (int j = 0; j < roomInstance.ConnectedRoomIds.Length; j++)
                    {
                        int connId = roomInstance.ConnectedRoomIds[j];
                        Assert.IsTrue(stationRoom.Connections.Contains(connId),
                            $"Room {roomInstance.Id} should be connected to {connId}");
                    }
                }
            }
        }

        // ----------------------------------------------------------------
        // TC-04: ToStationLayout preserves inter-floor connections
        // ----------------------------------------------------------------

        [Test]
        public void ToStationLayout_PreservesInterFloorConnections()
        {
            var multiFloor = GenerateLayout(floors: 2);
            var layout = MultiFloorAdapter.ToStationLayout(multiFloor);

            // Floor 1 entrance should be connected to Floor 0 exit
            var floor0 = multiFloor.Floors[0];
            var floor1 = multiFloor.Floors[1];
            var floor1Entrance = layout.GetRoom(floor1.Rooms[0].Id);

            Assert.IsNotNull(floor1Entrance);
            Assert.IsTrue(floor1Entrance.Connections.Contains(floor0.ExitRoomId),
                "Floor 1 entrance should be connected to Floor 0 exit");
        }

        // ----------------------------------------------------------------
        // TC-05: FloorToStationLayout single floor
        // ----------------------------------------------------------------

        [Test]
        public void FloorToStationLayout_CorrectRoomCount()
        {
            var multiFloor = GenerateLayout();
            var floor = multiFloor.Floors[0];
            var layout = MultiFloorAdapter.FloorToStationLayout(floor);

            Assert.AreEqual(floor.Rooms.Count, layout.RoomCount);
        }

        // ----------------------------------------------------------------
        // TC-06: FloorToStationLayout excludes cross-floor connections
        // ----------------------------------------------------------------

        [Test]
        public void FloorToStationLayout_ExcludesCrossFloorConnections()
        {
            var multiFloor = GenerateLayout(floors: 2);
            var floor1 = multiFloor.Floors[1];
            var layout = MultiFloorAdapter.FloorToStationLayout(floor1);

            // Floor 1 entrance has cross-floor connection to Floor 0 exit
            // FloorToStationLayout should exclude that connection
            var floor1Entrance = layout.GetRoom(floor1.Rooms[0].Id);
            Assert.IsNotNull(floor1Entrance);

            var floor0ExitId = multiFloor.Floors[0].ExitRoomId;
            Assert.IsFalse(floor1Entrance.Connections.Contains(floor0ExitId),
                "FloorToStationLayout should exclude cross-floor connections");
        }

        // ----------------------------------------------------------------
        // TC-07: GetRoomFloorMap correct mapping
        // ----------------------------------------------------------------

        [Test]
        public void GetRoomFloorMap_CorrectMapping()
        {
            var multiFloor = GenerateLayout(floors: 3);
            var map = MultiFloorAdapter.GetRoomFloorMap(multiFloor);

            for (int f = 0; f < multiFloor.Floors.Count; f++)
            {
                var floor = multiFloor.Floors[f];
                for (int i = 0; i < floor.Rooms.Count; i++)
                {
                    Assert.IsTrue(map.ContainsKey(floor.Rooms[i].Id),
                        $"Map should contain room {floor.Rooms[i].Id}");
                    Assert.AreEqual(floor.FloorIndex, map[floor.Rooms[i].Id],
                        $"Room {floor.Rooms[i].Id} should map to floor {floor.FloorIndex}");
                }
            }
        }

        // ----------------------------------------------------------------
        // TC-08: ToStationLayout is fully connected
        // ----------------------------------------------------------------

        [Test]
        public void ToStationLayout_IsFullyConnected()
        {
            var multiFloor = GenerateLayout();
            var layout = MultiFloorAdapter.ToStationLayout(multiFloor);

            Assert.IsTrue(layout.IsFullyConnected(),
                "Converted layout should be fully connected");
        }

        // ----------------------------------------------------------------
        // TC-09: ToStationLayout with null returns empty layout
        // ----------------------------------------------------------------

        [Test]
        public void ToStationLayout_Null_ReturnsEmptyLayout()
        {
            var layout = MultiFloorAdapter.ToStationLayout(null);
            Assert.AreEqual(0, layout.RoomCount);
        }

        // ----------------------------------------------------------------
        // TC-10: FloorToStationLayout with null returns empty layout
        // ----------------------------------------------------------------

        [Test]
        public void FloorToStationLayout_Null_ReturnsEmptyLayout()
        {
            var layout = MultiFloorAdapter.FloorToStationLayout(null);
            Assert.AreEqual(0, layout.RoomCount);
        }

        // ----------------------------------------------------------------
        // TC-11: GetRoomFloorMap with null returns empty map
        // ----------------------------------------------------------------

        [Test]
        public void GetRoomFloorMap_Null_ReturnsEmptyMap()
        {
            var map = MultiFloorAdapter.GetRoomFloorMap(null);
            Assert.AreEqual(0, map.Count);
        }

        // ----------------------------------------------------------------
        // TC-12: ToStationLayout preserves room positions
        // ----------------------------------------------------------------

        [Test]
        public void ToStationLayout_PreservesRoomPositions()
        {
            var multiFloor = GenerateLayout();
            var layout = MultiFloorAdapter.ToStationLayout(multiFloor);

            for (int f = 0; f < multiFloor.Floors.Count; f++)
            {
                var floor = multiFloor.Floors[f];
                for (int i = 0; i < floor.Rooms.Count; i++)
                {
                    var roomInstance = floor.Rooms[i];
                    var stationRoom = layout.GetRoom(roomInstance.Id);
                    Assert.IsNotNull(stationRoom);
                    Assert.AreEqual(roomInstance.GridX, stationRoom.Position.x);
                    Assert.AreEqual(roomInstance.GridY, stationRoom.Position.y);
                }
            }
        }
    }
}
