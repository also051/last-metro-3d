# STATION-002: MultiFloorLayout Adapter

**Sprint**: 6
**Priority**: Must Have
**Estimate**: 2h
**Status**: Ready

## Goal

创建适配器，将 MultiFloorLayout 转换为现有系统使用的 StationLayout，使 AnomalySystem、MapDataManager、FogOfWar 等系统无需重写即可支持多楼层。

## Context

现有系统（AnomalySystem、MapDataManager、FogOfWar）都使用单楼层的 StationLayout。FloorGenerator 生成的是 MultiFloorLayout。需要一个适配层来桥接两种数据结构。

## Acceptance Criteria

- [ ] MultiFloorAdapter.cs — 适配器类
- [ ] MultiFloorAdapterTests.cs — 至少 8 个测试
- [ ] 支持将 MultiFloorLayout 转换为 StationLayout
- [ ] 保留房间连接关系（包括跨楼层连接）
- [ ] 保留房间类型和属性

## Design

```csharp
namespace LastMetro.Station
{
    /// <summary>
    /// 将 MultiFloorLayout 适配为 StationLayout。
    /// 使现有单楼层系统可以处理多楼层数据。
    /// </summary>
    public static class MultiFloorAdapter
    {
        /// <summary>
        /// 将 MultiFloorLayout 转换为单个 StationLayout。
        /// 所有楼层的房间合并到一个布局中，保留所有连接。
        /// </summary>
        public static StationLayout ToStationLayout(MultiFloorLayout multiFloor);

        /// <summary>
        /// 将单个楼层转换为 StationLayout。
        /// </summary>
        public static StationLayout FloorToStationLayout(FloorData floor);

        /// <summary>
        /// 获取楼层信息映射（roomId -> floorIndex）。
        /// </summary>
        public static Dictionary<int, int> GetRoomFloorMap(MultiFloorLayout multiFloor);
    }
}
```

## Test Cases

1. ToStationLayout_SingleFloor_PreservesRooms — 单楼层保留所有房间
2. ToStationLayout_MultiFloor_MergesAllRooms — 多楼层合并所有房间
3. ToStationLayout_PreservesConnections — 保留同层连接
4. ToStationLayout_PreservesInterFloorConnections — 保留跨楼层连接
5. ToStationLayout_PreservesRoomTypes — 保留房间类型
6. FloorToStationLayout_CorrectRoomCount — 单层转换房间数正确
7. GetRoomFloorMap_CorrectMapping — 楼层映射正确
8. ToStationLayout_IsFullyConnected — 转换后布局连通

## Technical Notes

- StationRoom 使用 Vector2Int Position，RoomInstance 使用 GridX/GridY — 需要转换
- StationRoom 的 Connections 是 List<int>，RoomInstance 的 ConnectedRoomIds 是 int[] — 需要适配
- 跨楼层连接需要保留，使 BFS 可以遍历所有楼层
- RoomType 枚举在两个系统中一致（Platform, Corridor, Service, Exit）
