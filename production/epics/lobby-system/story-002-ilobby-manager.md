# Story 002: ILobbyManager Interface

> **Epic**: Lobby System
> **Status**: Complete
> **Layer**: Core
> **Type**: Feature
> **Estimate**: 1h
> **Manifest Version**: 2026-06-13
> **Last Updated**: 2026-06-13

## Context

**GDD**: `design/gdd/lobby-system.md`
**Requirement**: TR-LOBBY-001, TR-LOBBY-003

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

---

## Acceptance Criteria

- [x] `Lobby/ILobbyManager.cs` 存在
- [x] 定义房间管理方法（CreateRoom, JoinRoom, LeaveRoom, CloseRoom）
- [x] 定义准备状态方法（ToggleReady, IsLocalReady）
- [x] 定义倒计时方法（StartCountdown, CancelCountdown, IsCountdownActive, CountdownRemaining）
- [x] 定义踢人方法（KickPlayer）
- [x] 定义状态查询属性（IsInLobby, IsHost, OnlinePlayerCount, MinPlayersToStart, CanStart）
- [x] 编译通过

---

## Implementation Notes

### 文件变更

| 文件 | 说明 |
|------|------|
| `Lobby/ILobbyManager.cs` | 接口定义（15个方法/属性） |

---

## QA Test Cases

- **TC-01**: 接口可被实现类实现 ✅
- **TC-02**: 所有方法签名与 GDD 匹配 ✅

---

## Dependencies

- Depends on: LOBBY-001 (Events + Config)
- Unlocks: LOBBY-003 (LobbyManager 实现)
