// ============================================================================
// MapMarkerTests.cs — Last Metro Tests
// ============================================================================
// Tests for MapMarkerManager: add/remove markers, type queries,
// nearest marker, and auto-cleanup.
// ============================================================================

using System;
using System.Collections.Generic;
using NUnit.Framework;
using LastMetro.Station;

namespace LastMetro.Tests.EditMode.MapTests
{
    [TestFixture]
    public class MapMarkerTests
    {
        private MapMarkerManager _markers;
        private float _mockTime;

        [SetUp]
        public void SetUp()
        {
            _mockTime = 100f;
            _markers = new MapMarkerManager(() => _mockTime);
        }

        // ── Add / Remove ─────────────────────────────────────────────

        [Test]
        public void AddMarker_IncreasesCount()
        {
            _markers.AddMarker(0, MapMarkerType.Exit);
            Assert.AreEqual(1, _markers.Count);
        }

        [Test]
        public void AddMarker_WithLabel()
        {
            _markers.AddMarker(0, MapMarkerType.Exit, "Main Exit");
            var atRoom = _markers.GetMarkersAt(0);
            Assert.AreEqual(1, atRoom.Count);
            Assert.AreEqual("Main Exit", atRoom[0].Label);
        }

        [Test]
        public void RemoveMarker_ByType_Removes()
        {
            _markers.AddMarker(0, MapMarkerType.Exit);
            _markers.AddMarker(0, MapMarkerType.Danger);
            bool removed = _markers.RemoveMarker(0, MapMarkerType.Exit);

            Assert.IsTrue(removed);
            Assert.AreEqual(1, _markers.Count);
            Assert.IsFalse(_markers.HasMarker(0, MapMarkerType.Exit));
            Assert.IsTrue(_markers.HasMarker(0, MapMarkerType.Danger));
        }

        [Test]
        public void RemoveMarker_NotFound_ReturnsFalse()
        {
            Assert.IsFalse(_markers.RemoveMarker(0, MapMarkerType.Exit));
        }

        [Test]
        public void ClearRoom_RemovesAllAtRoom()
        {
            _markers.AddMarker(0, MapMarkerType.Exit);
            _markers.AddMarker(0, MapMarkerType.Danger);
            _markers.AddMarker(1, MapMarkerType.Item);

            _markers.ClearRoom(0);

            Assert.AreEqual(1, _markers.Count);
            Assert.AreEqual(0, _markers.GetMarkersAt(0).Count);
        }

        [Test]
        public void ClearAll_RemovesEverything()
        {
            _markers.AddMarker(0, MapMarkerType.Exit);
            _markers.AddMarker(1, MapMarkerType.Danger);
            _markers.ClearAll();
            Assert.AreEqual(0, _markers.Count);
        }

        // ── Query ────────────────────────────────────────────────────

        [Test]
        public void GetMarkersAt_ReturnsCorrectRoom()
        {
            _markers.AddMarker(0, MapMarkerType.Exit);
            _markers.AddMarker(1, MapMarkerType.Danger);
            _markers.AddMarker(0, MapMarkerType.Item);

            var atRoom0 = _markers.GetMarkersAt(0);
            Assert.AreEqual(2, atRoom0.Count);
        }

        [Test]
        public void GetMarkersAt_EmptyRoom_ReturnsEmpty()
        {
            _markers.AddMarker(0, MapMarkerType.Exit);
            Assert.AreEqual(0, _markers.GetMarkersAt(1).Count);
        }

        [Test]
        public void GetMarkersByType_ReturnsAllOfType()
        {
            _markers.AddMarker(0, MapMarkerType.Exit);
            _markers.AddMarker(1, MapMarkerType.Exit);
            _markers.AddMarker(2, MapMarkerType.Danger);

            var exits = _markers.GetMarkersByType(MapMarkerType.Exit);
            Assert.AreEqual(2, exits.Count);
        }

        [Test]
        public void HasMarker_TrueWhenExists()
        {
            _markers.AddMarker(0, MapMarkerType.Exit);
            Assert.IsTrue(_markers.HasMarker(0, MapMarkerType.Exit));
            Assert.IsFalse(_markers.HasMarker(0, MapMarkerType.Danger));
            Assert.IsFalse(_markers.HasMarker(1, MapMarkerType.Exit));
        }

        // ── Nearest marker ───────────────────────────────────────────

        [Test]
        public void FindNearestMarker_ReturnsClosest()
        {
            var map = new MapDataManager();
            map.InitializeFromData(CreateLinearLayout(5));

            _markers.AddMarker(0, MapMarkerType.Exit);
            _markers.AddMarker(4, MapMarkerType.Exit);

            int nearest = _markers.FindNearestMarker(MapMarkerType.Exit, 2, map);
            Assert.AreEqual(0, nearest); // 0 is distance 2, 4 is distance 2 — first found
        }

        [Test]
        public void FindNearestMarker_NoneFound_ReturnsMinus1()
        {
            var map = new MapDataManager();
            map.InitializeFromData(CreateLinearLayout(3));
            Assert.AreEqual(-1, _markers.FindNearestMarker(MapMarkerType.Exit, 0, map));
        }

        // ── Auto-cleanup ─────────────────────────────────────────────

        [Test]
        public void Tick_RemovesExpiredMarkers()
        {
            _markers.AddMarker(0, MapMarkerType.Danger, duration: 5f);
            _mockTime += 6f;
            _markers.Tick(new HashSet<int>());
            Assert.AreEqual(0, _markers.Count);
        }

        [Test]
        public void Tick_NotExpired_KeepsMarker()
        {
            _markers.AddMarker(0, MapMarkerType.Danger, duration: 10f);
            _mockTime += 5f;
            _markers.Tick(new HashSet<int>());
            Assert.AreEqual(1, _markers.Count);
        }

        [Test]
        public void Tick_TemporaryInExplored_Removes()
        {
            _markers.AddMarker(0, MapMarkerType.Item, isTemporary: true);
            var explored = new HashSet<int> { 0 };
            _markers.Tick(explored);
            Assert.AreEqual(0, _markers.Count);
        }

        [Test]
        public void Tick_TemporaryNotExplored_Keeps()
        {
            _markers.AddMarker(0, MapMarkerType.Item, isTemporary: true);
            var explored = new HashSet<int> { 1 };
            _markers.Tick(explored);
            Assert.AreEqual(1, _markers.Count);
        }

        [Test]
        public void Tick_PermanentMarker_NotRemoved()
        {
            _markers.AddMarker(0, MapMarkerType.Exit);
            _markers.Tick(new HashSet<int> { 0 });
            Assert.AreEqual(1, _markers.Count);
        }

        // ── Helpers ──────────────────────────────────────────────────

        private static List<(string, List<int>)> CreateLinearLayout(int n)
        {
            var data = new List<(string, List<int>)>();
            for (int i = 0; i < n; i++)
            {
                var connections = new List<int>();
                if (i > 0) connections.Add(i - 1);
                if (i < n - 1) connections.Add(i + 1);
                data.Add(("Corridor", connections));
            }
            return data;
        }
    }
}
