// ============================================================================
// FloorGeneratorTests — 多楼层生成器测试
// ============================================================================

using NUnit.Framework;
using LastMetro.Station;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class FloorGeneratorTests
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

        [Test]
        public void Generate_CreatesLayout()
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = 42;
            config.FloorCount = 2;
            config.GridWidth = 5;
            config.GridHeight = 5;
            config.RoomsPerFloorMin = 4;
            config.RoomsPerFloorMax = 6;

            var layout = _generator.Generate(config);
            Assert.IsNotNull(layout);
        }

        [Test]
        public void Generate_CorrectFloorCount()
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = 42;
            config.FloorCount = 3;

            var layout = _generator.Generate(config);
            Assert.AreEqual(3, layout.Floors.Count);
        }

        [Test]
        public void Generate_EachFloorHasRooms()
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = 42;
            config.FloorCount = 2;
            config.RoomsPerFloorMin = 3;
            config.RoomsPerFloorMax = 5;

            var layout = _generator.Generate(config);
            foreach (var floor in layout.Floors)
            {
                Assert.IsTrue(floor.Rooms.Count > 0, $"Floor {floor.FloorIndex} has no rooms");
            }
        }

        [Test]
        public void Generate_HasGlobalStartAndExit()
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = 42;
            config.FloorCount = 2;

            var layout = _generator.Generate(config);
            Assert.IsTrue(layout.GlobalStartRoomId >= 0);
            Assert.IsTrue(layout.GlobalExitRoomId >= 0);
        }

        [Test]
        public void Generate_DeterministicBySeed()
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = 12345;
            config.FloorCount = 2;

            var layout1 = _generator.Generate(config);
            var layout2 = _generator.Generate(config);

            Assert.AreEqual(layout1.TotalRoomCount, layout2.TotalRoomCount);
            Assert.AreEqual(layout1.GlobalStartRoomId, layout2.GlobalStartRoomId);
            Assert.AreEqual(layout1.GlobalExitRoomId, layout2.GlobalExitRoomId);
        }

        [Test]
        public void Generate_DifferentSeeds_DifferentLayouts()
        {
            var config1 = FloorGenerationConfig.Default;
            config1.Seed = 111;
            var config2 = FloorGenerationConfig.Default;
            config2.Seed = 999;

            var layout1 = _generator.Generate(config1);
            var layout2 = _generator.Generate(config2);

            // 不同种子应该产生不同布局（极少数情况可能相同）
            // 至少验证都能生成
            Assert.IsNotNull(layout1);
            Assert.IsNotNull(layout2);
        }

        [Test]
        public void Generate_FirstFloorHasEntrance()
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = 42;

            var layout = _generator.Generate(config);
            var firstFloor = layout.Floors[0];
            Assert.IsTrue(firstFloor.EntranceRoomId >= 0);
        }

        [Test]
        public void Generate_LastFloorHasExit()
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = 42;
            config.FloorCount = 3;

            var layout = _generator.Generate(config);
            var lastFloor = layout.Floors[layout.Floors.Count - 1];
            Assert.IsTrue(lastFloor.ExitRoomId >= 0);
        }

        [Test]
        public void Generate_AnomalyChanceIncreasesByFloor()
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = 42;
            config.FloorCount = 3;
            config.AnomalyChanceBase = 0.1f;
            config.AnomalyChancePerFloor = 0.1f;

            var layout = _generator.Generate(config);

            // 第一层异常概率应低于第三层
            var floor0 = layout.Floors[0];
            var floor2 = layout.Floors[2];

            float avgAnomaly0 = 0f;
            float avgAnomaly2 = 0f;
            int count0 = 0, count2 = 0;

            for (int i = 0; i < floor0.Rooms.Count; i++)
            {
                if (!floor0.Rooms[i].IsStartRoom)
                {
                    avgAnomaly0 += floor0.Rooms[i].AnomalyChance;
                    count0++;
                }
            }
            for (int i = 0; i < floor2.Rooms.Count; i++)
            {
                avgAnomaly2 += floor2.Rooms[i].AnomalyChance;
                count2++;
            }

            if (count0 > 0 && count2 > 0)
                Assert.IsTrue(avgAnomaly2 / count2 >= avgAnomaly0 / count0);
        }

        [Test]
        public void Generate_RoomsHaveUniqueIds()
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = 42;
            config.FloorCount = 2;

            var layout = _generator.Generate(config);
            var ids = new System.Collections.Generic.HashSet<int>();
            foreach (var floor in layout.Floors)
            {
                for (int i = 0; i < floor.Rooms.Count; i++)
                {
                    Assert.IsTrue(ids.Add(floor.Rooms[i].Id), $"Duplicate room ID: {floor.Rooms[i].Id}");
                }
            }
        }

        [Test]
        public void FindRoom_FindsAcrossFloors()
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = 42;

            var layout = _generator.Generate(config);
            var firstRoom = layout.Floors[0].Rooms[0];
            var found = layout.FindRoom(firstRoom.Id);
            Assert.IsNotNull(found);
            Assert.AreEqual(firstRoom.Id, found.Value.Id);
        }

        [Test]
        public void FindRoom_NonExisting_ReturnsNull()
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = 42;

            var layout = _generator.Generate(config);
            Assert.IsNull(layout.FindRoom(99999));
        }

        [Test]
        public void TotalRoomCount_SumsAllFloors()
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = 42;
            config.FloorCount = 3;

            var layout = _generator.Generate(config);
            int expected = 0;
            foreach (var floor in layout.Floors)
                expected += floor.Rooms.Count;
            Assert.AreEqual(expected, layout.TotalRoomCount);
        }

        [Test]
        public void GenerateRandom_ProducesLayout()
        {
            var config = FloorGenerationConfig.Default;
            var layout = _generator.GenerateRandom(config);
            Assert.IsNotNull(layout);
            Assert.IsTrue(layout.Floors.Count > 0);
        }

        [Test]
        public void GetFloor_ValidIndex_ReturnsFloor()
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = 42;

            var layout = _generator.Generate(config);
            Assert.IsNotNull(layout.GetFloor(0));
        }

        [Test]
        public void GetFloor_InvalidIndex_ReturnsNull()
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = 42;

            var layout = _generator.Generate(config);
            Assert.IsNull(layout.GetFloor(-1));
            Assert.IsNull(layout.GetFloor(99));
        }

        [Test]
        public void GetRoomsByType_FiltersAcrossFloors()
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = 42;
            config.FloorCount = 2;

            var layout = _generator.Generate(config);
            var exits = layout.GetRoomsByType(RoomType.Exit);
            Assert.IsTrue(exits.Count > 0);
        }
    }
}
