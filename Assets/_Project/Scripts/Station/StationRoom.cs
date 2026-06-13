// ============================================================================
// StationRoom.cs — Last Metro Station System
// ============================================================================
// Data structure representing a single room in the station layout.
// Rooms are placed on a 2D grid and connected by corridors.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

namespace LastMetro.Station
{
    /// <summary>
    /// Functional type of a room — affects gameplay rules and entity behavior.
    /// </summary>
    public enum RoomType
    {
        Platform,   // 站台 — main area where trains stop
        Corridor,   // 走廊 — connecting passage
        Service,    // 设备间 — maintenance room, may hide anomalies
        Exit        // 出口 — escape point for players
    }

    /// <summary>
    /// Immutable data for a single room in the station layout.
    /// Position and size are in grid coordinates.
    /// </summary>
    [System.Serializable]
    public class StationRoom
    {
        /// <summary>Unique room ID within a layout.</summary>
        public int RoomId { get; }

        /// <summary>Functional type.</summary>
        public RoomType RoomType { get; }

        /// <summary>Grid position (top-left corner).</summary>
        public Vector2Int Position { get; }

        /// <summary>Size in grid cells.</summary>
        public Vector2Int Size { get; }

        /// <summary>IDs of directly connected rooms.</summary>
        public IReadOnlyList<int> Connections => _connections;

        private readonly List<int> _connections;

        public StationRoom(int roomId, RoomType roomType, Vector2Int position, Vector2Int size)
        {
            RoomId = roomId;
            RoomType = roomType;
            Position = position;
            Size = size;
            _connections = new List<int>();
        }

        /// <summary>Center of the room in grid coordinates.</summary>
        public Vector2 Center => new Vector2(
            Position.x + Size.x * 0.5f,
            Position.y + Size.y * 0.5f
        );

        /// <summary>Area in grid cells.</summary>
        public int Area => Size.x * Size.y;

        /// <summary>Right edge (exclusive).</summary>
        public int Right => Position.x + Size.x;

        /// <summary>Bottom edge (exclusive).</summary>
        public int Bottom => Position.y + Size.y;

        /// <summary>
        /// Tests if this room's bounding box overlaps another room's.
        /// Includes an optional padding between rooms.
        /// </summary>
        public bool Overlaps(StationRoom other, int padding = 0)
        {
            return Position.x < other.Right + padding &&
                   Right + padding > other.Position.x &&
                   Position.y < other.Bottom + padding &&
                   Bottom + padding > other.Position.y;
        }

        /// <summary>
        /// Returns true if the given grid point is inside this room.
        /// </summary>
        public bool Contains(Vector2Int point)
        {
            return point.x >= Position.x && point.x < Right &&
                   point.y >= Position.y && point.y < Bottom;
        }

        /// <summary>
        /// Manhattan distance between room centers (in grid units).
        /// </summary>
        public float DistanceTo(StationRoom other)
        {
            return Vector2.Distance(Center, other.Center);
        }

        /// <summary>
        /// Adds a bidirectional connection. Idempotent.
        /// </summary>
        public void ConnectTo(int otherRoomId)
        {
            if (!_connections.Contains(otherRoomId))
                _connections.Add(otherRoomId);
        }

        /// <summary>
        /// Removes a bidirectional connection.
        /// </summary>
        public void DisconnectFrom(int otherRoomId)
        {
            _connections.Remove(otherRoomId);
        }

        public override string ToString()
        {
            return $"Room[{RoomId}] {RoomType} at ({Position.x},{Position.y}) " +
                   $"size ({Size.x},{Size.y}) connections:{_connections.Count}";
        }
    }
}
