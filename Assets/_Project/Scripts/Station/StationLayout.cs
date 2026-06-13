// ============================================================================
// StationLayout.cs — Last Metro Station System
// ============================================================================
// Holds the complete layout: rooms, connections, and grid occupancy.
// Provides reachability validation via BFS.
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LastMetro.Station
{
    /// <summary>
    /// Complete station layout — rooms, connections, and grid state.
    /// </summary>
    public class StationLayout
    {
        /// <summary>All rooms in this layout.</summary>
        public IReadOnlyList<StationRoom> Rooms => _rooms;

        /// <summary>Grid dimensions.</summary>
        public int Width { get; }
        public int Height { get; }

        private readonly List<StationRoom> _rooms;
        private readonly Dictionary<int, StationRoom> _roomMap;

        public StationLayout(int width, int height)
        {
            Width = width;
            Height = height;
            _rooms = new List<StationRoom>();
            _roomMap = new Dictionary<int, StationRoom>();
        }

        // ----------------------------------------------------------------
        // Room management
        // ----------------------------------------------------------------

        /// <summary>
        /// Adds a room to the layout. Returns false if ID is duplicate.
        /// </summary>
        public bool AddRoom(StationRoom room)
        {
            if (_roomMap.ContainsKey(room.RoomId))
                return false;

            _rooms.Add(room);
            _roomMap[room.RoomId] = room;
            return true;
        }

        /// <summary>
        /// Gets a room by ID. Returns null if not found.
        /// </summary>
        public StationRoom GetRoom(int roomId)
        {
            _roomMap.TryGetValue(roomId, out var room);
            return room;
        }

        /// <summary>
        /// Gets all rooms of a specific type.
        /// </summary>
        public IEnumerable<StationRoom> GetRoomsByType(RoomType type)
        {
            return _rooms.Where(r => r.RoomType == type);
        }

        /// <summary>
        /// Number of rooms.
        /// </summary>
        public int RoomCount => _rooms.Count;

        // ----------------------------------------------------------------
        // Connections
        // ----------------------------------------------------------------

        /// <summary>
        /// Creates a bidirectional connection between two rooms.
        /// Returns false if either room doesn't exist or is the same room.
        /// </summary>
        public bool ConnectRooms(int roomAId, int roomBId)
        {
            if (roomAId == roomBId) return false;
            if (!_roomMap.ContainsKey(roomAId) || !_roomMap.ContainsKey(roomBId))
                return false;

            _roomMap[roomAId].ConnectTo(roomBId);
            _roomMap[roomBId].ConnectTo(roomAId);
            return true;
        }

        /// <summary>
        /// Total number of unique connections.
        /// </summary>
        public int ConnectionCount
        {
            get
            {
                int total = _rooms.Sum(r => r.Connections.Count);
                return total / 2; // bidirectional, so count each once
            }
        }

        // ----------------------------------------------------------------
        // Overlap detection
        // ----------------------------------------------------------------

        /// <summary>
        /// Returns true if any two rooms overlap (with optional padding).
        /// </summary>
        public bool HasOverlappingRooms(int padding = 0)
        {
            for (int i = 0; i < _rooms.Count; i++)
            {
                for (int j = i + 1; j < _rooms.Count; j++)
                {
                    if (_rooms[i].Overlaps(_rooms[j], padding))
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Returns pairs of overlapping room IDs.
        /// </summary>
        public List<(int, int)> GetOverlappingPairs(int padding = 0)
        {
            var pairs = new List<(int, int)>();
            for (int i = 0; i < _rooms.Count; i++)
            {
                for (int j = i + 1; j < _rooms.Count; j++)
                {
                    if (_rooms[i].Overlaps(_rooms[j], padding))
                        pairs.Add((_rooms[i].RoomId, _rooms[j].RoomId));
                }
            }
            return pairs;
        }

        // ----------------------------------------------------------------
        // Bounds checking
        // ----------------------------------------------------------------

        /// <summary>
        /// Returns true if all rooms are within grid bounds.
        /// </summary>
        public bool AllRoomsInBounds()
        {
            foreach (var room in _rooms)
            {
                if (room.Position.x < 0 || room.Position.y < 0)
                    return false;
                if (room.Right > Width || room.Bottom > Height)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Returns rooms that extend outside grid bounds.
        /// </summary>
        public List<StationRoom> GetOutOfBoundsRooms()
        {
            return _rooms.Where(r =>
                r.Position.x < 0 || r.Position.y < 0 ||
                r.Right > Width || r.Bottom > Height
            ).ToList();
        }

        // ----------------------------------------------------------------
        // Reachability (BFS)
        // ----------------------------------------------------------------

        /// <summary>
        /// Checks if all rooms are reachable from room 0 via connections.
        /// Uses BFS traversal.
        /// </summary>
        public bool IsFullyConnected()
        {
            if (_rooms.Count == 0) return true;

            var visited = new HashSet<int>();
            var queue = new Queue<int>();

            int startId = _rooms[0].RoomId;
            visited.Add(startId);
            queue.Enqueue(startId);

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                var room = _roomMap[current];

                foreach (int neighborId in room.Connections)
                {
                    if (!visited.Contains(neighborId))
                    {
                        visited.Add(neighborId);
                        queue.Enqueue(neighborId);
                    }
                }
            }

            return visited.Count == _rooms.Count;
        }

        /// <summary>
        /// Gets all room IDs reachable from the given start room.
        /// </summary>
        public HashSet<int> GetReachableRooms(int startRoomId)
        {
            var visited = new HashSet<int>();
            if (!_roomMap.ContainsKey(startRoomId)) return visited;

            var queue = new Queue<int>();
            visited.Add(startRoomId);
            queue.Enqueue(startRoomId);

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                var room = _roomMap[current];

                foreach (int neighborId in room.Connections)
                {
                    if (!visited.Contains(neighborId))
                    {
                        visited.Add(neighborId);
                        queue.Enqueue(neighborId);
                    }
                }
            }

            return visited;
        }

        /// <summary>
        /// Shortest path between two rooms (BFS). Returns room IDs in order.
        /// Empty list if no path exists.
        /// </summary>
        public List<int> FindPath(int fromRoomId, int toRoomId)
        {
            if (!_roomMap.ContainsKey(fromRoomId) || !_roomMap.ContainsKey(toRoomId))
                return new List<int>();

            if (fromRoomId == toRoomId)
                return new List<int> { fromRoomId };

            var visited = new HashSet<int>();
            var parent = new Dictionary<int, int>();
            var queue = new Queue<int>();

            visited.Add(fromRoomId);
            queue.Enqueue(fromRoomId);

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                var room = _roomMap[current];

                foreach (int neighborId in room.Connections)
                {
                    if (!visited.Contains(neighborId))
                    {
                        visited.Add(neighborId);
                        parent[neighborId] = current;
                        queue.Enqueue(neighborId);

                        if (neighborId == toRoomId)
                        {
                            // Reconstruct path
                            var path = new List<int>();
                            int node = toRoomId;
                            while (node != fromRoomId)
                            {
                                path.Add(node);
                                node = parent[node];
                            }
                            path.Add(fromRoomId);
                            path.Reverse();
                            return path;
                        }
                    }
                }
            }

            return new List<int>(); // no path
        }

        // ----------------------------------------------------------------
        // Validation summary
        // ----------------------------------------------------------------

        /// <summary>
        /// Validates the layout and returns a list of issues.
        /// </summary>
        public List<string> Validate()
        {
            var issues = new List<string>();

            if (_rooms.Count == 0)
            {
                issues.Add("布局中没有房间");
                return issues;
            }

            if (!AllRoomsInBounds())
                issues.Add("有房间超出网格边界");

            if (HasOverlappingRooms())
                issues.Add("有房间重叠");

            if (!IsFullyConnected())
                issues.Add("布局不完全连通");

            // Must have at least one platform and one exit
            if (!_rooms.Any(r => r.RoomType == RoomType.Platform))
                issues.Add("缺少站台类型房间");

            if (!_rooms.Any(r => r.RoomType == RoomType.Exit))
                issues.Add("缺少出口类型房间");

            return issues;
        }

        /// <summary>True if layout has no issues.</summary>
        public bool IsValid => Validate().Count == 0;

        public override string ToString()
        {
            return $"StationLayout {Width}x{Height} Rooms:{_rooms.Count} " +
                   $"Connections:{ConnectionCount} Connected:{IsFullyConnected()}";
        }
    }
}
