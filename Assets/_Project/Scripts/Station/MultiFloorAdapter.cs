// ============================================================================
// MultiFloorAdapter — 多楼层布局适配器
// ============================================================================
// 将 MultiFloorLayout 转换为 StationLayout，使现有单楼层系统
// （AnomalySystem、MapDataManager、FogOfWar）可以处理多楼层数据。
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

namespace LastMetro.Station
{
    /// <summary>
    /// 将 MultiFloorLayout 适配为 StationLayout。
    /// 所有楼层的房间合并到一个布局中，保留所有连接（包括跨楼层连接）。
    /// </summary>
    public static class MultiFloorAdapter
    {
        /// <summary>
        /// 将 MultiFloorLayout 转换为单个 StationLayout。
        /// 所有楼层的房间合并，保留所有连接关系。
        /// </summary>
        public static StationLayout ToStationLayout(MultiFloorLayout multiFloor)
        {
            if (multiFloor == null) return new StationLayout(0, 0);

            // 计算最大网格尺寸
            int maxWidth = 0;
            int maxHeight = 0;
            for (int f = 0; f < multiFloor.Floors.Count; f++)
            {
                maxWidth = Mathf.Max(maxWidth, multiFloor.Floors[f].GridWidth);
                maxHeight = Mathf.Max(maxHeight, multiFloor.Floors[f].GridHeight);
            }

            var layout = new StationLayout(maxWidth, maxHeight);

            // 添加所有房间
            for (int f = 0; f < multiFloor.Floors.Count; f++)
            {
                var floor = multiFloor.Floors[f];
                for (int i = 0; i < floor.Rooms.Count; i++)
                {
                    var roomInstance = floor.Rooms[i];
                    var stationRoom = ToStationRoom(roomInstance);
                    layout.AddRoom(stationRoom);
                }
            }

            // 建立连接（需要先添加所有房间，再建连接）
            for (int f = 0; f < multiFloor.Floors.Count; f++)
            {
                var floor = multiFloor.Floors[f];
                for (int i = 0; i < floor.Rooms.Count; i++)
                {
                    var roomInstance = floor.Rooms[i];
                    for (int j = 0; j < roomInstance.ConnectedRoomIds.Length; j++)
                    {
                        layout.ConnectRooms(roomInstance.Id, roomInstance.ConnectedRoomIds[j]);
                    }
                }
            }

            return layout;
        }

        /// <summary>
        /// 将单个楼层转换为 StationLayout（不含跨楼层连接）。
        /// </summary>
        public static StationLayout FloorToStationLayout(FloorData floor)
        {
            if (floor == null) return new StationLayout(0, 0);

            var layout = new StationLayout(floor.GridWidth, floor.GridHeight);

            for (int i = 0; i < floor.Rooms.Count; i++)
            {
                var roomInstance = floor.Rooms[i];
                var stationRoom = ToStationRoom(roomInstance);
                layout.AddRoom(stationRoom);
            }

            // 只建立本楼层内的连接
            var floorRoomIds = new HashSet<int>();
            for (int i = 0; i < floor.Rooms.Count; i++)
                floorRoomIds.Add(floor.Rooms[i].Id);

            for (int i = 0; i < floor.Rooms.Count; i++)
            {
                var roomInstance = floor.Rooms[i];
                for (int j = 0; j < roomInstance.ConnectedRoomIds.Length; j++)
                {
                    int neighborId = roomInstance.ConnectedRoomIds[j];
                    if (floorRoomIds.Contains(neighborId))
                        layout.ConnectRooms(roomInstance.Id, neighborId);
                }
            }

            return layout;
        }

        /// <summary>
        /// 获取楼层信息映射（roomId → floorIndex）。
        /// </summary>
        public static Dictionary<int, int> GetRoomFloorMap(MultiFloorLayout multiFloor)
        {
            var map = new Dictionary<int, int>();
            if (multiFloor == null) return map;

            for (int f = 0; f < multiFloor.Floors.Count; f++)
            {
                var floor = multiFloor.Floors[f];
                for (int i = 0; i < floor.Rooms.Count; i++)
                {
                    map[floor.Rooms[i].Id] = floor.FloorIndex;
                }
            }
            return map;
        }

        // ----------------------------------------------------------------
        // 内部转换
        // ----------------------------------------------------------------

        private static StationRoom ToStationRoom(RoomInstance roomInstance)
        {
            return new StationRoom(
                roomInstance.Id,
                roomInstance.Type,
                new Vector2Int(roomInstance.GridX, roomInstance.GridY),
                new Vector2Int(1, 1) // 每个房间占 1x1 格子
            );
        }
    }
}
