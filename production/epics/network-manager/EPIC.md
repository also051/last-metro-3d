# Epic: Network Manager

> **Layer**: Foundation
> **GDD**: design/gdd/multiplayer-network.md
> **Architecture Module**: Foundation/NetworkManager
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories network-manager`

## Overview

实现 NetworkManager 门面，封装 Photon PUN2，桥接 PUN2 回调到 EventBus struct 事件。实现 Host 权限守卫、Custom Properties 短键同步、RPC 桥接、重连快照、Host 迁移处理。

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|-----------------|-------------|
| ADR-0003: Photon PUN2 Integration | NetworkManager 门面 + PUN2→EventBus 桥接 + Host 权限 | MEDIUM |
| ADR-0013: Network Sync Strategy | 同步方法分类 + Custom Properties schema + 频率分层 | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-NET-001 | Host-authoritative state mutations | ADR-0003 ✅ |
| TR-NET-002 | PUN2 callbacks bridge to EventBus | ADR-0003 ✅ |
| TR-NET-003 | AutomaticallySyncScene = false | ADR-0003 ✅ |
| TR-NET-004 | Custom Properties short keys (2-3 chars) | ADR-0013 ✅ |
| TR-NET-005 | Reconnection snapshot (~500 bytes) | ADR-0013 ✅ |
| TR-NET-006 | Host migration stabilization (5s) | ADR-0003 ✅ |

## Definition of Done

- NetworkManager.cs（MonoBehaviourPunCallbacks 门面）
- RoomManager（加入/离开/创建房间）
- PropertySyncManager（Custom Properties 读写）
- RPCBridge（RPC→EventBus 事件桥接）
- HostMigrationHandler（迁移快照 + 稳定化流程）
- HostAuthorityGuard（权限检查辅助类）
- 重连快照序列化（~500 bytes JSON）
- 集成测试：房间创建/加入、属性同步、重连

## Next Step

Run `/create-stories network-manager` to break this epic into implementable stories.
