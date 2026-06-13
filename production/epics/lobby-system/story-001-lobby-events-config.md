# Story 001: Lobby Events + Config

> **Epic**: Lobby System
> **Status**: Complete
> **Layer**: Core
> **Type**: Feature
> **Estimate**: 1.5h
> **Manifest Version**: 2026-06-13
> **Last Updated**: 2026-06-13

## Context

**GDD**: `design/gdd/lobby-system.md`
**Requirement**: TR-LOBBY-001, TR-LOBBY-003

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

---

## Acceptance Criteria

- [x] `Foundation/Events/LobbyEvents.cs` 存在
- [x] 9个 lobby 事件 struct 定义正确
- [x] `Lobby/LobbyRoomConfig.cs` 存在（ScriptableObject）
- [x] `Lobby/LobbyPlayerInfo.cs` 存在（玩家信息数据类）
- [x] NetworkRPCs 添加 3个 lobby RPC
- [x] `EditMode/LobbyEventTests.cs` 存在且测试通过

---

## Implementation Notes

### 文件变更

| 文件 | 说明 |
|------|------|
| `Foundation/Events/LobbyEvents.cs` | 9个 lobby 事件 readonly struct |
| `Lobby/LobbyRoomConfig.cs` | ScriptableObject（房间名/密码/人数/倒计时） |
| `Lobby/LobbyPlayerInfo.cs` | 玩家信息 readonly struct |
| `Lobby/LastMetro.Lobby.asmdef` | Lobby 程序集定义 |
| `Foundation/Network/NetworkRPCs.cs` | 新增 3个 lobby RPC |
| `Tests/EditMode/LobbyEventTests.cs` | 13个测试 |
| `Tests/EditMode/LastMetro.Tests.EditMode.asmdef` | 新增 Lobby 引用 |

---

## QA Test Cases

- **TC-01~07**: 9个事件构造正确 ✅
- **TC-08**: EventBus 集成 ✅
- **TC-09**: LobbyRoomConfig 默认值 ✅
- **TC-10**: 房间名/密码验证 ✅
- **TC-11**: LobbyPlayerInfo 构造 ✅
- **TC-12**: Lobby RPC 值正确 ✅
- **TC-13**: NetworkRPCs 总数 22 ✅

---

## Dependencies

- Depends on: NET-002 (NetworkRPCs)
- Unlocks: LOBBY-002 (ILobbyManager 使用事件和配置)
