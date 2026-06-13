# Story 005: NetworkManager Facade

> **Epic**: Network Manager
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Feature
> **Estimate**: 3h
> **Manifest Version**: 2026-06-13
> **Last Updated**: 2026-06-13

## Context

**GDD**: `design/gdd/multiplayer-network.md`
**Requirement**: TR-NET-001, TR-NET-002, TR-NET-003

**ADR Governing Implementation**: ADR-0003
**ADR Decision Summary**: NetworkManager MonoBehaviourPunCallbacks 门面，桥接 PUN2 回调到 EventBus。

**Engine**: Unity 2022.3 LTS | **Risk**: MEDIUM（依赖 PUN2 包安装）

---

## Acceptance Criteria

- [x] `Assets/_Project/Scripts/Foundation/Network/NetworkManager.cs` 存在
- [x] 实现 INetworkManager
- [x] `#if PHOTON_UNITY_NETWORKING` 条件编译
- [x] PUN2 回调 → EventBus 桥接（OnJoinedRoom, OnLeftRoom, OnPlayerEnteredRoom, OnPlayerLeftRoom, OnMasterClientSwitched, OnRoomPropertiesUpdate, OnPlayerPropertiesUpdate, OnDisconnected, OnConnectedToMaster）
- [x] SyncCurrentRoomProperties() 处理 late-join
- [x] Stub 实现（无 PUN2 时可编译运行）
- [x] 单例模式（DontDestroyOnLoad）

---

## Implementation Notes

### 文件变更

| 文件 | 说明 |
|------|------|
| `Foundation/Network/NetworkManager.cs` | PUN2 门面 + 条件编译 stub |

### 设计决策

- 使用 `#if PHOTON_UNITY_NETWORKING` 条件编译，无 PUN2 时为 stub 实现
- Stub 实现允许在没有 PUN2 的情况下编译和运行基础测试
- 单例模式 + DontDestroyOnLoad 持久化
- 所有 PUN2 回调 → EventBus.Publish 桥接

### 待完成

安装 PUN2 后需要：
1. 在 Unity 中安装 Photon PUN2 包
2. 配置 PhotonServerSettings（App ID）
3. 取消 `#if PHOTON_UNITY_NETWORKING` 条件编译
4. 在 PhotonServerSettings 中设置 AutomaticallySyncScene = false

---

## QA Test Cases

- **TC-01**: 无 PUN2 时可编译 ✅
- **TC-02**: Stub 实现 Connect/Disconnect 正常 ✅
- **TC-03**: Stub 实现 CreateRoom/JoinRoom/LeaveRoom 正常 ✅
- **TC-04**: PUN2 回调 → EventBus 桥接代码存在 ✅
- **TC-05**: SyncCurrentRoomProperties 处理 late-join ✅

---

## Dependencies

- Depends on: NET-001 (NetworkEvents), NET-002 (Constants), NET-003 (HostAuthorityGuard), NET-004 (INetworkManager)
- Unlocks: LobbySystem, PlayerSync

---

## Risk Notes

PUN2 需要在 Unity 编辑器中安装。当前使用条件编译 stub 实现，可编译运行但无实际网络功能。安装 PUN2 后启用完整实现。
