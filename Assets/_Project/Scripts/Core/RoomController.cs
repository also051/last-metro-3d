// ============================================================================
// RoomController.cs — Last Metro Core
// ============================================================================
// Manages room lifecycle: enter → explore → events → leave.
// Coordinates between map data, anomaly detection, entity spawning,
// puzzle activation, and rule system.
//
// Room lifecycle:
//   1. Player enters → activate room (anomalies, puzzles, entities)
//   2. Player explores → track progress, trigger events
//   3. Player leaves → deactivate room, cleanup
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Audio;
using LastMetro.Events.Audio;
using LastMetro.Foundation;
using LastMetro.Station;

namespace LastMetro.Core
{
    // ── Events ───────────────────────────────────────────────────────

    public readonly struct RoomActivatedEvent
    {
        public readonly int RoomIndex;
        public readonly bool HasAnomaly;
        public readonly bool HasPuzzle;
        public readonly bool HasEntity;

        public RoomActivatedEvent(int roomIndex, bool hasAnomaly, bool hasPuzzle, bool hasEntity)
        {
            RoomIndex = roomIndex;
            HasAnomaly = hasAnomaly;
            HasPuzzle = hasPuzzle;
            HasEntity = hasEntity;
        }
    }

    public readonly struct RoomDeactivatedEvent
    {
        public readonly int RoomIndex;
        public readonly float TimeSpent;

        public RoomDeactivatedEvent(int roomIndex, float timeSpent)
        {
            RoomIndex = roomIndex;
            TimeSpent = timeSpent;
        }
    }

    public readonly struct RoomExplorationProgressEvent
    {
        public readonly int RoomIndex;
        public readonly float Progress; // 0-1

        public RoomExplorationProgressEvent(int roomIndex, float progress)
        {
            RoomIndex = roomIndex;
            Progress = progress;
        }
    }

    /// <summary>
    /// Room runtime state.
    /// </summary>
    public class RoomRuntimeState
    {
        public int RoomIndex;
        public bool IsActive;
        public bool HasAnomaly;
        public bool HasPuzzle;
        public bool HasEntity;
        public int AnomalyId = -1;
        public int PuzzleIndex = -1;
        public float EnterTime;
        public float ExplorationProgress; // 0-1
        public bool IsFullyExplored;
    }

    /// <summary>
    /// Manages room lifecycle and coordinates room-level events.
    /// </summary>
    public class RoomController
    {
        private readonly MapDataManager _mapData;
        private readonly AnomalyDetector _anomalyDetector;
        private readonly TerrorDirector _terrorDirector;
        private readonly Func<float> _timeSource;

        private readonly Dictionary<int, RoomRuntimeState> _roomStates = new();
        private int _currentRoom = -1;
        private float _currentRoomEnterTime;

        // Exploration rates
        private const float BaseExploreRate = 0.1f; // Progress per second
        private const float AnomalyExploreBonus = 1.5f;

        public RoomController(MapDataManager mapData, AnomalyDetector anomalyDetector,
            TerrorDirector terrorDirector, Func<float> timeSource = null)
        {
            _mapData = mapData ?? throw new ArgumentNullException(nameof(mapData));
            _anomalyDetector = anomalyDetector ?? throw new ArgumentNullException(nameof(anomalyDetector));
            _terrorDirector = terrorDirector ?? throw new ArgumentNullException(nameof(terrorDirector));
            _timeSource = timeSource ?? (() => UnityEngine.Time.time);
        }

        // ── Properties ───────────────────────────────────────────────

        public int CurrentRoom => _currentRoom;
        public float CurrentRoomTimeSpent => _currentRoom >= 0 ? _timeSource() - _currentRoomEnterTime : 0f;

        // ── Room lifecycle ───────────────────────────────────────────

        /// <summary>
        /// Enter a room: activate anomalies, puzzles, entities.
        /// </summary>
        public RoomRuntimeState EnterRoom(int roomIndex, bool hasAnomaly = false,
            int anomalyId = -1, bool hasPuzzle = false, int puzzleIndex = -1,
            bool hasEntity = false)
        {
            // Leave current room first
            if (_currentRoom >= 0)
                LeaveRoom();

            _currentRoom = roomIndex;
            _currentRoomEnterTime = _timeSource();

            // Get or create state
            if (!_roomStates.TryGetValue(roomIndex, out var state))
            {
                state = new RoomRuntimeState { RoomIndex = roomIndex };
                _roomStates[roomIndex] = state;
            }

            state.IsActive = true;
            state.HasAnomaly = hasAnomaly;
            state.HasPuzzle = hasPuzzle;
            state.HasEntity = hasEntity;
            state.AnomalyId = anomalyId;
            state.PuzzleIndex = puzzleIndex;
            state.EnterTime = _currentRoomEnterTime;

            // Register anomaly for detection
            if (hasAnomaly && anomalyId >= 0)
            {
                _anomalyDetector.RegisterAnomaly(anomalyId, roomIndex,
                    DetectionMethod.Visual | DetectionMethod.Proximity);
            }

            // Update map
            _mapData.MoveToRoom(roomIndex);

            // Anomaly room → ambient overlay
            if (hasAnomaly)
                _terrorDirector.SetContribution(TerrorSource.Darkness, 10f);

            EventBus.Publish(new RoomActivatedEvent(roomIndex, hasAnomaly, hasPuzzle, hasEntity));

            return state;
        }

        /// <summary>
        /// Leave the current room: deactivate and cleanup.
        /// </summary>
        public void LeaveRoom()
        {
            if (_currentRoom < 0) return;

            if (_roomStates.TryGetValue(_currentRoom, out var state))
            {
                state.IsActive = false;
                float timeSpent = _timeSource() - _currentRoomEnterTime;

                // Clear room-specific terror contributions
                if (state.HasAnomaly)
                    _terrorDirector.ClearContribution(TerrorSource.Darkness);

                EventBus.Publish(new RoomDeactivatedEvent(_currentRoom, timeSpent));
            }

            _currentRoom = -1;
        }

        // ── Exploration ──────────────────────────────────────────────

        /// <summary>
        /// Update exploration progress for the current room.
        /// Call each frame/tick while player is in a room.
        /// </summary>
        public void TickExploration()
        {
            if (_currentRoom < 0) return;
            if (!_roomStates.TryGetValue(_currentRoom, out var state)) return;
            if (state.IsFullyExplored) return;

            float dt = _timeSource() - _currentRoomEnterTime;
            float rate = BaseExploreRate;
            if (state.HasAnomaly) rate *= AnomalyExploreBonus;

            state.ExplorationProgress = Math.Min(1f, state.ExplorationProgress + rate * dt);

            EventBus.Publish(new RoomExplorationProgressEvent(_currentRoom, state.ExplorationProgress));

            if (state.ExplorationProgress >= 1f)
                state.IsFullyExplored = true;
        }

        // ── Query ────────────────────────────────────────────────────

        /// <summary>
        /// Get runtime state for a room.
        /// </summary>
        public RoomRuntimeState GetRoomState(int roomIndex)
        {
            return _roomStates.TryGetValue(roomIndex, out var state) ? state : null;
        }

        /// <summary>
        /// Get current room state.
        /// </summary>
        public RoomRuntimeState CurrentRoomState => _currentRoom >= 0 ? GetRoomState(_currentRoom) : null;

        /// <summary>
        /// Check if a room has been entered.
        /// </summary>
        public bool HasVisitedRoom(int roomIndex) => _roomStates.ContainsKey(roomIndex);

        /// <summary>
        /// Get count of visited rooms.
        /// </summary>
        public int VisitedRoomCount => _roomStates.Count;

        /// <summary>
        /// Get count of fully explored rooms.
        /// </summary>
        public int FullyExploredCount
        {
            get
            {
                int count = 0;
                foreach (var s in _roomStates.Values)
                    if (s.IsFullyExplored) count++;
                return count;
            }
        }

        /// <summary>
        /// Reset all room state.
        /// </summary>
        public void Reset()
        {
            _roomStates.Clear();
            _currentRoom = -1;
        }
    }
}
