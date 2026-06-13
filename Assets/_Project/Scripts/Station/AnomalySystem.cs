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
    /// </summary>
    public enum AnomalyState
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
        public AnomalyState State { get; set; }

        public AnomalyInstance(int id, AnomalyType type, AnomalySeverity severity, int roomId)
        {
            AnomalyId = id;
            Type = type;
            Severity = severity;
            RoomId = roomId;
            State = AnomalyState.Dormant;
        }
    }

    /// <summary>
    /// Event published when anomaly state changes.
    /// </summary>
    public readonly struct AnomalyStateChangedEvent
    {
        public readonly int AnomalyId;
        public readonly AnomalyType Type;
        public readonly AnomalySeverity Severity;
        public readonly AnomalyState OldState;
        public readonly AnomalyState NewState;
        public readonly int RoomId;

        public AnomalyStateChangedEvent(int id, AnomalyType type, AnomalySeverity severity,
            AnomalyState oldState, AnomalyState newState, int roomId)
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
        public IEnumerable<AnomalyInstance> GetByState(AnomalyState state)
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
            a.State == AnomalyState.Active || a.State == AnomalyState.Detected);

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
            return TransitionState(anomalyId, AnomalyState.Active);
        }

        /// <summary>
        /// Marks anomaly as detected by a player.
        /// </summary>
        public bool Detect(int anomalyId)
        {
            return TransitionState(anomalyId, AnomalyState.Detected);
        }

        /// <summary>
        /// Resolves an anomaly (player took correct action).
        /// </summary>
        public bool Resolve(int anomalyId, int playerActorId)
        {
            var anomaly = GetAnomaly(anomalyId);
            if (anomaly == null) return false;
            if (anomaly.State != AnomalyState.Detected && anomaly.State != AnomalyState.Active)
                return false;

            var oldState = anomaly.State;
            anomaly.State = AnomalyState.Resolved;

            EventBus.Publish(new AnomalyStateChangedEvent(
                anomaly.AnomalyId, anomaly.Type, anomaly.Severity,
                oldState, AnomalyState.Resolved, anomaly.RoomId));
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
            if (anomaly.State != AnomalyState.Active && anomaly.State != AnomalyState.Detected)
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
            foreach (var anomaly in GetByRoom(roomId).Where(a => a.State == AnomalyState.Dormant))
            {
                if (TransitionState(anomaly.AnomalyId, AnomalyState.Active))
                    activated.Add(anomaly);
            }
            return activated;
        }

        // ----------------------------------------------------------------
        // Internals
        // ----------------------------------------------------------------

        private bool TransitionState(int anomalyId, AnomalyState newState)
        {
            var anomaly = GetAnomaly(anomalyId);
            if (anomaly == null) return false;

            // Validate transition
            if (!IsValidTransition(anomaly.State, newState))
                return false;

            var oldState = anomaly.State;
            anomaly.State = newState;

            EventBus.Publish(new AnomalyStateChangedEvent(
                anomaly.AnomalyId, anomaly.Type, anomaly.Severity,
                oldState, newState, anomaly.RoomId));

            return true;
        }

        private static bool IsValidTransition(AnomalyState from, AnomalyState to)
        {
            return from switch
            {
                AnomalyState.Dormant => to == AnomalyState.Active,
                AnomalyState.Active => to == AnomalyState.Detected || to == AnomalyState.Resolved,
                AnomalyState.Detected => to == AnomalyState.Resolved,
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
