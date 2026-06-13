# Story 001: Network Event Structs

> **Epic**: Network Manager
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Feature
> **Estimate**: 1.5h
> **Manifest Version**: 2026-06-13
> **Last Updated**: 2026-06-13

## Context

**GDD**: `design/gdd/multiplayer-network.md`
**Requirement**: TR-NET-002 (PUN2 callbacks bridge to EventBus)

**ADR Governing Implementation**: ADR-0003
**ADR Decision Summary**: 12个网络事件结构体，通过EventBus解耦PUN2回调。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

---

## Acceptance Criteria

- [x] `Assets/_Project/Scripts/Foundation/Events/NetworkEvents.cs` 存在
- [x] 12个 readonly struct 定义正确
- [x] 含 string 字段的 struct: NetworkRoomJoinedEvent, NetworkPlayerJoinedEvent, NetworkPlayerLeftEvent, NetworkHostMigratedEvent, NetworkStationChangedEvent, NetworkDisconnectedEvent
- [x] 无 string 字段的 struct: NetworkRoomLeftEvent, NetworkGameStateChangedEvent, NetworkAnomalyStateChangedEvent, NetworkPlayerSanityChangedEvent, NetworkPlayerAliveChangedEvent, NetworkConnectedEvent
- [x] `EditMode/NetworkEventTests.cs` 存在且测试通过

---

## Implementation Notes

### 文件变更

| 文件 | 说明 |
|------|------|
| `Foundation/Events/NetworkEvents.cs` | 12个网络事件 readonly struct，命名空间 `LastMetro.Events.Network` |
| `Tests/EditMode/NetworkEventTests.cs` | 17个测试（存在性、readonly、构造、EventBus集成） |

### 事件列表

| 事件 | 字段 | PUN2 回调来源 |
|------|------|--------------|
| NetworkRoomJoinedEvent | string RoomName, int PlayerCount | OnJoinedRoom |
| NetworkRoomLeftEvent | （空） | OnLeftRoom |
| NetworkPlayerJoinedEvent | int ActorId, string PlayerName | OnPlayerEnteredRoom |
| NetworkPlayerLeftEvent | int ActorId, string PlayerName | OnPlayerLeftRoom |
| NetworkHostMigratedEvent | int NewHostActorId, string NewHostName | OnMasterClientSwitched |
| NetworkGameStateChangedEvent | GameState NewState | OnRoomPropertiesUpdate |
| NetworkAnomalyStateChangedEvent | AnomalyState NewState | OnRoomPropertiesUpdate |
| NetworkStationChangedEvent | string StationId | OnRoomPropertiesUpdate |
| NetworkPlayerSanityChangedEvent | int ActorId, float Sanity | OnPlayerPropertiesUpdate |
| NetworkPlayerAliveChangedEvent | int ActorId, bool IsAlive | OnPlayerPropertiesUpdate |
| NetworkDisconnectedEvent | string Cause | OnDisconnected |
| NetworkConnectedEvent | （空） | OnConnectedToMaster |

---

## QA Test Cases

- **TC-01**: 所有12个网络事件类型存在 ✅
- **TC-02**: 所有 struct readonly ✅
- **TC-03**: 命名规范（以Event结尾）✅
- **TC-04~15**: 各事件构造/取值正确 ✅
- **TC-16**: EventBus 发布/订阅集成 ✅
- **TC-17**: 命名空间 LastMetro.Events.Network ✅

---

## Dependencies

- Depends on: ADR-0001 (EventBus), ADR-0003 (Network Events 定义)
- Unlocks: NET-002 (Property Keys 依赖事件类型)
