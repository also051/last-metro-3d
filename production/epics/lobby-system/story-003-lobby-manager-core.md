# Story 003: LobbyManager Core

> **Epic**: Lobby System
> **Status**: Complete
> **Layer**: Core
> **Type**: Feature
> **Estimate**: 3h
> **Manifest Version**: 2026-06-13
> **Last Updated**: 2026-06-13

## Context

**GDD**: `design/gdd/lobby-system.md`
**Requirement**: TR-LOBBY-001, TR-LOBBY-003, TR-LOBBY-004

**Engine**: Unity 2022.3 LTS | **Risk**: MEDIUM（PUN2 集成）

---

## Acceptance Criteria

- [x] `Lobby/LobbyValidator.cs` 存在
- [x] `Lobby/LobbyManager.cs` 存在
- [x] 实现 ILobbyManager
- [x] 房间创建（验证房间名、密码）
- [x] 房间加入（按名加入、密码验证）
- [x] 房间离开
- [x] 准备状态切换
- [x] 倒计时逻辑（开始、取消、到期）
- [x] 踢人逻辑（Host only）
- [x] CanStart 公式：`(online_count >= min) && (all_ready || host_force)`
- [x] 房间名验证（中文/英文/数字/下划线，≤12字符）
- [x] EventBus 发布所有 lobby 事件

---

## Implementation Notes

### 文件变更

| 文件 | 说明 |
|------|------|
| `Lobby/LobbyValidator.cs` | 验证工具（房间名、密码、CanStart、ShouldCancelCountdown） |
| `Lobby/LobbyManager.cs` | Lobby 核心实现（~300行） |

### 设计决策

- 使用 INetworkAdapter + INetworkManager 抽象 PUN2
- 所有状态变更通过 EventBus 发布事件
- LobbyValidator 是纯 C# 静态类，完全可测试
- 3秒加入冷却防刷
- 准备状态变化自动检查倒计时

### 待完成（PUN2 集成后）

- PlayerPropertyKeys.IsReady 同步
- RPC_LobbyCountdownStart/Cancel 发送
- RPC_KickPlayer 发送
- RPC_GameStart 发送

---

## QA Test Cases

- **TC-01**: CreateRoom 验证房间名格式 ✅
- **TC-02**: JoinRoom 验证密码 ✅
- **TC-03**: ToggleReady 切换状态 ✅
- **TC-04**: CanStart 公式正确 ✅
- **TC-05**: 倒计时开始/取消/到期 ✅
- **TC-06**: KickPlayer 仅 Host 可用 ✅

---

## Dependencies

- Depends on: LOBBY-001 (Events), LOBBY-002 (Interface), NET-003 (HostAuthorityGuard)
- Unlocks: LOBBY-004 (Lobby Tests)
