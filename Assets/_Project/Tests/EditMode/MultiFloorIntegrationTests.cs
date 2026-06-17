// ============================================================================
// MultiFloorIntegrationTests — 多楼层系统集成测试
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using LastMetro.Station;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class MultiFloorIntegrationTests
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
            config.AnomalyChanceBase = 0.3f;
            config.AnomalyChancePerFloor = 0.1f;
            config.GuaranteeSafeRoom = true;
            return _generator.Generate(config);
        }

        // ----------------------------------------------------------------
        // AnomalySystem — MultiFloorLayout injection
        // ----------------------------------------------------------------

        [Test]
        public void AnomalySystem_InjectMultiFloor_CreatesAnomalies()
        {
            var layout = GenerateLayout();
            var anomalySystem = new AnomalySystem(1.0f, seed: 42);

            var injected = anomalySystem.InjectForMultiFloorLayout(layout);

            Assert.Greater(injected.Count, 0, "Should inject anomalies in multi-floor layout");
        }

        [Test]
        public void AnomalySystem_InjectMultiFloor_SafeRoomsSkipped()
        {
            var layout = GenerateLayout();
            var anomalySystem = new AnomalySystem(1.0f, seed: 42);

            // Find safe zone rooms
            var safeRoomIds = new HashSet<int>();
            for (int f = 0; f < layout.Floors.Count; f++)
            {
                for (int i = 0; i < layout.Floors[f].Rooms.Count; i++)
                {
                    var room = layout.Floors[f].Rooms[i];
                    if ((room.Tags & RoomTag.SafeZone) != 0 || room.IsStartRoom)
                        safeRoomIds.Add(room.Id);
                }
            }

            anomalySystem.InjectForMultiFloorLayout(layout);

            // No anomaly should be in a safe room
            foreach (var anomaly in anomalySystem.All)
            {
                Assert.IsFalse(safeRoomIds.Contains(anomaly.RoomId),
                    $"Anomaly {anomaly.AnomalyId} should not be in safe room {anomaly.RoomId}");
            }
        }

        [Test]
        public void AnomalySystem_InjectMultiFloor_RespectsIntensity()
        {
            var layout = GenerateLayout();

            var lowIntensity = new AnomalySystem(0.1f, seed: 42);
            var highIntensity = new AnomalySystem(1.0f, seed: 42);

            var lowInjected = lowIntensity.InjectForMultiFloorLayout(layout);
            var highInjected = highIntensity.InjectForMultiFloorLayout(layout);

            Assert.LessOrEqual(lowInjected.Count, highInjected.Count,
                "Higher intensity should produce at least as many anomalies");
        }

        // ----------------------------------------------------------------
        // MapDataManager — MultiFloorLayout initialization
        // ----------------------------------------------------------------

        [Test]
        public void MapDataManager_InitMultiFloor_AllRoomsTracked()
        {
            var layout = GenerateLayout();
            var mapData = new MapDataManager();

            mapData.Initialize((MultiFloorLayout)layout);

            Assert.AreEqual(layout.TotalRoomCount, mapData.TotalRooms);
        }

        [Test]
        public void MapDataManager_InitMultiFloor_CorrectFloorMapping()
        {
            var layout = GenerateLayout(floors: 3);
            var mapData = new MapDataManager();

            mapData.Initialize((MultiFloorLayout)layout);

            // Check floor mapping for known rooms
            for (int f = 0; f < layout.Floors.Count; f++)
            {
                var floor = layout.Floors[f];
                for (int i = 0; i < floor.Rooms.Count; i++)
                {
                    int roomId = floor.Rooms[i].Id;
                    Assert.AreEqual(floor.FloorIndex, mapData.GetFloorForRoom(roomId),
                        $"Room {roomId} should be on floor {floor.FloorIndex}");
                }
            }
        }

        [Test]
        public void MapDataManager_InitMultiFloor_CanMoveToRoom()
        {
            var layout = GenerateLayout();
            var mapData = new MapDataManager();

            mapData.Initialize((MultiFloorLayout)layout);

            // Move to first room
            var firstRoom = layout.Floors[0].Rooms[0];
            mapData.MoveToRoom(firstRoom.Id);

            Assert.AreEqual(firstRoom.Id, mapData.CurrentRoom);
        }

        [Test]
        public void MapDataManager_GetFloorForRoom_UnknownRoom_ReturnsNeg1()
        {
            var layout = GenerateLayout();
            var mapData = new MapDataManager();

            mapData.Initialize((MultiFloorLayout)layout);

            Assert.AreEqual(-1, mapData.GetFloorForRoom(99999));
        }

        // ----------------------------------------------------------------
        // FogOfWar — MultiFloorLayout support
        // ----------------------------------------------------------------

        [Test]
        public void FogOfWar_MultiFloor_InitializesWithoutError()
        {
            var layout = GenerateLayout();
            var stationLayout = MultiFloorAdapter.ToStationLayout(layout);
            var mapData = new MapDataManager();
            mapData.Initialize(stationLayout);

            // FogOfWar should initialize without error for multi-floor layouts
            var fog = new FogOfWar(mapData);
            Assert.AreEqual(mapData.TotalRooms, fog.TotalRooms);
            Assert.AreEqual(0, fog.VisibleCount);
            Assert.AreEqual(0, fog.RevealedCount);
        }

        [Test]
        public void FogOfWar_MultiFloor_RevealAll_Works()
        {
            var layout = GenerateLayout(floors: 2);
            var stationLayout = MultiFloorAdapter.ToStationLayout(layout);
            var mapData = new MapDataManager();
            mapData.Initialize(stationLayout);

            var fog = new FogOfWar(mapData);
            fog.RevealAll();

            // All rooms should be revealed
            Assert.AreEqual(mapData.TotalRooms, fog.EverVisibleCount);
        }
    }
}
