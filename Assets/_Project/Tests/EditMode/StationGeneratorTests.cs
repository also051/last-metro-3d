// ============================================================================
// StationGeneratorTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for StationGenerator procedural layout generation.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using LastMetro.Station;

namespace LastMetro.Tests
{
    [TestFixture]
    public class StationGeneratorTests
    {
        private StationConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<StationConfig>();
            _config.gridWidth = 20;
            _config.gridHeight = 20;
            _config.roomCount = 6;
            _config.seed = 42;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        // ----------------------------------------------------------------
        // TC-01: Generate produces a layout
        // ----------------------------------------------------------------

        [Test]
        public void Generate_ProducesLayout()
        {
            var gen = new StationGenerator(_config);
            var layout = gen.Generate();

            Assert.IsNotNull(layout);
            Assert.Greater(layout.RoomCount, 0);
        }

        // ----------------------------------------------------------------
        // TC-02: Deterministic — same seed = same layout
        // ----------------------------------------------------------------

        [Test]
        public void Generate_SameSeed_SameLayout()
        {
            var gen1 = new StationGenerator(_config);
            var layout1 = gen1.Generate();

            var gen2 = new StationGenerator(_config);
            var layout2 = gen2.Generate();

            Assert.AreEqual(layout1.RoomCount, layout2.RoomCount);

            // Compare room positions
            for (int i = 0; i < layout1.RoomCount; i++)
            {
                Assert.AreEqual(layout1.Rooms[i].Position, layout2.Rooms[i].Position);
                Assert.AreEqual(layout1.Rooms[i].Size, layout2.Rooms[i].Size);
                Assert.AreEqual(layout1.Rooms[i].RoomType, layout2.Rooms[i].RoomType);
            }
        }

        // ----------------------------------------------------------------
        // TC-03: Different seeds = different layouts
        // ----------------------------------------------------------------

        [Test]
        public void Generate_DifferentSeeds_DifferentLayouts()
        {
            _config.seed = 1;
            var gen1 = new StationGenerator(_config);
            var layout1 = gen1.Generate();

            _config.seed = 999;
            var gen2 = new StationGenerator(_config);
            var layout2 = gen2.Generate();

            // At least one room should differ
            bool anyDifferent = false;
            int count = Mathf.Min(layout1.RoomCount, layout2.RoomCount);
            for (int i = 0; i < count; i++)
            {
                if (layout1.Rooms[i].Position != layout2.Rooms[i].Position)
                {
                    anyDifferent = true;
                    break;
                }
            }

            Assert.IsTrue(anyDifferent, "Different seeds should produce different layouts");
        }

        // ----------------------------------------------------------------
        // TC-04: Layout is fully connected
        // ----------------------------------------------------------------

        [Test]
        public void Generate_LayoutIsFullyConnected()
        {
            var gen = new StationGenerator(_config);
            var layout = gen.Generate();

            Assert.IsTrue(layout.IsFullyConnected(),
                "Generated layout should be fully connected");
        }

        // ----------------------------------------------------------------
        // TC-05: Rooms don't overlap
        // ----------------------------------------------------------------

        [Test]
        public void Generate_RoomsDoNotOverlap()
        {
            var gen = new StationGenerator(_config);
            var layout = gen.Generate();

            Assert.IsFalse(layout.HasOverlappingRooms(),
                "Generated rooms should not overlap");
        }

        // ----------------------------------------------------------------
        // TC-06: All rooms within grid bounds
        // ----------------------------------------------------------------

        [Test]
        public void Generate_AllRoomsInBounds()
        {
            var gen = new StationGenerator(_config);
            var layout = gen.Generate();

            Assert.IsTrue(layout.AllRoomsInBounds(),
                "All rooms should be within grid bounds");
        }

        // ----------------------------------------------------------------
        // TC-07: Has at least one platform and one exit
        // ----------------------------------------------------------------

        [Test]
        public void Generate_HasPlatformAndExit()
        {
            var gen = new StationGenerator(_config);
            var layout = gen.Generate();

            Assert.IsTrue(layout.Rooms.Any(r => r.RoomType == RoomType.Platform),
                "Should have at least one platform");
            Assert.IsTrue(layout.Rooms.Any(r => r.RoomType == RoomType.Exit),
                "Should have at least one exit");
        }

        // ----------------------------------------------------------------
        // TC-08: Room count matches config (or is close)
        // ----------------------------------------------------------------

        [Test]
        public void Generate_RoomCountNearConfig()
        {
            _config.roomCount = 8;
            var gen = new StationGenerator(_config);
            var layout = gen.Generate();

            // Generator may place fewer if grid is too tight, but should be close
            Assert.GreaterOrEqual(layout.RoomCount, 3,
                "Should place at least 3 rooms");
            Assert.LessOrEqual(layout.RoomCount, _config.roomCount,
                "Should not exceed configured room count");
        }

        // ----------------------------------------------------------------
        // TC-09: Generate with explicit seed override
        // ----------------------------------------------------------------

        [Test]
        public void Generate_ExplicitSeed_OverridesConfig()
        {
            _config.seed = 1;
            var gen = new StationGenerator(_config);

            var layout1 = gen.Generate(42);
            var layout2 = gen.Generate(42);

            Assert.AreEqual(layout1.RoomCount, layout2.RoomCount);
            for (int i = 0; i < layout1.RoomCount; i++)
            {
                Assert.AreEqual(layout1.Rooms[i].Position, layout2.Rooms[i].Position);
            }
        }

        // ----------------------------------------------------------------
        // TC-10: Small grid — handles gracefully
        // ----------------------------------------------------------------

        [Test]
        public void Generate_SmallGrid_PlacesSomeRooms()
        {
            _config.gridWidth = 10;
            _config.gridHeight = 10;
            _config.roomCount = 5;

            var gen = new StationGenerator(_config);
            var layout = gen.Generate();

            Assert.GreaterOrEqual(layout.RoomCount, 2,
                "Should place at least 2 rooms even on small grid");
        }

        // ----------------------------------------------------------------
        // TC-11: Large grid — places all rooms
        // ----------------------------------------------------------------

        [Test]
        public void Generate_LargeGrid_PlacesAllRooms()
        {
            _config.gridWidth = 30;
            _config.gridHeight = 30;
            _config.roomCount = 12;

            var gen = new StationGenerator(_config);
            var layout = gen.Generate();

            Assert.AreEqual(12, layout.RoomCount,
                "Large grid should fit all rooms");
        }

        // ----------------------------------------------------------------
        // TC-12: Minimum config (3 rooms)
        // ----------------------------------------------------------------

        [Test]
        public void Generate_MinimumRooms_Works()
        {
            _config.roomCount = 3;
            var gen = new StationGenerator(_config);
            var layout = gen.Generate();

            Assert.GreaterOrEqual(layout.RoomCount, 3);
            Assert.IsTrue(layout.IsFullyConnected());
        }

        // ----------------------------------------------------------------
        // TC-13: Connection count >= roomCount - 1 (MST property)
        // ----------------------------------------------------------------

        [Test]
        public void Generate_ConnectionCountAtLeastMST()
        {
            var gen = new StationGenerator(_config);
            var layout = gen.Generate();

            // MST has exactly N-1 edges; generator adds extras
            Assert.GreaterOrEqual(layout.ConnectionCount, layout.RoomCount - 1,
                "Should have at least MST edges");
        }

        // ----------------------------------------------------------------
        // TC-14: Room IDs are unique
        // ----------------------------------------------------------------

        [Test]
        public void Generate_RoomIdsAreUnique()
        {
            var gen = new StationGenerator(_config);
            var layout = gen.Generate();

            var ids = layout.Rooms.Select(r => r.RoomId).ToList();
            Assert.AreEqual(ids.Count, ids.Distinct().Count(),
                "All room IDs should be unique");
        }

        // ----------------------------------------------------------------
        // TC-15: Rooms have valid sizes
        // ----------------------------------------------------------------

        [Test]
        public void Generate_RoomsHaveValidSizes()
        {
            var gen = new StationGenerator(_config);
            var layout = gen.Generate();

            foreach (var room in layout.Rooms)
            {
                Assert.Greater(room.Size.x, 0, "Room width should be > 0");
                Assert.Greater(room.Size.y, 0, "Room height should be > 0");
                Assert.Greater(room.Area, 0, "Room area should be > 0");
            }
        }
    }
}
