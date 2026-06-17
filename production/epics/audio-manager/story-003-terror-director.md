# AUDIO-003: TerrorDirector — 恐怖氛围控制

**Sprint**: 8
**Priority**: Should Have
**Estimate**: 2h
**Status**: Ready

## Goal

恐怖氛围控制系统 — 根据异常、实体、理智值动态调整恐怖音乐参数。

## Context

TerrorDirector 直接调用 IAudioAdapter.SetGlobalParameter（10Hz 频率），不经过 EventBus。监听 AnomalyStateChangedEvent 和 EntityNearPlayerEvent。

## Acceptance Criteria

- [ ] TerrorDirector.cs — 恐怖氛围控制器
- [ ] TerrorLevel.cs — 恐怖等级枚举
- [ ] TerrorTests.cs — 至少 8 个测试

## Design

```csharp
public class TerrorDirector
{
    public TerrorLevel CurrentLevel { get; }
    public float TerrorIntensity { get; } // 0.0 ~ 1.0

    public void OnAnomalyActivated(int anomalyId, AnomalySeverity severity);
    public void OnEntityNearPlayer(EntityType entityType, float distance);
    public void OnSanityChanged(float sanity, SanityTier tier);
    public void Update(float deltaTime);
    public void Reset();
}
```

## Test Cases

1. DefaultState_Calm — 默认平静
2. OnAnomalyActivated_Mild_SlightIncrease — 轻微异常小幅增加
3. OnAnomalyActivated_Critical_LargeIncrease — 严重异常大幅增加
4. OnEntityNearPlayer_Close_HighTerror — 实体靠近高恐怖
5. OnEntityNearPlayer_Far_LowTerror — 实体远离低恐怖
6. OnSanityChanged_Low_IncreasesTerror — 低理智增加恐怖
7. Update_DecreasesOverTime — 无事件时恐怖衰减
8. Reset_ClearsTerror — 重置清空恐怖
