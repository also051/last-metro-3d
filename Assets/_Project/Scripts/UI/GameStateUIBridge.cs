// ============================================================================
// GameStateUIBridge.cs — Last Metro UI System
// ============================================================================
// 游戏状态 UI 桥接器 — 监听游戏事件，更新 HUDController 和 UIManager。
// 连接 EventBus 事件到 HUDController/UIManager，实现游戏逻辑与 UI 的解耦。
//
// 架构：
//   EventBus (游戏事件) → GameStateUIBridge → HUDController (数据模型) → View (渲染)
//                        → UIManager (状态切换)
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Audio;
using LastMetro.Core;
using LastMetro.Events;
using LastMetro.Events.Audio;
using LastMetro.Events.Entity;
using LastMetro.Events.Lobby;
using LastMetro.Foundation;
using LastMetro.Player;
using LastMetro.Station;

namespace LastMetro.UI
{
    /// <summary>
    /// 游戏状态 UI 桥接器。
    /// 监听 EventBus 事件，更新 HUDController 和 UIManager。
    /// </summary>
    public class GameStateUIBridge
    {
        private readonly HUDController _hudController;
        private readonly UIManager _uiManager;

        private bool _initialized;

        public GameStateUIBridge(HUDController hudController, UIManager uiManager)
        {
            _hudController = hudController ?? throw new ArgumentNullException(nameof(hudController));
            _uiManager = uiManager ?? throw new ArgumentNullException(nameof(uiManager));
        }

        /// <summary>HUD 控制器。</summary>
        public HUDController HudController => _hudController;

        /// <summary>UI 管理器。</summary>
        public UIManager UIManager => _uiManager;

        // ----------------------------------------------------------------
        // 初始化 / 清理
        // ----------------------------------------------------------------

        /// <summary>
        /// 初始化：订阅所有游戏事件。
        /// </summary>
        public void Initialize()
        {
            if (_initialized) return;

            // RunManager events
            EventBus.Subscribe<RunPhaseChangedEvent>(OnRunPhaseChanged);
            EventBus.Subscribe<RunScoreChangedEvent>(OnScoreChanged);
            EventBus.Subscribe<FloorChangedEvent>(OnFloorChanged);

            // Player events
            EventBus.Subscribe<SanityChangedEvent>(OnSanityChanged);

            // Terror events
            EventBus.Subscribe<TerrorLevelChangedEvent>(OnTerrorLevelChanged);

            // Anomaly events
            EventBus.Subscribe<AnomalyInstanceStateChangedEvent>(OnAnomalyStateChanged);

            // Puzzle events
            EventBus.Subscribe<PuzzleStateChangedEvent>(OnPuzzleStateChanged);
            EventBus.Subscribe<PuzzleProgressEvent>(OnPuzzleProgress);

            // Entity events
            EventBus.Subscribe<EntityNearPlayerEvent>(OnEntityNearPlayer);

            _initialized = true;
        }

        /// <summary>
        /// 清理：重置状态。
        /// </summary>
        public void Cleanup()
        {
            _initialized = false;
        }

        // ----------------------------------------------------------------
        // RunManager event handlers
        // ----------------------------------------------------------------

        private void OnRunPhaseChanged(RunPhaseChangedEvent evt)
        {
            switch (evt.NewPhase)
            {
                case RunPhase.Lobby:
                    _uiManager.Clear(UIState.MainMenu);
                    break;
                case RunPhase.Loading:
                    _uiManager.Clear(UIState.Loading);
                    break;
                case RunPhase.Playing:
                    _uiManager.Clear(UIState.InGame);
                    _hudController.Reset();
                    break;
                case RunPhase.Completed:
                case RunPhase.Failed:
                    // Stay in-game until summary
                    break;
                case RunPhase.Summary:
                    _uiManager.Clear(UIState.Summary);
                    break;
            }
        }

        private void OnScoreChanged(RunScoreChangedEvent evt)
        {
            _hudController.SetScore(evt.NewScore);
        }

        private void OnFloorChanged(FloorChangedEvent evt)
        {
            _hudController.SetFloor(evt.NewFloor, $"B{evt.NewFloor + 1}");
        }

        // ----------------------------------------------------------------
        // Player event handlers
        // ----------------------------------------------------------------

        private void OnSanityChanged(SanityChangedEvent evt)
        {
            _hudController.SetSanity(evt.NewSanity, 100f, GetSanityTierName(evt.NewSanity));
        }

        // ----------------------------------------------------------------
        // Terror event handlers
        // ----------------------------------------------------------------

        private void OnTerrorLevelChanged(TerrorLevelChangedEvent evt)
        {
            // Terror affects HUD visuals (vignette, color grading)
            // The actual visual effects are handled by TerrorVisualEffects
            // HUD just needs to know the level for UI indicators
            // No direct HUD update needed — visual system handles it
        }

        // ----------------------------------------------------------------
        // Anomaly event handlers
        // ----------------------------------------------------------------

        private void OnAnomalyStateChanged(AnomalyInstanceStateChangedEvent evt)
        {
            switch (evt.NewState)
            {
                case AnomalyInstanceState.Active:
                    _hudController.ShowAnomalyHint(GetAnomalyHintText(evt.Type));
                    break;
                case AnomalyInstanceState.Detected:
                    _hudController.ShowAnomalyHint("异常已发现！寻找解决方法...");
                    break;
                case AnomalyInstanceState.Resolved:
                    _hudController.HideAnomalyHint();
                    break;
            }
        }

        // ----------------------------------------------------------------
        // Puzzle event handlers
        // ----------------------------------------------------------------

        private void OnPuzzleStateChanged(PuzzleStateChangedEvent evt)
        {
            switch (evt.NewState)
            {
                case PuzzleState.Available:
                    _hudController.ShowPuzzleProgress(0f);
                    break;
                case PuzzleState.Solved:
                case PuzzleState.Failed:
                    _hudController.HidePuzzleProgress();
                    break;
            }
        }

        private void OnPuzzleProgress(PuzzleProgressEvent evt)
        {
            _hudController.ShowPuzzleProgress(evt.Progress);
        }

        // ----------------------------------------------------------------
        // Entity event handlers
        // ----------------------------------------------------------------

        private void OnEntityNearPlayer(EntityNearPlayerEvent evt)
        {
            if (evt.IsAttack)
            {
                _hudController.ShowEntityWarning("⚠ 实体攻击！快跑！");
            }
            else if (evt.Distance < 10f)
            {
                _hudController.ShowEntityWarning("⚠ 感觉到不对劲...");
            }
            else if (evt.Distance < 20f)
            {
                _hudController.ShowEntityWarning("有东西在附近...");
            }
            else
            {
                _hudController.HideEntityWarning();
            }
        }

        // ----------------------------------------------------------------
        // HUD helpers
        // ----------------------------------------------------------------

        private static string GetSanityTierName(float sanity)
        {
            if (sanity >= 80f) return "正常";
            if (sanity >= 60f) return "警觉";
            if (sanity >= 40f) return "恐慌";
            if (sanity >= 20f) return "边缘";
            return "崩溃";
        }

        private static string GetAnomalyHintText(AnomalyType type)
        {
            return type switch
            {
                AnomalyType.Visual => "视觉异常...仔细看看周围",
                AnomalyType.Audio => "声音不对...注意听",
                AnomalyType.Spatial => "空间扭曲...检查布局",
                AnomalyType.Entity => "实体异常...保持警惕",
                _ => "有异常..."
            };
        }

        // ----------------------------------------------------------------
        // 手动更新
        // ----------------------------------------------------------------

        /// <summary>
        /// 更新计时器（每帧调用）。
        /// </summary>
        public void UpdateTimer(float deltaTime)
        {
            _hudController.SetElapsedTime(_hudController.Data.ElapsedTime + deltaTime);
        }

        /// <summary>
        /// 更新玩家数量。
        /// </summary>
        public void SetPlayerCount(int total, int alive)
        {
            _hudController.SetPlayerCount(total, alive);
        }
    }
}
