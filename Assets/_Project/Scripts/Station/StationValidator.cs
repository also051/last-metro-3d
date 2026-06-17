// ============================================================================
// StationValidator — 站点布局验证器
// 验证生成结果的合法性、连通性、平衡性
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Station
{
    /// <summary>验证严重程度</summary>
    public enum ValidationSeverity
    {
        Info,
        Warning,
        Error
    }

    /// <summary>验证问题</summary>
    public struct ValidationIssue
    {
        public ValidationSeverity Severity;
        public string Message;
        public string Context;

        public ValidationIssue(ValidationSeverity severity, string message, string context = null)
        {
            Severity = severity;
            Message = message;
            Context = context;
        }

        public override string ToString()
        {
            return $"[{Severity}] {Message}";
        }
    }

    /// <summary>验证结果</summary>
    public struct ValidationResult
    {
        public List<ValidationIssue> Issues;
        public bool HasErrors;
        public bool HasWarnings;
        public int ErrorCount;
        public int WarningCount;

        public bool IsValid => !HasErrors;
    }

    /// <summary>站点验证器</summary>
    public sealed class StationValidator
    {
        /// <summary>验证多楼层布局</summary>
        public ValidationResult Validate(MultiFloorLayout layout)
        {
            var result = new ValidationResult
            {
                Issues = new List<ValidationIssue>()
            };

            if (layout == null)
            {
                result.Issues.Add(new ValidationIssue(ValidationSeverity.Error, "布局为空"));
                Summarize(ref result);
                return result;
            }

            ValidateStructure(layout, ref result);
            ValidateConnectivity(layout, ref result);
            ValidateBalance(layout, ref result);
            ValidateSpecialRooms(layout, ref result);

            Summarize(ref result);
            return result;
        }

        /// <summary>验证单楼层</summary>
        public ValidationResult ValidateFloor(FloorData floor)
        {
            var result = new ValidationResult
            {
                Issues = new List<ValidationIssue>()
            };

            if (floor == null)
            {
                result.Issues.Add(new ValidationIssue(ValidationSeverity.Error, "楼层为空"));
                Summarize(ref result);
                return result;
            }

            if (floor.Rooms.Count == 0)
                result.Issues.Add(new ValidationIssue(ValidationSeverity.Error, $"楼层{floor.FloorIndex}没有房间"));

            if (floor.EntranceRoomId < 0)
                result.Issues.Add(new ValidationIssue(ValidationSeverity.Error, $"楼层{floor.FloorIndex}没有入口"));

            if (floor.ExitRoomId < 0)
                result.Issues.Add(new ValidationIssue(ValidationSeverity.Error, $"楼层{floor.FloorIndex}没有出口"));

            // 检查连通性
            if (!IsFloorConnected(floor))
                result.Issues.Add(new ValidationIssue(ValidationSeverity.Error, $"楼层{floor.FloorIndex}房间不完全连通"));

            // 检查重叠
            var overlaps = GetOverlappingRooms(floor);
            if (overlaps.Count > 0)
                result.Issues.Add(new ValidationIssue(ValidationSeverity.Warning, $"楼层{floor.FloorIndex}有{overlaps.Count}个房间重叠"));

            Summarize(ref result);
            return result;
        }

        // ---- 结构验证 ----

        private void ValidateStructure(MultiFloorLayout layout, ref ValidationResult result)
        {
            if (layout.FloorCount < 1)
                result.Issues.Add(new ValidationIssue(ValidationSeverity.Error, "楼层数必须大于0"));

            if (layout.Floors.Count == 0)
                result.Issues.Add(new ValidationIssue(ValidationSeverity.Error, "没有楼层数据"));
            else if (layout.Floors.Count != layout.FloorCount)
                result.Issues.Add(new ValidationIssue(ValidationSeverity.Warning, $"实际楼层数({layout.Floors.Count})与配置({layout.FloorCount})不匹配"));

            for (int i = 0; i < layout.Floors.Count; i++)
            {
                var floor = layout.Floors[i];
                if (floor.Rooms.Count == 0)
                    result.Issues.Add(new ValidationIssue(ValidationSeverity.Error, $"楼层{i}没有房间"));

                // 检查房间ID唯一性
                var ids = new HashSet<int>();
                for (int j = 0; j < floor.Rooms.Count; j++)
                {
                    if (!ids.Add(floor.Rooms[j].Id))
                        result.Issues.Add(new ValidationIssue(ValidationSeverity.Error, $"楼层{i}有重复房间ID: {floor.Rooms[j].Id}"));
                }
            }
        }

        // ---- 连通性验证 ----

        private void ValidateConnectivity(MultiFloorLayout layout, ref ValidationResult result)
        {
            for (int i = 0; i < layout.Floors.Count; i++)
            {
                var floor = layout.Floors[i];
                if (!IsFloorConnected(floor))
                    result.Issues.Add(new ValidationIssue(ValidationSeverity.Error, $"楼层{i}不完全连通"));
            }

            // 验证楼层间连接
            for (int i = 1; i < layout.Floors.Count; i++)
            {
                var prevFloor = layout.Floors[i - 1];
                var currFloor = layout.Floors[i];

                bool hasInterFloor = false;
                for (int j = 0; j < currFloor.Rooms.Count; j++)
                {
                    var room = currFloor.Rooms[j];
                    for (int k = 0; k < room.ConnectedRoomIds.Length; k++)
                    {
                        if (room.ConnectedRoomIds[k] == prevFloor.ExitRoomId)
                        {
                            hasInterFloor = true;
                            break;
                        }
                    }
                    if (hasInterFloor) break;
                }

                if (!hasInterFloor)
                    result.Issues.Add(new ValidationIssue(ValidationSeverity.Warning, $"楼层{i}与楼层{i - 1}之间没有楼梯连接"));
            }
        }

        // ---- 平衡性验证 ----

        private void ValidateBalance(MultiFloorLayout layout, ref ValidationResult result)
        {
            int totalRooms = layout.TotalRoomCount;
            if (totalRooms < layout.FloorCount * 3)
                result.Issues.Add(new ValidationIssue(ValidationSeverity.Warning, "房间数量偏少，可能影响游戏体验"));

            // 检查每层房间数是否均衡
            int minRooms = int.MaxValue;
            int maxRooms = 0;
            foreach (var floor in layout.Floors)
            {
                minRooms = Math.Min(minRooms, floor.Rooms.Count);
                maxRooms = Math.Max(maxRooms, floor.Rooms.Count);
            }

            if (maxRooms > minRooms * 3)
                result.Issues.Add(new ValidationIssue(ValidationSeverity.Info, "楼层间房间数量差异较大"));

            // 检查异常概率分布
            foreach (var floor in layout.Floors)
            {
                int zeroAnomaly = 0;
                for (int i = 0; i < floor.Rooms.Count; i++)
                {
                    if (floor.Rooms[i].AnomalyChance <= 0f) zeroAnomaly++;
                }
                if (zeroAnomaly == floor.Rooms.Count)
                    result.Issues.Add(new ValidationIssue(ValidationSeverity.Info, $"楼层{floor.FloorIndex}没有异常房间"));
            }
        }

        // ---- 特殊房间验证 ----

        private void ValidateSpecialRooms(MultiFloorLayout layout, ref ValidationResult result)
        {
            // 检查全局入口和出口
            if (layout.GlobalStartRoomId < 0)
                result.Issues.Add(new ValidationIssue(ValidationSeverity.Error, "没有全局入口"));

            if (layout.GlobalExitRoomId < 0)
                result.Issues.Add(new ValidationIssue(ValidationSeverity.Error, "没有全局出口"));

            // 检查出口在最后一层
            if (layout.Floors.Count > 0)
            {
                var lastFloor = layout.Floors[layout.Floors.Count - 1];
                bool hasExit = false;
                for (int i = 0; i < lastFloor.Rooms.Count; i++)
                {
                    if (lastFloor.Rooms[i].IsExitRoom) { hasExit = true; break; }
                }
                if (!hasExit)
                    result.Issues.Add(new ValidationIssue(ValidationSeverity.Warning, "最后一层没有出口房间"));
            }
        }

        // ---- 工具方法 ----

        private bool IsFloorConnected(FloorData floor)
        {
            if (floor.Rooms.Count <= 1) return true;

            // 构建本楼层房间ID集合，过滤跨楼层连接
            var floorRoomIds = new HashSet<int>();
            for (int i = 0; i < floor.Rooms.Count; i++)
                floorRoomIds.Add(floor.Rooms[i].Id);

            var visited = new HashSet<int>();
            var queue = new Queue<int>();

            visited.Add(floor.Rooms[0].Id);
            queue.Enqueue(floor.Rooms[0].Id);

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                RoomInstance? currentRoom = null;
                for (int i = 0; i < floor.Rooms.Count; i++)
                {
                    if (floor.Rooms[i].Id == current) { currentRoom = floor.Rooms[i]; break; }
                }

                if (!currentRoom.HasValue) continue;

                for (int i = 0; i < currentRoom.Value.ConnectedRoomIds.Length; i++)
                {
                    int neighbor = currentRoom.Value.ConnectedRoomIds[i];
                    // 只跟踪本楼层内的连接
                    if (!floorRoomIds.Contains(neighbor)) continue;
                    if (!visited.Contains(neighbor))
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                    }
                }
            }

            return visited.Count >= floor.Rooms.Count;
        }

        private List<(int, int)> GetOverlappingRooms(FloorData floor)
        {
            var overlaps = new List<(int, int)>();
            // 简化：基于网格位置检测（同一格子多个房间）
            var positions = new Dictionary<(int x, int y), int>();
            for (int i = 0; i < floor.Rooms.Count; i++)
            {
                var room = floor.Rooms[i];
                var key = (room.GridX, room.GridY);
                if (positions.TryGetValue(key, out var existingId))
                    overlaps.Add((existingId, room.Id));
                else
                    positions[key] = room.Id;
            }
            return overlaps;
        }

        private void Summarize(ref ValidationResult result)
        {
            result.ErrorCount = 0;
            result.WarningCount = 0;
            for (int i = 0; i < result.Issues.Count; i++)
            {
                if (result.Issues[i].Severity == ValidationSeverity.Error) result.ErrorCount++;
                if (result.Issues[i].Severity == ValidationSeverity.Warning) result.WarningCount++;
            }
            result.HasErrors = result.ErrorCount > 0;
            result.HasWarnings = result.WarningCount > 0;
        }
    }
}
