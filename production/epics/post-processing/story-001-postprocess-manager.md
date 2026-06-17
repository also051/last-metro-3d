# VISUAL-001: PostProcessManager — 后处理管理

**Sprint**: 10
**Priority**: Must Have
**Estimate**: 2h
**Status**: Ready

## Goal

后处理参数管理系统 — 通过 EffectSource 注册/注销，max-value 混合，dirty-flag 优化。

## Context

URP 后处理需要统一管理多个效果源（恐怖、异常、受伤等）的参数混合。纯逻辑层，不依赖 UGUI。

## Acceptance Criteria

- [ ] PostProcessChannel.cs — 11 通道枚举
- [ ] EffectSource.cs — 效果源数据
- [ ] PostProcessManager.cs — 管理器
- [ ] PostProcessTests.cs — 至少 10 个测试

## Design

```csharp
public enum PostProcessChannel
{
    Vignette, ChromaticAberration, Bloom, ColorGrading,
    MotionBlur, LensDistortion, FilmGrain, ShadowsMidtonesHighlights,
    DepthOfField, PaniniProjection, Noise
}

public class EffectSource
{
    public string SourceId;
    public int Priority;
    public float[] ChannelIntensities; // 11 floats
}

public class PostProcessManager
{
    public bool IsDirty { get; }
    public void RegisterSource(EffectSource source);
    public void UnregisterSource(string sourceId);
    public float GetChannelIntensity(PostProcessChannel channel);
    public void ClearDirty();
}
```

## Test Cases

1. RegisterSource_AddsSource
2. UnregisterSource_RemovesSource
3. GetChannelIntensity_NoSources_ReturnsZero
4. GetChannelIntensity_SingleSource_ReturnsValue
5. GetChannelIntensity_MultipleSources_ReturnsMax
6. IsDirty_TrueAfterChange
7. ClearDirty_ResetsFlag
8. RegisterSource_Duplicate_Replaces
9. GetChannelIntensity_Priority_HigherWins
10. UnregisterSource_NonExisting_NoError
