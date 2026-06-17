// ============================================================================
// FogOfWarTests.cs — Last Metro Tests
// ============================================================================
// Tests for FogOfWar: visibility propagation, reveal, reset,
// and vision range.
// ============================================================================

using System;
using System.Collections.Generic;
using NUnit.Framework;
using LastMetro.Station;

namespace LastMetro.Tests.EditMode.MapTests
{
    [TestFixture]
    public class FogOfWarTests
    {
        private MapDataManager _map;
        private FogOfWar _fog;

        [SetUp]
        public void SetUp()
        {
            _map = new MapDataManager();
            _map.InitializeFromData(CreateLinearLayout(5));
            _fog = new FogOfWar(_map);
        }

        // ── Initial state ────────────────────────────────────────────

        [Test]
        public void Initial_AllHidden()
        {
            for (int i = 0; i < 5; i++)
                Assert.AreEqual(FogState.Hidden, _fog.GetState(i));
        }

        [Test]
        public void TotalRooms_MatchesMap()
        {
            Assert.AreEqual(5, _fog.TotalRooms);
        }

        [Test]
        public void VisibleCount_ZeroInitially()
        {
            Assert.AreEqual(0, _fog.VisibleCount);
        }

        [Test]
        public void RevealedCount_ZeroInitially()
        {
            Assert.AreEqual(0, _fog.RevealedCount);
        }

        [Test]
        public void Constructor_NullMap_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new FogOfWar(null));
        }

        // ── Update (visibility propagation) ──────────────────────────

        [Test]
        public void Update_CurrentRoomBecomesVisible()
        {
            _map.MoveToRoom(2);
            _fog.Update(2);
            Assert.AreEqual(FogState.Visible, _fog.GetState(2));
        }

        [Test]
        public void Update_NeighborsBecomeVisible()
        {
            _map.MoveToRoom(2);
            _fog.Update(2);
            Assert.AreEqual(FogState.Visible, _fog.GetState(1));
            Assert.AreEqual(FogState.Visible, _fog.GetState(3));
        }

        [Test]
        public void Update_DistantRoomsStayHidden()
        {
            _map.MoveToRoom(2);
            _fog.Update(2);
            Assert.AreEqual(FogState.Hidden, _fog.GetState(0));
            Assert.AreEqual(FogState.Hidden, _fog.GetState(4));
        }

        [Test]
        public void Update_MovingDemotesOldVisible()
        {
            _map.MoveToRoom(2);
            _fog.Update(2);
            Assert.AreEqual(FogState.Visible, _fog.GetState(1));

            _map.MoveToRoom(3);
            _fog.Update(3);

            // Room 1 was visible, now should be Revealed (out of range from 3)
            Assert.AreEqual(FogState.Revealed, _fog.GetState(1));
            // Room 2 is now neighbor of 3 → still visible
            Assert.AreEqual(FogState.Visible, _fog.GetState(2));
            // Room 0 is 2 hops from 3 → Hidden (range 1)
            Assert.AreEqual(FogState.Hidden, _fog.GetState(0));
        }

        [Test]
        public void Update_EdgeRoom_FewerVisible()
        {
            _map.MoveToRoom(0);
            _fog.Update(0);
            Assert.AreEqual(FogState.Visible, _fog.GetState(0));
            Assert.AreEqual(FogState.Visible, _fog.GetState(1));
            Assert.AreEqual(2, _fog.VisibleCount);
        }

        // ── Vision range ─────────────────────────────────────────────

        [Test]
        public void VisionRange_2_SeesFurther()
        {
            _fog.VisionRange = 2;
            _map.MoveToRoom(2);
            _fog.Update(2);

            // Range 2: rooms 0,1,2,3,4 all visible
            Assert.AreEqual(FogState.Visible, _fog.GetState(0));
            Assert.AreEqual(FogState.Visible, _fog.GetState(4));
            Assert.AreEqual(5, _fog.VisibleCount);
        }

        [Test]
        public void VisionRange_ClampedToMin1()
        {
            _fog.VisionRange = 0;
            Assert.AreEqual(1, _fog.VisionRange);
        }

        // ── Reveal ───────────────────────────────────────────────────

        [Test]
        public void RevealRoom_MakesRevealed()
        {
            _fog.RevealRoom(3);
            Assert.AreEqual(FogState.Revealed, _fog.GetState(3));
        }

        [Test]
        public void RevealRoom_AlreadyVisible_NoChange()
        {
            _map.MoveToRoom(2);
            _fog.Update(2);
            _fog.RevealRoom(2);
            Assert.AreEqual(FogState.Visible, _fog.GetState(2));
        }

        [Test]
        public void RevealAll_RevealsAll()
        {
            _fog.RevealAll();
            for (int i = 0; i < 5; i++)
                Assert.AreEqual(FogState.Revealed, _fog.GetState(i));
        }

        [Test]
        public void RevealRoom_InvalidIndex_DoesNotCrash()
        {
            _fog.RevealRoom(-1);
            _fog.RevealRoom(10);
        }

        // ── Ever visible tracking ────────────────────────────────────

        [Test]
        public void HasEverBeenVisible_TracksCorrectly()
        {
            Assert.IsFalse(_fog.HasEverBeenVisible(0));
            _fog.RevealRoom(0);
            Assert.IsTrue(_fog.HasEverBeenVisible(0));
        }

        [Test]
        public void EverVisibleCount_TracksCorrectly()
        {
            _fog.RevealRoom(0);
            _fog.RevealRoom(2);
            Assert.AreEqual(2, _fog.EverVisibleCount);
        }

        // ── Reset ────────────────────────────────────────────────────

        [Test]
        public void Reset_AllHidden()
        {
            _map.MoveToRoom(2);
            _fog.Update(2);
            _fog.Reset();

            for (int i = 0; i < 5; i++)
                Assert.AreEqual(FogState.Hidden, _fog.GetState(i));
            Assert.AreEqual(0, _fog.EverVisibleCount);
        }

        // ── GetVisibleRooms / GetRevealedRooms ───────────────────────

        [Test]
        public void GetVisibleRooms_ReturnsCurrentVisible()
        {
            _map.MoveToRoom(2);
            _fog.Update(2);
            var visible = _fog.GetVisibleRooms();
            Assert.Contains(1, visible);
            Assert.Contains(2, visible);
            Assert.Contains(3, visible);
            Assert.AreEqual(3, visible.Count);
        }

        [Test]
        public void GetRevealedRooms_ReturnsRevealed()
        {
            _map.MoveToRoom(2);
            _fog.Update(2);
            _map.MoveToRoom(4);
            _fog.Update(4);

            // Room 1 was visible, now revealed
            var revealed = _fog.GetRevealedRooms();
            Assert.Contains(1, revealed);
        }

        // ── Invalid input ────────────────────────────────────────────

        [Test]
        public void GetState_InvalidIndex_ReturnsHidden()
        {
            Assert.AreEqual(FogState.Hidden, _fog.GetState(-1));
            Assert.AreEqual(FogState.Hidden, _fog.GetState(10));
        }

        [Test]
        public void Update_InvalidRoom_DoesNotCrash()
        {
            _fog.Update(-1);
            _fog.Update(10);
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
