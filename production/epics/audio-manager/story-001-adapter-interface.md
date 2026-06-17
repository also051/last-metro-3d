# AUDIO-001: IAudioAdapter + Audio Events

**Sprint**: 8
**Priority**: Must Have
**Estimate**: 1.5h
**Status**: Ready

## Goal

定义音频系统核心接口和事件结构，为后续 AmbientManager 和 TerrorDirector 提供抽象层。

## Context

音频播放需要与具体引擎（FMOD/Wwise/Unity Audio）解耦。通过 IAudioAdapter 接口，逻辑层只依赖抽象。

## Acceptance Criteria

- [ ] IAudioAdapter.cs — 音频播放接口
- [ ] AudioEvents.cs — 音频相关事件结构
- [ ] AudioBusType.cs — 总线类型枚举
- [ ] AudioTests.cs — 至少 8 个测试

## Design

```csharp
public interface IAudioAdapter
{
    void PlayOneShot(string eventPath, float volume = 1f);
    void PlayMusic(string eventPath, float fadeIn = 0f);
    void StopMusic(float fadeOut = 0f);
    void SetGlobalParameter(string name, float value);
    void SetBusVolume(AudioBusType bus, float volume);
    void MuteBus(AudioBusType bus, bool muted);
}

public enum AudioBusType
{
    Master, Music, SFX, Ambient, Voice, UI, Terror, Entity
}
```

## Test Cases

1. IAudioAdapter_HasPlayOneShot — 接口有 PlayOneShot
2. IAudioAdapter_HasPlayMusic — 接口有 PlayMusic
3. IAudioAdapter_HasStopMusic — 接口有 StopMusic
4. IAudioAdapter_HasSetGlobalParameter — 接口有 SetGlobalParameter
5. IAudioAdapter_HasSetBusVolume — 接口有 SetBusVolume
6. AudioBusType_HasExpectedValues — 枚举有 8 个值
7. AudioEvents_MusicStarted_HasFields — 事件结构正确
8. AudioEvents_TerrorLevelChanged_HasFields — 事件结构正确
