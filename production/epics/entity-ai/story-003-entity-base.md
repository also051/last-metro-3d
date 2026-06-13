# Story 003: EntityBase + State Machine

> **Epic**: Entity AI
> **Status**: Complete
> **Layer**: Core
> **Type**: Feature
> **Estimate**: 2h

## Acceptance Criteria

- [x] `Entities/IEntityState.cs` 存在（状态接口）
- [x] `Entities/EntityBase.cs` 存在（抽象类）
- [x] 7个状态实现：Dormant/Spawning/Idle/Hunting/Frozen/Attacking/Despawn
- [x] 状态机模式（State Pattern）
- [x] EventBus 集成（EntityStateChangedEvent）
- [x] `EditMode/EntityStateMachineTests.cs` 存在且测试通过

## Implementation Notes

| 文件 | 说明 |
|------|------|
| `Entities/IEntityState.cs` | 状态接口（Enter/Update/Exit/StateId） |
| `Entities/EntityBase.cs` | 抽象基类（状态机、目标管理、生命周期） |
| `Entities/States/*.cs` | 7个状态实现 |
| `Tests/EditMode/EntityStateMachineTests.cs` | 17个测试 |
