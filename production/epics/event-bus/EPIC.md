# Epic: EventBus

> **Layer**: Foundation
> **GDD**: design/gdd/game-state-management.md
> **Architecture Module**: Foundation/EventBus
> **Status**: Ready
## Stories

| # | Story | Type | Status | ADR |
|---|-------|------|--------|-----|
| 001 | EventBus Core (Subscribe/Publish/ClearAll) | Logic | Ready | ADR-0001 |
| 002 | AutoUnsubscriber (MonoBehaviour cleanup) | Logic | Ready | ADR-0001 |
| 003 | Thread Safety + Domain Reload | Logic | Ready | ADR-0014 |
| 004 | Event Struct Definitions | Config/Data | Ready | ADR-0001 |
| 005 | EventBus Unit Tests (9 criteria) | Integration | Ready | ADR-0001, 0014 |

## Overview

实现类型安全的静态 EventBus，作为全部 34 个系统的主要通信机制。包含 AutoUnsubscriber 自动清理、cached snapshot 零分配 Publish、主线程安全检查、域重载安全。所有事件为 struct，`where T : struct` 约束。

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|-----------------|-------------|
| ADR-0001: EventBus Implementation | 类型安全静态 EventBus + AutoUnsubscriber | LOW |
| ADR-0014: EventBus Thread Safety | 主线程限制 + cached snapshot + FIFO + 域重载安全 | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-STATE-001 | Event-driven FSM with C# enum | ADR-0001 ✅ |
| TR-STATE-004 | State transitions event-driven (not polling) | ADR-0001 ✅ |
| TR-STATE-010 | EventBus iterates subscriber list copies (ToArray()) | ADR-0014 ✅ |
| TR-STATE-018 | Event ordering | ADR-0014 ✅ |

## Definition of Done

- EventBus.cs 静态类实现（Subscribe/Unsubscribe/Publish/ClearAll）
- AutoUnsubscriber.cs MonoBehaviour 帮助类
- 所有事件 struct 定义（LastMetro.Events 命名空间）
- 单元测试：9 个验证标准全部通过（ADR-0001 Validation Criteria）
- 34 个系统可无编译错误地 subscribe/publish

## Next Step

Run `/create-stories event-bus` to break this epic into implementable stories.
