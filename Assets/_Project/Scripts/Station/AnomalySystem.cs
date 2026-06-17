// ============================================================================
// AnomalySystem.cs — Last Metro Station System
// ============================================================================
// Manages anomaly lifecycle: injection, activation, detection, resolution.
// Anomalies are environmental hazards that players must identify and resolve.
// Publishes events via EventBus.
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using LastMetro.Events;
using LastMetro.Events.Entity;
using LastMetro.Foundation;
using UnityEngine;

namespace LastMetro.Station
{
    /// <summary>
    /// Type of anomaly — affects detection method and resolution.
    /// </summary>
    public enum AnomalyType
    {
        Visual,     // 视觉异常 — things that look wrong
        Audio,      // 声音异常 — wrong sounds
        Spatial,    // 空间异常 — layout changes
        Entity      // 实体异常 — wrong entity behavior
    }

    /// <summary>
    /// Severity level of an anomaly.
    /// </summary>
    public enum AnomalySeverity
    {
        Minor,      // 轻微 — subtle hint
        Moderate,   // 中等 — clearly wrong
        Critical    // 严重 — immediate danger
    }

    /// <summary>
    /// Current state of an anomaly instance.
    /// (Named AnomalyInstanceState to avoid conflict with Events.AnomalyInstanceState which is station-level.)
    /// </summary>
    public enum AnomalyInstanceState
    {
        Dormant,    // 未激活 — exists but not yet visible
        Active,     // 已激活 — players can detect it
        Detected,   // 已发现 — a player has identified it
        Resolved    // 已解决 — player took corrective action
    }

    /// <summary>
    /// Data for a single anomaly instance.
    /// </summary>
    [System.Serializable]
    public class AnomalyInstance
    {
        public int AnomalyId { get; }
        public AnomalyType Type { get; }
        public AnomalySeverity Severity { get; }
        public int RoomId { get; }
        public AnomalyInstanceState State { get; set; }

        public AnomalyInstance(int id, AnomalyType type, AnomalySeverity severity, int roomId)
        {
            AnomalyId = id;
            Type = type;
            Severity = severity;
            RoomId = roomId;
            State = AnomalyInstanceState.Dormant;
        }
    }

    /// <summary>
    /// Event published when anomaly state changes.
    /// </summary>
    public readonly struct AnomalyInstanceStateChangedEvent
    {
        public readonly int AnomalyId;
        public readonly AnomalyType Type;
        public readonly AnomalySeverity Severity;
        public readonly AnomalyInstanceState OldState;
        public readonly AnomalyInstanceState NewState;
        public readonly int RoomId;

        public AnomalyInstanceStateChangedEvent(int id, AnomalyType type, AnomalySeverity severity,
            AnomalyInstanceState oldState, AnomalyInstanceState newState, int roomId)
        {
            AnomalyId = id;
            Type = type;
            Severity = severity;
            OldState = oldState;
            NewState = newState;
            RoomId = roomId;
        }
    }

    /// <summary>
    /// Event published when a player interacts with an anomaly.
    /// </summary>
    public readonly struct AnomalyInteractionEvent
    {
        public readonly int AnomalyId;
        public readonly int PlayerActorId;
        public readonly bool WasCorrect; // true = resolved, false = penalty

        public AnomalyInteractionEvent(int anomalyId, int playerActorId, bool wasCorrect)
        {
            AnomalyId = anomalyId;
            PlayerActorId = playerActorId;
            WasCorrect = wasCorrect;
        }
    }

    /// <summary>
    /// Manages all anomalies in a station run.
    /// </summary>
    public class AnomalySystem
    {
        private readonly Dictionary<int, AnomalyInstance> _anomalies = new();
        private int _nextId;

        private readonly float _intensity;
        private readonly System.Random _rng;

        public AnomalySystem(float intensity, int seed = 0)
        {
            _intensity = Mathf.Clamp01(intensity);
            _rng = new System.Random(seed != 0 ? seed : System.Environment.TickCount);
        }

        // ----------------------------------------------------------------
        // Query
        // ----------------------------------------------------------------

        /// <summary>Gets an anomaly by ID, or null.</summary>
        public AnomalyInstance GetAnomaly(int anomalyId)
        {
            _anomalies.TryGetValue(anomalyId, out var a);
            return a;
        }

        /// <summary>All anomalies.</summary>
        public IReadOnlyCollection<AnomalyInstance> All => _anomalies.Values;

        /// <summary>Anomalies in a specific state.</summary>
        public IEnumerable<AnomalyInstance> GetByState(AnomalyInstanceState state)
        {
            return _anomalies.Values.Where(a => a.State == state);
        }

        /// <summary>Anomalies in a specific room.</summary>
        public IEnumerable<AnomalyInstance> GetByRoom(int roomId)
        {
            return _anomalies.Values.Where(a => a.RoomId == roomId);
        }

        /// <summary>Total anomaly count.</summary>
        public int Count => _anomalies.Count;

        /// <summary>Active anomaly count (not resolved).</summary>
        public int ActiveCount => _anomalies.Values.Count(a =>
            a.State == AnomalyInstanceState.Active || a.State == AnomalyInstanceState.Detected);

        // ----------------------------------------------------------------
        // Injection
        // ----------------------------------------------------------------

        /// <summary>
        /// Injects anomalies into the layout based on intensity.
        /// More rooms = more potential anomalies. Intensity scales count.
        /// </summary>
        public List<AnomalyInstance> InjectForLayout(StationLayout layout)
        {
            var injected = new List<AnomalyInstance>();
            if (_intensity <= 0f) return injected;

            // Base: 1 anomaly per 3 rooms, scaled by intensity
            int baseCount = Mathf.Max(1, layout.RoomCount / 3);
            int targetCount = Mathf.Max(1, Mathf.RoundToInt(baseCount * _intensity));

            // Only inject in non-exit rooms
            var eligibleRooms = layout.Rooms
                .Where(r => r.RoomType != RoomType.Exit)
                .ToList();

            if (eligibleRooms.Count == 0) return injected;

            for (int i = 0; i < targetCount && eligibleRooms.Count > 0; i++)
            {
                int roomIdx = _rng.Next(0, eligibleRooms.Count);
                var room = eligibleRooms[roomIdx];

                var type = (AnomalyType)_rng.Next(0, System.Enum.GetValues(typeof(AnomalyType)).Length);
                var severity = RollSeverity();

                var anomaly = InjectAnomaly(type, severity, room.RoomId);
                injected.Add(anomaly);

                // Remove room to avoid double-injection
                eligibleRooms.RemoveAt(roomIdx);
            }

            return injected;
        }

        /// <summary>
        /// Injects anomalies into a multi-floor layout using per-room anomaly chances.
        /// Safe zones and start rooms are skipped (AnomalyChance = 0).
        /// </summary>
        public List<AnomalyInstance> InjectForMultiFloorLayout(MultiFloorLayout layout)
        {
            var injected = new List<AnomalyInstance>();
            if (layout == null || _intensity <= 0f) return injected;

            for (int f = 0; f < layout.Floors.Count; f++)
            {
                var floor = layout.Floors[f];
                for (int i = 0; i < floor.Rooms.Count; i++)
                {
                    var room = floor.Rooms[i];
                    if (room.AnomalyChance <= 0f) continue;
                    if (room.Type == RoomType.Exit) continue;

                    // Roll against per-room chance, scaled by global intensity
                    float roll = (float)_rng.NextDouble();
                    if (roll < room.AnomalyChance * _intensity)
                    {
                        var type = (AnomalyType)_rng.Next(0, System.Enum.GetValues(typeof(AnomalyType)).Length);
                        var severity = RollSeverity();
                        var anomaly = InjectAnomaly(type, severity, room.Id);
                        injected.Add(anomaly);
                    }
                }
            }

            return injected;
        }

        /// <summary>
        /// Injects a specific anomaly.
        /// </summary>
        public AnomalyInstance InjectAnomaly(AnomalyType type, AnomalySeverity severity, int roomId)
        {
            var anomaly = new AnomalyInstance(_nextId++, type, severity, roomId);
            _anomalies[anomaly.AnomalyId] = anomaly;
            return anomaly;
        }

        // ----------------------------------------------------------------
        // State transitions
        // ----------------------------------------------------------------

        /// <summary>
        /// Activates a dormant anomaly.
        /// </summary>
        public bool Activate(int anomalyId)
        {
            return TransitionState(anomalyId, AnomalyInstanceState.Active);
        }

        /// <summary>
        /// Marks anomaly as detected by a player.
        /// </summary>
        public bool Detect(int anomalyId)
        {
            return TransitionState(anomalyId, AnomalyInstanceState.Detected);
        }

        /// <summary>
        /// Resolves an anomaly (player took correct action).
        /// </summary>
        public bool Resolve(int anomalyId, int playerActorId)
        {
            var anomaly = GetAnomaly(anomalyId);
            if (anomaly == null) return false;
            if (anomaly.State != AnomalyInstanceState.Detected && anomaly.State != AnomalyInstanceState.Active)
                return false;

            var oldState = anomaly.State;
            anomaly.State = AnomalyInstanceState.Resolved;

            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                anomaly.AnomalyId, anomaly.Type, anomaly.Severity,
                oldState, AnomalyInstanceState.Resolved, anomaly.RoomId));
            EventBus.Publish(new AnomalyInteractionEvent(anomaly.AnomalyId, playerActorId, true));

            return true;
        }

        /// <summary>
        /// Player interacted incorrectly — anomaly stays active, penalty event.
        /// </summary>
        public bool ReportIncorrect(int anomalyId, int playerActorId)
        {
            var anomaly = GetAnomaly(anomalyId);
            if (anomaly == null) return false;
            if (anomaly.State != AnomalyInstanceState.Active && anomaly.State != AnomalyInstanceState.Detected)
                return false;

            EventBus.Publish(new AnomalyInteractionEvent(anomaly.AnomalyId, playerActorId, false));
            return true;
        }

        /// <summary>
        /// Activates all dormant anomalies (called when players enter a room).
        /// </summary>
        public List<AnomalyInstance> ActivateInRoom(int roomId)
        {
            var activated = new List<AnomalyInstance>();
            foreach (var anomaly in GetByRoom(roomId).Where(a => a.State == AnomalyInstanceState.Dormant))
            {
                if (TransitionState(anomaly.AnomalyId, AnomalyInstanceState.Active))
                    activated.Add(anomaly);
            }
            return activated;
        }

        // ----------------------------------------------------------------
        // Internals
        // ----------------------------------------------------------------

        private bool TransitionState(int anomalyId, AnomalyInstanceState newState)
        {
            var anomaly = GetAnomaly(anomalyId);
            if (anomaly == null) return false;

            // Validate transition
            if (!IsValidTransition(anomaly.State, newState))
                return false;

            var oldState = anomaly.State;
            anomaly.State = newState;

            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                anomaly.AnomalyId, anomaly.Type, anomaly.Severity,
                oldState, newState, anomaly.RoomId));

            return true;
        }

        private static bool IsValidTransition(AnomalyInstanceState from, AnomalyInstanceState to)
        {
            return from switch
            {
                AnomalyInstanceState.Dormant => to == AnomalyInstanceState.Active,
                AnomalyInstanceState.Active => to == AnomalyInstanceState.Detected || to == AnomalyInstanceState.Resolved,
                AnomalyInstanceState.Detected => to == AnomalyInstanceState.Resolved,
                _ => false // Resolved is terminal
            };
        }

        private AnomalySeverity RollSeverity()
        {
            float roll = (float)_rng.NextDouble();
            // Higher intensity = more critical anomalies
            float criticalThreshold = 0.8f - (_intensity * 0.3f);
            float moderateThreshold = 0.5f - (_intensity * 0.2f);

            if (roll > criticalThreshold) return AnomalySeverity.Critical;
            if (roll > moderateThreshold) return AnomalySeverity.Moderate;
            return AnomalySeverity.Minor;
        }
    }
}
