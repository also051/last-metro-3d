// ============================================================================
// RoomTemplateRegistry — 房间模板注册表
// 定义房间模板元数据：标签、异常槽位、楼层约束、生成权重
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Station
{
    /// <summary>房间标签</summary>
    [Flags]
    public enum RoomTag
    {
        None = 0,
        Dark = 1,           // 无照明
        Claustrophobic = 2, // 密闭空间
        OpenArea = 4,       // 开放区域
        WaterPresent = 8,   // 有水源
        Machinery = 16,     // 机械设备
        EmergencyExit = 32, // 紧急出口
        ShopArea = 64,      // 商店区域
        SafeZone = 128,     // 安全区
        Restricted = 256    // 限制区域
    }

    /// <summary>房间模板定义</summary>
    public sealed class RoomTemplate
    {
        public string Id;
        public string Name;
        public RoomType Type;
        public RoomTag Tags;
        public float Weight;           // 生成权重（越高越容易被选中）
        public int MinFloor;           // 最低出现楼层
        public int MaxFloor;           // 最高出现楼层
        public int MinAnomalySlots;    // 最少异常槽位
        public int MaxAnomalySlots;    // 最多异常槽位
        public int MinPuzzleSlots;     // 最少解谜槽位
        public int MaxPuzzleSlots;     // 最多解谜槽位
        public int MinEntitySlots;     // 最少实体槽位
        public int MaxEntitySlots;     // 最多实体槽位
        public bool Unique;            // 是否唯一（每站最多一个）
        public bool RequiresLighting;  // 是否需要照明
        public float AmbientLightMod;  // 环境光修正

        public RoomTemplate(string id)
        {
            Id = id;
            Tags = RoomTag.None;
            Weight = 1f;
            MinFloor = 0;
            MaxFloor = 99;
            RequiresLighting = true;
            AmbientLightMod = 1f;
        }
    }

    /// <summary>房间模板注册表</summary>
    public sealed class RoomTemplateRegistry
    {
        private readonly Dictionary<string, RoomTemplate> _templates = new Dictionary<string, RoomTemplate>();
        private readonly Dictionary<RoomType, List<RoomTemplate>> _byType = new Dictionary<RoomType, List<RoomTemplate>>();

        public int Count => _templates.Count;

        /// <summary>注册模板</summary>
        public void Register(RoomTemplate template)
        {
            if (template == null) return;
            _templates[template.Id] = template;

            if (!_byType.TryGetValue(template.Type, out var list))
            {
                list = new List<RoomTemplate>();
                _byType[template.Type] = list;
            }
            if (!list.Contains(template))
                list.Add(template);
        }

        /// <summary>批量注册</summary>
        public void RegisterAll(IEnumerable<RoomTemplate> templates)
        {
            foreach (var t in templates)
                Register(t);
        }

        /// <summary>移除模板</summary>
        public bool Unregister(string templateId)
        {
            if (!_templates.TryGetValue(templateId, out var template)) return false;
            _templates.Remove(templateId);
            if (_byType.TryGetValue(template.Type, out var list))
                list.Remove(template);
            return true;
        }

        /// <summary>清除所有</summary>
        public void Clear()
        {
            _templates.Clear();
            _byType.Clear();
        }

        /// <summary>获取模板</summary>
        public RoomTemplate Get(string templateId)
        {
            return _templates.TryGetValue(templateId, out var t) ? t : null;
        }

        /// <summary>获取所有模板</summary>
        public IReadOnlyDictionary<string, RoomTemplate> GetAll() => _templates;

        /// <summary>按类型获取</summary>
        public IReadOnlyList<RoomTemplate> GetByType(RoomType type)
        {
            return _byType.TryGetValue(type, out var list) ? list : Array.Empty<RoomTemplate>();
        }

        /// <summary>按楼层约束筛选</summary>
        public List<RoomTemplate> GetForFloor(int floor, RoomType? type = null)
        {
            var result = new List<RoomTemplate>();
            foreach (var t in _templates.Values)
            {
                if (floor >= t.MinFloor && floor <= t.MaxFloor)
                {
                    if (!type.HasValue || t.Type == type.Value)
                        result.Add(t);
                }
            }
            return result;
        }

        /// <summary>按标签筛选</summary>
        public List<RoomTemplate> GetByTag(RoomTag tag)
        {
            var result = new List<RoomTemplate>();
            foreach (var t in _templates.Values)
            {
                if ((t.Tags & tag) != 0)
                    result.Add(t);
            }
            return result;
        }

        /// <summary>加权随机选择模板</summary>
        public RoomTemplate SelectRandom(System.Random rng, RoomType type, int floor)
        {
            var candidates = GetForFloor(floor, type);
            if (candidates.Count == 0)
            {
                // 回退：不限楼层
                candidates = new List<RoomTemplate>(GetByType(type));
            }
            if (candidates.Count == 0) return null;

            float totalWeight = 0f;
            for (int i = 0; i < candidates.Count; i++)
                totalWeight += candidates[i].Weight;

            float roll = (float)(rng.NextDouble() * totalWeight);
            float acc = 0f;
            for (int i = 0; i < candidates.Count; i++)
            {
                acc += candidates[i].Weight;
                if (roll <= acc)
                    return candidates[i];
            }

            return candidates[candidates.Count - 1];
        }

        /// <summary>验证模板完整性</summary>
        public List<string> Validate()
        {
            var issues = new List<string>();
            foreach (var t in _templates.Values)
            {
                if (string.IsNullOrEmpty(t.Id))
                    issues.Add("模板ID为空");
                if (t.Weight <= 0f)
                    issues.Add($"模板{t.Id}权重必须大于0");
                if (t.MinFloor > t.MaxFloor)
                    issues.Add($"模板{t.Id}楼层范围无效");
                if (t.MinAnomalySlots > t.MaxAnomalySlots)
                    issues.Add($"模板{t.Id}异常槽位范围无效");
            }
            return issues;
        }
    }
}
