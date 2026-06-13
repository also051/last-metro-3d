# Epic: Station Generation

> **Layer**: Core
> **GDD**: design/gdd/station-generation.md
> **Architecture Module**: Core/StationGeneration
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories station-generation`

## Overview

站点场景加载和动态内容生成：Addressables 异步加载、NavMesh 烘焙、物品/谜题/NPC 生成点配置。6 阶段站点转换流程。

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|-----------------|-------------|
| ADR-0006: Multi-Scene Architecture | 三场景架构 + Addressables + 站点转换 6 阶段 | MEDIUM |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-GEN-001 | Addressables scene loading | ADR-0006 ✅ |
| TR-GEN-002 | 6-phase station transition | ADR-0006 ✅ |
| TR-GEN-003 | Station scene contract (MUST/MUST NOT) | ADR-0006 ✅ |
| TR-GEN-004 | StationCleanupRegistry | ADR-0006 ✅ |
| TR-GEN-005 | Overlap-frame safety protocol | ADR-0006 ✅ |

## Definition of Done

- StationGenerator.cs（站点生成管理）
- SceneLoader.cs（Addressables 异步加载封装）
- StationCleanupRegistry.cs（非 MonoBehaviour 订阅者清理）
- 6 阶段转换流程实现
- 站点场景合约验证
- 集成测试：加载/卸载、清理验证、内存检查

## Next Step

Run `/create-stories station-generation` to break this epic into implementable stories.
