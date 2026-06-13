# Story 006: PlayerController Unit Tests

> **Epic**: Player Controller
> **Status**: Complete
> **Layer**: Core
> **Type**: Integration
> **Estimate**: 2h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-13

## Context

**GDD**: `design/gdd/player-controller.md`
**Requirement**: All TR-PC-* requirements

**ADR Governing Implementation**: ADR-0005
**ADR Decision Summary**: 状态转换、耐力计算、相机夹紧的单元测试。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

---

## Acceptance Criteria

- [x] `tests/EditMode/PlayerControllerTests.cs` 存在
- [x] 状态转换测试: Idle→Walking, Walking→Running, Running→ForcedWalk
- [x] 耐力计算测试: drain rate, recovery rates, exhaustion
- [x] 相机夹紧测试: pitch ±85°
- [x] 对角线速度标准化测试
- [x] 禁用状态忽略输入测试
- [x] 所有测试通过

---

## Implementation Notes

测试分布在4个文件中，共55+个测试：

| 文件 | 测试数 | 覆盖范围 |
|------|--------|----------|
| `PlayerControllerTests.cs` | 22 | 状态转换、对角线标准化、Disabled状态、耐力计算、完整耗尽链 |
| `StaminaSystemTests.cs` | 15 | 耐力消耗/恢复/耗尽/冷却 |
| `CameraControlTests.cs` | 12 | pitch夹紧、平滑、头部晃动 |
| `InteractionTests.cs` | 10 | 交互raycast、范围、取消 |

新增测试：
- `DisabledState_IgnoresMovementInput` — Disabled状态下移动输入无效
- `DisabledState_IgnoresSprintInput` — Disabled状态下冲刺输入无效
- `DisabledState_IgnoresCrouchInput` — Disabled状态下蹲伏输入无效
- `StaminaRecovery_Crouching_NoRecovery` — 蹲伏不恢复耐力（TC-06）
- `StateChain_RunningToForcedWalkToWalking` — 完整耗尽→恢复→行走链

---

## QA Test Cases

ADR-0005 Validation Criteria:
- **TC-01**: Walk speed = 3.5 m/s ✅
- **TC-02**: Sprint speed = 5.5 m/s ✅
- **TC-03**: Crouch speed = 2.0 m/s ✅
- **TC-04**: Stamina drain 15/s during sprint ✅
- **TC-05**: Stamina recovery 20/s idle, 5/s walking ✅
- **TC-06**: Stamina does NOT recover when crouching ✅
- **TC-07**: ForcedWalk triggers at stamina=0 ✅
- **TC-08**: 3s cooldown before re-sprint ✅
- **TC-09**: Camera pitch clamped ±85° ✅
- **TC-10**: Diagonal movement does not exceed state speed ✅

---

## Dependencies

- Depends on: Story 001-005
- Unlocks: None (last story in epic)
