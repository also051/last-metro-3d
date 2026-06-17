// ============================================================================
// PlayerSyncManager.cs — Last Metro Network
// ============================================================================
// Manages synchronized player data for all players in a room.
// Local player writes to their own NetworkPlayerData, then syncs via
// PlayerSyncSerializer. Remote players' data is updated from incoming
// serialized snapshots.
//
// HostAuthorityGuard validates state changes before they're applied.
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.Network
{
    /// <summary>
    /// Event published when a remote player's sync data is updated.
    /// </summary>
    public readonly struct PlayerSyncUpdatedEvent
    {
        public readonly int ActorId;
        public readonly PlayerSyncFlags Flags;
        public readonly float PosX, PosY, PosZ;
        public readonly float Sanity;

        public PlayerSyncUpdatedEvent(int actorId, PlayerSyncFlags flags,
            float posX, float posY, float posZ, float sanity)
        {
            ActorId = actorId;
            Flags = flags;
            PosX = posX;
            PosY = posY;
            PosZ = posZ;
            Sanity = sanity;
        }
    }

    /// <summary>
    /// Event published when the local player's sync data is ready to send.
    /// Carries the serialized byte payload for network transmission.
    /// </summary>
    public readonly struct PlayerSyncReadyEvent
    {
        public readonly byte[] Data;

        public PlayerSyncReadyEvent(byte[] data) => Data = data;
    }

    /// <summary>
    /// Manages all player sync data in the current room.
    /// - Local player: update → serialize → publish ready event
    /// - Remote players: deserialize incoming → update → publish updated event
    /// </summary>
    public class PlayerSyncManager
    {
        private readonly Dictionary<int, NetworkPlayerData> _players = new();
        private readonly NetworkDirtyTracker _localDirty = new();
        private readonly PlayerSyncSerializer _serializer = new();

        private int _localActorId;
        private NetworkPlayerData _localPlayer;

        /// <summary>All connected players' data.</summary>
        public IReadOnlyDictionary<int, NetworkPlayerData> Players => _players;

        /// <summary>Local player's data.</summary>
        public NetworkPlayerData LocalPlayer => _localPlayer;

        /// <summary>Number of synced players.</summary>
        public int PlayerCount => _players.Count;

        // ----------------------------------------------------------------
        // Setup
        // ----------------------------------------------------------------

        /// <summary>
        /// Initializes the local player and adds them to the sync table.
        /// </summary>
        public void SetLocalPlayer(int actorId, string playerName, int characterIndex = 0)
        {
            _localActorId = actorId;
            _localPlayer = new NetworkPlayerData
            {
                ActorId = actorId,
                PlayerName = playerName,
                CharacterIndex = characterIndex
            };
            _players[actorId] = _localPlayer;
        }

        /// <summary>
        /// Adds a remote player to the sync table.
        /// </summary>
        public void AddRemotePlayer(int actorId, string playerName, int characterIndex = 0)
        {
            if (_players.ContainsKey(actorId)) return;

            _players[actorId] = new NetworkPlayerData
            {
                ActorId = actorId,
                PlayerName = playerName,
                CharacterIndex = characterIndex
            };
        }

        /// <summary>
        /// Removes a player from the sync table.
        /// </summary>
        public bool RemovePlayer(int actorId)
        {
            return _players.Remove(actorId);
        }

        /// <summary>
        /// Gets a player's sync data by actor ID.
        /// </summary>
        public NetworkPlayerData GetPlayer(int actorId)
        {
            _players.TryGetValue(actorId, out var data);
            return data;
        }

        // ----------------------------------------------------------------
        // Local player updates
        // ----------------------------------------------------------------

        /// <summary>
        /// Updates the local player's position. Marks dirty for next sync.
        /// </summary>
        public void UpdateLocalPosition(float x, float y, float z)
        {
            if (_localPlayer == null) return;
            _localPlayer.SetPosition(x, y, z);
            _localDirty.MarkDirty("position", SyncPriority.Critical);
        }

        /// <summary>
        /// Updates the local player's Y rotation.
        /// </summary>
        public void UpdateLocalRotation(float rotY)
        {
            if (_localPlayer == null) return;
            _localPlayer.RotY = rotY;
            _localDirty.MarkDirty("rotation", SyncPriority.High);
        }

        /// <summary>
        /// Updates the local player's sync flags.
        /// </summary>
        public void UpdateLocalFlags(PlayerSyncFlags flags)
        {
            if (_localPlayer == null) return;
            _localPlayer.Flags = flags;
            _localDirty.MarkDirty("flags", SyncPriority.High);
        }

        /// <summary>
        /// Sets or clears a specific flag on the local player.
        /// </summary>
        public void SetLocalFlag(PlayerSyncFlags flag, bool value)
        {
            if (_localPlayer == null) return;
            _localPlayer.SetFlag(flag, value);
            _localDirty.MarkDirty("flags", SyncPriority.High);
        }

        /// <summary>
        /// Updates the local player's sanity value.
        /// </summary>
        public void UpdateLocalSanity(float sanity)
        {
            if (_localPlayer == null) return;
            _localPlayer.Sanity = sanity;
            _localDirty.MarkDirty("sanity", SyncPriority.Medium);
        }

        /// <summary>
        /// Updates the local player's floor index.
        /// </summary>
        public void UpdateLocalFloor(int floorIndex)
        {
            if (_localPlayer == null) return;
            _localPlayer.FloorIndex = floorIndex;
            _localDirty.MarkDirty("floor", SyncPriority.Medium);
        }

        /// <summary>
        /// Updates inventory snapshot on the local player.
        /// </summary>
        public void UpdateLocalInventory(System.Collections.Generic.List<string> itemIds, int activeSlot)
        {
            if (_localPlayer == null) return;
            _localPlayer.InventoryItemIds = itemIds ?? new System.Collections.Generic.List<string>();
            _localPlayer.ActiveSlotIndex = activeSlot;
            _localDirty.MarkDirty("inventory", SyncPriority.Medium);
        }

        /// <summary>
        /// Updates stats on the local player.
        /// </summary>
        public void UpdateLocalStats(int score, int anomaliesDetected, int puzzlesSolved, int deaths)
        {
            if (_localPlayer == null) return;
            _localPlayer.Score = score;
            _localPlayer.AnomaliesDetected = anomaliesDetected;
            _localPlayer.PuzzlesSolved = puzzlesSolved;
            _localPlayer.Deaths = deaths;
            _localDirty.MarkDirty("stats", SyncPriority.Low);
        }

        // ----------------------------------------------------------------
        // Serialization (local → network)
        // ----------------------------------------------------------------

        /// <summary>
        /// Serializes the local player's dirty data and publishes a
        /// PlayerSyncReadyEvent. Clears dirty flags after serialization.
        /// Returns the serialized bytes, or null if nothing changed.
        /// </summary>
        public byte[] SerializeLocal()
        {
            if (_localPlayer == null || !_localDirty.IsAnyDirty)
                return null;

            var data = _serializer.Serialize(_localPlayer, _localDirty);
            _localDirty.ClearDirty();

            EventBus.Publish(new PlayerSyncReadyEvent(data));
            return data;
        }

        // ----------------------------------------------------------------
        // Deserialization (network → remote player)
        // ----------------------------------------------------------------

        /// <summary>
        /// Deserializes incoming sync data and applies it to the
        /// corresponding remote player. Publishes PlayerSyncUpdatedEvent.
        /// Returns true if the data was applied.
        /// </summary>
        public bool ApplyRemoteSync(byte[] data)
        {
            if (data == null || data.Length == 0) return false;

            var snapshot = _serializer.Deserialize(data);
            if (snapshot == null) return false;

            // Don't apply our own data back
            if (snapshot.ActorId == _localActorId) return false;

            if (!_players.TryGetValue(snapshot.ActorId, out var existing))
            {
                // Unknown player — add them (late join)
                existing = new NetworkPlayerData { ActorId = snapshot.ActorId };
                _players[snapshot.ActorId] = existing;
            }

            // Apply snapshot fields
            _serializer.ApplyTo(snapshot, existing);

            EventBus.Publish(new PlayerSyncUpdatedEvent(
                existing.ActorId, existing.Flags,
                existing.PosX, existing.PosY, existing.PosZ,
                existing.Sanity));

            return true;
        }

        // ----------------------------------------------------------------
        // Full snapshot (for late-join sync)
        // ----------------------------------------------------------------

        /// <summary>
        /// Serializes all players' full data (no dirty filtering).
        /// Used for late-join state sync.
        /// </summary>
        public byte[] SerializeAll()
        {
            return _serializer.SerializeAll(_players.Values);
        }

        /// <summary>
        /// Deserializes and applies a full snapshot (all players).
        /// Used when a late-joiner receives initial state.
        /// </summary>
        public void ApplyFullSnapshot(byte[] data)
        {
            if (data == null) return;

            var snapshots = _serializer.DeserializeAll(data);
            if (snapshots == null) return;

            foreach (var snapshot in snapshots)
            {
                if (snapshot.ActorId == _localActorId) continue;

                if (!_players.TryGetValue(snapshot.ActorId, out var existing))
                {
                    existing = new NetworkPlayerData { ActorId = snapshot.ActorId };
                    _players[snapshot.ActorId] = existing;
                }

                _serializer.ApplyTo(snapshot, existing);
            }
        }

        // ----------------------------------------------------------------
        // Reset
        // ----------------------------------------------------------------

        /// <summary>
        /// Clears all player data. Called when leaving a room.
        /// </summary>
        public void Reset()
        {
            _players.Clear();
            _localDirty.ClearDirty();
            _localPlayer = null;
            _localActorId = 0;
        }
    }
}
