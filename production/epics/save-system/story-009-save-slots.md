# SAVE-009: SaveSlotManager — 存档槽管理

**Sprint**: 9
**Priority**: Should Have
**Estimate**: 1.5h
**Status**: Ready

## Goal

多存档槽管理 — 支持创建、加载、删除存档，元数据预览。

## Context

玩家需要多个存档槽位。SaveSlotManager 管理槽位元数据和存档操作。

## Acceptance Criteria

- [ ] SaveSlotInfo.cs — 存档元数据
- [ ] SaveSlotManager.cs — 槽位管理器
- [ ] SaveSlotTests.cs — 至少 8 个测试

## Design

```csharp
[Serializable]
public class SaveSlotInfo
{
    public int SlotIndex;
    public string DisplayName;
    public DateTime LastSaved;
    public float PlayTimeHours;
    public int FloorReached;
}

public class SaveSlotManager
{
    public int MaxSlots { get; }
    public IReadOnlyList<SaveSlotInfo> Slots { get; }
    public int? ActiveSlot { get; }

    public void CreateSlot(int index, string name);
    public void DeleteSlot(int index);
    public void SetActiveSlot(int index);
    public SaveSlotInfo GetSlotInfo(int index);
}
```

## Test Cases

1. MaxSlots_DefaultIs5
2. CreateSlot_AddsToList
3. DeleteSlot_RemovesFromList
4. SetActiveSlot_SetsActive
5. GetSlotInfo_Existing_ReturnsInfo
6. GetSlotInfo_Empty_ReturnsNull
7. CreateSlot_Duplicate_Overwrites
8. ActiveSlot_DefaultIsNull
