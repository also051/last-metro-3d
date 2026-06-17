# AUDIO-004: AudioManager Facade + StationRuntime 集成

**Sprint**: 8
**Priority**: Must Have
**Estimate**: 1.5h
**Status**: Ready

## Goal

AudioManager 门面类整合 AmbientManager 和 TerrorDirector，与 StationRuntime 集成。

## Context

AudioManager 是音频系统的入口，持有 AmbientManager 和 TerrorDirector 实例。StationRuntime 初始化时创建 AudioManager。

## Acceptance Criteria

- [ ] AudioManager.cs — 门面类
- [ ] StationRuntime 持有 AudioManager
- [ ] 集成测试通过

## Design

```csharp
public class AudioManager
{
    public IAudioAdapter Adapter { get; }
    public AmbientManager Ambient { get; }
    public TerrorDirector Terror { get; }

    public AudioManager(IAudioAdapter adapter);
    public void Update(float deltaTime);
    public void OnPlayerEnterRoom(RoomType roomType);
    public void OnPlayerLeaveRoom();
}
```

## Test Cases

1. Constructor_CreatesAmbientManager — 创建环境音管理器
2. Constructor_CreatesTerrorDirector — 创建恐怖导演
3. Update_UpdatesAmbient — 更新环境音
4. Update_UpdatesTerror — 更新恐怖
5. OnPlayerEnterRoom_DelegatesToAmbient — 委托给环境音
6. StationRuntime_HasAudioManager — StationRuntime 有音频管理器
7. StationRuntime_Initialize_CreatesAudio — 初始化创建音频
