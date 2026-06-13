// ============================================================================
// StationGenerator.cs — Last Metro Station System
// ============================================================================
// Procedural station layout generator. Uses seed-based RNG to place rooms
// on a grid, then connects them with corridors. Ensures full connectivity.
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LastMetro.Station
{
    /// <summary>
    /// Generates a StationLayout from a StationConfig.
    /// Deterministic: same seed + config = same layout.
    /// </summary>
    public class StationGenerator
    {
        private readonly StationConfig _config;
        private System.Random _rng;

        public StationGenerator(StationConfig config)
        {
            _config = config;
        }

        // ----------------------------------------------------------------
        // Public API
        // ----------------------------------------------------------------

        /// <summary>
        /// Generates a complete StationLayout.
        /// </summary>
        public StationLayout Generate()
        {
            int seed = _config.seed != 0 ? _config.seed : System.Environment.TickCount;
            _rng = new System.Random(seed);

            var layout = new StationLayout(_config.gridWidth, _config.gridHeight);

            // Phase 1: Place rooms without overlap
            PlaceRooms(layout);

            // Phase 2: Connect rooms (MST + extra connections)
            ConnectRooms(layout);

            return layout;
        }

        /// <summary>
        /// Generates with an explicit seed (overrides config.seed).
        /// </summary>
        public StationLayout Generate(int seed)
        {
            _rng = new System.Random(seed);
            var layout = new StationLayout(_config.gridWidth, _config.gridHeight);
            PlaceRooms(layout);
            ConnectRooms(layout);
            return layout;
        }

        // ----------------------------------------------------------------
        // Room Placement
        // ----------------------------------------------------------------

        private void PlaceRooms(StationLayout layout)
        {
            int maxAttempts = _config.roomCount * 20;
            int placed = 0;
            int attempts = 0;
            int nextId = 0;

            // Determine room type distribution
            var roomTypes = DistributeRoomTypes();

            while (placed < _config.roomCount && attempts < maxAttempts)
            {
                attempts++;
                RoomType type = placed < roomTypes.Count ? roomTypes[placed] : RoomType.Corridor;

                var room = TryPlaceRoom(nextId, type, layout);
                if (room != null)
                {
                    layout.AddRoom(room);
                    nextId++;
                    placed++;
                }
            }
        }

        private StationRoom TryPlaceRoom(int id, RoomType type, StationLayout layout)
        {
            // Random size based on room type
            Vector2Int size = RandomRoomSize(type);

            // Random position ensuring room fits in grid
            int maxX = _config.gridWidth - size.x;
            int maxY = _config.gridHeight - size.y;

            if (maxX < 0 || maxY < 0) return null;

            for (int attempt = 0; attempt < 10; attempt++)
            {
                int x = _rng.Next(0, maxX + 1);
                int y = _rng.Next(0, maxY + 1);
                var pos = new Vector2Int(x, y);

                var candidate = new StationRoom(id, type, pos, size);

                // Check no overlap with existing rooms (padding = 1)
                bool overlaps = false;
                foreach (var existing in layout.Rooms)
                {
                    if (candidate.Overlaps(existing, padding: 1))
                    {
                        overlaps = true;
                        break;
                    }
                }

                if (!overlaps)
                    return candidate;
            }

            return null;
        }

        private Vector2Int RandomRoomSize(RoomType type)
        {
            return type switch
            {
                RoomType.Platform => new Vector2Int(
                    _rng.Next(4, 8),
                    _rng.Next(3, 6)),
                RoomType.Corridor => new Vector2Int(
                    _rng.Next(2, 4),
                    _rng.Next(2, 4)),
                RoomType.Service => new Vector2Int(
                    _rng.Next(2, 4),
                    _rng.Next(2, 4)),
                RoomType.Exit => new Vector2Int(
                    _rng.Next(2, 4),
                    _rng.Next(2, 4)),
                _ => new Vector2Int(3, 3)
            };
        }

        /// <summary>
        /// Distributes room types: 1-2 platforms, 1-2 exits, rest corridor/service.
        /// </summary>
        private List<RoomType> DistributeRoomTypes()
        {
            var types = new List<RoomType>();

            // Always 1 platform, up to 2 for larger stations
            int platforms = _config.roomCount >= 10 ? 2 : 1;
            for (int i = 0; i < platforms; i++)
                types.Add(RoomType.Platform);

            // 1-2 exits
            int exits = _config.roomCount >= 8 ? 2 : 1;
            for (int i = 0; i < exits; i++)
                types.Add(RoomType.Exit);

            // Remaining: mix of corridor and service
            int remaining = _config.roomCount - types.Count;
            for (int i = 0; i < remaining; i++)
            {
                types.Add(i % 3 == 0 ? RoomType.Service : RoomType.Corridor);
            }

            // Shuffle (Fisher-Yates)
            for (int i = types.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(0, i + 1);
                (types[i], types[j]) = (types[j], types[i]);
            }

            return types;
        }

        // ----------------------------------------------------------------
        // Room Connection (MST + extras)
        // ----------------------------------------------------------------

        private void ConnectRooms(StationLayout layout)
        {
            var rooms = layout.Rooms.ToList();
            if (rooms.Count < 2) return;

            // Phase 1: Minimum Spanning Tree using Prim's algorithm
            // (ensures full connectivity with minimum edges)
            var connected = new HashSet<int> { rooms[0].RoomId };
            var unconnected = new HashSet<int>(rooms.Skip(1).Select(r => r.RoomId));

            while (unconnected.Count > 0)
            {
                float bestDist = float.MaxValue;
                int bestFrom = -1;
                int bestTo = -1;

                foreach (int fromId in connected)
                {
                    var fromRoom = layout.GetRoom(fromId);
                    foreach (int toId in unconnected)
                    {
                        var toRoom = layout.GetRoom(toId);
                        float dist = fromRoom.DistanceTo(toRoom);
                        if (dist < bestDist)
                        {
                            bestDist = dist;
                            bestFrom = fromId;
                            bestTo = toId;
                        }
                    }
                }

                if (bestTo >= 0)
                {
                    layout.ConnectRooms(bestFrom, bestTo);
                    connected.Add(bestTo);
                    unconnected.Remove(bestTo);
                }
            }

            // Phase 2: Add extra connections for loops (more interesting layout)
            // Connect rooms that are close but not yet connected
            int extraCount = Mathf.Max(1, rooms.Count / 4);
            int added = 0;

            // Sort all possible edges by distance
            var edges = new List<(int a, int b, float dist)>();
            for (int i = 0; i < rooms.Count; i++)
            {
                for (int j = i + 1; j < rooms.Count; j++)
                {
                    if (!rooms[i].Connections.Contains(rooms[j].RoomId))
                    {
                        edges.Add((rooms[i].RoomId, rooms[j].RoomId,
                                   rooms[i].DistanceTo(rooms[j])));
                    }
                }
            }
            edges.Sort((a, b) => a.dist.CompareTo(b.dist));

            foreach (var (a, b, _) in edges)
            {
                if (added >= extraCount) break;

                // Only add if rooms aren't already directly connected
                var roomA = layout.GetRoom(a);
                if (!roomA.Connections.Contains(b))
                {
                    layout.ConnectRooms(a, b);
                    added++;
                }
            }
        }
    }
}
