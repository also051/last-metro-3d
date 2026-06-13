# Story 002: Movement State Machine + CharacterController

> **Epic**: Player Controller
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic
> **Estimate**: 3h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-12

## Context

**GDD**: `design/gdd/player-controller.md`
**Requirement**: TR-PC-001 (CharacterController), movement states

**ADR Governing Implementation**: ADR-0005: Player Movement
**ADR Decision Summary**: CharacterController.Move() + 手动重力 + 状态机。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

---

## Acceptance Criteria

- [x] `PlayerController` MonoBehaviour 实现 `IPlayerController` 接口
- [x] 状态机: Idle, Walking, Running, Crouching, CrouchWalking, ForcedWalk, Interacting, Disabled
- [x] `CharacterController.Move(velocity * dt)` 驱动移动
- [x] WASD 相机相对方向移动，对角线标准化
- [x] 手动重力: `isGrounded` 检查 + gravity accumulation
- [x] Delta time clamping: `Mathf.Min(Time.deltaTime, MaxFrameTime)`
- [x] 状态转换规则: Shift→Sprint(有耐力), C→Toggle蹲伏, 耐力耗尽→ForcedWalk
- [x] `PlayerMovementState` 枚举定义

---

## Implementation Notes

状态转换逻辑:
```
Idle + WASD → Walking
Walking + Shift + stamina>0 → Running
Running + 释放Shift / stamina≤0 → Walking / ForcedWalk
任何状态 + C → Crouching (toggle)
Crouching + WASD → CrouchWalking
ForcedWalk + cooldown结束 → Walking
```

---

## Out of Scope

- Story 003: Camera
- Story 004: Stamina
- Story 005: Interaction

---

## QA Test Cases

- **TC-01**: Idle→Walking 状态转换（WASD 输入）
- **TC-02**: Walking→Running 状态转换（Shift + 耐力充足）
- **TC-03**: Running→ForcedWalk（耐力耗尽）
- **TC-04**: Crouch toggle 正确切换
- **TC-05**: 对角线移动不超速
- **TC-06**: Disabled 状态忽略输入

---

## Dependencies

- Depends on: Story 001 (PlayerConfig)
- Unlocks: Story 003-006
