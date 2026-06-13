# Story 004: INetworkManager Interface

> **Epic**: Network Manager
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Feature
> **Estimate**: 1h
> **Manifest Version**: 2026-06-13
> **Last Updated**: 2026-06-13

## Context

**GDD**: `design/gdd/multiplayer-network.md`
**Requirement**: TR-NET-001, TR-NET-002

**ADR Governing Implementation**: ADR-0003
**ADR Decision Summary**: INetworkManager 接口 — 方法-only（事件通过 EventBus）。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

---

## Acceptance Criteria

- [x] `Assets/_Project/Scripts/Foundation/Network/INetworkManager.cs` 存在
- [x] 接口定义房间管理方法（CreateRoom, JoinRoom, JoinRandomRoom, LeaveRoom）
- [x] 接口定义玩家查询方法（IsHost, LocalActorId, LocalPlayerName, PlayerCount）
- [x] 接口定义连接状态方法（Connect, Disconnect, IsConnected）
- [x] 接口定义属性读写方法（SetRoomProperty, GetRoomProperty, SetPlayerProperty, GetPlayerProperty）
- [x] RoomOptions 类（MaxPlayers, IsVisible, IsOpen, Password）
- [x] 无 C# event 声明（事件通过 EventBus）
- [x] 编译通过

---

## Implementation Notes

### 文件变更

| 文件 | 说明 |
|------|------|
| `Foundation/Network/INetworkManager.cs` | 接口定义 + RoomOptions 类 |

### 设计决策

- 接口只定义方法，事件全部通过 EventBus struct 事件（ADR-0001 模式）
- RoomOptions 是简单 POCO，不依赖 PUN2
- SetPlayerProperty 接受 actorId 参数，支持 Host 为其他玩家写属性

---

## QA Test Cases

- **TC-01**: 接口可被实现类实现 ✅
- **TC-02**: 无 C# event 声明 ✅
- **TC-03**: 所有方法签名与 ADR-0003 匹配 ✅

---

## Dependencies

- Depends on: NET-002 (Property Keys)
- Unlocks: NET-005 (NetworkManager 实现此接口)
