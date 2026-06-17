# SAVE-010: StationRuntime 存档集成

**Sprint**: 9
**Priority**: Must Have
**Estimate**: 1.5h
**Status**: Ready

## Goal

将 StationRuntime 状态序列化为存档数据，支持保存和恢复。

## Context

玩家在游戏中需要保存/加载进度。StationRuntime 的布局、异常、谜题、恐怖状态都需要持久化。

## Acceptance Criteria

- [ ] StationSaveData.cs — 存档数据结构
- [ ] StationRuntime 扩展方法 (ToSaveData / LoadFromSaveData)
- [ ] RuntimeSaveTests.cs — 至少 6 个测试

## Design

```csharp
[Serializable]
public class StationSaveData
{
    public int Seed;
    public int CurrentFloor;
    public List<AnomalySaveData> Anomalies;
    public List<PuzzleSaveData> Puzzles;
    public float TerrorLevel;
}

public static class StationRuntimeSaver
{
    public static StationSaveData ToSaveData(this StationRuntime runtime);
    public static void LoadFromSaveData(this StationRuntime runtime, StationSaveData data);
}
```

## Test Cases

1. ToSaveData_PreservesSeed
2. ToSaveData_PreservesFloor
3. ToSaveData_PreservesTerrorLevel
4. RoundTrip_PreservesState
5. LoadFromSaveData_RestoresAnomalies
6. LoadFromSaveData_RestoresPuzzles
