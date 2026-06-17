// ============================================================================
// RunSession.cs — Last Metro Core
// ============================================================================
// Complete run session orchestrator. Ties together RunManager, FloorManager,
// FloorTransitionController, DifficultyManager, and RunResultExporter.
//
// This is the high-level API for starting, playing, and ending a run.
// GameFlowManager handles event routing; RunSession handles lifecycle.
//
// Usage:
//   var session = new RunSession(runManager, floorManager, ...);
//   session.StartRun(config);
//   // ... gameplay ...
//   session.CompleteFloor();
//   // ... or ...
//   session.FailRun();
//   var summary = session.EndRun();
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Foundation;
using UnityEngine;

namespace LastMetro.Core
{
    /// <summary>
    /// Event published when a run session starts.
    /// </summary>
    public readonly struct RunSessionStartedEvent
    {
        public readonly int MaxFloors;
        public readonly bool InfiniteMode;
        public readonly float StartingSanity;

        public RunSessionStartedEvent(int maxFloors, bool infiniteMode,
            float startingSanity)
        {
            MaxFloors = maxFloors;
            InfiniteMode = infiniteMode;
            StartingSanity = startingSanity;
        }
    }

    /// <summary>
    /// Event published when a run session ends.
    /// </summary>
    public readonly struct RunSessionEndedEvent
    {
        public readonly RunResult Result;
        public readonly int FinalFloor;
        public readonly int Score;
        public readonly float TotalTime;

        public RunSessionEndedEvent(RunResult result, int finalFloor,
            int score, float totalTime)
        {
            Result = result;
            FinalFloor = finalFloor;
            Score = score;
            TotalTime = totalTime;
        }
    }

    /// <summary>
    /// Complete run session state.
    /// </summary>
    public enum RunSessionState
    {
        Idle,           // 空闲 — 等待开始
        Active,         // 活跃 — 游戏进行中
        Transitioning,  // 过渡中 — 楼层切换
        Ending,         // 结束中 — 计算结果
        Ended           // 已结束 — 可获取结果
    }

    /// <summary>
    /// Orchestrates a complete run session.
    /// </summary>
    public class RunSession
    {
        private readonly RunManager _runManager;
        private readonly FloorManager _floorManager;
        private readonly FloorTransitionController _transitionController;
        private readonly DifficultyManager _difficultyManager;
        private readonly SanitySystem _sanitySystem;

        private RunSessionState _state = RunSessionState.Idle;
        private RunConfig _config;
        private RunResult _finalResult;
        private SummaryData _summary;

        public RunSession(
            RunManager runManager,
            FloorManager floorManager,
            FloorTransitionController transitionController,
            DifficultyManager difficultyManager,
            SanitySystem sanitySystem)
        {
            _runManager = runManager ?? throw new ArgumentNullException(nameof(runManager));
            _floorManager = floorManager ?? throw new ArgumentNullException(nameof(floorManager));
            _transitionController = transitionController ?? throw new ArgumentNullException(nameof(transitionController));
            _difficultyManager = difficultyManager ?? throw new ArgumentNullException(nameof(difficultyManager));
            _sanitySystem = sanitySystem ?? throw new ArgumentNullException(nameof(sanitySystem));
        }

        // ── Properties ───────────────────────────────────────────────

        /// <summary>Current session state.</summary>
        public RunSessionState State => _state;

        /// <summary>Run configuration for this session.</summary>
        public RunConfig Config => _config;

        /// <summary>Current floor index.</summary>
        public int CurrentFloor => _floorManager.CurrentFloor;

        /// <summary>Total floors configured.</summary>
        public int TotalFloors => _floorManager.TotalFloors;

        /// <summary>Whether the session is active.</summary>
        public bool IsActive => _state == RunSessionState.Active;

        /// <summary>Whether a floor transition is in progress.</summary>
        public bool IsTransitioning => _state == RunSessionState.Transitioning;

        /// <summary>Final result (only valid when State == Ended).</summary>
        public RunResult FinalResult => _finalResult;

        /// <summary>Summary data (only valid when State == Ended).</summary>
        public SummaryData Summary => _summary;

        // ── Lifecycle ────────────────────────────────────────────────

        /// <summary>
        /// Start a new run session with the given config.
        /// </summary>
        public bool StartRun(RunConfig config)
        {
            if (_state != RunSessionState.Idle && _state != RunSessionState.Ended)
                return false;

            if (config == null || !config.IsValid())
                return false;

            _config = config;
            _summary = null;
            _finalResult = RunResult.InProgress;

            // Initialize floor manager
            _floorManager.Initialize(config);

            // Set starting sanity
            _sanitySystem.SetSanity(config.StartingSanity);

            // Set initial difficulty
            _difficultyManager.SetFloor(0);

            // Start the run in RunManager
            if (!_runManager.StartRun())
                return false;

            _state = RunSessionState.Active;

            EventBus.Publish(new RunSessionStartedEvent(
                config.GetEffectiveMaxFloors(),
                config.InfiniteMode,
                config.StartingSanity));

            return true;
        }

        /// <summary>
        /// Complete the current floor. If more floors remain, starts
        /// transition to next floor. If this was the last floor, ends the run.
        /// </summary>
        public bool CompleteFloor()
        {
            if (_state != RunSessionState.Active) return false;
            if (_runManager.Phase != RunPhase.Playing) return false;

            // Mark floor objective as complete
            _floorManager.CompleteObjective();

            // Record floor stats in RunManager
            var floorState = _floorManager.CurrentFloorState;
            if (floorState != null)
            {
                for (int i = 0; i < floorState.AnomaliesFound; i++)
                    _runManager.RecordAnomalyDetected();
                for (int i = 0; i < floorState.PuzzlesSolved; i++)
                    _runManager.RecordPuzzleSolved();
            }

            // Check if more floors remain BEFORE advancing
            bool hasMoreFloors = _floorManager.HasNextFloor;

            // Tell RunManager the floor is complete
            _runManager.CompleteFloor();

            if (hasMoreFloors)
            {
                // Target floor is the next one
                int targetFloor = _floorManager.CurrentFloor + 1;

                // Advance floor manager to next floor
                _floorManager.CompleteFloor();

                // Advance RunManager to Loading state for next floor
                _runManager.AdvanceFloor();

                // Start floor transition
                _state = RunSessionState.Transitioning;
                _transitionController.BeginTransition(targetFloor);
            }
            else
            {
                // Record time on final floor
                _floorManager.CompleteFloor();

                // All floors completed — end the run
                _finalResult = RunResult.Completed;
                EndSession();
            }

            return true;
        }

        /// <summary>
        /// Fail the run (player death, sanity zero, etc.).
        /// </summary>
        public bool FailRun()
        {
            if (_state != RunSessionState.Active) return false;
            if (_runManager.Phase != RunPhase.Playing) return false;

            _floorManager.FailRun();
            _runManager.FailRun();
            _finalResult = RunResult.Failed;

            EndSession();
            return true;
        }

        /// <summary>
        /// Abandon the run (player quit).
        /// </summary>
        public bool AbandonRun()
        {
            if (_state != RunSessionState.Active &&
                _state != RunSessionState.Transitioning)
                return false;

            _floorManager.AbandonRun();
            _finalResult = RunResult.Abandoned;

            // If we were transitioning, cancel it
            if (_state == RunSessionState.Transitioning)
            {
                _transitionController.Cancel();
            }

            // End run in RunManager if playing
            if (_runManager.Phase == RunPhase.Playing)
            {
                _runManager.FailRun();
            }

            EndSession();
            return true;
        }

        // ── Tick ─────────────────────────────────────────────────────

        /// <summary>
        /// Update the session. Call from Update() when active or transitioning.
        /// </summary>
        public void Tick()
        {
            if (_state == RunSessionState.Active)
            {
                _runManager.UpdateTime();
            }
            else if (_state == RunSessionState.Transitioning)
            {
                bool complete = _transitionController.Tick();
                if (complete)
                {
                    OnTransitionComplete();
                }
            }
        }

        // ── Floor state updates ──────────────────────────────────────

        /// <summary>
        /// Record an anomaly found on the current floor.
        /// </summary>
        public void RecordAnomalyFound()
        {
            if (_state != RunSessionState.Active) return;
            _floorManager.RecordAnomalyFound();
            _runManager.RecordAnomalyDetected();
        }

        /// <summary>
        /// Record an anomaly resolved on the current floor.
        /// </summary>
        public void RecordAnomalyResolved(int scoreValue = 100)
        {
            if (_state != RunSessionState.Active) return;
            _runManager.RecordAnomalyResolved(scoreValue);
        }

        /// <summary>
        /// Record a puzzle solved on the current floor.
        /// </summary>
        public void RecordPuzzleSolved(int scoreValue = 200)
        {
            if (_state != RunSessionState.Active) return;
            _floorManager.RecordPuzzleSolved();
            _runManager.RecordPuzzleSolved(scoreValue);
        }

        /// <summary>
        /// Record a player death.
        /// </summary>
        public void RecordPlayerDeath()
        {
            if (_state != RunSessionState.Active) return;
            _runManager.RecordPlayerDeath();
        }

        /// <summary>
        /// Record entity avoided.
        /// </summary>
        public void RecordEntityAvoided(int scoreValue = 50)
        {
            if (_state != RunSessionState.Active) return;
            _runManager.RecordEntityAvoided(scoreValue);
        }

        /// <summary>
        /// Add score.
        /// </summary>
        public void AddScore(int amount, string reason)
        {
            if (_state != RunSessionState.Active) return;
            _runManager.AddScore(amount, reason);
        }

        // ── Query ────────────────────────────────────────────────────

        /// <summary>
        /// Get a progress summary string.
        /// </summary>
        public string GetProgressSummary()
        {
            return _state switch
            {
                RunSessionState.Idle => "等待开始",
                RunSessionState.Active => _floorManager.GetRunSummary(),
                RunSessionState.Transitioning => $"过渡中 → 楼层{_floorManager.CurrentFloor + 1}",
                RunSessionState.Ending => "结算中",
                RunSessionState.Ended => $"已结束: {_finalResult}",
                _ => "未知"
            };
        }

        /// <summary>
        /// Get the floor manager for direct queries.
        /// </summary>
        public FloorManager GetFloorManager() => _floorManager;

        /// <summary>
        /// Get the run manager for direct queries.
        /// </summary>
        public RunManager GetRunManager() => _runManager;

        // ── Internals ────────────────────────────────────────────────

        private void OnTransitionComplete()
        {
            // Floor manager already advanced during BeginTransition → CompleteFloor
            // Update difficulty for new floor
            _difficultyManager.SetFloor(_floorManager.CurrentFloor);

            // Tell RunManager to begin playing on new floor
            _runManager.BeginPlaying();

            _state = RunSessionState.Active;
        }

        private void EndSession()
        {
            _state = RunSessionState.Ending;

            // Update run time
            _runManager.UpdateTime();

            // Generate summary if we have a sanity system
            if (_sanitySystem != null)
            {
                var exporter = new RunResultExporter(_runManager, _sanitySystem);
                _summary = exporter.GenerateSummary();
            }

            EventBus.Publish(new RunSessionEndedEvent(
                _finalResult,
                _floorManager.CurrentFloor,
                _runManager.Data.Score,
                _runManager.Data.ElapsedTime));

            _state = RunSessionState.Ended;
        }

        // ── Reset ────────────────────────────────────────────────────

        /// <summary>
        /// Reset session to idle state.
        /// </summary>
        public void Reset()
        {
            _floorManager.Reset();
            _transitionController.Reset();
            _runManager.ResetToLobby();
            _config = null;
            _summary = null;
            _finalResult = RunResult.InProgress;
            _state = RunSessionState.Idle;
        }
    }
}
