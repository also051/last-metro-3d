# STATION-003: Multi-Floor System Integration

**Sprint**: 6
**Priority**: Must Have
**Estimate**: 3h
**Status**: Ready

## Goal

更新 AnomalySystem、MapDataManager、FogOfWar 系统，使其原生支持 MultiFloorLayout，或通过适配器无缝集成。

## Context

STATION-002 创建了适配器。现在需要将适配器集成到各系统中，使它们可以接受 MultiFloorLayout 输入。

## Acceptance Criteria

- [ ] AnomalySystem 支持 MultiFloorLayout 注入
- [ ] MapDataManager 支持 MultiFloorLayout 初始化
- [ ] FogOfWar 支持多楼层可见性
- [ ] 所有现有测试仍然通过
- [ ] 新增多楼层集成测试

## Changes

### 1. AnomalySystem — 多楼层注入

```csharp
// 新增方法
public void InjectForMultiFloorLayout(MultiFloorLayout layout)
{
    var roomFloorMap = MultiFloorAdapter.GetRoomFloorMap(layout);
    foreach (var floor in layout.Floors)
    {
        for (int i = 0; i < floor.Rooms.Count; i++)
        {
            var room = floor.Rooms[i];
            if (room.AnomalyChance > 0f && _rng.NextDouble() < room.AnomalyChance)
            {
                var type = (AnomalyType)_rng.Next(4);
                var severity = (AnomalySeverity)_rng.Next(3);
                InjectAnomaly(type, severity, room.Id, roomFloorMap[room.Id]);
            }
        }
    }
}
```

### 2. MapDataManager — 多楼层初始化

```csharp
// 新增重载
public void Initialize(MultiFloorLayout multiFloor)
{
    var layout = MultiFloorAdapter.ToStationLayout(multiFloor);
    Initialize(layout);
    _roomFloorMap = MultiFloorAdapter.GetRoomFloorMap(multiFloor);
}

// 新增属性
public int GetFloorForRoom(int roomId) =>
    _roomFloorMap.TryGetValue(roomId, out int floor) ? floor : -1;
```

### 3. FogOfWar — 无变更

FogOfWar 依赖 MapDataManager，只要 MapDataManager 支持多楼层，FogOfWar 自动支持。BFS 遍历已经处理跨楼层连接。

## Test Cases

1. AnomalySystem_InjectMultiFloor_CreatesAnomaliesAcrossFloors — 跨楼层异常创建
2. AnomalySystem_InjectMultiFloor_SafeRoomsSkipped — 安全区跳过
3. MapDataManager_InitMultiFloor_AllRoomsTracked — 所有房间被追踪
4. MapDataManager_InitMultiFloor_CorrectFloorMapping — 楼层映射正确
5. MapDataManager_MoveToRoom_CrossFloor_Works — 跨楼层移动正确
6. FogOfWar_MultiFloor_VisibilityPropagates — 跨楼层可见性传播
7. FogOfWar_MultiFloor_VisionRangeRespected — 视野范围正确

## Technical Notes

- 优先使用适配器模式，避免重写现有系统
- 保持向后兼容：现有单楼层 API 不变
- MapDataManager 的 _roomFloorMap 是私有字段，需要新增
