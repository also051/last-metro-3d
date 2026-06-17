// ============================================================================
// NetworkPlayer.cs — Last Metro Network
// ============================================================================
// Player sync data: position, rotation, state, inventory snapshot,
// sanity, and animation state.  Designed for bandwidth efficiency
// with dirty-flag-based selective sync.
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Network
{
    /// <summary>
    /// Player sync state — what's currently happening to the player.
    /// </summary>
    [Flags]
    public enum PlayerSyncFlags : byte
    {
        None = 0,
        Moving = 1 << 0,
        Interacting = 1 << 1,
        UsingItem = 1 << 2,
        Downed = 1 << 3,     // Collapsed (low sanity)
        Dead = 1 << 4,
        FlashlightOn = 1 << 5,
        InSafeZone = 1 << 6
    }

    /// <summary>
    /// Sync priority levels for bandwidth management.
    /// </summary>
    public enum SyncPriority
    {
        Critical = 0,  // Health, death, position (every tick)
        High = 1,      // Rotation, state flags (every 2 ticks)
        Medium = 2,    // Inventory changes, sanity (every 5 ticks)
        Low = 3        // Cosmetic, stats (every 10 ticks)
    }

    /// <summary>
    /// Networked player data (synced across all clients).
    /// </summary>
    [Serializable]
    public class NetworkPlayerData
    {
        // Identity
        public int ActorId;
        public string PlayerName;
        public int CharacterIndex;

        // Transform (Critical priority)
        public float PosX, PosY, PosZ;
        public float RotY; // Only Y rotation for top-down / 2.5D

        // State (High priority)
        public PlayerSyncFlags Flags;
        public float Sanity;
        public int FloorIndex;

        // Inventory snapshot (Medium priority)
        public List<string> InventoryItemIds = new List<string>();
        public int ActiveSlotIndex;

        // Stats (Low priority)
        public int Score;
        public int AnomaliesDetected;
        public int PuzzlesSolved;
        public int Deaths;

        /// <summary>
        /// Set position from x, y, z.
        /// </summary>
        public void SetPosition(float x, float y, float z)
        {
            PosX = x; PosY = y; PosZ = z;
        }

        /// <summary>
        /// Get position as tuple.
        /// </summary>
        public (float x, float y, float z) GetPosition() => (PosX, PosY, PosZ);

        /// <summary>
        /// Check if a sync flag is set.
        /// </summary>
        public bool HasFlag(PlayerSyncFlags flag) => (Flags & flag) != 0;

        /// <summary>
        /// Set or clear a sync flag.
        /// </summary>
        public void SetFlag(PlayerSyncFlags flag, bool value)
        {
            if (value) Flags |= flag;
            else Flags &= ~flag;
        }

        /// <summary>
        /// Create a shallow copy.
        /// </summary>
        public NetworkPlayerData Clone()
        {
            return new NetworkPlayerData
            {
                ActorId = ActorId,
                PlayerName = PlayerName,
                CharacterIndex = CharacterIndex,
                PosX = PosX, PosY = PosY, PosZ = PosZ,
                RotY = RotY,
                Flags = Flags,
                Sanity = Sanity,
                FloorIndex = FloorIndex,
                InventoryItemIds = new List<string>(InventoryItemIds),
                ActiveSlotIndex = ActiveSlotIndex,
                Score = Score,
                AnomaliesDetected = AnomaliesDetected,
                PuzzlesSolved = PuzzlesSolved,
                Deaths = Deaths
            };
        }
    }

    /// <summary>
    /// Tracks which fields have changed since last sync (dirty flag).
    /// Used to minimize bandwidth by only sending changed data.
    /// </summary>
    public class NetworkDirtyTracker
    {
        private SyncPriority _highestDirty = (SyncPriority)99;
        private readonly HashSet<string> _dirtyFields = new HashSet<string>();

        /// <summary>
        /// Mark a field as dirty with given priority.
        /// </summary>
        public void MarkDirty(string fieldName, SyncPriority priority)
        {
            _dirtyFields.Add(fieldName);
            if (priority < _highestDirty)
                _highestDirty = priority;
        }

        /// <summary>
        /// Check if any fields at or above priority are dirty.
        /// </summary>
        public bool IsDirtyAtPriority(SyncPriority priority)
        {
            return _dirtyFields.Count > 0;
        }

        /// <summary>
        /// Check if a specific field is dirty.
        /// </summary>
        public bool IsFieldDirty(string fieldName)
        {
            return _dirtyFields.Contains(fieldName);
        }

        /// <summary>
        /// Get all dirty fields.
        /// </summary>
        public IEnumerable<string> GetDirtyFields() => _dirtyFields;

        /// <summary>
        /// Get count of dirty fields.
        /// </summary>
        public int DirtyCount => _dirtyFields.Count;

        /// <summary>
        /// Get the highest (lowest number) dirty priority.
        /// </summary>
        public SyncPriority HighestDirtyPriority => _highestDirty;

        /// <summary>
        /// Clear all dirty flags (call after sync).
        /// </summary>
        public void ClearDirty()
        {
            _dirtyFields.Clear();
            _highestDirty = (SyncPriority)99;
        }

        /// <summary>
        /// Check if any field is dirty.
        /// </summary>
        public bool IsAnyDirty => _dirtyFields.Count > 0;
    }
}
