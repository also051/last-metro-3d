# Story 005: EventBus Unit Tests

> **Epic**: EventBus
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: 3h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-12

## Context

**GDD**: `design/gdd/game-state-management.md`
**Requirement**: ADR-0001 Validation Criteria (9 items)

**ADR Governing Implementation**: ADR-0001, ADR-0014
**ADR Decision Summary**: 9 个验证标准覆盖 EventBus 核心功能、线程安全、性能。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

**Control Manifest Rules (Foundation)**:
- Required: all 34 systems can subscribe/publish without compile errors
- Required: zero GC allocations on Publish when stable
- Guardrail: ~0.1ms/frame for 100 Publish calls

---

## Acceptance Criteria

- [x] 测试文件 `tests/EditMode/EventBusTests.cs` 存在
- [x] 9 个验证标准全部有对应测试方法：
  1. All 34 systems can subscribe/publish without compile errors — TC-01~TC-04
  2. Zero GC allocations on Publish (stable subscriber list) — V-02 (Publish_StableSubscribers_SnapshotReusedAcrossCalls)
  3. AutoUnsubscriber cleans up on MonoBehaviour destroy — AutoUnsubscriberTests (4 tests)
  4. Re-entrant Publish doesn't cause infinite loops — V-04 (Publish_ReentrantPublish_DoesNotCauseInfiniteLoop)
  5. EnsureMainThread throws on background thread (DEBUG) — TC-23~TC-27
  6. FIFO ordering with 10+ subscribers — TC-04 + V-06 (20 subscribers)
  7. ClearAll removes all subscribers and snapshots — ClearAll_RemovesAllSubscribersAcrossAllTypes + V-07
  8. Static state cleared on Play Mode entry (domain reload disabled) — TC-23 (Initialize)
  9. Cached snapshot rebuilt only when subscriber list changes — V-09 (2 tests)
- [x] 所有测试通过
- [x] 测试使用 `[Test]` 属性和 NUnit 断言

---

## Implementation Notes

测试结构：
```csharp
using NUnit.Framework;
using LastMetro.Foundation;
using LastMetro.Events;

[TestFixture]
public class EventBusTests
{
    [SetUp] public void SetUp() { EventBus.ClearAll(); }
    [TearDown] public void TearDown() { EventBus.ClearAll(); }

    [Test] public void Subscribe_Publish_CallsHandler() { ... }
    [Test] public void StructConstraint_RejectsClass() { ... } // 编译时验证
    [Test] public void Publish_StableSubscribers_ZeroAllocation() { ... }
    [Test] public void ReentrantPublish_NoInfiniteLoop() { ... }
    [Test] public void FIFO_MaintainsOrder() { ... }
    [Test] public void ClearAll_RemovesEverything() { ... }
    [Test] public void HandlerException_DoesNotBlockOthers() { ... }
    [Test] public void CachedSnapshot_RebuiltOnlyOnChange() { ... }
    // EnsureMainThread 测试需要在后台线程中执行
}
```

---

## Out of Scope

- Story 001-004: 实现代码

---

## QA Test Cases

**Test file**: `tests/EditMode/EventBusTests.cs`

ADR-0001 Validation Criteria — 每个标准对应一个测试方法：

- **TC-01**: 所有 34 系统可 subscribe/publish 无编译错误
- **TC-02**: 稳定 subscriber list 下 Publish 零 GC 分配
- **TC-03**: AutoUnsubscriber 在 MonoBehaviour destroy 时清理
- **TC-04**: Re-entrant Publish 不导致无限循环
- **TC-05**: EnsureMainThread 在 DEBUG 后台线程抛出异常
- **TC-06**: 10+ subscribers FIFO 排序
- **TC-07**: ClearAll 移除所有 subscribers 和 snapshots
- **TC-08**: 域重载禁用时 Play Mode 入口清空静态状态
- **TC-09**: Cached snapshot 仅在 subscriber list 变化时重建

**Edge cases**:
- Re-entrant: handler A 在处理 event A 时发布 event B
- ClearAll during Publish — 不影响当前迭代（snapshot）
- ClearAll 后 Subscribe — 正常工作
- 性能: 100 次 Publish <0.1ms

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `tests/EditMode/EventBusTests.cs` — must exist and pass
**Status**: [x] Created — 35 tests at `Assets/_Project/Tests/EditMode/EventBusTests.cs` (27 existing from EB-001~003 + 8 new for ADR validation)

---

## Dependencies

- Depends on: Story 001, 002, 003, 004 (all implementation stories)
- Unlocks: None (last story in epic)
