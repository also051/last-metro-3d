// ============================================================================
// GameEnums.cs — Last Metro Foundation
// ============================================================================
// Core game enums used by event structs and game systems.
// All enums are value types — zero heap allocation.
// ============================================================================

namespace LastMetro.Events
{
    /// <summary>
    /// Game state machine states. Only one global state active at any time.
    /// </summary>
    public enum GameState
    {
        None,        // 初始占位，不应作为运行时状态
        MainMenu,    // 主菜单
        Lobby,       // 大厅（多人匹配）
        Loading,     // 加载场景/资源
        Playing,     // 游戏进行中
        Paused,      // 暂停
        Inventory,   // 背包/菜单界面
        Cutscene,    // 过场动画
        GameOver,    // 游戏结束（失败）
        Victory,     // 胜利
        Credits,     // 制作人员名单
        Quitting     // 正在退出
    }

    /// <summary>
    /// Player sanity tiers. Derived from sanity float value.
    /// </summary>
    public enum SanityTier
    {
        Normal,      // 100-70
        Alert,       // 70-50
        Panic,       // 50-30
        Edge,        // 30-10
        Collapsed    // 10-0
    }

    /// <summary>
    /// Entity AI states. Drives entity behavior and animation.
    /// </summary>
    public enum EntityState
    {
        Dormant,     // 未激活 — 站点正常或未加载
        Spawning,    // 生成中 — 寻找生成点、播放生成动画
        Idle,        // 待机 — 刚生成的短暂静止期
        Hunting,     // 猎杀 — 主动追踪目标玩家
        Frozen,      // 冻结 — 被玩家注视，静止不动
        Attacking,   // 攻击 — 接触玩家，播放攻击动画
        Despawn      // 消散 — 攻击后或超时后消失
    }

    /// <summary>
    /// Entity types. Each has distinct AI behavior.
    /// </summary>
    public enum EntityType
    {
        Watcher,     // 注视者 — 被注视时停止移动
        Mimic,       // 模仿者 — 伪装成队友
        Hunter       // 追猎者 — 被噪音吸引
    }

    /// <summary>
    /// Anomaly switching states. Controls station anomaly behavior.
    /// </summary>
    public enum AnomalyState
    {
        Dormant,     // 未激活 — 站点未加载或已离开
        Normal,      // 正常 — 灯光正常、广播正常、出口可见
        Switching,   // 切换中 — 过渡动画播放（1-3秒）
        Abnormal     // 异常 — 灯光异常、广播异常、出口可能消失
    }

    /// <summary>
    /// Save data categories. Each maps to a separate file.
    /// </summary>
    public enum SaveDataType
    {
        Settings,      // 游戏设置（音量、画质等）
        Progression,   // 进度（解锁、统计等）
        KeyBindings    // 按键绑定
    }
}
