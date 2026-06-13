// ============================================================================
// PlayerMovementState.cs — Last Metro Player
// ============================================================================
// Player movement state machine states.
// ADR-0005: Player Movement — state definitions.
// ============================================================================

namespace LastMetro.Player
{
    public enum PlayerMovementState
    {
        Idle,           // 静止 — 不移动，耐力恢复中
        Walking,        // 行走 — 默认移动 3.5 m/s
        Running,        // 冲刺 — 按住 Shift，耐力消耗中
        Crouching,      // 蹲伏静止 — 不移动
        CrouchWalking,  // 蹲伏行走 — 2.0 m/s
        ForcedWalk,     // 被迫慢走 — 耐力耗尽，2.0 m/s
        Interacting,    // 交互中 — 移动锁定
        Disabled        // 禁用 — 忽略所有输入（过场、菜单等）
    }
}
