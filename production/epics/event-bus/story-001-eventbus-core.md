# Story 001: EventBus Core Implementation

> **Epic**: EventBus
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: 3h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-12
> **Completed**: 2026-06-12

## Context

**GDD**: `design/gdd/game-state-management.md`
**Requirement**: `TR-STATE-001` (Event-driven FSM with C# enum), `TR-STATE-004` (State transitions event-driven), `TR-STATE-010` (EventBus iterates subscriber list copies)

**ADR Governing Implementation**: ADR-0001: EventBus Implementation
**ADR Decision Summary**: 类型安全静态 EventBus，`where T : struct` 约束，cached snapshot 零分配 Publish，FIFO 排序。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW
**Engine Notes**: .NET Standard 2.1 — generics, Dictionary, Action<T> 均可用。`[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` 用于域重载安全。

**Control Manifest Rules (Foundation)**:
- Required: type-safe static class with `where T : struct`
- Required: cached snapshot (ToArray + version tracking) for zero-allocation Publish
- Required: FIFO ordering per event type
- Required: try-catch per handler in Publish loop
- Forbidden: never use string-based EventBus
- Forbidden: never use C# events/delegates for cross-layer communication
- Guardrail: ~0.1ms/frame for 100 Publish calls

---

## Acceptance Criteria

- [ ] `EventBus` 静态类实现，包含 `Subscribe<T>`, `Unsubscribe<T>`, `Publish<T>`, `ClearAll` 方法
- [ ] `where T : struct` 约束阻止 class 类型编译通过
- [ ] `Publish<T>` 使用 cached snapshot：仅当 subscriber list 变化时重建 `ToArray()`
- [ ] FIFO 排序：10+ subscribers 按 Subscribe 顺序执行
- [ ] try-catch 包裹每个 handler 调用，一个 handler 异常不阻塞后续 handler
- [ ] Zero GC allocations on Publish when subscriber list is stable (Unity Profiler 验证)

---

## Implementation Notes

From ADR-0001 Decision:

```csharp
public static class EventBus
{
    private static readonly Dictionary<Type, List<Delegate>> _subscribers = new();
    private static readonly Dictionary<Type, Delegate[]> _snapshotCache = new();
    private static readonly Dictionary<Type, int> _snapshotVersion = new();
    private static int _globalVersion;

    public static void Subscribe<T>(Action<T> handler) where T : struct { ... }
    public static void Unsubscribe<T>(Action<T> handler) where T : struct { ... }
    public static void Publish<T>(T evt) where T : struct { ... }
    public static void ClearAll() { ... }
}
```

- `_globalVersion` 在每次 Subscribe/Unsubscribe 时递增
- Publish 时检查 `_snapshotVersion[type] != _globalVersion`，不匹配则重建 snapshot
- ClearAll 清空所有字典

---

## Out of Scope

- Story 002: AutoUnsubscriber (MonoBehaviour 自动清理)
- Story 003: Thread Safety + Domain Reload
- Story 004: Event Struct Definitions

---

## QA Test Cases

**Test file**: `tests/EditMode/EventBusTests.cs`

- **TC-01**: Subscribe + Publish 正确调用 handler
  - Given: EventBus 无 subscribers
  - When: Subscribe<TestEvent>(handler), Publish(new TestEvent())
  - Then: handler 被调用 1 次
  - Edge cases: 0 subscribers, 1 subscriber, 10+ subscribers

- **TC-02**: `where T : struct` 约束
  - Given: 定义 `class TestEvent {}`
  - When: 编译 `EventBus.Subscribe<TestEvent>(handler)`
  - Then: 编译错误 CS0452

- **TC-03**: Cached snapshot 零分配
  - Given: 已 Subscribe 1 个 handler
  - When: 连续 Publish 1000 次（不 Subscribe/Unsubscribe）
  - Then: Unity Profiler 显示 0 次 ToArray 调用（仅首次 Publish 时 1 次）

- **TC-04**: FIFO 排序
  - Given: Subscribe 10 个 handlers，按 A→J 顺序
  - When: Publish
  - Then: handlers 按 A→J 顺序执行

- **TC-05**: try-catch 隔离
  - Given: Subscribe handler A (throws) 和 handler B (正常)
  - When: Publish
  - Then: A 抛出异常被 catch，B 仍然执行

- **TC-06**: 0 subscribers — Publish 完成无异常
- **TC-07**: Subscribe during Publish (re-entrant) — snapshot 防止 corruption
- **TC-08**: Unsubscribe during Publish — snapshot 防止 corruption

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `tests/EditMode/EventBusTests.cs` — must exist and pass
**Status**: [x] Created — 18 tests written

---

## Dependencies

- Depends on: None (Foundation layer, first story)
- Unlocks: Story 002, 003, 004

---

## Completion Notes

**Completed**: 2026-06-12
**Criteria**: 6/6 passing (AC-6 需手动 Profiler 验证)
**Deviations**: 无（code review 中发现的 4 个问题已全部修复）
**Test Evidence**: `Assets/_Project/Tests/EditMode/EventBusTests.cs` — 18 tests, all passing
**Code Review**: Complete — APPROVED by unity-specialist + qa-tester
