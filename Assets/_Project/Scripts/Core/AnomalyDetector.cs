// ============================================================================
// AnomalyDetector.cs — Last Metro Core
// ============================================================================
// Anomaly detection logic: compares current room state against rule
// definitions, determines if an anomaly is present, and calculates
// detection confidence based on player proximity and observation time.
//
// Detection mechanics:
//   - Player must be in the same room as the anomaly
//   - Observation time increases confidence (0-100%)
//   - Proximity to anomaly source affects detection speed
//   - Some anomalies require specific detection methods (light, sound, touch)
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Foundation;

namespace LastMetro.Core
{
    // ── Events ───────────────────────────────────────────────────────

    public readonly struct AnomalyObservationEvent
    {
        public readonly int PlayerActorId;
        public readonly int AnomalyId;
        public readonly float Confidence;
        public readonly float ObservationTime;

        public AnomalyObservationEvent(int playerActorId, int anomalyId,
            float confidence, float observationTime)
        {
            PlayerActorId = playerActorId;
            AnomalyId = anomalyId;
            Confidence = confidence;
            ObservationTime = observationTime;
        }
    }

    public readonly struct AnomalyConfirmedEvent
    {
        public readonly int PlayerActorId;
        public readonly int AnomalyId;
        public readonly float DetectionTime;

        public AnomalyConfirmedEvent(int playerActorId, int anomalyId, float detectionTime)
        {
            PlayerActorId = playerActorId;
            AnomalyId = anomalyId;
            DetectionTime = detectionTime;
        }
    }

    /// <summary>
    /// Detection method required for an anomaly.
    /// </summary>
    [Flags]
    public enum DetectionMethod
    {
        None = 0,
        Visual = 1,      // Look at it
        Audio = 2,       // Listen for wrong sounds
        Proximity = 4,   // Get close
        Light = 8,       // Use flashlight
        Interaction = 16 // Interact with object
    }

    /// <summary>
    /// State of an anomaly detection attempt.
    /// </summary>
    public class AnomalyDetectionState
    {
        public int AnomalyId;
        public int RoomIndex;
        public DetectionMethod RequiredMethods;
        public float Confidence;        // 0-100
        public float ObservationTime;   // Seconds observed
        public float DetectionThreshold; // Confidence needed to confirm
        public bool IsConfirmed;
        public bool IsActive;

        // Per-method observation tracking
        public DetectionMethod ObservedMethods;
    }

    /// <summary>
    /// Detects anomalies through player observation and rule comparison.
    /// </summary>
    public class AnomalyDetector
    {
        private readonly Dictionary<int, AnomalyDetectionState> _activeDetections = new();
        private readonly Func<float> _timeSource;
        private float _lastTickTime;

        // Detection rates
        private const float BaseDetectionRate = 15f;    // Confidence per second
        private const float ProximityBonus = 1.5f;      // Multiplier when close
        private const float LightBonus = 1.3f;           // Multiplier with flashlight
        private const float DefaultThreshold = 80f;      // Confidence to confirm

        public AnomalyDetector(Func<float> timeSource = null)
        {
            _timeSource = timeSource ?? (() => UnityEngine.Time.time);
            _lastTickTime = _timeSource();
        }

        // ── Properties ───────────────────────────────────────────────

        public int ActiveDetectionCount => _activeDetections.Count;
        public int ConfirmedCount
        {
            get
            {
                int count = 0;
                foreach (var s in _activeDetections.Values)
                    if (s.IsConfirmed) count++;
                return count;
            }
        }

        // ── Registration ─────────────────────────────────────────────

        /// <summary>
        /// Register an anomaly for detection tracking.
        /// </summary>
        public void RegisterAnomaly(int anomalyId, int roomIndex,
            DetectionMethod requiredMethods, float threshold = DefaultThreshold)
        {
            _activeDetections[anomalyId] = new AnomalyDetectionState
            {
                AnomalyId = anomalyId,
                RoomIndex = roomIndex,
                RequiredMethods = requiredMethods,
                Confidence = 0f,
                ObservationTime = 0f,
                DetectionThreshold = threshold,
                IsConfirmed = false,
                IsActive = true,
                ObservedMethods = DetectionMethod.None
            };
        }

        /// <summary>
        /// Remove an anomaly from tracking (e.g., when resolved).
        /// </summary>
        public void UnregisterAnomaly(int anomalyId)
        {
            _activeDetections.Remove(anomalyId);
        }

        // ── Observation ──────────────────────────────────────────────

        /// <summary>
        /// Player observes an anomaly. Increases confidence based on
        /// time spent and detection method used.
        /// </summary>
        public AnomalyDetectionState Observe(int playerActorId, int anomalyId,
            DetectionMethod method, float distance = 5f, bool hasLight = false)
        {
            if (!_activeDetections.TryGetValue(anomalyId, out var state))
                return null;
            if (!state.IsActive || state.IsConfirmed)
                return state;

            // Track which methods have been used
            state.ObservedMethods |= method;

            // Calculate detection rate with bonuses
            float rate = BaseDetectionRate;
            if (distance < 3f) rate *= ProximityBonus;
            if (hasLight && (state.RequiredMethods & DetectionMethod.Light) != 0)
                rate *= LightBonus;

            // Bonus for using correct detection method
            if ((state.RequiredMethods & method) != 0)
                rate *= 1.5f;

            // Apply observation
            float now = _timeSource();
            float dt = now - _lastTickTime;
            state.ObservationTime += dt;
            state.Confidence = Math.Min(100f, state.Confidence + rate * dt);

            // Check if threshold reached
            if (state.Confidence >= state.DetectionThreshold && !state.IsConfirmed)
            {
                state.IsConfirmed = true;
                EventBus.Publish(new AnomalyConfirmedEvent(playerActorId, anomalyId,
                    state.ObservationTime));
            }

            EventBus.Publish(new AnomalyObservationEvent(playerActorId, anomalyId,
                state.Confidence, state.ObservationTime));

            _lastTickTime = now;
            return state;
        }

        // ── Tick ─────────────────────────────────────────────────────

        /// <summary>
        /// Update detections (decay confidence when not observing).
        /// </summary>
        public void Tick()
        {
            float now = _timeSource();
            float dt = now - _lastTickTime;

            foreach (var state in _activeDetections.Values)
            {
                if (!state.IsActive || state.IsConfirmed) continue;

                // Decay confidence when not being observed
                // (Observe() resets the timer, so this runs between observations)
                state.Confidence = Math.Max(0f, state.Confidence - 5f * dt);
            }

            _lastTickTime = now;
        }

        // ── Query ────────────────────────────────────────────────────

        /// <summary>
        /// Get detection state for an anomaly.
        /// </summary>
        public AnomalyDetectionState GetState(int anomalyId)
        {
            return _activeDetections.TryGetValue(anomalyId, out var state) ? state : null;
        }

        /// <summary>
        /// Check if an anomaly has been confirmed.
        /// </summary>
        public bool IsConfirmed(int anomalyId)
        {
            return _activeDetections.TryGetValue(anomalyId, out var state) && state.IsConfirmed;
        }

        /// <summary>
        /// Get all active (unconfirmed) anomaly IDs.
        /// </summary>
        public List<int> GetActiveAnomalies()
        {
            var result = new List<int>();
            foreach (var kvp in _activeDetections)
                if (kvp.Value.IsActive && !kvp.Value.IsConfirmed)
                    result.Add(kvp.Key);
            return result;
        }

        /// <summary>
        /// Get all confirmed anomaly IDs.
        /// </summary>
        public List<int> GetConfirmedAnomalies()
        {
            var result = new List<int>();
            foreach (var kvp in _activeDetections)
                if (kvp.Value.IsConfirmed)
                    result.Add(kvp.Key);
            return result;
        }

        /// <summary>
        /// Reset all detection state.
        /// </summary>
        public void Reset()
        {
            _activeDetections.Clear();
        }
    }
}
