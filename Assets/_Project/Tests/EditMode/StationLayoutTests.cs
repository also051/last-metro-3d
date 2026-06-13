// ============================================================================
// StationLayoutTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for StationRoom and StationLayout.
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
    public class StationRoomTests
    {
        // ----------------------------------------------------------------
        // TC-01: Constructor sets properties
        // ----------------------------------------------------------------

        [Test]
        public void Constructor_SetsProperties()
        {
            var room = new StationRoom(1, RoomType.Platform, new Vector2Int(2, 3), new Vector2Int(4, 5));

            Assert.AreEqual(1, room.RoomId);
            Assert.AreEqual(RoomType.Platform, room.RoomType);
            Assert.AreEqual(new Vector2Int(2, 3), room.Position);
            Assert.AreEqual(new Vector2Int(4, 5), room.Size);
        }

        // ----------------------------------------------------------------
        // TC-02: Center calculation
        // ----------------------------------------------------------------

        [Test]
        public void Center_CalculatesCorrectly()
        {
            var room = new StationRoom(0, RoomType.Corridor, new Vector2Int(2, 4), new Vector2Int(6, 8));
            Vector2 center = room.Center;

            Assert.AreEqual(5f, center.x, 0.01f); // 2 + 6/2
            Assert.AreEqual(8f, center.y, 0.01f); // 4 + 8/2
        }

        // ----------------------------------------------------------------
        // TC-03: Area calculation
        // ----------------------------------------------------------------

        [Test]
        public void Area_CalculatesCorrectly()
        {
            var room = new StationRoom(0, RoomType.Service, Vector2Int.zero, new Vector2Int(3, 4));
            Assert.AreEqual(12, room.Area);
        }

        // ----------------------------------------------------------------
        // TC-04: Right and Bottom edges
        // ----------------------------------------------------------------

        [Test]
        public void Edges_CalculatedCorrectly()
        {
            var room = new StationRoom(0, RoomType.Exit, new Vector2Int(5, 10), new Vector2Int(3, 4));

            Assert.AreEqual(8, room.Right);   // 5 + 3
            Assert.AreEqual(14, room.Bottom);  // 10 + 4
        }

        // ----------------------------------------------------------------
        // TC-05: Overlap detection
        // ----------------------------------------------------------------

        [Test]
        public void Overlaps_DetectsOverlap()
        {
            var a = new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4));
            var b = new StationRoom(1, RoomType.Corridor, new Vector2Int(2, 2), new Vector2Int(4, 4));
            var c = new StationRoom(2, RoomType.Service, new Vector2Int(5, 5), new Vector2Int(2, 2));

            Assert.IsTrue(a.Overlaps(b));
            Assert.IsFalse(a.Overlaps(c));
        }

        [Test]
        public void Overlaps_WithPadding()
        {
            var a = new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4));
            var b = new StationRoom(1, RoomType.Corridor, new Vector2Int(4, 0), new Vector2Int(2, 2));

            Assert.IsFalse(a.Overlaps(b, padding: 0));
            Assert.IsTrue(a.Overlaps(b, padding: 1)); // adjacent with padding
        }

        // ----------------------------------------------------------------
        // TC-06: Contains point
        // ----------------------------------------------------------------

        [Test]
        public void Contains_PointInside_ReturnsTrue()
        {
            var room = new StationRoom(0, RoomType.Platform, new Vector2Int(2, 3), new Vector2Int(4, 4));

            Assert.IsTrue(room.Contains(new Vector2Int(2, 3)));  // top-left
            Assert.IsTrue(room.Contains(new Vector2Int(5, 6)));  // bottom-right (exclusive)
            Assert.IsTrue(room.Contains(new Vector2Int(4, 5)));  // middle
        }

        [Test]
        public void Contains_PointOutside_ReturnsFalse()
        {
            var room = new StationRoom(0, RoomType.Platform, new Vector2Int(2, 3), new Vector2Int(4, 4));

            Assert.IsFalse(room.Contains(new Vector2Int(1, 3)));  // left of
            Assert.IsFalse(room.Contains(new Vector2Int(6, 3)));  // right of (exclusive)
            Assert.IsFalse(room.Contains(new Vector2Int(2, 7)));  // below (exclusive)
        }

        // ----------------------------------------------------------------
        // TC-07: Distance calculation
        // ----------------------------------------------------------------

        [Test]
        public void DistanceTo_CalculatesCorrectly()
        {
            var a = new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(2, 2));
            var b = new StationRoom(1, RoomType.Exit, new Vector2Int(3, 4), new Vector2Int(2, 2));

            float dist = a.DistanceTo(b);
            // Center A = (1,1), Center B = (4,5), distance = sqrt(9+16) = 5
            Assert.AreEqual(5f, dist, 0.1f);
        }

        // ----------------------------------------------------------------
        // TC-08: ConnectTo / DisconnectFrom
        // ----------------------------------------------------------------

        [Test]
        public void ConnectTo_AddsConnection()
        {
            var room = new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(2, 2));
            room.ConnectTo(1);

            Assert.AreEqual(1, room.Connections.Count);
            Assert.AreEqual(1, room.Connections[0]);
        }

        [Test]
        public void ConnectTo_Idempotent()
        {
            var room = new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(2, 2));
            room.ConnectTo(1);
            room.ConnectTo(1);

            Assert.AreEqual(1, room.Connections.Count);
        }

        [Test]
        public void DisconnectFrom_RemovesConnection()
        {
            var room = new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(2, 2));
            room.ConnectTo(1);
            room.ConnectTo(2);
            room.DisconnectFrom(1);

            Assert.AreEqual(1, room.Connections.Count);
            Assert.AreEqual(2, room.Connections[0]);
        }
    }

    // ====================================================================
    // StationLayout Tests
    // ====================================================================

    [TestFixture]
    public class StationLayoutTests
    {
        // ----------------------------------------------------------------
        // TC-09: AddRoom and GetRoom
        // ----------------------------------------------------------------

        [Test]
        public void AddRoom_AddsSuccessfully()
        {
            var layout = new StationLayout(20, 20);
            var room = new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4));

            Assert.IsTrue(layout.AddRoom(room));
            Assert.AreEqual(1, layout.RoomCount);
            Assert.AreSame(room, layout.GetRoom(0));
        }

        [Test]
        public void AddRoom_DuplicateId_ReturnsFalse()
        {
            var layout = new StationLayout(20, 20);
            var a = new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4));
            var b = new StationRoom(0, RoomType.Corridor, new Vector2Int(5, 5), new Vector2Int(2, 2));

            Assert.IsTrue(layout.AddRoom(a));
            Assert.IsFalse(layout.AddRoom(b));
        }

        [Test]
        public void GetRoom_NotFound_ReturnsNull()
        {
            var layout = new StationLayout(20, 20);
            Assert.IsNull(layout.GetRoom(99));
        }

        // ----------------------------------------------------------------
        // TC-10: GetRoomsByType
        // ----------------------------------------------------------------

        [Test]
        public void GetRoomsByType_FiltersCorrectly()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4)));
            layout.AddRoom(new StationRoom(1, RoomType.Corridor, new Vector2Int(5, 0), new Vector2Int(2, 2)));
            layout.AddRoom(new StationRoom(2, RoomType.Platform, new Vector2Int(0, 5), new Vector2Int(4, 4)));

            var platforms = layout.GetRoomsByType(RoomType.Platform).ToList();
            Assert.AreEqual(2, platforms.Count);
        }

        // ----------------------------------------------------------------
        // TC-11: ConnectRooms
        // ----------------------------------------------------------------

        [Test]
        public void ConnectRooms_CreatesBidirectionalConnection()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4)));
            layout.AddRoom(new StationRoom(1, RoomType.Corridor, new Vector2Int(5, 0), new Vector2Int(2, 2)));

            Assert.IsTrue(layout.ConnectRooms(0, 1));
            Assert.AreEqual(1, layout.GetRoom(0).Connections.Count);
            Assert.AreEqual(1, layout.GetRoom(1).Connections.Count);
        }

        [Test]
        public void ConnectRooms_SameRoom_ReturnsFalse()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4)));

            Assert.IsFalse(layout.ConnectRooms(0, 0));
        }

        [Test]
        public void ConnectRooms_NonexistentRoom_ReturnsFalse()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4)));

            Assert.IsFalse(layout.ConnectRooms(0, 99));
        }

        // ----------------------------------------------------------------
        // TC-12: ConnectionCount
        // ----------------------------------------------------------------

        [Test]
        public void ConnectionCount_CountsUnique()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4)));
            layout.AddRoom(new StationRoom(1, RoomType.Corridor, new Vector2Int(5, 0), new Vector2Int(2, 2)));
            layout.AddRoom(new StationRoom(2, RoomType.Exit, new Vector2Int(0, 5), new Vector2Int(2, 2)));

            layout.ConnectRooms(0, 1);
            layout.ConnectRooms(1, 2);

            Assert.AreEqual(2, layout.ConnectionCount);
        }

        // ----------------------------------------------------------------
        // TC-13: Overlap detection
        // ----------------------------------------------------------------

        [Test]
        public void HasOverlappingRooms_DetectsOverlap()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4)));
            layout.AddRoom(new StationRoom(1, RoomType.Corridor, new Vector2Int(2, 2), new Vector2Int(4, 4)));

            Assert.IsTrue(layout.HasOverlappingRooms());
        }

        [Test]
        public void HasOverlappingRooms_NoOverlap_ReturnsFalse()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4)));
            layout.AddRoom(new StationRoom(1, RoomType.Corridor, new Vector2Int(5, 5), new Vector2Int(2, 2)));

            Assert.IsFalse(layout.HasOverlappingRooms());
        }

        // ----------------------------------------------------------------
        // TC-14: Bounds checking
        // ----------------------------------------------------------------

        [Test]
        public void AllRoomsInBounds_InsideGrid_ReturnsTrue()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4)));

            Assert.IsTrue(layout.AllRoomsInBounds());
        }

        [Test]
        public void AllRoomsInBounds_OutsideGrid_ReturnsFalse()
        {
            var layout = new StationLayout(10, 10);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, new Vector2Int(8, 8), new Vector2Int(4, 4)));

            Assert.IsFalse(layout.AllRoomsInBounds());
        }

        // ----------------------------------------------------------------
        // TC-15: IsFullyConnected — connected layout
        // ----------------------------------------------------------------

        [Test]
        public void IsFullyConnected_ConnectedLayout_ReturnsTrue()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4)));
            layout.AddRoom(new StationRoom(1, RoomType.Corridor, new Vector2Int(5, 0), new Vector2Int(2, 2)));
            layout.AddRoom(new StationRoom(2, RoomType.Exit, new Vector2Int(8, 0), new Vector2Int(2, 2)));

            layout.ConnectRooms(0, 1);
            layout.ConnectRooms(1, 2);

            Assert.IsTrue(layout.IsFullyConnected());
        }

        // ----------------------------------------------------------------
        // TC-16: IsFullyConnected — disconnected layout
        // ----------------------------------------------------------------

        [Test]
        public void IsFullyConnected_DisconnectedLayout_ReturnsFalse()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4)));
            layout.AddRoom(new StationRoom(1, RoomType.Corridor, new Vector2Int(5, 0), new Vector2Int(2, 2)));
            layout.AddRoom(new StationRoom(2, RoomType.Exit, new Vector2Int(10, 0), new Vector2Int(2, 2)));

            layout.ConnectRooms(0, 1);
            // Room 2 is isolated

            Assert.IsFalse(layout.IsFullyConnected());
        }

        // ----------------------------------------------------------------
        // TC-17: IsFullyConnected — empty layout
        // ----------------------------------------------------------------

        [Test]
        public void IsFullyConnected_EmptyLayout_ReturnsTrue()
        {
            var layout = new StationLayout(20, 20);
            Assert.IsTrue(layout.IsFullyConnected());
        }

        // ----------------------------------------------------------------
        // TC-18: GetReachableRooms
        // ----------------------------------------------------------------

        [Test]
        public void GetReachableRooms_ReturnsConnectedSet()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4)));
            layout.AddRoom(new StationRoom(1, RoomType.Corridor, new Vector2Int(5, 0), new Vector2Int(2, 2)));
            layout.AddRoom(new StationRoom(2, RoomType.Exit, new Vector2Int(10, 0), new Vector2Int(2, 2)));

            layout.ConnectRooms(0, 1);
            // Room 2 isolated

            var reachable = layout.GetReachableRooms(0);
            Assert.AreEqual(2, reachable.Count);
            Assert.IsTrue(reachable.Contains(0));
            Assert.IsTrue(reachable.Contains(1));
            Assert.IsFalse(reachable.Contains(2));
        }

        // ----------------------------------------------------------------
        // TC-19: FindPath — shortest path
        // ----------------------------------------------------------------

        [Test]
        public void FindPath_ReturnsShortestPath()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4)));
            layout.AddRoom(new StationRoom(1, RoomType.Corridor, new Vector2Int(5, 0), new Vector2Int(2, 2)));
            layout.AddRoom(new StationRoom(2, RoomType.Service, new Vector2Int(8, 0), new Vector2Int(2, 2)));
            layout.AddRoom(new StationRoom(3, RoomType.Exit, new Vector2Int(5, 5), new Vector2Int(2, 2)));

            layout.ConnectRooms(0, 1);
            layout.ConnectRooms(1, 2);
            layout.ConnectRooms(1, 3);

            var path = layout.FindPath(0, 3);
            Assert.AreEqual(3, path.Count); // 0 → 1 → 3
            Assert.AreEqual(0, path[0]);
            Assert.AreEqual(1, path[1]);
            Assert.AreEqual(3, path[2]);
        }

        [Test]
        public void FindPath_NoPath_ReturnsEmpty()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4)));
            layout.AddRoom(new StationRoom(1, RoomType.Exit, new Vector2Int(10, 10), new Vector2Int(2, 2)));

            var path = layout.FindPath(0, 1);
            Assert.AreEqual(0, path.Count);
        }

        [Test]
        public void FindPath_SameRoom_ReturnsSingleElement()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4)));

            var path = layout.FindPath(0, 0);
            Assert.AreEqual(1, path.Count);
            Assert.AreEqual(0, path[0]);
        }

        // ----------------------------------------------------------------
        // TC-20: Validate
        // ----------------------------------------------------------------

        [Test]
        public void Validate_EmptyLayout_ReturnsIssue()
        {
            var layout = new StationLayout(20, 20);
            var issues = layout.Validate();
            Assert.That(issues, Has.Some.Contains("没有房间"));
        }

        [Test]
        public void Validate_MissingPlatform_ReturnsIssue()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Corridor, Vector2Int.zero, new Vector2Int(4, 4)));
            layout.AddRoom(new StationRoom(1, RoomType.Exit, new Vector2Int(5, 0), new Vector2Int(2, 2)));
            layout.ConnectRooms(0, 1);

            var issues = layout.Validate();
            Assert.That(issues, Has.Some.Contains("缺少站台"));
        }

        [Test]
        public void Validate_MissingExit_ReturnsIssue()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4)));
            layout.AddRoom(new StationRoom(1, RoomType.Corridor, new Vector2Int(5, 0), new Vector2Int(2, 2)));
            layout.ConnectRooms(0, 1);

            var issues = layout.Validate();
            Assert.That(issues, Has.Some.Contains("缺少出口"));
        }

        [Test]
        public void Validate_ValidLayout_NoIssues()
        {
            var layout = new StationLayout(20, 20);
            layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(4, 4)));
            layout.AddRoom(new StationRoom(1, RoomType.Exit, new Vector2Int(5, 0), new Vector2Int(2, 2)));
            layout.ConnectRooms(0, 1);

            var issues = layout.Validate();
            Assert.AreEqual(0, issues.Count, $"Issues: {string.Join(", ", issues)}");
        }

        // ----------------------------------------------------------------
        // TC-21: RoomType enum has all expected values
        // ----------------------------------------------------------------

        [Test]
        public void RoomType_HasExpectedValues()
        {
            Assert.AreEqual(4, System.Enum.GetValues(typeof(RoomType)).Length);
            Assert.IsTrue(System.Enum.IsDefined(typeof(RoomType), RoomType.Platform));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RoomType), RoomType.Corridor));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RoomType), RoomType.Service));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RoomType), RoomType.Exit));
        }
    }
}
