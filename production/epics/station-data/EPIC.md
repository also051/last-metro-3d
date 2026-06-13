# Epic: Station Data

> **Layer**: Foundation
> **GDD**: design/gdd/station-data.md
> **Architecture Module**: Foundation/StationData
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories station-data`

## Overview

定义站点数据的 ScriptableObject 架构。StationData 包含站点模板、规则配置、异常参数、物品生成点。StationDataManager 单例管理所有站点数据的加载和查询。

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|-----------------|-------------|
| — | 无专用 ADR（数据层，ScriptableObject 定义） | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-SD-001 | ScriptableObject architecture for station data | — ⚠️ |
| TR-SD-002 | StationData schema (name, rules, anomalies, items) | — ⚠️ |
| TR-SD-019 | StationDataManager singleton | — ⚠️ |

> ⚠️ 无 ADR 覆盖。这些是数据定义需求，风险较低，可在实现时直接定义。

## Definition of Done

- StationData.cs（ScriptableObject 定义）
- StationDataManager.cs（单例，加载/查询）
- 至少 1 个示例站点数据 asset
- 数据验证编辑器工具
- 单元测试：数据加载、字段验证

## Next Step

Run `/create-stories station-data` to break this epic into implementable stories.
