# Epic: Anomaly Switching

> **Layer**: Core
> **GDD**: design/gdd/anomaly-switching.md
> **Architecture Module**: Core/AnomalySwitching
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories anomaly-switching`

## Overview

站点异常状态切换：每个站点有正常/异常两种状态，全局状态机控制切换。影响环境布局、规则含义、实体行为。

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|-----------------|-------------|
| — | 无专用 ADR | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-ANOM-001 | Normal/Anomaly state per station | — ⚠️ |
| TR-ANOM-002 | Global anomaly state machine | — ⚠️ |
| TR-ANOM-003 | State affects environment/rules/entities | — ⚠️ |

## Definition of Done

- AnomalyManager.cs（状态机：Dormant/Active/Triggered）
- AnomalyState 枚举
- EventBus 事件（AnomalyStateChangedEvent）
- 状态切换触发器配置
- 单元测试：状态转换、事件发布

## Next Step

Run `/create-stories anomaly-switching` to break this epic into implementable stories.
