// ============================================================================
// HintSystem — 上下文提示系统
// 管理游戏内提示、条件触发、冷却、优先级
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Foundation;

namespace LastMetro.UI
{
    /// <summary>提示优先级</summary>
    public enum HintPriority
    {
        Low = 0,
        Normal = 1,
        High = 2,
        Critical = 3
    }

    /// <summary>提示状态</summary>
    public enum HintState
    {
        Pending,
        Showing,
        Dismissed,
        Expired
    }

    /// <summary>提示定义</summary>
    public sealed class HintDefinition
    {
        public string Id;
        public string TextKey;         // 本地化键
        public HintPriority Priority;
        public float DisplayDuration;  // 显示时长（秒）
        public float Cooldown;         // 冷却时间（秒）
        public int MaxShowCount;       // 最大显示次数，0=无限
        public string[] Prerequisites; // 前置提示ID（需已显示过）
        public string TriggerAction;   // 触发动作ID
        public string TriggerRoom;     // 触发房间ID
        public bool Dismissible;       // 可手动关闭

        public HintDefinition(string id)
        {
            Id = id;
            Prerequisites = Array.Empty<string>();
            DisplayDuration = 5f;
            Cooldown = 30f;
            MaxShowCount = 3;
            Dismissible = true;
            Priority = HintPriority.Normal;
        }
    }

    /// <summary>提示运行时状态</summary>
    public struct HintRuntimeState
    {
        public string HintId;
        public HintState State;
        public int ShowCount;
        public float LastShowTime;
        public float LastDismissTime;

        public HintRuntimeState(string hintId)
        {
            HintId = hintId;
            State = HintState.Pending;
            ShowCount = 0;
            LastShowTime = -999f;
            LastDismissTime = -999f;
        }
    }

    /// <summary>提示系统</summary>
    public sealed class HintSystem
    {
        private readonly Dictionary<string, HintDefinition> _definitions = new Dictionary<string, HintDefinition>();
        private readonly Dictionary<string, HintRuntimeState> _states = new Dictionary<string, HintRuntimeState>();
        private readonly List<string> _shownHints = new List<string>();
        private readonly Func<float> _getTime;
        private string _activeHintId;
        private float _activeHintStartTime;
        private bool _disabled;

        public event Action<HintDefinition> OnHintShown;
        public event Action<HintDefinition> OnHintDismissed;
        public event Action<HintDefinition> OnHintExpired;
        public event Action<string> OnActiveHintChanged;

        public bool Disabled
        {
            get => _disabled;
            set => _disabled = value;
        }

        public string ActiveHintId => _activeHintId;
        public IReadOnlyList<string> ShownHints => _shownHints;

        public HintSystem(Func<float> getTime)
        {
            _getTime = getTime ?? throw new ArgumentNullException(nameof(getTime));
        }

        // ---- 注册 ----

        /// <summary>注册提示定义</summary>
        public void Register(HintDefinition definition)
        {
            if (definition == null) return;
            _definitions[definition.Id] = definition;
            _states[definition.Id] = new HintRuntimeState(definition.Id);
        }

        /// <summary>批量注册</summary>
        public void RegisterAll(IEnumerable<HintDefinition> definitions)
        {
            foreach (var def in definitions)
                Register(def);
        }

        /// <summary>移除提示</summary>
        public bool Unregister(string hintId)
        {
            if (_activeHintId == hintId) DismissActive();
            _states.Remove(hintId);
            return _definitions.Remove(hintId);
        }

        // ---- 触发 ----

        /// <summary>尝试显示提示</summary>
        public bool TryShow(string hintId)
        {
            if (_disabled) return false;
            if (!_definitions.TryGetValue(hintId, out var def)) return false;

            var state = _states[hintId];
            float now = _getTime();

            // 检查冷却
            if (now - state.LastShowTime < def.Cooldown)
                return false;

            // 检查最大次数
            if (def.MaxShowCount > 0 && state.ShowCount >= def.MaxShowCount)
                return false;

            // 检查前置
            if (!ArePrerequisitesMet(def))
                return false;

            // 如果有更高优先级的提示正在显示，不打断
            if (_activeHintId != null)
            {
                if (_definitions.TryGetValue(_activeHintId, out var activeDef))
                {
                    if (activeDef.Priority >= def.Priority)
                        return false;
                }
            }

            ShowHint(def, ref state);
            return true;
        }

        /// <summary>通知动作执行</summary>
        public void NotifyAction(string actionId)
        {
            if (_disabled) return;
            foreach (var kv in _definitions)
            {
                if (kv.Value.TriggerAction == actionId)
                {
                    TryShow(kv.Key);
                }
            }
        }

        /// <summary>通知进入房间</summary>
        public void NotifyRoomEntered(string roomId)
        {
            if (_disabled) return;
            foreach (var kv in _definitions)
            {
                if (kv.Value.TriggerRoom == roomId)
                {
                    TryShow(kv.Key);
                }
            }
        }

        // ---- 操作 ----

        /// <summary>关闭当前提示</summary>
        public bool DismissActive()
        {
            if (_activeHintId == null) return false;
            if (!_definitions.TryGetValue(_activeHintId, out var def)) return false;

            var state = _states[_activeHintId];
            state.State = HintState.Dismissed;
            state.LastDismissTime = _getTime();
            _states[_activeHintId] = state;

            OnHintDismissed?.Invoke(def);

            _activeHintId = null;
            OnActiveHintChanged?.Invoke(null);
            return true;
        }

        /// <summary>每帧更新</summary>
        public void Tick(float deltaTime)
        {
            if (_activeHintId == null) return;
            if (!_definitions.TryGetValue(_activeHintId, out var def)) return;

            float elapsed = _getTime() - _activeHintStartTime;
            if (elapsed >= def.DisplayDuration)
            {
                var state = _states[_activeHintId];
                state.State = HintState.Expired;
                _states[_activeHintId] = state;

                OnHintExpired?.Invoke(def);
                _activeHintId = null;
                OnActiveHintChanged?.Invoke(null);
            }
        }

        // ---- 查询 ----

        /// <summary>获取提示状态</summary>
        public HintState GetHintState(string hintId)
        {
            return _states.TryGetValue(hintId, out var state) ? state.State : HintState.Pending;
        }

        /// <summary>提示是否已显示过</summary>
        public bool HasBeenShown(string hintId)
        {
            return _states.TryGetValue(hintId, out var state) && state.ShowCount > 0;
        }

        /// <summary>获取剩余显示时间</summary>
        public float GetRemainingTime()
        {
            if (_activeHintId == null) return 0f;
            if (!_definitions.TryGetValue(_activeHintId, out var def)) return 0f;
            float elapsed = _getTime() - _activeHintStartTime;
            return Math.Max(0f, def.DisplayDuration - elapsed);
        }

        /// <summary>重置所有状态</summary>
        public void ResetAll()
        {
            foreach (var id in _definitions.Keys)
                _states[id] = new HintRuntimeState(id);
            _shownHints.Clear();
            _activeHintId = null;
        }

        /// <summary>重置指定提示</summary>
        public void Reset(string hintId)
        {
            if (_states.ContainsKey(hintId))
                _states[hintId] = new HintRuntimeState(hintId);
            if (_activeHintId == hintId)
            {
                _activeHintId = null;
                OnActiveHintChanged?.Invoke(null);
            }
        }

        // ---- 内部 ----

        private void ShowHint(HintDefinition def, ref HintRuntimeState state)
        {
            // 关闭当前提示
            if (_activeHintId != null)
            {
                var current = _states[_activeHintId];
                current.State = HintState.Dismissed;
                _states[_activeHintId] = current;
            }

            state.ShowCount++;
            state.LastShowTime = _getTime();
            state.State = HintState.Showing;
            _states[def.Id] = state;

            _activeHintId = def.Id;
            _activeHintStartTime = _getTime();

            if (!_shownHints.Contains(def.Id))
                _shownHints.Add(def.Id);

            OnHintShown?.Invoke(def);
            OnActiveHintChanged?.Invoke(def.Id);
        }

        private bool ArePrerequisitesMet(HintDefinition def)
        {
            if (def.Prerequisites == null) return true;
            foreach (var prereq in def.Prerequisites)
            {
                if (!HasBeenShown(prereq))
                    return false;
            }
            return true;
        }
    }
}
