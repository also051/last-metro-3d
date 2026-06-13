// ============================================================================
// UIState.cs — Last Metro UI System
// ============================================================================
// UI state definitions and events. UIManager drives transitions between
// these states via a stack-based model (push/pop/switch).
// ============================================================================

using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.UI
{
    /// <summary>
    /// All possible UI screens. Only one active at a time; others are
    /// stacked underneath and paused.
    /// </summary>
    public enum UIState
    {
        None,           // 初始占位
        MainMenu,       // 主菜单
        Lobby,          // 大厅（多人匹配）
        InGame,         // 游戏内 HUD
        Pause,          // 暂停菜单
        Settings,       // 设置面板
        Inventory,      // 背包界面
        Dialogue,       // 对话界面
        Summary,        // 结算统计
        Loading         // 加载画面
    }

    /// <summary>
    /// How the transition between UI states should be animated.
    /// </summary>
    public enum UITransition
    {
        None,           // 立即切换
        Fade,           // 淡入淡出
        SlideLeft,      // 从右滑入
        SlideRight,     // 从左滑入
        Pop             // 弹出（覆盖在当前之上）
    }

    /// <summary>
    /// Event published when UI state changes.
    /// </summary>
    public readonly struct UIStateChangedEvent
    {
        public readonly UIState OldState;
        public readonly UIState NewState;
        public readonly UITransition Transition;
        public readonly bool IsStackPush;

        public UIStateChangedEvent(UIState oldState, UIState newState,
            UITransition transition, bool isStackPush)
        {
            OldState = oldState;
            NewState = newState;
            Transition = transition;
            IsStackPush = isStackPush;
        }
    }

    /// <summary>
    /// Event published when a UI screen is requested to show.
    /// Consumed by the view layer (MonoBehaviour) to actually instantiate/show UI.
    /// </summary>
    public readonly struct UIShowScreenEvent
    {
        public readonly UIState Screen;

        public UIShowScreenEvent(UIState screen)
        {
            Screen = screen;
        }
    }

    /// <summary>
    /// Event published when a UI screen is requested to hide.
    /// </summary>
    public readonly struct UIHideScreenEvent
    {
        public readonly UIState Screen;

        public UIHideScreenEvent(UIState screen)
        {
            Screen = screen;
        }
    }
}
