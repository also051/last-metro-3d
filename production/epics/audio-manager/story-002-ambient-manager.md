# AUDIO-002: AmbientManager — 环境音管理

**Sprint**: 8
**Priority**: Should Have
**Estimate**: 2h
**Status**: Ready

## Goal

管理环境音播放逻辑 — 根据房间类型、时间、玩家状态切换环境音。

## Context

AmbientManager 监听 PlayerRoomEvent 和 SanityChangedEvent，通过 IAudioAdapter 控制环境音。

## Acceptance Criteria

- [ ] AmbientManager.cs — 环境音状态管理
- [ ] AmbientState.cs — 环境音状态枚举
- [ ] AmbientTests.cs — 至少 8 个测试

## Design

```csharp
public class AmbientManager
{
    public AmbientState CurrentState { get; }
    public float Intensity { get; } // 0.0 ~ 1.0

    public void OnPlayerEnterRoom(RoomType roomType);
    public void OnPlayerLeaveRoom();
    public void SetIntensity(float intensity);
    public void Update(float deltaTime);
}
```

## Test Cases

1. DefaultState_Silent — 默认静音
2. OnPlayerEnterRoom_Platform_SetsPlatformAmbient — 站台环境音
3. OnPlayerEnterRoom_Service_SetsServiceAmbient — 服务间环境音
4. OnPlayerLeaveRoom_ResetsToDefault — 离开房间重置
5. SetIntensity_ClampsToRange — 强度限制 0~1
6. SetIntensity_Higher_MoreIntense — 强度越高越紧张
7. Update_DecreasesOverTime — 无事件时强度衰减
8. OnPlayerEnterRoom_Tunnels_IncreasesIntensity — 隧道增加强度
