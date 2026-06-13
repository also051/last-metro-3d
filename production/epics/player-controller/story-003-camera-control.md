# Story 003: Camera Control

> **Epic**: Player Controller
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic
> **Estimate**: 2h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-12

## Context

**GDD**: `design/gdd/player-controller.md`
**Requirement**: TR-PC-009 (camera smoothing), head bob

**ADR Governing Implementation**: ADR-0005: Player Movement
**ADR Decision Summary**: 指数平滑相机 + pitch clamping + sinusoidal head bob.

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

---

## Acceptance Criteria

- [x] 鼠标 X → 角色 Y 轴旋转（yaw）
- [x] 鼠标 Y → 相机 X 轴旋转（pitch）
- [x] Pitch 限制 ±85°
- [x] 指数平滑: `1 - exp(-smooth * dt)`
- [x] Head bob: 行走/冲刺时激活，蹲伏/静止时关闭
- [x] Head bob 正弦波: amplitude 0.02m, frequency 2Hz
- [x] Head bob 强度随速度线性增长
- [x] 可通过 PlayerConfig.HeadBobEnabled 关闭

---

## Out of Scope

- Story 004: Stamina
- Story 005: Interaction

---

## QA Test Cases

- **TC-01**: Pitch 限制 ±85°
- **TC-02**: Yaw 旋转正确应用到 player body
- **TC-03**: 指数平滑系数正确
- **TC-04**: Head bob 在 Idle 时关闭
- **TC-05**: Head bob 在 Walking 时激活
- **TC-06**: HeadBobEnabled=false 时无 head bob

---

## Dependencies

- Depends on: Story 002 (PlayerController)
- Unlocks: Story 005
