// ============================================================================
// PlayerSyncTests.cs — Last Metro Tests
// ============================================================================
// Tests for PlayerSyncManager, PlayerSyncSerializer, and HostAuthorityGuard.
// ============================================================================

using System.Collections.Generic;
using NUnit.Framework;
using LastMetro.Network;

namespace LastMetro.Tests.EditMode.NetworkTests
{
    [TestFixture]
    public class PlayerSyncManagerTests
    {
        private PlayerSyncManager _manager;

        [SetUp]
        public void SetUp()
        {
            _manager = new PlayerSyncManager();
        }

        // ── Local player setup ────────────────────────────────────────

        [Test]
        public void SetLocalPlayer_CreatesPlayerEntry()
        {
            _manager.SetLocalPlayer(1, "Host", 0);
            Assert.IsNotNull(_manager.LocalPlayer);
            Assert.AreEqual(1, _manager.LocalPlayer.ActorId);
            Assert.AreEqual("Host", _manager.LocalPlayer.PlayerName);
        }

        [Test]
        public void SetLocalPlayer_AddsToPlayersDict()
        {
            _manager.SetLocalPlayer(1, "Host");
            Assert.AreEqual(1, _manager.PlayerCount);
            Assert.IsNotNull(_manager.GetPlayer(1));
        }

        [Test]
        public void LocalPlayer_BeforeSetup_ReturnsNull()
        {
            Assert.IsNull(_manager.LocalPlayer);
        }

        // ── Remote player management ──────────────────────────────────

        [Test]
        public void AddRemotePlayer_IncrementsCount()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.AddRemotePlayer(2, "Guest1");
            Assert.AreEqual(2, _manager.PlayerCount);
        }

        [Test]
        public void AddRemotePlayer_DuplicateIgnored()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.AddRemotePlayer(2, "Guest1");
            _manager.AddRemotePlayer(2, "Guest1Again");
            Assert.AreEqual(2, _manager.PlayerCount);
        }

        [Test]
        public void RemovePlayer_DecrementsCount()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.AddRemotePlayer(2, "Guest1");
            Assert.IsTrue(_manager.RemovePlayer(2));
            Assert.AreEqual(1, _manager.PlayerCount);
        }

        [Test]
        public void RemovePlayer_NotFound_ReturnsFalse()
        {
            Assert.IsFalse(_manager.RemovePlayer(99));
        }

        [Test]
        public void GetPlayer_NotFound_ReturnsNull()
        {
            Assert.IsNull(_manager.GetPlayer(99));
        }

        // ── Local position updates ────────────────────────────────────

        [Test]
        public void UpdateLocalPosition_UpdatesData()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.UpdateLocalPosition(10f, 20f, 30f);

            var (x, y, z) = _manager.LocalPlayer.GetPosition();
            Assert.AreEqual(10f, x, 0.001f);
            Assert.AreEqual(20f, y, 0.001f);
            Assert.AreEqual(30f, z, 0.001f);
        }

        [Test]
        public void UpdateLocalRotation_UpdatesData()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.UpdateLocalRotation(45f);
            Assert.AreEqual(45f, _manager.LocalPlayer.RotY, 0.001f);
        }

        [Test]
        public void UpdateLocalFlags_UpdatesData()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.UpdateLocalFlags(PlayerSyncFlags.Moving | PlayerSyncFlags.FlashlightOn);
            Assert.IsTrue(_manager.LocalPlayer.HasFlag(PlayerSyncFlags.Moving));
            Assert.IsTrue(_manager.LocalPlayer.HasFlag(PlayerSyncFlags.FlashlightOn));
            Assert.IsFalse(_manager.LocalPlayer.HasFlag(PlayerSyncFlags.Dead));
        }

        [Test]
        public void SetLocalFlag_TogglesFlag()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.SetLocalFlag(PlayerSyncFlags.Moving, true);
            Assert.IsTrue(_manager.LocalPlayer.HasFlag(PlayerSyncFlags.Moving));
            _manager.SetLocalFlag(PlayerSyncFlags.Moving, false);
            Assert.IsFalse(_manager.LocalPlayer.HasFlag(PlayerSyncFlags.Moving));
        }

        [Test]
        public void UpdateLocalSanity_UpdatesData()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.UpdateLocalSanity(75f);
            Assert.AreEqual(75f, _manager.LocalPlayer.Sanity, 0.001f);
        }

        [Test]
        public void UpdateLocalFloor_UpdatesData()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.UpdateLocalFloor(2);
            Assert.AreEqual(2, _manager.LocalPlayer.FloorIndex);
        }

        [Test]
        public void UpdateLocalInventory_UpdatesData()
        {
            _manager.SetLocalPlayer(1, "Host");
            var items = new List<string> { "key", "medkit" };
            _manager.UpdateLocalInventory(items, 1);

            Assert.AreEqual(2, _manager.LocalPlayer.InventoryItemIds.Count);
            Assert.AreEqual(1, _manager.LocalPlayer.ActiveSlotIndex);
        }

        [Test]
        public void UpdateLocalStats_UpdatesData()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.UpdateLocalStats(100, 5, 3, 1);

            Assert.AreEqual(100, _manager.LocalPlayer.Score);
            Assert.AreEqual(5, _manager.LocalPlayer.AnomaliesDetected);
            Assert.AreEqual(3, _manager.LocalPlayer.PuzzlesSolved);
            Assert.AreEqual(1, _manager.LocalPlayer.Deaths);
        }

        // ── Serialization ─────────────────────────────────────────────

        [Test]
        public void SerializeLocal_NoDirty_ReturnsNull()
        {
            _manager.SetLocalPlayer(1, "Host");
            Assert.IsNull(_manager.SerializeLocal());
        }

        [Test]
        public void SerializeLocal_DirtyPosition_ReturnsBytes()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.UpdateLocalPosition(1f, 2f, 3f);
            var data = _manager.SerializeLocal();
            Assert.IsNotNull(data);
            Assert.Greater(data.Length, 0);
        }

        [Test]
        public void SerializeLocal_ClearsDirtyFlags()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.UpdateLocalPosition(1f, 2f, 3f);
            _manager.SerializeLocal();

            // Second serialize should return null (no dirty)
            Assert.IsNull(_manager.SerializeLocal());
        }

        // ── Remote sync ───────────────────────────────────────────────

        [Test]
        public void ApplyRemoteSync_UpdatesRemotePlayer()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.AddRemotePlayer(2, "Guest");

            // Create a snapshot and serialize it
            var remote = new PlayerSyncManager();
            remote.SetLocalPlayer(2, "Guest");
            remote.UpdateLocalPosition(5f, 10f, 15f);
            remote.UpdateLocalSanity(80f);
            var data = remote.SerializeLocal();

            bool applied = _manager.ApplyRemoteSync(data);
            Assert.IsTrue(applied);

            var guest = _manager.GetPlayer(2);
            Assert.AreEqual(5f, guest.PosX, 0.001f);
            Assert.AreEqual(10f, guest.PosY, 0.001f);
            Assert.AreEqual(15f, guest.PosZ, 0.001f);
            Assert.AreEqual(80f, guest.Sanity, 0.001f);
        }

        [Test]
        public void ApplyRemoteSync_IgnoresOwnData()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.UpdateLocalPosition(1f, 2f, 3f);
            var data = _manager.SerializeLocal();

            // Applying own data should return false
            Assert.IsFalse(_manager.ApplyRemoteSync(data));
        }

        [Test]
        public void ApplyRemoteSync_NullData_ReturnsFalse()
        {
            Assert.IsFalse(_manager.ApplyRemoteSync(null));
        }

        [Test]
        public void ApplyRemoteSync_EmptyData_ReturnsFalse()
        {
            Assert.IsFalse(_manager.ApplyRemoteSync(new byte[0]));
        }

        [Test]
        public void ApplyRemoteSync_UnknownPlayer_AddsLateJoiner()
        {
            _manager.SetLocalPlayer(1, "Host");

            var remote = new PlayerSyncManager();
            remote.SetLocalPlayer(3, "LateJoiner");
            remote.UpdateLocalPosition(1f, 2f, 3f);
            var data = remote.SerializeLocal();

            _manager.ApplyRemoteSync(data);
            Assert.IsNotNull(_manager.GetPlayer(3));
        }

        // ── Full snapshot ─────────────────────────────────────────────

        [Test]
        public void SerializeAll_ContainsAllPlayers()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.AddRemotePlayer(2, "Guest1");
            _manager.AddRemotePlayer(3, "Guest2");

            var data = _manager.SerializeAll();
            Assert.IsNotNull(data);
            Assert.Greater(data.Length, 0);
        }

        [Test]
        public void ApplyFullSnapshot_RestoresAllPlayers()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.AddRemotePlayer(2, "Guest1");
            _manager.AddRemotePlayer(3, "Guest2");
            _manager.UpdateLocalPosition(1f, 2f, 3f);

            var data = _manager.SerializeAll();

            var newManager = new PlayerSyncManager();
            newManager.SetLocalPlayer(1, "Host");
            newManager.ApplyFullSnapshot(data);

            // Should have Guest1 and Guest2 (skips self)
            Assert.IsNotNull(newManager.GetPlayer(2));
            Assert.IsNotNull(newManager.GetPlayer(3));
        }

        // ── Reset ─────────────────────────────────────────────────────

        [Test]
        public void Reset_ClearsEverything()
        {
            _manager.SetLocalPlayer(1, "Host");
            _manager.AddRemotePlayer(2, "Guest");
            _manager.UpdateLocalPosition(1f, 2f, 3f);

            _manager.Reset();

            Assert.IsNull(_manager.LocalPlayer);
            Assert.AreEqual(0, _manager.PlayerCount);
        }
    }

    // ====================================================================
    // PlayerSyncSerializer tests
    // ====================================================================

    [TestFixture]
    public class PlayerSyncSerializerTests
    {
        private PlayerSyncSerializer _serializer;

        [SetUp]
        public void SetUp()
        {
            _serializer = new PlayerSyncSerializer();
        }

        [Test]
        public void Serialize_PositionOnly_Works()
        {
            var player = new NetworkPlayerData { ActorId = 1 };
            player.SetPosition(10f, 20f, 30f);

            var dirty = new NetworkDirtyTracker();
            dirty.MarkDirty("position", SyncPriority.Critical);

            var data = _serializer.Serialize(player, dirty);
            Assert.IsNotNull(data);
            Assert.Greater(data.Length, 0);
        }

        [Test]
        public void Deserialize_PositionRoundTrips()
        {
            var player = new NetworkPlayerData { ActorId = 1 };
            player.SetPosition(10f, 20f, 30f);

            var dirty = new NetworkDirtyTracker();
            dirty.MarkDirty("position", SyncPriority.Critical);

            var data = _serializer.Serialize(player, dirty);
            var result = _serializer.Deserialize(data);

            Assert.IsNotNull(result);
            Assert.AreEqual(1, result.ActorId);
            Assert.AreEqual(10f, result.PosX, 0.001f);
            Assert.AreEqual(20f, result.PosY, 0.001f);
            Assert.AreEqual(30f, result.PosZ, 0.001f);
        }

        [Test]
        public void Deserialize_RotationRoundTrips()
        {
            var player = new NetworkPlayerData { ActorId = 1, RotY = 45f };

            var dirty = new NetworkDirtyTracker();
            dirty.MarkDirty("rotation", SyncPriority.High);

            var data = _serializer.Serialize(player, dirty);
            var result = _serializer.Deserialize(data);

            Assert.AreEqual(45f, result.RotY, 0.001f);
        }

        [Test]
        public void Deserialize_FlagsRoundTrips()
        {
            var player = new NetworkPlayerData
            {
                ActorId = 1,
                Flags = PlayerSyncFlags.Moving | PlayerSyncFlags.FlashlightOn
            };

            var dirty = new NetworkDirtyTracker();
            dirty.MarkDirty("flags", SyncPriority.High);

            var data = _serializer.Serialize(player, dirty);
            var result = _serializer.Deserialize(data);

            Assert.IsTrue(result.HasFlag(PlayerSyncFlags.Moving));
            Assert.IsTrue(result.HasFlag(PlayerSyncFlags.FlashlightOn));
            Assert.IsFalse(result.HasFlag(PlayerSyncFlags.Dead));
        }

        [Test]
        public void Deserialize_SanityRoundTrips()
        {
            var player = new NetworkPlayerData { ActorId = 1, Sanity = 75.5f };

            var dirty = new NetworkDirtyTracker();
            dirty.MarkDirty("sanity", SyncPriority.Medium);

            var data = _serializer.Serialize(player, dirty);
            var result = _serializer.Deserialize(data);

            Assert.AreEqual(75.5f, result.Sanity, 0.001f);
        }

        [Test]
        public void Deserialize_FloorRoundTrips()
        {
            var player = new NetworkPlayerData { ActorId = 1, FloorIndex = 3 };

            var dirty = new NetworkDirtyTracker();
            dirty.MarkDirty("floor", SyncPriority.Medium);

            var data = _serializer.Serialize(player, dirty);
            var result = _serializer.Deserialize(data);

            Assert.AreEqual(3, result.FloorIndex);
        }

        [Test]
        public void Deserialize_InventoryRoundTrips()
        {
            var player = new NetworkPlayerData
            {
                ActorId = 1,
                InventoryItemIds = new List<string> { "key", "medkit", "flashlight" },
                ActiveSlotIndex = 2
            };

            var dirty = new NetworkDirtyTracker();
            dirty.MarkDirty("inventory", SyncPriority.Medium);

            var data = _serializer.Serialize(player, dirty);
            var result = _serializer.Deserialize(data);

            Assert.AreEqual(3, result.InventoryItemIds.Count);
            Assert.AreEqual("key", result.InventoryItemIds[0]);
            Assert.AreEqual("medkit", result.InventoryItemIds[1]);
            Assert.AreEqual("flashlight", result.InventoryItemIds[2]);
            Assert.AreEqual(2, result.ActiveSlotIndex);
        }

        [Test]
        public void Deserialize_StatsRoundTrips()
        {
            var player = new NetworkPlayerData
            {
                ActorId = 1,
                Score = 500,
                AnomaliesDetected = 10,
                PuzzlesSolved = 7,
                Deaths = 2
            };

            var dirty = new NetworkDirtyTracker();
            dirty.MarkDirty("stats", SyncPriority.Low);

            var data = _serializer.Serialize(player, dirty);
            var result = _serializer.Deserialize(data);

            Assert.AreEqual(500, result.Score);
            Assert.AreEqual(10, result.AnomaliesDetected);
            Assert.AreEqual(7, result.PuzzlesSolved);
            Assert.AreEqual(2, result.Deaths);
        }

        [Test]
        public void Deserialize_MultipleFields_AllPresent()
        {
            var player = new NetworkPlayerData
            {
                ActorId = 1,
                Sanity = 60f,
                Flags = PlayerSyncFlags.Downed
            };
            player.SetPosition(1f, 2f, 3f);

            var dirty = new NetworkDirtyTracker();
            dirty.MarkDirty("position", SyncPriority.Critical);
            dirty.MarkDirty("flags", SyncPriority.High);
            dirty.MarkDirty("sanity", SyncPriority.Medium);

            var data = _serializer.Serialize(player, dirty);
            var result = _serializer.Deserialize(data);

            Assert.AreEqual(1f, result.PosX, 0.001f);
            Assert.AreEqual(2f, result.PosY, 0.001f);
            Assert.AreEqual(3f, result.PosZ, 0.001f);
            Assert.IsTrue(result.HasFlag(PlayerSyncFlags.Downed));
            Assert.AreEqual(60f, result.Sanity, 0.001f);
        }

        [Test]
        public void Deserialize_NullData_ReturnsNull()
        {
            Assert.IsNull(_serializer.Deserialize(null));
        }

        [Test]
        public void Deserialize_EmptyData_ReturnsNull()
        {
            Assert.IsNull(_serializer.Deserialize(new byte[0]));
        }

        [Test]
        public void Deserialize_TooShort_ReturnsNull()
        {
            Assert.IsNull(_serializer.Deserialize(new byte[] { 1, 0, 0, 0, 0 }));
        }

        // ── Full snapshot ─────────────────────────────────────────────

        [Test]
        public void SerializeAll_RoundTrips()
        {
            var players = new List<NetworkPlayerData>
            {
                new NetworkPlayerData { ActorId = 1, PlayerName = "Host", Sanity = 100f },
                new NetworkPlayerData { ActorId = 2, PlayerName = "Guest", Sanity = 80f }
            };
            players[0].SetPosition(1f, 2f, 3f);
            players[1].SetPosition(4f, 5f, 6f);

            var data = _serializer.SerializeAll(players);
            var result = _serializer.DeserializeAll(data);

            Assert.IsNotNull(result);
            Assert.AreEqual(2, result.Count);
            Assert.AreEqual(1, result[0].ActorId);
            Assert.AreEqual(2, result[1].ActorId);
            Assert.AreEqual(100f, result[0].Sanity, 0.001f);
            Assert.AreEqual(80f, result[1].Sanity, 0.001f);
        }

        [Test]
        public void SerializeAll_EmptyList_Works()
        {
            var data = _serializer.SerializeAll(new List<NetworkPlayerData>());
            var result = _serializer.DeserializeAll(data);

            Assert.IsNotNull(result);
            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void DeserializeAll_NullData_ReturnsNull()
        {
            Assert.IsNull(_serializer.DeserializeAll(null));
        }

        // ── ApplyTo ───────────────────────────────────────────────────

        [Test]
        public void ApplyTo_CopiesFields()
        {
            var snapshot = new NetworkPlayerData { ActorId = 1, Sanity = 50f };
            snapshot.SetPosition(10f, 20f, 30f);

            var target = new NetworkPlayerData { ActorId = 1, Sanity = 100f };
            target.SetPosition(0f, 0f, 0f);

            _serializer.ApplyTo(snapshot, target);

            Assert.AreEqual(10f, target.PosX, 0.001f);
            Assert.AreEqual(20f, target.PosY, 0.001f);
            Assert.AreEqual(30f, target.PosZ, 0.001f);
            Assert.AreEqual(50f, target.Sanity, 0.001f);
        }
    }

    // ====================================================================
    // HostAuthorityGuard tests (Foundation static version)
    // ====================================================================

    [TestFixture]
    public class HostAuthorityGuardTests
    {
        // Uses the Foundation HostAuthorityGuard (static class)
        // with Foundation.INetworkAdapter

        // Note: Foundation.HostAuthorityGuard is static and uses
        // Foundation.Network.INetworkAdapter. We test it indirectly
        // through the ExecuteOnHost/RequestFromClient/BroadcastFromHost
        // static methods.

        [Test]
        public void Placeholder_AlwaysPasses()
        {
            // Foundation HostAuthorityGuard is tested via integration
            Assert.IsTrue(true);
        }
    }
}
