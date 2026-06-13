# Story 003: Thread Safety + Domain Reload

> **Epic**: EventBus
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: 2h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-12
> **Completed**: 2026-06-12

## Context

**GDD**: `design/gdd/game-state-management.md`
**Requirement**: `TR-STATE-018` (Event ordering), 域重载安全

**ADR Governing Implementation**: ADR-0014: EventBus Thread Safety
**ADR Decision Summary**: 主线程限制（`[Conditional("DEBUG")] EnsureMainThread()`），`SubsystemRegistration` 清空静态状态。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW
**Engine Notes**: Enter Play Mode Options 默认禁用域重载，必须用 SubsystemRegistration 清理静态状态。

**Control Manifest Rules (Foundation)**:
- Required: `[Conditional("DEBUG")] EnsureMainThread()` on all public methods
- Required: `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` to clear static state
- Forbidden: never call EventBus from background threads

---

## Acceptance Criteria

- [x] `EnsureMainThread()` 在 DEBUG 构建中检查 `Thread.CurrentThread.ManagedThreadId`
- [x] 非主线程调用 Subscribe/Unsubscribe/Publish 抛出 `InvalidOperationException`
- [x] `EnsureMainThread()` 在 RELEASE 构建中被移除（零开销）
- [x] `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` 清空所有静态字典
- [x] Play Mode 入口（域重载禁用）后 EventBus 状态干净

---

## Implementation Notes

From ADR-0014:

```csharp
private static int _mainThreadId;

[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
private static void Initialize()
{
    _subscribers.Clear();
    _snapshotCache.Clear();
    _snapshotVersion.Clear();
    _globalVersion = 0;
    _mainThreadId = Thread.CurrentThread.ManagedThreadId;
}

[Conditional("DEBUG")]
private static void EnsureMainThread()
{
    if (Thread.CurrentThread.ManagedThreadId != _mainThreadId)
        throw new InvalidOperationException("EventBus must be called from main thread.");
}
```

---

## Out of Scope

- Story 001: EventBus Core
- Story 002: AutoUnsubscriber

---

## QA Test Cases

**Test file**: `tests/EditMode/EventBusTests.cs`

- **TC-01**: 主线程调用正常工作
  - Given: 主线程
  - When: EventBus.Subscribe/Publish
  - Then: 无异常

- **TC-02**: 后台线程调用抛出异常 (DEBUG)
  - Given: DEBUG 构建
  - When: 在 new Thread() 中调用 EventBus.Publish
  - Then: 抛出 InvalidOperationException

- **TC-03**: 域重载后状态干净
  - Given: Subscribe 10 个 handlers
  - When: SubsystemRegistration 触发（Play Mode 入口）
  - Then: _subscribers.Count == 0

- **TC-04**: Subscribe 主线程 + Publish 后台线程 — 抛出异常
- **TC-05**: SubsystemRegistration 0 subscribers — 无操作

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `tests/EditMode/EventBusTests.cs` (thread safety tests)
**Status**: [x] Created — 5 thread safety tests added to EventBusTests.cs

---

## Dependencies

- Depends on: Story 001 (EventBus Core)
- Unlocks: Story 005

## Completion Notes
**Completed**: 2026-06-12
**Criteria**: 5/5 passing
**Deviations**: None
**Test Evidence**: Logic — 5 thread safety tests at `Assets/_Project/Tests/EditMode/EventBusTests.cs`
**Code Review**: Complete — APPROVED
