// ============================================================================
// StationEventBridge.cs — Last Metro Core
// ============================================================================
// Subscribes to EventBus events and coordinates Audio + Visual subsystems.
// Bridges: AnomalyState → TerrorDirector → TerrorVisual
//          PlayerRoom → AmbientManager
//          TerrorLevel → TerrorVisual sync
// ============================================================================

using System;
using LastMetro.Audio;
using LastMetro.Events.Audio;
using LastMetro.Foundation;
using LastMetro.Station;
using LastMetro.Visual;

namespace LastMetro.Core
{
    /// <summary>
    /// Terror contribution weights per anomaly severity.
    /// </summary>
    public static class AnomalyTerrorWeights
    {
        public const float Minor = 10f;
        public const float Moderate = 25f;
        public const float Critical = 50f;
    }

    /// <summary>
    /// Wires EventBus events to Audio/Visual subsystems.
    /// Owns no state — purely a coordination layer.
    /// </summary>
    public class StationEventBridge
    {
        private readonly StationRuntime _runtime;

        public StationEventBridge(StationRuntime runtime)
        {
            _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
        }

        /// <summary>
        /// Subscribe to all relevant EventBus events.
        /// Call after StationRuntime.Initialize().
        /// </summary>
        public void Subscribe()
        {
            EventBus.Subscribe<AnomalyInstanceStateChangedEvent>(OnAnomalyStateChanged);
            EventBus.Subscribe<TerrorLevelChangedEvent>(OnTerrorLevelChanged);
            EventBus.Subscribe<PlayerRoomEvent>(OnPlayerRoomChanged);
        }

        // ── Anomaly → Terror ──────────────────────────────────────────

        private void OnAnomalyStateChanged(AnomalyInstanceStateChangedEvent evt)
        {
            if (evt.NewState == AnomalyInstanceState.Active)
            {
                float terror = evt.Severity switch
                {
                    AnomalySeverity.Minor => AnomalyTerrorWeights.Minor,
                    AnomalySeverity.Moderate => AnomalyTerrorWeights.Moderate,
                    AnomalySeverity.Critical => AnomalyTerrorWeights.Critical,
                    _ => AnomalyTerrorWeights.Minor
                };

                _runtime.Audio.Terror.SetContribution(TerrorSource.Anomaly, terror);
                _runtime.SetTerrorLevel(_runtime.Audio.Terror.TerrorLevel);
            }
            else if (evt.NewState == AnomalyInstanceState.Resolved)
            {
                _runtime.Audio.Terror.ClearContribution(TerrorSource.Anomaly);
                _runtime.SetTerrorLevel(_runtime.Audio.Terror.TerrorLevel);
            }
        }

        // ── Terror sync ───────────────────────────────────────────────

        private void OnTerrorLevelChanged(TerrorLevelChangedEvent evt)
        {
            _runtime.SetTerrorLevel(evt.NewLevel);
        }

        // ── Room change → Audio ───────────────────────────────────────

        private void OnPlayerRoomChanged(PlayerRoomEvent evt)
        {
            if (evt.IsEntering)
                _runtime.Audio.OnPlayerEnterRoom(evt.RoomType);
            else
                _runtime.Audio.OnPlayerLeaveRoom();
        }
    }
}
