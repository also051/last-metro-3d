# Story 002: Network Constants

> **Epic**: Network Manager
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Feature
> **Estimate**: 1h
> **Manifest Version**: 2026-06-13
> **Last Updated**: 2026-06-13

## Context

**GDD**: `design/gdd/multiplayer-network.md`
**Requirement**: TR-NET-004 (Custom Properties short keys)

**ADR Governing Implementation**: ADR-0003, ADR-0013
**ADR Decision Summary**: RoomPropertyKeys + PlayerPropertyKeys + NetworkRPCs 常量类。

**Engine**: Unity 2022.3 LTS | **Risk**: LOW

---

## Acceptance Criteria

- [x] `Assets/_Project/Scripts/Foundation/Network/RoomPropertyKeys.cs` 存在
- [x] `Assets/_Project/Scripts/Foundation/Network/PlayerPropertyKeys.cs` 存在
- [x] `Assets/_Project/Scripts/Foundation/Network/NetworkRPCs.cs` 存在
- [x] 所有 key 值与 ADR-0003 完全匹配
- [x] 无重复 key 值
- [x] `EditMode/NetworkConstantsTests.cs` 存在且测试通过

---

## Implementation Notes

### 文件变更

| 文件 | 说明 |
|------|------|
| `Foundation/Network/RoomPropertyKeys.cs` | 6个房间属性 key（2-3字符） |
| `Foundation/Network/PlayerPropertyKeys.cs` | 6个玩家属性 key（2-3字符） |
| `Foundation/Network/NetworkRPCs.cs` | 19个 RPC 名称常量 |
| `Tests/EditMode/NetworkConstantsTests.cs` | 10个测试 |

---

## QA Test Cases

- **TC-01**: RoomPropertyKeys 值与 ADR 匹配 ✅
- **TC-02**: PlayerPropertyKeys 值与 ADR 匹配 ✅
- **TC-03**: NetworkRPCs 值与 ADR 匹配 ✅
- **TC-04**: 跨类无重复 key ✅
- **TC-05**: 所有 RPC 以 "RPC_" 前缀 ✅
- **TC-06**: 无重复 RPC 名称 ✅
- **TC-07**: RoomPropertyKeys 有 6 个 ✅
- **TC-08**: PlayerPropertyKeys 有 6 个 ✅
- **TC-09**: NetworkRPCs 有 19 个 ✅
- **TC-10**: 所有 key 为 2-3 字符 ✅

---

## Dependencies

- Depends on: ADR-0003
- Unlocks: NET-003 (HostAuthorityGuard 使用 RPC 常量)
