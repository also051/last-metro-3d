// ============================================================================
// FogOfWar.cs — Last Metro Station
// ============================================================================
// Fog of War system: tracks which rooms are visible, discovered, or hidden.
// Integrates with MapDataManager for exploration state.
//
// Visibility rules:
//   - Current room: always Visible
//   - Adjacent to current: Visible (1-hop)
//   - Previously visible: Revealed (discovered but not currently visible)
//   - Never seen: Hidden
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Foundation;

namespace LastMetro.Station
{
    // ── Events ───────────────────────────────────────────────────────

    public readonly struct FogRevealedEvent
    {
        public readonly int RoomIndex;

        public FogRevealedEvent(int roomIndex)
        {
            RoomIndex = roomIndex;
        }
    }

    /// <summary>
    /// Fog of war state for a room.
    /// </summary>
    public enum FogState
    {
        Hidden = 0,    // Never seen
        Revealed = 1,  // Previously visible, now in fog
        Visible = 2    // Currently visible
    }

    /// <summary>
    /// Manages fog of war: visibility propagation and exploration tracking.
    /// </summary>
    public class FogOfWar
    {
        private readonly MapDataManager _mapData;
        private readonly FogState[] _fogStates;
        private readonly HashSet<int> _everVisible = new HashSet<int>();
        private int _visionRange = 1; // How many hops are visible

        public FogOfWar(MapDataManager mapData)
        {
            _mapData = mapData ?? throw new ArgumentNullException(nameof(mapData));
            _fogStates = new FogState[mapData.TotalRooms];
        }

        // ── Properties ───────────────────────────────────────────────

        public int TotalRooms => _fogStates.Length;

        public int VisibleCount
        {
            get
            {
                int count = 0;
                foreach (var s in _fogStates)
                    if (s == FogState.Visible) count++;
                return count;
            }
        }

        public int RevealedCount
        {
            get
            {
                int count = 0;
                foreach (var s in _fogStates)
                    if (s >= FogState.Revealed) count++;
                return count;
            }
        }

        public int EverVisibleCount => _everVisible.Count;

        /// <summary>
        /// Vision range (hops from current room). Default 1.
        /// </summary>
        public int VisionRange
        {
            get => _visionRange;
            set => _visionRange = Math.Max(1, value);
        }

        // ── Query ────────────────────────────────────────────────────

        /// <summary>
        /// Get fog state for a room.
        /// </summary>
        public FogState GetState(int roomIndex)
        {
            if (roomIndex < 0 || roomIndex >= _fogStates.Length) return FogState.Hidden;
            return _fogStates[roomIndex];
        }

        /// <summary>
        /// Check if a room has ever been visible.
        /// </summary>
        public bool HasEverBeenVisible(int roomIndex)
        {
            return _everVisible.Contains(roomIndex);
        }

        /// <summary>
        /// Get all currently visible room indices.
        /// </summary>
        public List<int> GetVisibleRooms()
        {
            var result = new List<int>();
            for (int i = 0; i < _fogStates.Length; i++)
                if (_fogStates[i] == FogState.Visible)
                    result.Add(i);
            return result;
        }

        /// <summary>
        /// Get all revealed (discovered but not currently visible) room indices.
        /// </summary>
        public List<int> GetRevealedRooms()
        {
            var result = new List<int>();
            for (int i = 0; i < _fogStates.Length; i++)
                if (_fogStates[i] == FogState.Revealed)
                    result.Add(i);
            return result;
        }

        // ── Update ───────────────────────────────────────────────────

        /// <summary>
        /// Update fog of war based on current player position.
        /// Call after player moves.
        /// </summary>
        public void Update(int currentRoom)
        {
            if (currentRoom < 0 || currentRoom >= _fogStates.Length) return;

            // Step 1: Demote all Visible → Revealed
            for (int i = 0; i < _fogStates.Length; i++)
            {
                if (_fogStates[i] == FogState.Visible)
                    _fogStates[i] = FogState.Revealed;
            }

            // Step 2: BFS to find rooms within vision range
            var visible = GetRoomsInRange(currentRoom, _visionRange);

            // Step 3: Promote visible rooms
            foreach (int idx in visible)
            {
                bool wasEverVisible = _everVisible.Contains(idx);
                _fogStates[idx] = FogState.Visible;
                _everVisible.Add(idx);

                if (!wasEverVisible)
                    EventBus.Publish(new FogRevealedEvent(idx));
            }
        }

        /// <summary>
        /// Force-reveal a room (e.g., from a map item or event).
        /// </summary>
        public void RevealRoom(int roomIndex)
        {
            if (roomIndex < 0 || roomIndex >= _fogStates.Length) return;

            bool wasEverVisible = _everVisible.Contains(roomIndex);
            if (_fogStates[roomIndex] == FogState.Hidden)
                _fogStates[roomIndex] = FogState.Revealed;
            _everVisible.Add(roomIndex);

            if (!wasEverVisible)
                EventBus.Publish(new FogRevealedEvent(roomIndex));
        }

        /// <summary>
        /// Reveal all rooms (e.g., debug or special item).
        /// </summary>
        public void RevealAll()
        {
            for (int i = 0; i < _fogStates.Length; i++)
            {
                if (_fogStates[i] == FogState.Hidden)
                {
                    _fogStates[i] = FogState.Revealed;
                    _everVisible.Add(i);
                    EventBus.Publish(new FogRevealedEvent(i));
                }
            }
        }

        /// <summary>
        /// Reset all fog to hidden.
        /// </summary>
        public void Reset()
        {
            for (int i = 0; i < _fogStates.Length; i++)
                _fogStates[i] = FogState.Hidden;
            _everVisible.Clear();
        }

        // ── Internal ─────────────────────────────────────────────────

        private HashSet<int> GetRoomsInRange(int startRoom, int range)
        {
            var result = new HashSet<int>();
            var visited = new HashSet<int>();
            var queue = new Queue<(int room, int depth)>();

            queue.Enqueue((startRoom, 0));
            visited.Add(startRoom);

            while (queue.Count > 0)
            {
                var (room, depth) = queue.Dequeue();
                result.Add(room);

                if (depth >= range) continue;

                var roomData = _mapData.GetRoom(room);
                if (roomData == null) continue;

                foreach (int neighbor in roomData.Connections)
                {
                    if (neighbor < 0 || neighbor >= TotalRooms) continue;
                    if (visited.Contains(neighbor)) continue;

                    visited.Add(neighbor);
                    queue.Enqueue((neighbor, depth + 1));
                }
            }

            return result;
        }
    }
}
