# Epic: Steam Integration

> **Layer**: Foundation
> **GDD**: design/gdd/steam-integration.md
> **Architecture Module**: Foundation/SteamIntegration
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories steam-integration`

## Overview

实现 Steam 平台集成：成就系统、云存档路径映射、好友邀请。通过 Steamworks.NET 或 Facepunch.Steamworks 库接入。

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|-----------------|-------------|
| — | 无专用 ADR（平台集成层） | MEDIUM |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-STEAM-001 | Steam成就系统 | — ⚠️ |
| TR-STEAM-002 | 云存档路径映射 | — ⚠️ |
| TR-STEAM-003 | 好友邀请系统 | — ⚠️ |

> ⚠️ 无 ADR 覆盖。平台集成通常不需要架构决策，但 Steam API 集成方式应在实现时确认。

## Definition of Done

- SteamManager.cs（初始化 + 生命周期管理）
- SteamAchievements.cs（成就解锁）
- SteamCloudSave.cs（云存档路径映射到 SaveSystem）
- SteamFriends.cs（好友邀请）
- 集成测试：初始化、成就触发、云存档同步

## Next Step

Run `/create-stories steam-integration` to break this epic into implementable stories.
