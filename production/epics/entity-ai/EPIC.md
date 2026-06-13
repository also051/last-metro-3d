# Epic: Entity AI System

> **Layer**: Core
> **GDD**: design/gdd/entity-system.md
> **Architecture Module**: Core/Entities
> **Status**: Ready
> **Stories**: Sprint 5 implementation

## Overview

实现三种恐怖实体的 AI 系统：Watcher（注视者）、Mimic（模仿者）、Hunter（追猎者）。使用状态机 + 行为树模式，Host 权限控制，NavMesh 寻路。

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|-----------------|-------------|
| ADR-0007: Entity AI Sync | Host 权限实体同步 + IPunObservable | MEDIUM |
| ADR-0012: Entity Visual Shader | 实体视觉效果管线 | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-ENTITY-001 | Watcher 注视冻结机制 | ADR-0007 ✅ |
| TR-ENTITY-002 | 实体状态机（7状态） | ADR-0007 ✅ |
| TR-ENTITY-003 | NavMesh 寻路 | ADR-0007 ✅ |
| TR-ENTITY-004 | 注视检测（距离+FOV+射线） | ADR-0007 ✅ |
| TR-ENTITY-005 | 实体生成/消散生命周期 | ADR-0007 ✅ |
| TR-ENTITY-006 | 攻击机制（即时击杀） | ADR-0007 ✅ |

## Definition of Done

- EntityConfig ScriptableObject（所有调优参数）
- EntityBase 抽象类（状态机、生命周期）
- WatcherAI 具体实现（7状态状态机）
- GazeDetection 注视检测系统
- EntityManager 生命周期管理
- EntityEvents EventBus 事件
- 综合测试套件
