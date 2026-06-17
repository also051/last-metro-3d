// ============================================================================
// FloorGenerator — 多楼层站点生成器
// 在现有StationGenerator基础上扩展多楼层支持
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Station
{
    /// <summary>楼层数据</summary>
    public sealed class FloorData
    {
        public int FloorIndex;
        public string FloorName;
        public int GridWidth;
        public int GridHeight;
        public List<RoomInstance> Rooms;
        public int EntranceRoomId;
        public int ExitRoomId;
        public float AnomalyChanceBase;

        public FloorData()
        {
            Rooms = new List<RoomInstance>();
        }
    }

    /// <summary>楼层中的房间实例</summary>
    public struct RoomInstance
    {
        public int Id;
        public string TemplateId;
        public RoomType Type;
        public int GridX;
        public int GridY;
        public int FloorIndex;
        public RoomTag Tags;
        public int AnomalySlots;
        public int PuzzleSlots;
        public int EntitySlots;
        public float AnomalyChance;
        public bool IsStartRoom;
        public bool IsExitRoom;
        public bool IsStairwell;
        public int[] ConnectedRoomIds;

        public RoomInstance(int id)
        {
            Id = id;
            TemplateId = null;
            Type = RoomType.Corridor;
            GridX = 0;
            GridY = 0;
            FloorIndex = 0;
            Tags = RoomTag.None;
            AnomalySlots = 0;
            PuzzleSlots = 0;
            EntitySlots = 0;
            AnomalyChance = 0f;
            IsStartRoom = false;
            IsExitRoom = false;
            IsStairwell = false;
            ConnectedRoomIds = Array.Empty<int>();
        }
    }

    /// <summary>多楼层站点布局</summary>
    public sealed class MultiFloorLayout
    {
        public int Seed;
        public int FloorCount;
        public List<FloorData> Floors;
        public int GlobalStartRoomId;
        public int GlobalExitRoomId;

        public MultiFloorLayout()
        {
            Floors = new List<FloorData>();
        }

        /// <summary>获取指定楼层</summary>
        public FloorData GetFloor(int index)
        {
            return index >= 0 && index < Floors.Count ? Floors[index] : null;
        }

        /// <summary>按ID查找房间（全楼层）</summary>
        public RoomInstance? FindRoom(int roomId)
        {
            foreach (var floor in Floors)
            {
                for (int i = 0; i < floor.Rooms.Count; i++)
                {
                    if (floor.Rooms[i].Id == roomId)
                        return floor.Rooms[i];
                }
            }
            return null;
        }

        /// <summary>获取所有房间数</summary>
        public int TotalRoomCount
        {
            get
            {
                int count = 0;
                foreach (var floor in Floors)
                    count += floor.Rooms.Count;
                return count;
            }
        }

        /// <summary>获取指定类型的所有房间</summary>
        public List<RoomInstance> GetRoomsByType(RoomType type)
        {
            var result = new List<RoomInstance>();
            foreach (var floor in Floors)
            {
                for (int i = 0; i < floor.Rooms.Count; i++)
                {
                    if (floor.Rooms[i].Type == type)
                        result.Add(floor.Rooms[i]);
                }
            }
            return result;
        }
    }

    /// <summary>多楼层生成配置</summary>
    public struct FloorGenerationConfig
    {
        public int Seed;
        public int FloorCount;
        public int GridWidth;
        public int GridHeight;
        public int RoomsPerFloorMin;
        public int RoomsPerFloorMax;
        public float AnomalyChanceBase;
        public float AnomalyChancePerFloor;
        public bool GuaranteeShop;
        public bool GuaranteeSafeRoom;
        public int StairsPerFloor;  // 每层楼楼梯数

        public static FloorGenerationConfig Default => new FloorGenerationConfig
        {
            Seed = 0,
            FloorCount = 3,
            GridWidth = 5,
            GridHeight = 5,
            RoomsPerFloorMin = 5,
            RoomsPerFloorMax = 10,
            AnomalyChanceBase = 0.1f,
            AnomalyChancePerFloor = 0.05f,
            GuaranteeShop = true,
            GuaranteeSafeRoom = true,
            StairsPerFloor = 1
        };
    }

    /// <summary>多楼层生成器</summary>
    public sealed class FloorGenerator
    {
        private readonly RoomTemplateRegistry _registry;
        private int _nextRoomId;

        public FloorGenerator(RoomTemplateRegistry registry)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        /// <summary>生成多楼层布局</summary>
        public MultiFloorLayout Generate(FloorGenerationConfig config)
        {
            var rng = new System.Random(config.Seed);
            var layout = new MultiFloorLayout
            {
                Seed = config.Seed,
                FloorCount = config.FloorCount
            };

            _nextRoomId = 0;
            int? previousExitId = null;

            for (int floor = 0; floor < config.FloorCount; floor++)
            {
                int roomsThisFloor = rng.Next(config.RoomsPerFloorMin, config.RoomsPerFloorMax + 1);
                var floorData = GenerateFloor(rng, config, floor, roomsThisFloor, previousExitId);
                layout.Floors.Add(floorData);

                // 下一层的入口连接到本层的出口
                if (floorData.ExitRoomId >= 0)
                    previousExitId = floorData.ExitRoomId;
            }

            // 设置全局入口和出口
            if (layout.Floors.Count > 0)
            {
                layout.GlobalStartRoomId = layout.Floors[0].EntranceRoomId;
                layout.GlobalExitRoomId = layout.Floors[layout.Floors.Count - 1].ExitRoomId;
            }

            return layout;
        }

        /// <summary>使用随机种子生成</summary>
        public MultiFloorLayout GenerateRandom(FloorGenerationConfig config)
        {
            config.Seed = new System.Random().Next();
            return Generate(config);
        }

        // ---- 内部 ----

        private FloorData GenerateFloor(System.Random rng, FloorGenerationConfig config, int floor, int roomCount, int? connectedFromId)
        {
            var floorData = new FloorData
            {
                FloorIndex = floor,
                FloorName = $"B{floor + 1}F",
                GridWidth = config.GridWidth,
                GridHeight = config.GridHeight,
                AnomalyChanceBase = config.AnomalyChanceBase + config.AnomalyChancePerFloor * floor
            };

            // 生成房间路径
            var path = GeneratePath(rng, config.GridWidth, config.GridHeight, roomCount);
            var placed = new HashSet<(int x, int y)>();

            // 放置路径上的房间
            for (int i = 0; i < path.Count; i++)
            {
                var (px, py) = path[i];
                var template = _registry.SelectRandom(rng, RoomType.Corridor, floor)
                    ?? CreateFallbackTemplate(RoomType.Corridor);
                var room = CreateRoom(template, px, py, floor);
                floorData.Rooms.Add(room);
                placed.Add((px, py));
            }

            // 标记入口和出口
            if (floorData.Rooms.Count >= 2)
            {
                var entrance = floorData.Rooms[0];
                entrance.Type = RoomType.Platform;
                entrance.IsStartRoom = true;
                floorData.Rooms[0] = entrance;
                floorData.EntranceRoomId = entrance.Id;

                var exit = floorData.Rooms[floorData.Rooms.Count - 1];
                exit.Type = RoomType.Exit;
                exit.IsExitRoom = true;
                floorData.Rooms[floorData.Rooms.Count - 1] = exit;
                floorData.ExitRoomId = exit.Id;
            }

            // 添加支线房间
            int extraRooms = rng.Next(0, Math.Max(1, roomCount - path.Count + 1));
            AddBranchRooms(rng, floorData, config, floor, placed, extraRooms);

            // 放置特殊房间
            if (config.GuaranteeShop)
                PlaceSpecialRoom(rng, floorData, floor, placed, RoomType.Service, RoomTag.ShopArea);

            if (config.GuaranteeSafeRoom)
                PlaceSpecialRoom(rng, floorData, floor, placed, RoomType.Service, RoomTag.SafeZone);

            // 建立连接
            EstablishConnections(floorData);

            // 连接到上一层
            if (connectedFromId.HasValue)
            {
                ConnectToFloors(floorData, connectedFromId.Value);
            }

            // 设置异常概率
            SetAnomalyChances(floorData, rng);

            return floorData;
        }

        private List<(int x, int y)> GeneratePath(System.Random rng, int width, int height, int targetLength)
        {
            var path = new List<(int x, int y)>();
            int x = rng.Next(width);
            int y = 0;
            path.Add((x, y));

            int maxSteps = width * height;
            while (path.Count < targetLength && maxSteps-- > 0)
            {
                // 随机方向，偏向下
                int dir = rng.Next(4);
                switch (dir)
                {
                    case 0: y = Math.Min(height - 1, y + 1); break; // 下
                    case 1: x = Math.Max(0, x - 1); break;         // 左
                    case 2: x = Math.Min(width - 1, x + 1); break; // 右
                    case 3: y = Math.Max(0, y - 1); break;         // 上
                }

                if (!path.Contains((x, y)))
                    path.Add((x, y));
            }

            // 确保至少有一个最底部的房间
            bool hasBottom = false;
            foreach (var p in path)
            {
                if (p.y == height - 1) { hasBottom = true; break; }
            }
            if (!hasBottom)
            {
                // Find the lowest room in the path and place bottom room directly below it
                int maxY = -1;
                int bottomX = path[path.Count - 1].x;
                for (int i = 0; i < path.Count; i++)
                {
                    if (path[i].y > maxY)
                    {
                        maxY = path[i].y;
                        bottomX = path[i].x;
                    }
                }
                int targetY = Math.Min(height - 1, maxY + 1);
                path.Add((bottomX, targetY));
            }

            return path;
        }

        private void AddBranchRooms(System.Random rng, FloorData floorData, FloorGenerationConfig config, int floor, HashSet<(int x, int y)> placed, int count)
        {
            int added = 0;
            int attempts = 0;

            while (added < count && attempts < count * 10)
            {
                attempts++;
                int x = rng.Next(config.GridWidth);
                int y = rng.Next(config.GridHeight);

                if (placed.Contains((x, y))) continue;
                if (!HasAdjacentPlaced(placed, x, y)) continue;

                var roomTypes = new[] { RoomType.Corridor, RoomType.Service };
                var type = roomTypes[rng.Next(roomTypes.Length)];
                var template = _registry.SelectRandom(rng, type, floor)
                    ?? CreateFallbackTemplate(type);
                var room = CreateRoom(template, x, y, floor);
                floorData.Rooms.Add(room);
                placed.Add((x, y));
                added++;
            }
        }

        private void PlaceSpecialRoom(System.Random rng, FloorData floorData, int floor, HashSet<(int x, int y)> placed, RoomType type, RoomTag tag)
        {
            // 尝试替换一个普通房间
            for (int i = 0; i < floorData.Rooms.Count; i++)
            {
                var room = floorData.Rooms[i];
                if (room.Type == RoomType.Corridor && !room.IsStartRoom && !room.IsExitRoom)
                {
                    room.Type = type;
                    room.Tags |= tag;
                    floorData.Rooms[i] = room;
                    return;
                }
            }
        }

        private void EstablishConnections(FloorData floorData)
        {
            var rooms = floorData.Rooms;
            var directions = new (int dx, int dy)[] { (0, 1), (0, -1), (1, 0), (-1, 0) };

            for (int i = 0; i < rooms.Count; i++)
            {
                var room = rooms[i];
                var connections = new List<int>();

                foreach (var (dx, dy) in directions)
                {
                    int nx = room.GridX + dx;
                    int ny = room.GridY + dy;

                    for (int j = 0; j < rooms.Count; j++)
                    {
                        if (i == j) continue;
                        if (rooms[j].GridX == nx && rooms[j].GridY == ny)
                        {
                            connections.Add(rooms[j].Id);
                            break;
                        }
                    }
                }

                room.ConnectedRoomIds = connections.ToArray();
                rooms[i] = room;
            }
        }

        private void ConnectToFloors(FloorData floorData, int upperExitRoomId)
        {
            // 将本层入口连接到上层出口
            if (floorData.Rooms.Count == 0) return;

            var entrance = floorData.Rooms[0];
            var connections = new List<int>(entrance.ConnectedRoomIds);
            if (!connections.Contains(upperExitRoomId))
            {
                connections.Add(upperExitRoomId);
                entrance.ConnectedRoomIds = connections.ToArray();
                entrance.IsStairwell = true;
                floorData.Rooms[0] = entrance;
            }
        }

        private void SetAnomalyChances(FloorData floorData, System.Random rng)
        {
            for (int i = 0; i < floorData.Rooms.Count; i++)
            {
                var room = floorData.Rooms[i];
                if ((room.Tags & RoomTag.SafeZone) != 0 || room.IsStartRoom)
                {
                    room.AnomalyChance = 0f;
                }
                else
                {
                    room.AnomalyChance = Math.Min(1f, floorData.AnomalyChanceBase);
                }
                floorData.Rooms[i] = room;
            }
        }

        private RoomInstance CreateRoom(RoomTemplate template, int gridX, int gridY, int floor)
        {
            return new RoomInstance(_nextRoomId++)
            {
                TemplateId = template.Id,
                Type = template.Type,
                GridX = gridX,
                GridY = gridY,
                FloorIndex = floor,
                Tags = template.Tags,
                AnomalySlots = template.MaxAnomalySlots,
                PuzzleSlots = template.MaxPuzzleSlots,
                EntitySlots = template.MaxEntitySlots
            };
        }

        private bool HasAdjacentPlaced(HashSet<(int x, int y)> placed, int x, int y)
        {
            return placed.Contains((x, y - 1)) || placed.Contains((x, y + 1))
                || placed.Contains((x - 1, y)) || placed.Contains((x + 1, y));
        }

        private RoomTemplate CreateFallbackTemplate(RoomType type)
        {
            return new RoomTemplate($"fallback_{type}")
            {
                Type = type,
                Weight = 1f
            };
        }
    }
}
