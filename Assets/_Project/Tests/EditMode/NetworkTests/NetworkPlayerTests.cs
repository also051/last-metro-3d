// ============================================================================
// NetworkPlayerTests.cs — Last Metro Tests
// ============================================================================
// Tests for NetworkPlayerData and NetworkDirtyTracker.
// ============================================================================

using NUnit.Framework;
using LastMetro.Network;
using System.Collections.Generic;

namespace LastMetro.Tests.EditMode.NetworkTests
{
    [TestFixture]
    public class NetworkPlayerTests
    {
        // ── NetworkPlayerData ────────────────────────────────────────

        [Test]
        public void SetPosition_UpdatesXYZ()
        {
            var data = new NetworkPlayerData();
            data.SetPosition(1f, 2f, 3f);
            Assert.AreEqual(1f, data.PosX, 0.01f);
            Assert.AreEqual(2f, data.PosY, 0.01f);
            Assert.AreEqual(3f, data.PosZ, 0.01f);
        }

        [Test]
        public void GetPosition_ReturnsTuple()
        {
            var data = new NetworkPlayerData();
            data.SetPosition(4f, 5f, 6f);
            var (x, y, z) = data.GetPosition();
            Assert.AreEqual(4f, x, 0.01f);
            Assert.AreEqual(5f, y, 0.01f);
            Assert.AreEqual(6f, z, 0.01f);
        }

        [Test]
        public void HasFlag_Moving()
        {
            var data = new NetworkPlayerData();
            Assert.IsFalse(data.HasFlag(PlayerSyncFlags.Moving));
            data.SetFlag(PlayerSyncFlags.Moving, true);
            Assert.IsTrue(data.HasFlag(PlayerSyncFlags.Moving));
        }

        [Test]
        public void SetFlag_MultipleFlags()
        {
            var data = new NetworkPlayerData();
            data.SetFlag(PlayerSyncFlags.Moving, true);
            data.SetFlag(PlayerSyncFlags.FlashlightOn, true);

            Assert.IsTrue(data.HasFlag(PlayerSyncFlags.Moving));
            Assert.IsTrue(data.HasFlag(PlayerSyncFlags.FlashlightOn));
            Assert.IsFalse(data.HasFlag(PlayerSyncFlags.Dead));
        }

        [Test]
        public void SetFlag_ClearFlag()
        {
            var data = new NetworkPlayerData();
            data.SetFlag(PlayerSyncFlags.Moving, true);
            data.SetFlag(PlayerSyncFlags.Moving, false);
            Assert.IsFalse(data.HasFlag(PlayerSyncFlags.Moving));
        }

        [Test]
        public void Clone_CopiesAllFields()
        {
            var original = new NetworkPlayerData
            {
                ActorId = 1,
                PlayerName = "Test",
                CharacterIndex = 2,
                RotY = 45f,
                Flags = PlayerSyncFlags.Moving | PlayerSyncFlags.FlashlightOn,
                Sanity = 75f,
                FloorIndex = 3,
                ActiveSlotIndex = 1,
                Score = 100,
                AnomaliesDetected = 5,
                PuzzlesSolved = 3,
                Deaths = 1
            };
            original.SetPosition(1f, 2f, 3f);
            original.InventoryItemIds.Add("battery");
            original.InventoryItemIds.Add("medicine");

            var clone = original.Clone();

            Assert.AreEqual(original.ActorId, clone.ActorId);
            Assert.AreEqual(original.PlayerName, clone.PlayerName);
            Assert.AreEqual(original.CharacterIndex, clone.CharacterIndex);
            Assert.AreEqual(original.PosX, clone.PosX, 0.01f);
            Assert.AreEqual(original.RotY, clone.RotY, 0.01f);
            Assert.AreEqual(original.Flags, clone.Flags);
            Assert.AreEqual(original.Sanity, clone.Sanity, 0.01f);
            Assert.AreEqual(original.FloorIndex, clone.FloorIndex);
            Assert.AreEqual(2, clone.InventoryItemIds.Count);
            Assert.AreEqual(original.Score, clone.Score);
        }

        [Test]
        public void Clone_IsIndependentCopy()
        {
            var original = new NetworkPlayerData { ActorId = 1 };
            original.InventoryItemIds.Add("battery");

            var clone = original.Clone();
            clone.ActorId = 2;
            clone.InventoryItemIds.Add("medicine");

            Assert.AreEqual(1, original.ActorId);
            Assert.AreEqual(1, original.InventoryItemIds.Count);
        }

        [Test]
        public void DefaultFlags_None()
        {
            var data = new NetworkPlayerData();
            Assert.AreEqual(PlayerSyncFlags.None, data.Flags);
        }

        // ── NetworkDirtyTracker ──────────────────────────────────────

        [Test]
        public void DirtyTracker_InitiallyClean()
        {
            var tracker = new NetworkDirtyTracker();
            Assert.IsFalse(tracker.IsAnyDirty);
            Assert.AreEqual(0, tracker.DirtyCount);
        }

        [Test]
        public void DirtyTracker_MarkDirty()
        {
            var tracker = new NetworkDirtyTracker();
            tracker.MarkDirty("Position", SyncPriority.Critical);
            Assert.IsTrue(tracker.IsAnyDirty);
            Assert.AreEqual(1, tracker.DirtyCount);
        }

        [Test]
        public void DirtyTracker_IsFieldDirty()
        {
            var tracker = new NetworkDirtyTracker();
            tracker.MarkDirty("Position", SyncPriority.Critical);
            Assert.IsTrue(tracker.IsFieldDirty("Position"));
            Assert.IsFalse(tracker.IsFieldDirty("Rotation"));
        }

        [Test]
        public void DirtyTracker_IsDirtyAtPriority()
        {
            var tracker = new NetworkDirtyTracker();
            tracker.MarkDirty("Score", SyncPriority.Low);

            // Low priority dirty → Critical/High/Medium checks also true
            Assert.IsTrue(tracker.IsDirtyAtPriority(SyncPriority.Critical));
            Assert.IsTrue(tracker.IsDirtyAtPriority(SyncPriority.Low));
        }

        [Test]
        public void DirtyTracker_HighestDirtyPriority()
        {
            var tracker = new NetworkDirtyTracker();
            tracker.MarkDirty("Score", SyncPriority.Low);
            tracker.MarkDirty("Position", SyncPriority.Critical);

            Assert.AreEqual(SyncPriority.Critical, tracker.HighestDirtyPriority);
        }

        [Test]
        public void DirtyTracker_ClearDirty()
        {
            var tracker = new NetworkDirtyTracker();
            tracker.MarkDirty("Position", SyncPriority.Critical);
            tracker.MarkDirty("Score", SyncPriority.Low);
            tracker.ClearDirty();

            Assert.IsFalse(tracker.IsAnyDirty);
            Assert.AreEqual(0, tracker.DirtyCount);
        }

        [Test]
        public void DirtyTracker_GetDirtyFields()
        {
            var tracker = new NetworkDirtyTracker();
            tracker.MarkDirty("Position", SyncPriority.Critical);
            tracker.MarkDirty("Rotation", SyncPriority.High);
            tracker.MarkDirty("Score", SyncPriority.Low);

            var fields = new List<string>(tracker.GetDirtyFields());
            Assert.AreEqual(3, fields.Count);
            Assert.Contains("Position", fields);
            Assert.Contains("Rotation", fields);
            Assert.Contains("Score", fields);
        }

        [Test]
        public void DirtyTracker_SameField_NotDuplicated()
        {
            var tracker = new NetworkDirtyTracker();
            tracker.MarkDirty("Position", SyncPriority.Critical);
            tracker.MarkDirty("Position", SyncPriority.High);
            Assert.AreEqual(1, tracker.DirtyCount);
        }

        [Test]
        public void DirtyTracker_IsDirtyAtPriority_CleanAtAllLevels()
        {
            var tracker = new NetworkDirtyTracker();
            Assert.IsFalse(tracker.IsDirtyAtPriority(SyncPriority.Critical));
            Assert.IsFalse(tracker.IsDirtyAtPriority(SyncPriority.Low));
        }
    }
}
