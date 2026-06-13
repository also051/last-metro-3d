# Epic: Save System

> **Layer**: Foundation
> **GDD**: design/gdd/save-system.md
> **Architecture Module**: Foundation/SaveSystem
> **Status**: Ready
## Stories

| # | Story | Type | Status | ADR |
|---|-------|------|--------|-----|
| 001 | SaveSerializer (Newtonsoft.Json wrapper) | Logic | Ready | ADR-0002 |
| 002 | Atomic Write (.tmp → verify → File.Replace → .bak) | Logic | Ready | ADR-0002 |
| 003 | SaveManager (async read/write + EventBus events) | Integration | Ready | ADR-0002 |
| 004 | Version Migration (JObject chain) | Logic | Ready | ADR-0002 |
| 005 | Save Data Classes (schema definitions) | Config/Data | Ready | ADR-0002 |
| 006 | Save System Unit Tests | Integration | Ready | ADR-0002 |

## Overview

实现本地 JSON 存档系统，使用 Newtonsoft.Json 序列化 + 三层原子写入策略（.tmp → verify → File.Replace → .bak）。支持版本迁移链、Steam Cloud 同步路径。

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|-----------------|-------------|
| ADR-0002: Save System | Newtonsoft.Json + 三层原子写入 + 版本迁移 | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-SAVE-001 | Local JSON save files | ADR-0002 ✅ |
| TR-SAVE-002 | Atomic write (crash safety) | ADR-0002 ✅ |
| TR-SAVE-003 | Version migration chain | ADR-0002 ✅ |
| TR-SAVE-004 | Steam Cloud sync via file paths | ADR-0002 ✅ |

## Definition of Done

- SaveSerializer.cs（Newtonsoft.Json 封装）
- SaveManager.cs（异步读写 + 原子写入 + .bak 备份）
- 版本迁移链（JObject 级别迁移）
- 存档数据类定义
- 单元测试：序列化/反序列化往返、原子写入验证、版本迁移

## Next Step

Run `/create-stories save-system` to break this epic into implementable stories.
