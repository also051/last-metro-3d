# Epic: Player State

> **Layer**: Core
> **GDD**: design/gdd/player-state.md
> **Architecture Module**: Core/PlayerState
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories player-state`

## Overview

玩家状态管理：生命值、移动速度修饰符、状态效果。通过 IPlayerState 接口暴露给其他系统。

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|-----------------|-------------|
| — | 无专用 ADR（简单数据容器） | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-PS-001 | Health system with max/current | — ⚠️ |
| TR-PS-002 | Movement speed modifiers | — ⚠️ |
| TR-PS-003 | Status effects (poison, slow, etc.) | — ⚠️ |

## Definition of Done

- PlayerState.cs（IPlayerState 实现）
- 生命值系统（max/current, 伤害/治疗）
- 状态效果系统（修饰符叠加/衰减）
- EventBus 事件发布（HealthChangedEvent, StatusEffectEvent）
- 单元测试：伤害计算、效果叠加、边界条件

## Next Step

Run `/create-stories player-state` to break this epic into implementable stories.
