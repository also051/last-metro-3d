// ============================================================================
// MenuController.cs — Last Metro UI System
// ============================================================================
// Menu logic — handles main menu, pause menu, and summary menu actions.
// Publishes events for the game systems to respond to.
// ============================================================================

using System.Collections.Generic;
using LastMetro.Events;
using LastMetro.Foundation;
using UnityEngine;

namespace LastMetro.UI
{
    /// <summary>
    /// Menu action types.
    /// </summary>
    public enum MenuAction
    {
        StartGame,      // 开始游戏
        ContinueGame,   // 继续游戏
        JoinLobby,      // 加入大厅
        Settings,       // 设置
        ResumeGame,     // 继续（从暂停）
        RestartGame,    // 重新开始
        ReturnToMenu,   // 返回主菜单
        QuitGame,       // 退出游戏
        RetryFloor,     // 重试当前楼层
        NextFloor,      // 进入下一层
        ViewStats       // 查看统计
    }

    /// <summary>
    /// Event published when a menu action is selected.
    /// </summary>
    public readonly struct MenuActionEvent
    {
        public readonly MenuAction Action;
        public readonly string Source; // "main_menu", "pause", "summary"

        public MenuActionEvent(MenuAction action, string source)
        {
            Action = action;
            Source = source;
        }
    }

    /// <summary>
    /// Summary data shown at end of a run.
    /// </summary>
    [System.Serializable]
    public class SummaryData
    {
        public int FloorReached;
        public float TimeElapsed;
        public int Score;
        public int AnomaliesDetected;
        public int AnomaliesResolved;
        public int PuzzlesSolved;
        public int PlayerDeaths;
        public int EntitiesAvoided;
        public string Grade; // S/A/B/C/D

        public void Reset()
        {
            FloorReached = 0;
            TimeElapsed = 0f;
            Score = 0;
            AnomaliesDetected = 0;
            AnomaliesResolved = 0;
            PuzzlesSolved = 0;
            PlayerDeaths = 0;
            EntitiesAvoided = 0;
            Grade = "D";
        }
    }

    /// <summary>
    /// Event published when summary data is ready to display.
    /// </summary>
    public readonly struct SummaryReadyEvent
    {
        public readonly SummaryData Data;

        public SummaryReadyEvent(SummaryData data)
        {
            Data = data;
        }
    }

    /// <summary>
    /// Manages menu logic. Each menu type has its own action handler.
    /// </summary>
    public class MenuController
    {
        private readonly SummaryData _summaryData = new();

        public MenuController() { }

        // ----------------------------------------------------------------
        // Summary data
        // ----------------------------------------------------------------

        public SummaryData SummaryData => _summaryData;

        /// <summary>
        /// Populates summary data from run data. Calculates grade.
        /// </summary>
        public void SetSummaryData(int floor, float time, int score,
            int anomaliesDetected, int anomaliesResolved,
            int puzzlesSolved, int playerDeaths, int entitiesAvoided)
        {
            _summaryData.FloorReached = floor;
            _summaryData.TimeElapsed = time;
            _summaryData.Score = score;
            _summaryData.AnomaliesDetected = anomaliesDetected;
            _summaryData.AnomaliesResolved = anomaliesResolved;
            _summaryData.PuzzlesSolved = puzzlesSolved;
            _summaryData.PlayerDeaths = playerDeaths;
            _summaryData.EntitiesAvoided = entitiesAvoided;
            _summaryData.Grade = CalculateGrade(score, playerDeaths, floor);
        }

        // ----------------------------------------------------------------
        // Main menu actions
        // ----------------------------------------------------------------

        public void OnStartGame()
        {
            EventBus.Publish(new MenuActionEvent(MenuAction.StartGame, "main_menu"));
        }

        public void OnContinueGame()
        {
            EventBus.Publish(new MenuActionEvent(MenuAction.ContinueGame, "main_menu"));
        }

        public void OnJoinLobby()
        {
            EventBus.Publish(new MenuActionEvent(MenuAction.JoinLobby, "main_menu"));
        }

        public void OnOpenSettings()
        {
            EventBus.Publish(new MenuActionEvent(MenuAction.Settings, "main_menu"));
        }

        public void OnQuitGame()
        {
            EventBus.Publish(new MenuActionEvent(MenuAction.QuitGame, "main_menu"));
        }

        // ----------------------------------------------------------------
        // Pause menu actions
        // ----------------------------------------------------------------

        public void OnResumeGame()
        {
            EventBus.Publish(new MenuActionEvent(MenuAction.ResumeGame, "pause"));
        }

        public void OnRestartGame()
        {
            EventBus.Publish(new MenuActionEvent(MenuAction.RestartGame, "pause"));
        }

        public void OnReturnToMenu()
        {
            EventBus.Publish(new MenuActionEvent(MenuAction.ReturnToMenu, "pause"));
        }

        // ----------------------------------------------------------------
        // Summary menu actions
        // ----------------------------------------------------------------

        public void OnRetryFloor()
        {
            EventBus.Publish(new MenuActionEvent(MenuAction.RetryFloor, "summary"));
        }

        public void OnNextFloor()
        {
            EventBus.Publish(new MenuActionEvent(MenuAction.NextFloor, "summary"));
        }

        public void OnViewStats()
        {
            EventBus.Publish(new MenuActionEvent(MenuAction.ViewStats, "summary"));
        }

        /// <summary>
        /// Publishes the summary data for display.
        /// </summary>
        public void ShowSummary()
        {
            EventBus.Publish(new SummaryReadyEvent(_summaryData));
        }

        // ----------------------------------------------------------------
        // Grade calculation
        // ----------------------------------------------------------------

        private static string CalculateGrade(int score, int deaths, int floor)
        {
            // Base score threshold scales with floor
            float baseThreshold = 500f + floor * 200f;
            float ratio = score / Mathf.Max(1f, baseThreshold);

            // Death penalty
            float deathPenalty = deaths * 0.1f;
            float adjusted = ratio - deathPenalty;

            if (adjusted >= 1.0f) return "S";
            if (adjusted >= 0.8f) return "A";
            if (adjusted >= 0.6f) return "B";
            if (adjusted >= 0.4f) return "C";
            return "D";
        }

        private static float MathfMax(float a, float b) => a > b ? a : b;

        // ----------------------------------------------------------------
        // Validation
        // ----------------------------------------------------------------

        public List<string> ValidateSummaryData()
        {
            var issues = new List<string>();

            if (_summaryData.FloorReached < 0)
                issues.Add("楼层不能为负");

            if (_summaryData.Score < 0)
                issues.Add("分数不能为负");

            if (_summaryData.AnomaliesResolved > _summaryData.AnomaliesDetected)
                issues.Add("解决异常数不能超过发现数");

            return issues;
        }
    }
}
