// ============================================================================
// AchievementManager — 成就管理器
// 注册/查询/解锁/进度追踪/条件评估
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Foundation;

namespace LastMetro.UI
{
    /// <summary>成就管理器</summary>
    public sealed class AchievementManager
    {
        private readonly Dictionary<string, AchievementDefinition> _definitions = new Dictionary<string, AchievementDefinition>();
        private readonly Dictionary<string, AchievementRuntime> _runtime = new Dictionary<string, AchievementRuntime>();
        private readonly Dictionary<string, long> _stats = new Dictionary<string, long>();
        private readonly List<string> _unlockOrder = new List<string>();
        private readonly Func<float> _getTime;
        private bool _disabled;

        public event Action<AchievementDefinition> OnAchievementUnlocked;
        public event Action<AchievementDefinition, float> OnProgressChanged;
        public event Action<string, long> OnStatChanged;

        public bool Disabled
        {
            get => _disabled;
            set => _disabled = value;
        }

        public IReadOnlyCollection<string> UnlockOrder => _unlockOrder;

        public AchievementManager(Func<float> getTime)
        {
            _getTime = getTime ?? throw new ArgumentNullException(nameof(getTime));
        }

        // ---- 注册 ----

        /// <summary>注册成就定义</summary>
        public void Register(AchievementDefinition definition)
        {
            if (definition == null) return;
            _definitions[definition.Id] = definition;
            _runtime[definition.Id] = new AchievementRuntime(definition.Id);
        }

        /// <summary>批量注册</summary>
        public void RegisterAll(IEnumerable<AchievementDefinition> definitions)
        {
            foreach (var def in definitions)
                Register(def);
        }

        /// <summary>移除成就</summary>
        public bool Unregister(string achievementId)
        {
            _runtime.Remove(achievementId);
            return _definitions.Remove(achievementId);
        }

        // ---- 统计更新 ----

        /// <summary>设置统计值</summary>
        public void SetStat(string statKey, long value)
        {
            if (_disabled) return;
            _stats[statKey] = value;
            OnStatChanged?.Invoke(statKey, value);
            CheckAllConditions();
        }

        /// <summary>增加计数器</summary>
        public void IncrementStat(string statKey, long amount = 1)
        {
            if (_disabled) return;
            long current = _stats.TryGetValue(statKey, out var v) ? v : 0;
            _stats[statKey] = current + amount;
            OnStatChanged?.Invoke(statKey, _stats[statKey]);
            CheckAllConditions();
        }

        /// <summary>设置布尔标记</summary>
        public void SetFlag(string statKey, bool value = true)
        {
            SetStat(statKey, value ? 1 : 0);
        }

        /// <summary>获取统计值</summary>
        public long GetStat(string statKey)
        {
            return _stats.TryGetValue(statKey, out var v) ? v : 0;
        }

        // ---- 解锁 ----

        /// <summary>手动解锁成就</summary>
        public bool Unlock(string achievementId)
        {
            if (_disabled) return false;
            if (!_definitions.TryGetValue(achievementId, out var def)) return false;
            if (!_runtime.TryGetValue(achievementId, out var rt)) return false;

            if (rt.State == AchievementState.Unlocked || rt.State == AchievementState.Rewarded)
                return false;

            rt.State = AchievementState.Unlocked;
            rt.Progress = 1f;
            rt.CurrentValue = def.Condition.TargetValue;
            rt.UnlockTime = _getTime();
            _runtime[achievementId] = rt;

            if (!_unlockOrder.Contains(achievementId))
                _unlockOrder.Add(achievementId);

            OnAchievementUnlocked?.Invoke(def);
            return true;
        }

        /// <summary>领取奖励</summary>
        public bool ClaimReward(string achievementId)
        {
            if (!_runtime.TryGetValue(achievementId, out var rt)) return false;
            if (rt.State != AchievementState.Unlocked) return false;

            rt.State = AchievementState.Rewarded;
            _runtime[achievementId] = rt;
            return true;
        }

        // ---- 查询 ----

        /// <summary>获取成就状态</summary>
        public AchievementState GetState(string achievementId)
        {
            return _runtime.TryGetValue(achievementId, out var rt) ? rt.State : AchievementState.Locked;
        }

        /// <summary>获取成就进度 0-1</summary>
        public float GetProgress(string achievementId)
        {
            return _runtime.TryGetValue(achievementId, out var rt) ? rt.Progress : 0f;
        }

        /// <summary>成就是否已解锁</summary>
        public bool IsUnlocked(string achievementId)
        {
            return _runtime.TryGetValue(achievementId, out var rt)
                && (rt.State == AchievementState.Unlocked || rt.State == AchievementState.Rewarded);
        }

        /// <summary>获取成就定义</summary>
        public AchievementDefinition GetDefinition(string achievementId)
        {
            return _definitions.TryGetValue(achievementId, out var def) ? def : null;
        }

        /// <summary>获取所有成就定义</summary>
        public IReadOnlyDictionary<string, AchievementDefinition> GetAllDefinitions() => _definitions;

        /// <summary>获取运行时数据</summary>
        public AchievementRuntime GetRuntime(string achievementId)
        {
            return _runtime.TryGetValue(achievementId, out var rt) ? rt : default;
        }

        /// <summary>获取统计快照</summary>
        public AchievementStats GetStats()
        {
            int totalPoints = 0;
            int earnedPoints = 0;
            int unlocked = 0;

            foreach (var def in _definitions.Values)
            {
                totalPoints += def.PointValue;
                if (IsUnlocked(def.Id))
                {
                    earnedPoints += def.PointValue;
                    unlocked++;
                }
            }

            return new AchievementStats
            {
                TotalAchievements = _definitions.Count,
                UnlockedCount = unlocked,
                TotalPoints = totalPoints,
                EarnedPoints = earnedPoints,
                CompletionRatio = _definitions.Count > 0 ? (float)unlocked / _definitions.Count : 0f
            };
        }

        /// <summary>按类别获取成就</summary>
        public List<AchievementDefinition> GetByCategory(AchievementCategory category)
        {
            var result = new List<AchievementDefinition>();
            foreach (var def in _definitions.Values)
            {
                if (def.Category == category)
                    result.Add(def);
            }
            return result;
        }

        /// <summary>获取已解锁成就列表</summary>
        public List<string> GetUnlockedIds()
        {
            var result = new List<string>();
            foreach (var kv in _runtime)
            {
                if (kv.Value.State == AchievementState.Unlocked || kv.Value.State == AchievementState.Rewarded)
                    result.Add(kv.Key);
            }
            return result;
        }

        // ---- 进度导出/导入 ----

        /// <summary>导出进度数据</summary>
        public Dictionary<string, AchievementRuntime> ExportProgress()
        {
            return new Dictionary<string, AchievementRuntime>(_runtime);
        }

        /// <summary>导入进度数据</summary>
        public void ImportProgress(Dictionary<string, AchievementRuntime> data)
        {
            if (data == null) return;
            foreach (var kv in data)
            {
                if (_runtime.ContainsKey(kv.Key))
                {
                    _runtime[kv.Key] = kv.Value;
                    if (kv.Value.State == AchievementState.Unlocked || kv.Value.State == AchievementState.Rewarded)
                    {
                        if (!_unlockOrder.Contains(kv.Key))
                            _unlockOrder.Add(kv.Key);
                    }
                }
            }
        }

        // ---- 内部 ----

        private void CheckAllConditions()
        {
            foreach (var kv in _definitions)
            {
                if (IsUnlocked(kv.Key)) continue;
                EvaluateCondition(kv.Key, kv.Value);
            }
        }

        private void EvaluateCondition(string achievementId, AchievementDefinition def)
        {
            var condition = def.Condition;
            long currentValue = 0;
            float progress = 0f;
            bool met = false;

            switch (condition.Type)
            {
                case AchievementConditionType.Counter:
                case AchievementConditionType.Statistic:
                    currentValue = _stats.TryGetValue(condition.StatKey, out var v) ? v : 0;
                    progress = condition.TargetValue > 0
                        ? Math.Min(1f, (float)currentValue / condition.TargetValue)
                        : 0f;
                    met = currentValue >= condition.TargetValue;
                    break;

                case AchievementConditionType.Flag:
                    currentValue = _stats.TryGetValue(condition.StatKey, out var fv) ? fv : 0;
                    met = currentValue > 0;
                    progress = met ? 1f : 0f;
                    break;

                case AchievementConditionType.Composite:
                    met = true;
                    int compositeDone = 0;
                    if (condition.SubConditions != null)
                    {
                        foreach (var subId in condition.SubConditions)
                        {
                            if (IsUnlocked(subId))
                                compositeDone++;
                            else
                                met = false;
                        }
                        progress = condition.SubConditions.Length > 0
                            ? (float)compositeDone / condition.SubConditions.Length
                            : 0f;
                    }
                    break;

                case AchievementConditionType.Any:
                    met = false;
                    if (condition.SubConditions != null)
                    {
                        foreach (var subId in condition.SubConditions)
                        {
                            if (IsUnlocked(subId))
                            {
                                met = true;
                                break;
                            }
                        }
                        progress = met ? 1f : 0f;
                    }
                    break;
            }

            // 更新运行时
            if (_runtime.TryGetValue(achievementId, out var rt))
            {
                if (rt.Progress != progress)
                {
                    rt.Progress = progress;
                    rt.CurrentValue = currentValue;
                    _runtime[achievementId] = rt;
                    OnProgressChanged?.Invoke(def, progress);
                }

                if (met && rt.State == AchievementState.Locked)
                {
                    Unlock(achievementId);
                }
            }
        }
    }
}
