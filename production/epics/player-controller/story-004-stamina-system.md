# Story 004: Stamina System

> **Epic**: Player Controller
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic
> **Estimate**: 2h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-12

## Context

**GDD**: `design/gdd/player-controller.md`
**Requirement**: TR-PC-001 (stamina drain/recovery)

**ADR Governing Implementation**: ADR-0005: Player Movement
**ADR Decision Summary**: 耐力消耗 15/s，恢复速率因状态而异，耗尽后强制慢走 3s。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

---

## Acceptance Criteria

- [x] 冲刺消耗耐力: 15/s
- [x] 静止恢复: 20/s
- [x] 行走恢复: 5/s
- [x] 蹲伏不恢复耐力
- [x] 耐力耗尽 → ForcedWalk 状态
- [x] ForcedWalk 冷却: 3s 后才能再次冲刺
- [x] 耐力值范围 0~100
- [x] EventBus 发布 StaminaChangedEvent

---

## Out of Scope

- Story 005: Interaction

---

## QA Test Cases

- **TC-01**: Sprint 消耗耐力 15/s
- **TC-02**: Idle 恢复耐力 20/s
- **TC-03**: Walking 恢复耐力 5/s
- **TC-04**: Crouching 不恢复耐力
- **TC-05**: 耐力=0 → ForcedWalk
- **TC-06**: ForcedWalk 3s 冷却后可再次冲刺

---

## Dependencies

- Depends on: Story 002 (PlayerController)
- Unlocks: None
