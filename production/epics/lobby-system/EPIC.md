# Epic: Lobby System

> **Layer**: Core
> **GDD**: design/gdd/lobby-system.md
> **Architecture Module**: Core/LobbySystem
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories lobby-system`

## Overview

多人游戏大厅：房间创建/加入/匹配、房间列表、准备状态、房主迁移。基于 PUN2 房间系统。

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|-----------------|-------------|
| ADR-0003: Photon PUN2 Integration | PUN2 房间管理 | MEDIUM |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-LOBBY-001 | Room create/join/leave | ADR-0003 ✅ |
| TR-LOBBY-002 | Room browser/list | — ⚠️ |
| TR-LOBBY-003 | Player ready state | — ⚠️ |
| TR-LOBBY-004 | Host migration in lobby | ADR-0003 ✅ |

## Definition of Done

- LobbyManager.cs（房间管理）
- RoomBrowser.cs（房间列表 UI 逻辑）
- PlayerReadyState（准备状态同步）
- LobbyUI.cs（大厅界面逻辑）
- 集成测试：房间创建/加入/离开、准备状态同步

## Next Step

Run `/create-stories lobby-system` to break this epic into implementable stories.
