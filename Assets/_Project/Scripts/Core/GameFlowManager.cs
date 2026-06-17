// ============================================================================
// GameFlowManager.cs — Last Metro Core
// ============================================================================
// Orchestrates the game lifecycle: initializes subsystems in order,
// routes events between them, and manages phase transitions.
//
// Lifecycle:
//   Lobby → Loading → Playing → Completed/Failed → Summary
//
// This is the "glue layer" — it owns no game state itself, but
// coordinates RunManager, StationRuntime, EntityManager, SanitySystem,
// DifficultyManager, TerrorDirector, AmbientManager, and UI.
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Audio;
using LastMetro.Events.Audio;
using LastMetro.Events.Entity;
using LastMetro.Foundation;
using LastMetro.Player;
using LastMetro.Station;

namespace LastMetro.Core
{
    /// <summary>
    /// Subsystem registration order (init/cleanup follows this).
    /// </summary>
    public enum SubsystemType
    {
        Difficulty = 0,
        Sanity = 1,
        Terror = 2,
        Ambient = 3,
        Station = 4,
        Entity = 5,
        Inventory = 6,
        UI = 7
    }

    /// <summary>
    /// Context passed to subsystems during initialization.
    /// </summary>
    public class GameFlowContext
    {
        public RunManager RunManager;
        public DifficultyManager DifficultyManager;
        public SanitySystem SanitySystem;
        public TerrorDirector TerrorDirector;
        public AmbientManager AmbientManager;
        public StationRuntime StationRuntime;
        public EntityManager EntityManager;
        public InventoryManager InventoryManager;
    }

    /// <summary>
    /// Orchestrates game lifecycle and inter-system event routing.
    /// </summary>
    public class GameFlowManager
    {
        private readonly GameFlowContext _ctx;
        private readonly RunManager _runManager;
        private readonly DifficultyManager _difficultyManager;
        private readonly SanitySystem _sanitySystem;
        private readonly TerrorDirector _terrorDirector;
        private readonly AmbientManager _ambientManager;
        private readonly StationRuntime _stationRuntime;
        private readonly EntityManager _entityManager;
        private readonly InventoryManager _inventoryManager;

        private RunPhase _lastPhase;
        private bool _initialized;

        // ── Event subscriptions (for cleanup) ────────────────────────
        private readonly List<System.IDisposable> _subscriptions = new List<System.IDisposable>();

        public GameFlowManager(GameFlowContext ctx)
        {
            _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
            _runManager = ctx.RunManager;
            _difficultyManager = ctx.DifficultyManager;
            _sanitySystem = ctx.SanitySystem;
            _terrorDirector = ctx.TerrorDirector;
            _ambientManager = ctx.AmbientManager;
            _stationRuntime = ctx.StationRuntime;
            _entityManager = ctx.EntityManager;
            _inventoryManager = ctx.InventoryManager;
        }

        // ── Properties ───────────────────────────────────────────────

        public RunPhase CurrentPhase => _runManager?.Phase ?? RunPhase.Lobby;
        public bool IsInitialized => _initialized;
        public GameFlowContext Context => _ctx;

        // ── Initialization ───────────────────────────────────────────

        /// <summary>
        /// Initialize the game flow: wire up event routing between subsystems.
        /// </summary>
        public void Initialize()
        {
            if (_initialized) return;

            WireEventRouting();
            _lastPhase = _runManager.Phase;
            _initialized = true;
        }

        /// <summary>
        /// Cleanup: unsubscribe all event handlers.
        /// </summary>
        public void Cleanup()
        {
            foreach (var sub in _subscriptions)
                sub.Dispose();
            _subscriptions.Clear();
            _initialized = false;
        }

        // ── Tick ─────────────────────────────────────────────────────

        /// <summary>
        /// Per-frame update: detect phase changes and update subsystems.
        /// </summary>
        public void Tick()
        {
            if (!_initialized) return;

            RunPhase current = _runManager.Phase;

            // Detect phase transitions
            if (current != _lastPhase)
            {
                OnPhaseChanged(_lastPhase, current);
                _lastPhase = current;
            }

            // Update active subsystems during play
            if (current == RunPhase.Playing)
            {
                _terrorDirector.Tick();
            }
        }

        // ── Phase transitions ────────────────────────────────────────

        private void OnPhaseChanged(RunPhase oldPhase, RunPhase newPhase)
        {
            switch (newPhase)
            {
                case RunPhase.Loading:
                    OnLoadingStart();
                    break;
                case RunPhase.Playing:
                    OnPlayingStart();
                    break;
                case RunPhase.Completed:
                case RunPhase.Failed:
                    OnRunEnd(newPhase);
                    break;
                case RunPhase.Summary:
                    OnSummaryStart();
                    break;
                case RunPhase.Lobby:
                    OnReturnToLobby();
                    break;
            }
        }

        private void OnLoadingStart()
        {
            // Reset subsystems for new run
            _terrorDirector.Reset();

            // Apply difficulty for current floor
            int floor = _runManager.Data.FloorIndex;
            _difficultyManager.SetFloor(floor);
        }

        private void OnPlayingStart()
        {
            // Activate ambient for the station
            if (_ambientManager != null)
                _ambientManager.ActivateProfile("station_default", 1f);
        }

        private void OnRunEnd(RunPhase endPhase)
        {
            // Stop ambient
            if (_ambientManager != null)
                _ambientManager.StopAllLayers(2f);

            // Stop terror
            _terrorDirector.Reset();
        }

        private void OnSummaryStart()
        {
            // Summary data is generated by RunResultExporter
        }

        private void OnReturnToLobby()
        {
            // Full cleanup
            _terrorDirector.Reset();
            _sanitySystem.SetSanity(100f);
            if (_ambientManager != null)
                _ambientManager.StopAllLayers(0f);
        }

        // ── Event routing ────────────────────────────────────────────

        private void WireEventRouting()
        {
            // Entity near player → sanity drain + terror contribution
            EventBus.Subscribe<EntityNearPlayerEvent>(OnEntityNearPlayer);

            // Anomaly state change → terror contribution
            // (AnomalyInstanceStateChangedEvent is in Station namespace)
            EventBus.Subscribe<AnomalyInstanceStateChangedEvent>(OnAnomalyStateChanged);

            // Player sanity tier change → terror contribution
            EventBus.Subscribe<SanityChangedEvent>(OnSanityChanged);

            // Floor change → difficulty scaling
            EventBus.Subscribe<FloorChangedEvent>(OnFloorChanged);
        }

        private void OnEntityNearPlayer(EntityNearPlayerEvent evt)
        {
            if (_runManager.Phase != RunPhase.Playing) return;

            // Entity proximity → terror contribution
            float terrorContribution = 0f;
            if (evt.IsAttack)
                terrorContribution = 40f;
            else if (evt.Distance < 5f)
                terrorContribution = 20f;
            else if (evt.Distance < 15f)
                terrorContribution = 10f;

            if (terrorContribution > 0f)
                _terrorDirector.SetContribution(TerrorSource.Entity, terrorContribution);

            // Entity proximity → sanity drain (scaled by difficulty)
            if (evt.Distance < 10f)
            {
                float multiplier = _difficultyManager.GetSanityDrainMultiplier();
                _sanitySystem.OnEntityProximity(multiplier);
            }
        }

        private void OnAnomalyStateChanged(AnomalyInstanceStateChangedEvent evt)
        {
            if (_runManager.Phase != RunPhase.Playing) return;

            // Active anomaly → terror contribution
            if (evt.NewState == AnomalyInstanceState.Active)
                _terrorDirector.SetContribution(TerrorSource.Anomaly, 25f);
            else if (evt.NewState == AnomalyInstanceState.Resolved)
                _terrorDirector.ClearContribution(TerrorSource.Anomaly);
        }

        private void OnSanityChanged(SanityChangedEvent evt)
        {
            if (_runManager.Phase != RunPhase.Playing) return;

            // Low sanity → additional terror
            if (evt.NewSanity < 30f)
                _terrorDirector.SetContribution(TerrorSource.Sanity, 15f);
            else if (evt.NewSanity >= 40f)
                _terrorDirector.ClearContribution(TerrorSource.Sanity);
        }

        private void OnFloorChanged(FloorChangedEvent evt)
        {
            if (_runManager.Phase != RunPhase.Playing) return;

            _difficultyManager.SetFloor(evt.NewFloor);
        }
    }
}
