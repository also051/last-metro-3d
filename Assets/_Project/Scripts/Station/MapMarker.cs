// ============================================================================
// MapMarker.cs — Last Metro Station
// ============================================================================
// Map marker system: place markers on rooms for navigation hints.
// Markers represent points of interest, objectives, and danger zones.
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Foundation;

namespace LastMetro.Station
{
    // ── Events ───────────────────────────────────────────────────────

    public readonly struct MapMarkerAddedEvent
    {
        public readonly int RoomIndex;
        public readonly MapMarkerType Type;

        public MapMarkerAddedEvent(int roomIndex, MapMarkerType type)
        {
            RoomIndex = roomIndex;
            Type = type;
        }
    }

    public readonly struct MapMarkerRemovedEvent
    {
        public readonly int RoomIndex;
        public readonly MapMarkerType Type;

        public MapMarkerRemovedEvent(int roomIndex, MapMarkerType type)
        {
            RoomIndex = roomIndex;
            Type = type;
        }
    }

    /// <summary>
    /// Types of map markers.
    /// </summary>
    public enum MapMarkerType
    {
        Exit = 0,       // Level exit
        Danger = 1,     // Anomaly or entity
        Objective = 2,  // Quest objective
        Item = 3,       // Notable item location
        NPC = 4,        // Friendly NPC
        Custom = 5      // Player-placed marker
    }

    /// <summary>
    /// A single map marker.
    /// </summary>
    public class MapMarker
    {
        public int RoomIndex;
        public MapMarkerType Type;
        public string Label;
        public bool IsTemporary; // Auto-removed when room is explored
        public float ExpiryTime; // 0 = no expiry
    }

    /// <summary>
    /// Manages map markers: add, remove, query, and auto-cleanup.
    /// </summary>
    public class MapMarkerManager
    {
        private readonly List<MapMarker> _markers = new List<MapMarker>();
        private readonly Func<float> _timeSource;

        public MapMarkerManager(Func<float> timeSource = null)
        {
            _timeSource = timeSource ?? (() => UnityEngine.Time.time);
        }

        // ── Properties ───────────────────────────────────────────────

        public int Count => _markers.Count;

        // ── Add / Remove ─────────────────────────────────────────────

        /// <summary>
        /// Add a marker to a room.
        /// </summary>
        public void AddMarker(int roomIndex, MapMarkerType type, string label = null,
            bool isTemporary = false, float duration = 0f)
        {
            var marker = new MapMarker
            {
                RoomIndex = roomIndex,
                Type = type,
                Label = label,
                IsTemporary = isTemporary,
                ExpiryTime = duration > 0f ? _timeSource() + duration : 0f
            };
            _markers.Add(marker);
            EventBus.Publish(new MapMarkerAddedEvent(roomIndex, type));
        }

        /// <summary>
        /// Remove all markers of a type from a room.
        /// </summary>
        public bool RemoveMarker(int roomIndex, MapMarkerType type)
        {
            bool removed = false;
            for (int i = _markers.Count - 1; i >= 0; i--)
            {
                if (_markers[i].RoomIndex == roomIndex && _markers[i].Type == type)
                {
                    _markers.RemoveAt(i);
                    EventBus.Publish(new MapMarkerRemovedEvent(roomIndex, type));
                    removed = true;
                }
            }
            return removed;
        }

        /// <summary>
        /// Remove all markers from a room.
        /// </summary>
        public void ClearRoom(int roomIndex)
        {
            for (int i = _markers.Count - 1; i >= 0; i--)
            {
                if (_markers[i].RoomIndex == roomIndex)
                {
                    var type = _markers[i].Type;
                    _markers.RemoveAt(i);
                    EventBus.Publish(new MapMarkerRemovedEvent(roomIndex, type));
                }
            }
        }

        /// <summary>
        /// Remove all markers.
        /// </summary>
        public void ClearAll()
        {
            _markers.Clear();
        }

        // ── Query ────────────────────────────────────────────────────

        /// <summary>
        /// Get all markers on a room.
        /// </summary>
        public List<MapMarker> GetMarkersAt(int roomIndex)
        {
            var result = new List<MapMarker>();
            foreach (var m in _markers)
                if (m.RoomIndex == roomIndex)
                    result.Add(m);
            return result;
        }

        /// <summary>
        /// Get all markers of a specific type.
        /// </summary>
        public List<MapMarker> GetMarkersByType(MapMarkerType type)
        {
            var result = new List<MapMarker>();
            foreach (var m in _markers)
                if (m.Type == type)
                    result.Add(m);
            return result;
        }

        /// <summary>
        /// Check if a room has a marker of a specific type.
        /// </summary>
        public bool HasMarker(int roomIndex, MapMarkerType type)
        {
            foreach (var m in _markers)
                if (m.RoomIndex == roomIndex && m.Type == type)
                    return true;
            return false;
        }

        /// <summary>
        /// Get the nearest marker of a type from a room.
        /// Returns -1 if none found.
        /// </summary>
        public int FindNearestMarker(MapMarkerType type, int fromRoom, MapDataManager mapData)
        {
            int nearest = -1;
            int minDist = int.MaxValue;

            foreach (var m in _markers)
            {
                if (m.Type != type) continue;
                int dist = mapData.GetDistance(fromRoom, m.RoomIndex);
                if (dist >= 0 && dist < minDist)
                {
                    minDist = dist;
                    nearest = m.RoomIndex;
                }
            }

            return nearest;
        }

        // ── Tick (auto-cleanup) ──────────────────────────────────────

        /// <summary>
        /// Update markers: remove expired and temporary markers in explored rooms.
        /// </summary>
        public void Tick(HashSet<int> exploredRooms)
        {
            float now = _timeSource();

            for (int i = _markers.Count - 1; i >= 0; i--)
            {
                var m = _markers[i];

                // Remove expired markers
                if (m.ExpiryTime > 0f && now >= m.ExpiryTime)
                {
                    _markers.RemoveAt(i);
                    continue;
                }

                // Remove temporary markers in explored rooms
                if (m.IsTemporary && exploredRooms.Contains(m.RoomIndex))
                {
                    _markers.RemoveAt(i);
                }
            }
        }
    }
}
