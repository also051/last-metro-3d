# Story 003: SaveManager

> **Epic**: Save System
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: 3h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-12

## Context

**GDD**: `design/gdd/save-system.md`
**Requirement**: `TR-SAVE-001` (Local JSON), `TR-SAVE-002` (Atomic write)

**ADR Governing Implementation**: ADR-0002: Save System
**ADR Decision Summary**: SaveManager MonoBehaviour 门面，管理存档生命周期，通过 EventBus 发布 SaveCompletedEvent。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

**Control Manifest Rules (Foundation)**:
- Required: EventBus for save/load notifications
- Required: ISaveSystem interface for testability

---

## Acceptance Criteria

- [x] `SaveManager` MonoBehaviour 实现 ISaveSystem 接口
- [x] `SaveAsync<T>(SaveDataType, T)` 异步写入
- [x] `LoadAsync<T>(SaveDataType)` 异步读取
- [x] `SaveCompletedEvent` 通过 EventBus 发布
- [x] `LoadCompletedEvent` 通过 EventBus 发布
- [x] SemaphoreSlim 写入锁防止并发写入
- [x] SaveDirectory 路径平台兼容（Windows: %APPDATA%/LastMetro/）

---

## Implementation Notes

From ADR-0002:

```csharp
public interface ISaveSystem
{
    Task SaveAsync<T>(SaveDataType type, T data) where T : class;
    Task<T> LoadAsync<T>(SaveDataType type) where T : class;
    bool HasSave(SaveDataType type);
    void DeleteSave(SaveDataType type);
}

public enum SaveDataType { Settings, Progression, KeyBindings }
```

SaveManager 内部调用 SaveSerializer + AtomicWrite，不直接操作文件。

---

## Out of Scope

- Story 004: Version Migration
- Story 006: Unit Tests

---

## QA Test Cases

**Test file**: `tests/EditMode/SaveManagerTests.cs`

- **TC-01**: Save → Load 往返
  - Given: 有效 SaveData
  - When: SaveAsync → LoadAsync
  - Then: 数据一致

- **TC-02**: 并发写入
  - Given: 两个同时的 SaveAsync 调用
  - When: 执行
  - Then: SemaphoreSlim 序列化写入，无数据损坏

- **TC-03**: EventBus 事件
  - Given: Subscribe<SaveCompletedEvent>
  - When: SaveAsync 完成
  - Then: SaveCompletedEvent 被发布

- **TC-04**: LoadCompletedEvent 发布
- **TC-05**: ISaveSystem 接口契约 — SaveAsync, LoadAsync, HasSave, DeleteSave
- **TC-06**: GDD #6: 两个同时 SaveAsync — 序列化无竞争
- **TC-07**: GDD #9: 缺失字段填充默认值，非法值钳制

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `tests/EditMode/SaveManagerTests.cs`
**Status**: [x] Created — 12 tests at `Assets/_Project/Tests/EditMode/SaveManagerTests.cs`

---

## Dependencies

- Depends on: Story 001 (Serializer), Story 002 (Atomic Write)
- Unlocks: Story 004, 006
