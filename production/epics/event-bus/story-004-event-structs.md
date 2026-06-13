# Story 004: Event Struct Definitions

> **Epic**: EventBus
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Config/Data
> **Estimate**: 2h
> **Manifest Version**: 2026-06-12
> **Last Updated**: 2026-06-12

## Context

**GDD**: `design/gdd/game-state-management.md`
**Requirement**: 34 系统可无编译错误地 subscribe/publish

**ADR Governing Implementation**: ADR-0001: EventBus Implementation
**ADR Decision Summary**: 所有事件为 readonly struct，PascalCase 命名以 "Event" 结尾，LastMetro.Events 命名空间。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

**Control Manifest Rules (Foundation)**:
- Required: all events must be structs (`where T : struct`)
- Required: keep event structs under 32 bytes
- Forbidden: never use string fields in event structs (use int/enum IDs)
- Convention: readonly struct, PascalCase name ending in "Event"
- Convention: namespace LastMetro.Events

---

## Acceptance Criteria

- [x] `LastMetro.Events` 命名空间下定义所有事件 struct
- [x] 每个事件 struct 为 `readonly struct`
- [x] 每个事件 struct 命名以 "Event" 结尾（PascalCase）
- [x] 所有事件 struct 小于 32 字节
- [x] 事件字段使用 int/enum，不使用 string（或使用 const string 缓存）
- [x] 至少定义以下核心事件：GameStateChangedEvent, SanityChangedEvent, StationEnteredEvent, StationExitedEvent, RuleDiscoveredEvent, RuleViolatedEvent, EntityStateChangedEvent, AnomalyDetectedEvent

---

## Implementation Notes

From ADR-0001:

```csharp
namespace LastMetro.Events
{
    public readonly struct GameStateChangedEvent
    {
        public readonly GameState PreviousState;
        public readonly GameState NewState;
        public GameStateChangedEvent(GameState previous, GameState newState) { ... }
    }
}
```

每个事件 struct：
- `readonly struct`（不可变）
- 构造函数初始化所有字段
- 字段类型：enum, int, float, bool（避免 string）

---

## Out of Scope

- Story 001-003: EventBus 基础设施
- Story 005: 单元测试

---

## QA Test Cases

**Test file**: `tests/EditMode/EventStructTests.cs`

- **TC-01**: 所有事件可编译
  - Given: LastMetro.Events 命名空间
  - When: 编译项目
  - Then: 无 CS 错误

- **TC-02**: struct 大小验证
  - Given: 每个事件 struct
  - When: `Unsafe.SizeOf<T>()` 或手动计算
  - Then: <= 32 bytes

- **TC-03**: 无 string 字段
  - Given: 每个事件 struct
  - When: 反射检查字段类型
  - Then: 无 string 类型字段（或为 const string）

- **TC-04**: 所有 struct 为 readonly — 反射检查
- **TC-05**: 命名以 "Event" 结尾 — 反射检查
- **TC-06**: 8 个核心事件全部存在 — 类型检查

---

## Test Evidence

**Story Type**: Config/Data
**Required evidence**: 编译通过 + 字段审查
**Status**: [x] Created — 6 tests at `Assets/_Project/Tests/EditMode/EventStructTests.cs`

---

## Dependencies

- Depends on: Story 001 (EventBus Core 存在)
- Unlocks: Story 005
