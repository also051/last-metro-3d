# Story 002: AutoUnsubscriber

> **Epic**: EventBus
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: 2h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-12

## Context

**GDD**: `design/gdd/game-state-management.md`
**Requirement**: EventBus 内存泄漏防护

**ADR Governing Implementation**: ADR-0001: EventBus Implementation
**ADR Decision Summary**: AutoUnsubscriber MonoBehaviour 帮助类，在 owner GameObject 销毁时自动执行 Unsubscribe。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

**Control Manifest Rules (Foundation)**:
- Required: `Subscribe<T>(handler, MonoBehaviour owner)` with AutoUnsubscriber
- Forbidden: never let subscriber lists grow unbounded

---

## Acceptance Criteria

- [ ] `AutoUnsubscriber` MonoBehaviour 实现，挂在 owner GameObject 上
- [ ] `Register(MonoBehaviour owner, Action cleanup)` 静态方法
- [ ] 当 owner GameObject 销毁时，所有注册的 cleanup actions 自动执行
- [ ] 同一 GameObject 多次 Register 只创建一个 AutoUnsubscriber 组件
- [ ] `_cache` 静态字典在 SubsystemRegistration 时清空

---

## Implementation Notes

From ADR-0001:

```csharp
public class AutoUnsubscriber : MonoBehaviour
{
    private readonly List<Action> _cleanupActions = new();
    private static readonly Dictionary<GameObject, AutoUnsubscriber> _cache = new();

    public static void Register(MonoBehaviour owner, Action cleanup) { ... }
    private void OnDestroy() { /* execute all cleanup actions */ }
}
```

EventBus 扩展方法：
```csharp
public static void Subscribe<T>(Action<T> handler, MonoBehaviour owner) where T : struct
{
    Subscribe<T>(handler);
    AutoUnsubscriber.Register(owner, () => Unsubscribe<T>(handler));
}
```

---

## Out of Scope

- Story 001: EventBus Core
- Story 003: Thread Safety

---

## QA Test Cases

**Test file**: `tests/EditMode/EventBusTests.cs`

- **TC-01**: Auto-cleanup on destroy
  - Given: Subscribe(handler, owner) 注册 1 个 handler
  - When: Destroy(owner.gameObject)
  - Then: handler 被自动 Unsubscribe（后续 Publish 不调用 handler）

- **TC-02**: Multiple registrations on same GameObject
  - Given: 同一 GameObject Register 3 次
  - When: 检查组件数量
  - Then: 只有 1 个 AutoUnsubscriber 组件，包含 3 个 cleanup actions

- **TC-03**: _cache 字典在 SubsystemRegistration 时清空
- **TC-04**: Register null owner — 抛出 ArgumentNullException
- **TC-05**: Destroy GameObject 后 Register — 静默处理

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `tests/EditMode/EventBusTests.cs` (AutoUnsubscriber tests)
**Status**: [x] Created — 4 AutoUnsubscriber tests + EventBus overload added

---

## Dependencies

- Depends on: Story 001 (EventBus Core)
- Unlocks: Story 003, 004

---

## Completion Notes

**Completed**: 2026-06-12
**Criteria**: 5/5 passing
**Deviations**: 无
**Test Evidence**: `Assets/_Project/Tests/EditMode/EventBusTests.cs` — 4 AutoUnsubscriber tests
**Code Review**: Complete — APPROVED
