// ============================================================================
// RunManager.cs — Last Metro Core
// ============================================================================
// Manages a single run lifecycle: Lobby → Loading → Playing → Completed/Failed
// → Summary. Tracks run-level data (floor, time, score) and publishes events.
// ============================================================================

using System.Collections.Generic;
using LastMetro.Events;
using LastMetro.Foundation;
using UnityEngine;

namespace LastMetro.Core
{
    /// <summary>
    /// Run-specific states (more granular than global GameState).
    /// </summary>
    public enum RunPhase
    {
        Lobby,      // 准备阶段 — 等待玩家、选择配置
        Loading,    // 加载阶段 — 生成站台、加载资源
        Playing,    // 游戏阶段 — 活跃游戏
        Completed,  // 完成 — 成功逃离当前站台
        Failed,     // 失败 — 全员死亡或理智归零
        Summary     // 结算 — 显示统计、奖励
    }

    /// <summary>
    /// Data tracked during a single run.
    /// </summary>
    [System.Serializable]
    public class RunData
    {
        public int FloorIndex;          // 当前楼层（0-based）
        public float ElapsedTime;       // 经过时间（秒）
        public int AnomaliesDetected;   // 发现的异常数
        public int AnomaliesResolved;   // 解决的异常数
        public int PuzzlesSolved;       // 解决的谜题数
        public int EntitiesAvoided;     // 躲避的实体次数
        public int PlayerDeaths;        // 玩家死亡次数
        public int SanityEventsTriggered; // 理智事件触发次数
        public int Score;               // 总分

        public void Reset()
        {
            FloorIndex = 0;
            ElapsedTime = 0f;
            AnomaliesDetected = 0;
            AnomaliesResolved = 0;
            PuzzlesSolved = 0;
            EntitiesAvoided = 0;
            PlayerDeaths = 0;
            SanityEventsTriggered = 0;
            Score = 0;
        }

        public override string ToString()
        {
            return $"RunData Floor:{FloorIndex} Time:{ElapsedTime:F1}s " +
                   $"Anomaly:{AnomaliesDetected}/{AnomaliesResolved} " +
                   $"Puzzles:{PuzzlesSolved} Score:{Score}";
        }
    }

    // ====================================================================
    // Events
    // ====================================================================

    public readonly struct RunPhaseChangedEvent
    {
        public readonly RunPhase OldPhase;
        public readonly RunPhase NewPhase;
        public readonly int FloorIndex;

        public RunPhaseChangedEvent(RunPhase oldPhase, RunPhase newPhase, int floorIndex)
        {
            OldPhase = oldPhase;
            NewPhase = newPhase;
            FloorIndex = floorIndex;
        }
    }

    public readonly struct RunScoreChangedEvent
    {
        public readonly int OldScore;
        public readonly int NewScore;
        public readonly string Reason;

        public RunScoreChangedEvent(int oldScore, int newScore, string reason)
        {
            OldScore = oldScore;
            NewScore = newScore;
            Reason = reason;
        }
    }

    public readonly struct FloorChangedEvent
    {
        public readonly int OldFloor;
        public readonly int NewFloor;

        public FloorChangedEvent(int oldFloor, int newFloor)
        {
            OldFloor = oldFloor;
            NewFloor = newFloor;
        }
    }

    // ====================================================================
    // RunManager
    // ====================================================================

    /// <summary>
    /// Manages a single run's lifecycle and data tracking.
    /// </summary>
    public class RunManager
    {
        private RunPhase _phase = RunPhase.Lobby;
        private readonly RunData _data = new();
        private float _runStartTime;

        // Injected time source for testability
        private readonly System.Func<float> _getTime;

        public RunManager() : this(() => Time.time) { }

        public RunManager(System.Func<float> getTime)
        {
            _getTime = getTime;
        }

        // ----------------------------------------------------------------
        // State
        // ----------------------------------------------------------------

        /// <summary>Current run phase.</summary>
        public RunPhase Phase => _phase;

        /// <summary>Run data snapshot (read-only access).</summary>
        public RunData Data => _data;

        /// <summary>Is the run in an active gameplay phase?</summary>
        public bool IsActive => _phase == RunPhase.Playing;

        // ----------------------------------------------------------------
        // Lifecycle
        // ----------------------------------------------------------------

        /// <summary>
        /// Starts a new run. Transitions from Lobby → Loading.
        /// Resets all run data.
        /// </summary>
        public bool StartRun()
        {
            if (_phase != RunPhase.Lobby)
                return false;

            _data.Reset();
            TransitionTo(RunPhase.Loading);
            return true;
        }

        /// <summary>
        /// Signals that loading is complete. Transitions Loading → Playing.
        /// </summary>
        public bool BeginPlaying()
        {
            if (_phase != RunPhase.Loading)
                return false;

            _runStartTime = _getTime();
            TransitionTo(RunPhase.Playing);
            return true;
        }

        /// <summary>
        /// Completes the current floor. Transitions Playing → Completed.
        /// </summary>
        public bool CompleteFloor()
        {
            if (_phase != RunPhase.Playing)
                return false;

            TransitionTo(RunPhase.Completed);
            return true;
        }

        /// <summary>
        /// Advances to the next floor. Transitions Completed → Loading.
        /// </summary>
        public bool AdvanceFloor()
        {
            if (_phase != RunPhase.Completed)
                return false;

            int oldFloor = _data.FloorIndex;
            _data.FloorIndex++;

            EventBus.Publish(new FloorChangedEvent(oldFloor, _data.FloorIndex));
            TransitionTo(RunPhase.Loading);
            return true;
        }

        /// <summary>
        /// Fails the run. Transitions Playing → Failed.
        /// </summary>
        public bool FailRun()
        {
            if (_phase != RunPhase.Playing)
                return false;

            TransitionTo(RunPhase.Failed);
            return true;
        }

        /// <summary>
        /// Shows the summary screen. Transitions Completed/Failed → Summary.
        /// </summary>
        public bool ShowSummary()
        {
            if (_phase != RunPhase.Completed && _phase != RunPhase.Failed)
                return false;

            TransitionTo(RunPhase.Summary);
            return true;
        }

        /// <summary>
        /// Returns to lobby. Transitions Summary → Lobby.
        /// </summary>
        public bool ReturnToLobby()
        {
            if (_phase != RunPhase.Summary)
                return false;

            TransitionTo(RunPhase.Lobby);
            return true;
        }

        /// <summary>
        /// Force-reset to lobby from any state. Used by RunSession.Reset().
        /// </summary>
        public void ResetToLobby()
        {
            if (_phase != RunPhase.Lobby)
            {
                TransitionTo(RunPhase.Lobby);
            }
            _data.Reset();
        }

        // ----------------------------------------------------------------
        // Data tracking (only during Playing phase)
        // ----------------------------------------------------------------

        /// <summary>
        /// Awards score and publishes event.
        /// </summary>
        public void AddScore(int amount, string reason)
        {
            if (_phase != RunPhase.Playing || amount <= 0) return;

            int oldScore = _data.Score;
            _data.Score += amount;
            EventBus.Publish(new RunScoreChangedEvent(oldScore, _data.Score, reason));
        }

        /// <summary>
        /// Records an anomaly detection.
        /// </summary>
        public void RecordAnomalyDetected()
        {
            if (_phase != RunPhase.Playing) return;
            _data.AnomaliesDetected++;
        }

        /// <summary>
        /// Records an anomaly resolution.
        /// </summary>
        public void RecordAnomalyResolved(int scoreValue = 100)
        {
            if (_phase != RunPhase.Playing) return;
            _data.AnomaliesResolved++;
            AddScore(scoreValue, "anomaly_resolved");
        }

        /// <summary>
        /// Records a puzzle solve.
        /// </summary>
        public void RecordPuzzleSolved(int scoreValue = 200)
        {
            if (_phase != RunPhase.Playing) return;
            _data.PuzzlesSolved++;
            AddScore(scoreValue, "puzzle_solved");
        }

        /// <summary>
        /// Records a player death.
        /// </summary>
        public void RecordPlayerDeath()
        {
            if (_phase != RunPhase.Playing) return;
            _data.PlayerDeaths++;
        }

        /// <summary>
        /// Records an entity avoidance.
        /// </summary>
        public void RecordEntityAvoided(int scoreValue = 50)
        {
            if (_phase != RunPhase.Playing) return;
            _data.EntitiesAvoided++;
            AddScore(scoreValue, "entity_avoided");
        }

        /// <summary>
        /// Records a sanity event trigger.
        /// </summary>
        public void RecordSanityEvent()
        {
            if (_phase != RunPhase.Playing) return;
            _data.SanityEventsTriggered++;
        }

        /// <summary>
        /// Updates elapsed time. Call from game loop.
        /// </summary>
        public void UpdateTime()
        {
            if (_phase != RunPhase.Playing) return;
            _data.ElapsedTime = _getTime() - _runStartTime;
        }

        // ----------------------------------------------------------------
        // Internals
        // ----------------------------------------------------------------

        private void TransitionTo(RunPhase newPhase)
        {
            var oldPhase = _phase;
            _phase = newPhase;
            EventBus.Publish(new RunPhaseChangedEvent(oldPhase, newPhase, _data.FloorIndex));
        }
    }
}
