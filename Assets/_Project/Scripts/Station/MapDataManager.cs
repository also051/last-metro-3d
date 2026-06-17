// ============================================================================
// MapDataManager.cs — Last Metro Station
// ============================================================================
// Manages map data: room exploration state, player position tracking,
// visibility calculation, and pathfinding (BFS).
//
// Design:
//   - Rooms are indexed by their position in StationLayout
//   - Visibility propagates to adjacent rooms (1-hop neighbors)
//   - BFS shortest path for navigation hints
//   - Injectable for testability
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Foundation;

namespace LastMetro.Station
{
    // ── Events ───────────────────────────────────────────────────────

    public readonly struct RoomExploredEvent
    {
        public readonly int RoomIndex;
        public readonly string RoomType;

        public RoomExploredEvent(int roomIndex, string roomType)
        {
            RoomIndex = roomIndex;
            RoomType = roomType;
        }
    }

    public readonly struct PlayerRoomChangedEvent
    {
        public readonly int OldRoom;
        public readonly int NewRoom;

        public PlayerRoomChangedEvent(int oldRoom, int newRoom)
        {
            OldRoom = oldRoom;
            NewRoom = newRoom;
        }
    }

    /// <summary>
    /// Exploration state of a room on the map.
    /// </summary>
    public enum MapRoomState
    {
        Unknown = 0,     // Not yet discovered
        Discovered = 1,  // Seen but not entered
        Explored = 2,    // Player has entered
        Visible = 3      // Currently in view range
    }

    /// <summary>
    /// Map data for a single room.
    /// </summary>
    public class MapRoomData
    {
        public int Index;
        public string RoomType;
        public MapRoomState State;
        public List<int> Connections = new List<int>();
        public bool HasAnomaly;
        public bool HasEntity;
    }

    /// <summary>
    /// Manages map exploration and navigation data.
    /// </summary>
    public class MapDataManager
    {
        private readonly List<MapRoomData> _rooms = new List<MapRoomData>();
        private int _currentRoom = -1;
        private int _totalRooms;

        public MapDataManager()
        {
        }

        // ── Properties ───────────────────────────────────────────────

        public int CurrentRoom => _currentRoom;
        public int TotalRooms => _totalRooms;
        public int ExploredCount
        {
            get
            {
                int count = 0;
                foreach (var r in _rooms)
                    if (r.State == MapRoomState.Explored) count++;
                return count;
            }
        }

        public int DiscoveredCount
        {
            get
            {
                int count = 0;
                foreach (var r in _rooms)
                    if (r.State >= MapRoomState.Discovered) count++;
                return count;
            }
        }

        // ── Initialization ───────────────────────────────────────────

        /// <summary>
        /// Initialize map from a station layout.
        /// </summary>
        public void Initialize(StationLayout layout)
        {
            if (layout == null) throw new ArgumentNullException(nameof(layout));

            _rooms.Clear();
            _totalRooms = layout.RoomCount;

            for (int i = 0; i < layout.RoomCount; i++)
            {
                var room = layout.GetRoom(i);
                var mapRoom = new MapRoomData
                {
                    Index = i,
                    RoomType = room.RoomType.ToString(),
                    State = MapRoomState.Unknown,
                    Connections = new List<int>(room.Connections)
                };
                _rooms.Add(mapRoom);
            }

            _currentRoom = -1;
        }

        /// <summary>
        /// Initialize map from a multi-floor layout.
        /// Converts to StationLayout via adapter, then initializes normally.
        /// Also stores floor mapping for cross-floor queries.
        /// </summary>
        public void Initialize(MultiFloorLayout multiFloor)
        {
            if (multiFloor == null) throw new ArgumentNullException(nameof(multiFloor));

            var layout = MultiFloorAdapter.ToStationLayout(multiFloor);
            Initialize(layout);
            _roomFloorMap = MultiFloorAdapter.GetRoomFloorMap(multiFloor);
        }

        /// <summary>
        /// Gets the floor index for a room, or -1 if unknown.
        /// </summary>
        public int GetFloorForRoom(int roomId)
        {
            if (_roomFloorMap != null && _roomFloorMap.TryGetValue(roomId, out int floor))
                return floor;
            return -1;
        }

        private Dictionary<int, int> _roomFloorMap;

        /// <summary>
        /// Initialize from raw data (for testing without StationLayout).
        /// </summary>
        public void InitializeFromData(List<(string roomType, List<int> connections)> roomData)
        {
            if (roomData == null) throw new ArgumentNullException(nameof(roomData));

            _rooms.Clear();
            _totalRooms = roomData.Count;

            for (int i = 0; i < roomData.Count; i++)
            {
                var (roomType, connections) = roomData[i];
                _rooms.Add(new MapRoomData
                {
                    Index = i,
                    RoomType = roomType,
                    State = MapRoomState.Unknown,
                    Connections = new List<int>(connections)
                });
            }

            _currentRoom = -1;
        }

        // ── Room access ──────────────────────────────────────────────

        /// <summary>
        /// Get map data for a room. Returns null if out of range.
        /// </summary>
        public MapRoomData GetRoom(int index)
        {
            if (index < 0 || index >= _rooms.Count) return null;
            return _rooms[index];
        }

        /// <summary>
        /// Get all rooms.
        /// </summary>
        public IReadOnlyList<MapRoomData> GetAllRooms()
        {
            return _rooms.AsReadOnly();
        }

        // ── Player movement ──────────────────────────────────────────

        /// <summary>
        /// Move player to a room. Marks it as Explored and discovers neighbors.
        /// </summary>
        public void MoveToRoom(int roomIndex)
        {
            if (roomIndex < 0 || roomIndex >= _rooms.Count)
                throw new ArgumentOutOfRangeException(nameof(roomIndex));

            int oldRoom = _currentRoom;
            _currentRoom = roomIndex;

            // Mark as explored
            var room = _rooms[roomIndex];
            if (room.State != MapRoomState.Explored)
            {
                room.State = MapRoomState.Explored;
                EventBus.Publish(new RoomExploredEvent(roomIndex, room.RoomType));
            }

            // Discover adjacent rooms
            foreach (int neighbor in room.Connections)
            {
                if (neighbor >= 0 && neighbor < _rooms.Count)
                {
                    if (_rooms[neighbor].State == MapRoomState.Unknown)
                        _rooms[neighbor].State = MapRoomState.Discovered;
                }
            }

            if (oldRoom >= 0)
                EventBus.Publish(new PlayerRoomChangedEvent(oldRoom, roomIndex));
        }

        /// <summary>
        /// Set a room's exploration state directly.
        /// </summary>
        public void SetRoomState(int roomIndex, MapRoomState state)
        {
            if (roomIndex < 0 || roomIndex >= _rooms.Count) return;
            _rooms[roomIndex].State = state;
        }

        // ── Visibility ───────────────────────────────────────────────

        /// <summary>
        /// Get indices of rooms visible from the current position (1-hop neighbors).
        /// </summary>
        public List<int> GetVisibleRooms()
        {
            var visible = new List<int>();
            if (_currentRoom < 0) return visible;

            // Current room is always visible
            visible.Add(_currentRoom);

            // Adjacent rooms are visible
            var room = _rooms[_currentRoom];
            foreach (int neighbor in room.Connections)
            {
                if (neighbor >= 0 && neighbor < _rooms.Count)
                    visible.Add(neighbor);
            }

            return visible;
        }

        /// <summary>
        /// Update visibility states (call each frame/tick).
        /// </summary>
        public void UpdateVisibility()
        {
            // Reset Visible states back to previous
            foreach (var room in _rooms)
            {
                if (room.State == MapRoomState.Visible)
                    room.State = MapRoomState.Discovered;
            }

            // Set current + neighbors as Visible
            var visible = GetVisibleRooms();
            foreach (int idx in visible)
            {
                if (_rooms[idx].State < MapRoomState.Visible)
                    _rooms[idx].State = MapRoomState.Visible;
            }
        }

        // ── Pathfinding (BFS) ────────────────────────────────────────

        /// <summary>
        /// Find shortest path between two rooms using BFS.
        /// Returns list of room indices (inclusive of start and end),
        /// or empty list if no path exists.
        /// </summary>
        public List<int> FindPath(int from, int to)
        {
            if (from < 0 || from >= _rooms.Count) return new List<int>();
            if (to < 0 || to >= _rooms.Count) return new List<int>();
            if (from == to) return new List<int> { from };

            var visited = new HashSet<int>();
            var parent = new Dictionary<int, int>();
            var queue = new Queue<int>();

            queue.Enqueue(from);
            visited.Add(from);

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();

                if (current == to)
                {
                    // Reconstruct path
                    return ReconstructPath(parent, from, to);
                }

                foreach (int neighbor in _rooms[current].Connections)
                {
                    if (neighbor < 0 || neighbor >= _rooms.Count) continue;
                    if (visited.Contains(neighbor)) continue;

                    visited.Add(neighbor);
                    parent[neighbor] = current;
                    queue.Enqueue(neighbor);
                }
            }

            return new List<int>(); // No path found
        }

        /// <summary>
        /// Get distance (number of hops) between two rooms.
        /// Returns -1 if unreachable.
        /// </summary>
        public int GetDistance(int from, int to)
        {
            var path = FindPath(from, to);
            return path.Count > 0 ? path.Count - 1 : -1;
        }

        // ── Room metadata ────────────────────────────────────────────

        /// <summary>
        /// Mark a room as having an anomaly.
        /// </summary>
        public void SetRoomAnomaly(int roomIndex, bool hasAnomaly)
        {
            if (roomIndex >= 0 && roomIndex < _rooms.Count)
                _rooms[roomIndex].HasAnomaly = hasAnomaly;
        }

        /// <summary>
        /// Mark a room as having an entity.
        /// </summary>
        public void SetRoomEntity(int roomIndex, bool hasEntity)
        {
            if (roomIndex >= 0 && roomIndex < _rooms.Count)
                _rooms[roomIndex].HasEntity = hasEntity;
        }

        /// <summary>
        /// Get rooms of a specific type.
        /// </summary>
        public List<int> FindRoomsByType(string roomType)
        {
            var result = new List<int>();
            for (int i = 0; i < _rooms.Count; i++)
                if (_rooms[i].RoomType == roomType)
                    result.Add(i);
            return result;
        }

        /// <summary>
        /// Get the nearest room of a specific type from current position.
        /// Returns -1 if none found.
        /// </summary>
        public int FindNearestRoomOfType(string roomType)
        {
            if (_currentRoom < 0) return -1;

            int nearest = -1;
            int minDist = int.MaxValue;

            for (int i = 0; i < _rooms.Count; i++)
            {
                if (_rooms[i].RoomType != roomType) continue;
                int dist = GetDistance(_currentRoom, i);
                if (dist >= 0 && dist < minDist)
                {
                    minDist = dist;
                    nearest = i;
                }
            }

            return nearest;
        }

        // ── Internal ─────────────────────────────────────────────────

        private static List<int> ReconstructPath(Dictionary<int, int> parent, int from, int to)
        {
            var path = new List<int>();
            int current = to;
            while (current != from)
            {
                path.Add(current);
                current = parent[current];
            }
            path.Add(from);
            path.Reverse();
            return path;
        }
    }
}
