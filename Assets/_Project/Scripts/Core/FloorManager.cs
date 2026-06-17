// ============================================================================
// FloorManager.cs — Last Metro Core
// ============================================================================
// Manages floor progression within a run. Generates floor configs,
// tracks current floor state, handles floor transitions, and publishes
// floor lifecycle events.
//
// Lifecycle:
//   Initialize(config) → GetCurrentFloor() → CompleteFloor()
//   → AdvanceFloor() → ... → IsRunComplete() → GetRunResult()
//
// Dependencies:
//   - RunConfig: defines floor count, types, intervals
//   - DifficultyManager: queried for per-floor difficulty
//   - EventBus: publishes floor events
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Foundation;
using UnityEngine;

namespace LastMetro.Core
{
    /// <summary>
    /// Event published when a floor transition begins.
    /// </summary>
    public readonly struct FloorTransitionStartedEvent
    {
        public readonly int FromFloor;
        public readonly int ToFloor;
        public readonly FloorType FromType;
        public readonly FloorType ToType;

        public FloorTransitionStartedEvent(int fromFloor, int toFloor,
            FloorType fromType, FloorType toType)
        {
            FromFloor = fromFloor;
            ToFloor = toFloor;
            FromType = fromType;
            ToType = toType;
        }
    }

    /// <summary>
    /// Event published when a floor transition completes.
    /// </summary>
    public readonly struct FloorTransitionCompletedEvent
    {
        public readonly int FloorIndex;
        public readonly FloorType FloorType;
        public readonly bool IsCheckpoint;

        public FloorTransitionCompletedEvent(int floorIndex, FloorType floorType,
            bool isCheckpoint)
        {
            FloorIndex = floorIndex;
            FloorType = floorType;
            IsCheckpoint = isCheckpoint;
        }
    }

    /// <summary>
    /// Event published when floor objective status changes.
    /// </summary>
    public readonly struct FloorObjectiveChangedEvent
    {
        public readonly int FloorIndex;
        public readonly string Objective;
        public readonly bool IsCompleted;

        public FloorObjectiveChangedEvent(int floorIndex, string objective,
            bool isCompleted)
        {
            FloorIndex = floorIndex;
            Objective = objective;
            IsCompleted = isCompleted;
        }
    }

    /// <summary>
    /// State of a single floor during the run.
    /// </summary>
    public class FloorState
    {
        public int Index;
        public FloorType Type;
        public bool IsCheckpoint;
        public string Objective;
        public bool ObjectiveCompleted;
        public float TimeSpent;
        public int AnomaliesFound;
        public int PuzzlesSolved;
        public bool IsVisited;

        public FloorState(FloorConfig config)
        {
            Index = config.FloorIndex;
            Type = config.Type;
            IsCheckpoint = config.IsCheckpoint;
            Objective = config.Objective;
            ObjectiveCompleted = false;
            TimeSpent = 0f;
            AnomaliesFound = 0;
            PuzzlesSolved = 0;
            IsVisited = false;
        }
    }

    /// <summary>
    /// Result of a completed run.
    /// </summary>
    public enum RunResult
    {
        InProgress,     // 进行中
        Completed,      // 全部楼层完成
        Failed,         // 失败 (全员死亡/理智归零)
        Abandoned       // 放弃 (主动退出)
    }

    /// <summary>
    /// Manages floor progression within a run.
    /// </summary>
    public class FloorManager
    {
        private RunConfig _config;
        private List<FloorConfig> _floorConfigs;
        private Dictionary<int, FloorState> _floorStates;
        private int _currentFloorIndex;
        private RunResult _result;
        private float _currentFloorStartTime;
        private bool _initialized;

        // Injected dependencies
        private readonly Func<float> _getTime;

        public FloorManager() : this(() => Time.time) { }

        public FloorManager(Func<float> getTime)
        {
            _getTime = getTime ?? (() => Time.time);
            _floorConfigs = new List<FloorConfig>();
            _floorStates = new Dictionary<int, FloorState>();
            _result = RunResult.InProgress;
        }

        // ── Properties ───────────────────────────────────────────────

        /// <summary>Current floor index (0-based).</summary>
        public int CurrentFloor => _currentFloorIndex;

        /// <summary>Total configured floors.</summary>
        public int TotalFloors => _floorConfigs.Count;

        /// <summary>Current floor config (null if not initialized).</summary>
        public FloorConfig CurrentFloorConfig =>
            _initialized && _currentFloorIndex < _floorConfigs.Count
                ? _floorConfigs[_currentFloorIndex]
                : null;

        /// <summary>Current floor state (null if not initialized).</summary>
        public FloorState CurrentFloorState =>
            _initialized ? GetFloorState(_currentFloorIndex) : null;

        /// <summary>Run result (InProgress until run ends).</summary>
        public RunResult Result => _result;

        /// <summary>Whether the manager has been initialized.</summary>
        public bool IsInitialized => _initialized;

        /// <summary>Whether the run has more floors to play.</summary>
        public bool HasNextFloor => _initialized &&
            (_config.InfiniteMode || _currentFloorIndex + 1 < _floorConfigs.Count);

        /// <summary>Whether current floor is a checkpoint.</summary>
        public bool IsCheckpoint =>
            CurrentFloorConfig?.IsCheckpoint ?? false;

        // ── Initialization ───────────────────────────────────────────

        /// <summary>
        /// Initialize with a run config. Generates floor progression.
        /// </summary>
        public void Initialize(RunConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (!config.IsValid())
                throw new ArgumentException("RunConfig 无效");

            _config = config;
            _floorConfigs.Clear();
            _floorStates.Clear();
            _currentFloorIndex = 0;
            _result = RunResult.InProgress;

            GenerateFloors(config);

            // Create state for first floor
            var firstConfig = _floorConfigs[0];
            _floorStates[0] = new FloorState(firstConfig);
            _floorStates[0].IsVisited = true;
            _currentFloorStartTime = _getTime();

            _initialized = true;

            EventBus.Publish(new FloorTransitionCompletedEvent(
                0, firstConfig.Type, firstConfig.IsCheckpoint));
        }

        /// <summary>
        /// Initialize with custom floor configs (for testing or scripted runs).
        /// </summary>
        public void Initialize(List<FloorConfig> customFloors, RunConfig config = null)
        {
            if (customFloors == null || customFloors.Count == 0)
                throw new ArgumentException("楼层配置列表不能为空");

            _config = config ?? RunConfig.CreateStandard();
            _floorConfigs = new List<FloorConfig>(customFloors);
            _floorStates.Clear();
            _currentFloorIndex = 0;
            _result = RunResult.InProgress;

            // Create states for all floors
            for (int i = 0; i < _floorConfigs.Count; i++)
            {
                _floorStates[i] = new FloorState(_floorConfigs[i]);
            }

            // Mark first floor as visited
            _floorStates[0].IsVisited = true;
            _currentFloorStartTime = _getTime();

            _initialized = true;

            EventBus.Publish(new FloorTransitionCompletedEvent(
                0, _floorConfigs[0].Type, _floorConfigs[0].IsCheckpoint));
        }

        // ── Floor progression ────────────────────────────────────────

        /// <summary>
        /// Complete the current floor and advance to the next.
        /// Returns false if the run is over (all floors done).
        /// </summary>
        public bool CompleteFloor()
        {
            if (!_initialized) return false;
            if (_result != RunResult.InProgress) return false;

            // Record time spent on current floor
            var state = CurrentFloorState;
            if (state != null)
            {
                state.TimeSpent = _getTime() - _currentFloorStartTime;
            }

            // Check if we have more floors
            if (!HasNextFloor)
            {
                _result = RunResult.Completed;
                return false;
            }

            // Advance to next floor
            int oldFloor = _currentFloorIndex;
            _currentFloorIndex++;

            // Generate next floor config if infinite mode
            if (_config.InfiniteMode && _currentFloorIndex >= _floorConfigs.Count)
            {
                var nextConfig = GenerateFloorConfig(_currentFloorIndex, _config);
                _floorConfigs.Add(nextConfig);
            }

            // Create state for new floor
            var newConfig = _floorConfigs[_currentFloorIndex];
            _floorStates[_currentFloorIndex] = new FloorState(newConfig);
            _floorStates[_currentFloorIndex].IsVisited = true;
            _currentFloorStartTime = _getTime();

            // Publish events
            EventBus.Publish(new FloorTransitionStartedEvent(
                oldFloor, _currentFloorIndex,
                _floorConfigs[oldFloor].Type, newConfig.Type));

            EventBus.Publish(new FloorChangedEvent(oldFloor, _currentFloorIndex));

            EventBus.Publish(new FloorTransitionCompletedEvent(
                _currentFloorIndex, newConfig.Type, newConfig.IsCheckpoint));

            return true;
        }

        /// <summary>
        /// Fail the run (all players died or sanity reached zero).
        /// </summary>
        public void FailRun()
        {
            if (!_initialized || _result != RunResult.InProgress) return;

            // Record time on current floor
            var state = CurrentFloorState;
            if (state != null)
            {
                state.TimeSpent = _getTime() - _currentFloorStartTime;
            }

            _result = RunResult.Failed;
        }

        /// <summary>
        /// Abandon the run (player quit).
        /// </summary>
        public void AbandonRun()
        {
            if (!_initialized || _result != RunResult.InProgress) return;

            var state = CurrentFloorState;
            if (state != null)
            {
                state.TimeSpent = _getTime() - _currentFloorStartTime;
            }

            _result = RunResult.Abandoned;
        }

        // ── Floor state queries ──────────────────────────────────────

        /// <summary>
        /// Get the state for a specific floor.
        /// </summary>
        public FloorState GetFloorState(int floorIndex)
        {
            return _floorStates.TryGetValue(floorIndex, out var state) ? state : null;
        }

        /// <summary>
        /// Get the config for a specific floor.
        /// </summary>
        public FloorConfig GetFloorConfig(int floorIndex)
        {
            if (floorIndex < 0 || floorIndex >= _floorConfigs.Count) return null;
            return _floorConfigs[floorIndex];
        }

        /// <summary>
        /// Mark the current floor's objective as completed.
        /// </summary>
        public bool CompleteObjective()
        {
            if (!_initialized) return false;

            var state = CurrentFloorState;
            if (state == null || state.ObjectiveCompleted) return false;

            state.ObjectiveCompleted = true;

            EventBus.Publish(new FloorObjectiveChangedEvent(
                _currentFloorIndex, state.Objective, true));

            return true;
        }

        /// <summary>
        /// Record anomaly found on current floor.
        /// </summary>
        public void RecordAnomalyFound()
        {
            var state = CurrentFloorState;
            if (state != null) state.AnomaliesFound++;
        }

        /// <summary>
        /// Record puzzle solved on current floor.
        /// </summary>
        public void RecordPuzzleSolved()
        {
            var state = CurrentFloorState;
            if (state != null) state.PuzzlesSolved++;
        }

        /// <summary>
        /// Get current floor elapsed time.
        /// </summary>
        public float GetCurrentFloorElapsedTime()
        {
            if (!_initialized) return 0f;
            return _getTime() - _currentFloorStartTime;
        }

        /// <summary>
        /// Get total elapsed time across all visited floors.
        /// </summary>
        public float GetTotalElapsedTime()
        {
            float total = 0f;
            foreach (var state in _floorStates.Values)
            {
                total += state.TimeSpent;
            }
            // Add current floor's time
            total += GetCurrentFloorElapsedTime();
            return total;
        }

        /// <summary>
        /// Get count of visited floors.
        /// </summary>
        public int GetVisitedFloorCount()
        {
            int count = 0;
            foreach (var state in _floorStates.Values)
            {
                if (state.IsVisited) count++;
            }
            return count;
        }

        // ── Progress queries ─────────────────────────────────────────

        /// <summary>
        /// Get progress as a 0-1 value (current floor / total floors).
        /// Returns 0 for infinite mode.
        /// </summary>
        public float GetProgress()
        {
            if (!_initialized || _config.InfiniteMode) return 0f;
            return (float)_currentFloorIndex / Mathf.Max(1, _floorConfigs.Count);
        }

        /// <summary>
        /// Get a summary of the run so far.
        /// </summary>
        public string GetRunSummary()
        {
            if (!_initialized) return "未初始化";

            int totalAnomalies = 0, totalPuzzles = 0;
            foreach (var state in _floorStates.Values)
            {
                totalAnomalies += state.AnomaliesFound;
                totalPuzzles += state.PuzzlesSolved;
            }

            return $"楼层:{_currentFloorIndex + 1}/{_floorConfigs.Count} " +
                   $"异常:{totalAnomalies} 谜题:{totalPuzzles} " +
                   $"时间:{GetTotalElapsedTime():F1}s 结果:{_result}";
        }

        // ── Floor generation ─────────────────────────────────────────

        private void GenerateFloors(RunConfig config)
        {
            int maxFloors = config.GetEffectiveMaxFloors();

            for (int i = 0; i < maxFloors; i++)
            {
                var floorConfig = GenerateFloorConfig(i, config);
                _floorConfigs.Add(floorConfig);
                _floorStates[i] = new FloorState(floorConfig);
            }
        }

        /// <summary>
        /// Generate a single floor config based on index and run config.
        /// </summary>
        private static FloorConfig GenerateFloorConfig(int index, RunConfig config)
        {
            // Last floor is always boss type (if not infinite)
            if (!config.InfiniteMode && index == config.MaxFloors - 1)
            {
                return FloorConfig.CreateBoss(index);
            }

            // Safe floor at intervals
            if (index > 0 && index % config.SafeFloorInterval == 0)
            {
                return FloorConfig.CreateSafe(index);
            }

            // Anomaly floor based on chance
            if (UnityEngine.Random.value < config.AnomalyFloorChance)
            {
                return FloorConfig.CreateAnomaly(index);
            }

            // Default: normal floor
            return FloorConfig.CreateNormal(index);
        }

        // ── Reset ────────────────────────────────────────────────────

        /// <summary>
        /// Reset to uninitialized state.
        /// </summary>
        public void Reset()
        {
            _floorConfigs.Clear();
            _floorStates.Clear();
            _currentFloorIndex = 0;
            _result = RunResult.InProgress;
            _initialized = false;
        }
    }
}
