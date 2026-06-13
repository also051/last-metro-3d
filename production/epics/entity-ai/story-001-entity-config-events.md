# Story 001: Entity Config + Events

> **Epic**: Entity AI
> **Status**: Complete
> **Layer**: Core
> **Type**: Feature
> **Estimate**: 1.5h

## Acceptance Criteria

- [x] `Entities/EntityConfig.cs` 存在（ScriptableObject）
- [x] `Entities/EntityType.cs` 存在（枚举）
- [x] `Foundation/Events/EntityEvents.cs` 存在
- [x] `EditMode/EntityConfigTests.cs` 存在且测试通过

## Implementation Notes

| 文件 | 说明 |
|------|------|
| `Entities/EntityConfig.cs` | 17个参数 + GetSpeed/GetFOV |
| `Entities/EntityType.cs` | Watcher/Mimic/Hunter |
| `Foundation/Events/EntityEvents.cs` | 5个事件 struct |
| `Entities/LastMetro.Entities.asmdef` | 实体程序集 |
| `Tests/EditMode/EntityConfigTests.cs` | 22个测试 |
