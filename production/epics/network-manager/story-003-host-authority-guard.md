# Story 003: HostAuthorityGuard

> **Epic**: Network Manager
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Feature
> **Estimate**: 1.5h
> **Manifest Version**: 2026-06-13
> **Last Updated**: 2026-06-13

## Context

**GDD**: `design/gdd/multiplayer-network.md`
**Requirement**: TR-NET-001 (Host-authoritative state mutations)

**ADR Governing Implementation**: ADR-0003
**ADR Decision Summary**: HostAuthorityGuard 工具类 — ExecuteOnHost, RequestFromClient, BroadcastFromHost。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

---

## Acceptance Criteria

- [x] `Assets/_Project/Scripts/Foundation/Network/INetworkAdapter.cs` 存在
- [x] `Assets/_Project/Scripts/Foundation/Network/HostAuthorityGuard.cs` 存在
- [x] ExecuteOnHost: Host 执行 action，Client 跳过
- [x] RequestFromClient: Client 发 RPC 到 Host，Host 本地执行
- [x] BroadcastFromHost: Host 广播 RPC 到 All，Client 跳过
- [x] 所有方法记录 warning 日志（Client 尝试 Host 操作时）
- [x] `EditMode/HostAuthorityGuardTests.cs` 存在且测试通过

---

## Implementation Notes

### 文件变更

| 文件 | 说明 |
|------|------|
| `Foundation/Network/INetworkAdapter.cs` | 网络适配器接口（IsHost, SendRPC 等） |
| `Foundation/Network/RPCSendTarget.cs` | RPC 发送目标枚举（MasterClient/All/Others） |
| `Foundation/Network/HostAuthorityGuard.cs` | 权限守卫静态类 |
| `Tests/EditMode/HostAuthorityGuardTests.cs` | 8个测试 + MockNetworkAdapter |

### 设计决策

使用 `INetworkAdapter` 接口抽象 PUN2 调用，使 HostAuthorityGuard 可在 EditMode 测试中使用 Mock。返回 `bool` 表示是否执行，便于调用方判断。

---

## QA Test Cases

- **TC-01**: Host 执行 ExecuteOnHost → action 被调用 ✅
- **TC-02**: Client 执行 ExecuteOnHost → action 不被调用 ✅
- **TC-03**: Client 执行 RequestFromClient → SendRPC(MasterClient) 被调用 ✅
- **TC-04**: Host 执行 RequestFromClient → 本地执行，不发 RPC ✅
- **TC-05**: Host 执行 BroadcastFromHost → SendRPC(All) 被调用 ✅
- **TC-06**: Client 执行 BroadcastFromHost → 不发 RPC ✅
- **TC-07**: ExecuteOnHost 传递参数 ✅
- **TC-08**: RequestFromClient 传递 RPC 参数 ✅

---

## Dependencies

- Depends on: NET-002 (NetworkRPCs 常量)
- Unlocks: NET-004 (NetworkManager 使用 HostAuthorityGuard)
