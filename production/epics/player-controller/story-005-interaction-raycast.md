# Story 005: Interaction Raycast

> **Epic**: Player Controller
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic
> **Estimate**: 2h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-12

## Context

**GDD**: `design/gdd/player-controller.md`
**Requirement**: TR-PC-001 (interaction raycast)

**ADR Governing Implementation**: ADR-0005: Player Movement
**ADR Decision Summary**: Physics.Raycast 从相机中心，2.5m 范围，Interactable layer。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

---

## Acceptance Criteria

- [x] `IInteractable` 接口定义（OnInteract, InteractionPrompt）
- [x] 从相机中心发射 Raycast，2.5m 范围
- [x] 检测 Interactable layer 上的物体
- [x] 按 E 键触发交互
- [x] 交互时进入 Interacting 状态（锁定移动）
- [x] 交互完成/取消后恢复正常状态
- [x] EventBus 发布 InteractionStartedEvent / InteractionCompletedEvent

---

## Out of Scope

- Story 006: Unit Tests

---

## QA Test Cases

- **TC-01**: Raycast 检测 2.5m 内的 Interactable
- **TC-02**: 超出范围不检测
- **TC-03**: E 键触发 OnInteract
- **TC-04**: 交互时锁定移动
- **TC-05**: 无目标时按 E 无效果

---

## Dependencies

- Depends on: Story 002 (PlayerController), Story 003 (Camera)
- Unlocks: Story 006
