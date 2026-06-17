// ============================================================================
// InputRemapper — 输入重映射系统
// 管理按键绑定、预设配置、冲突检测
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Player
{
    /// <summary>输入动作</summary>
    public enum InputAction
    {
        MoveForward,
        MoveBackward,
        MoveLeft,
        MoveRight,
        Interact,
        UseItem,
        Sprint,
        Crouch,
        Inventory,
        Map,
        Menu,
        VoicePushToTalk,
        Flashlight,
        DetectAnomaly
    }

    /// <summary>输入设备类型</summary>
    public enum InputDevice
    {
        Keyboard,
        Mouse,
        Gamepad
    }

    /// <summary>按键绑定</summary>
    public struct KeyBinding : IEquatable<KeyBinding>
    {
        public InputAction Action;
        public InputDevice Device;
        public int KeyCode;

        public KeyBinding(InputAction action, InputDevice device, int keyCode)
        {
            Action = action;
            Device = device;
            KeyCode = keyCode;
        }

        public bool Equals(KeyBinding other)
        {
            return Action == other.Action && Device == other.Device && KeyCode == other.KeyCode;
        }

        public override bool Equals(object obj) => obj is KeyBinding b && Equals(b);
        public override int GetHashCode() => HashCode.Combine(Action, Device, KeyCode);
    }

    /// <summary>输入预设</summary>
    public sealed class InputPreset
    {
        public string Name;
        public Dictionary<InputAction, KeyBinding> Bindings;

        public InputPreset(string name)
        {
            Name = name;
            Bindings = new Dictionary<InputAction, KeyBinding>();
        }

        public InputPreset Clone()
        {
            var clone = new InputPreset(Name);
            foreach (var kv in Bindings)
                clone.Bindings[kv.Key] = kv.Value;
            return clone;
        }
    }

    /// <summary>重映射结果</summary>
    public enum RemapResult
    {
        Success,
        Conflict,
        InvalidAction,
        ReservedKey
    }

    /// <summary>输入重映射管理器</summary>
    public sealed class InputRemapper
    {
        private readonly Dictionary<InputAction, KeyBinding> _bindings = new Dictionary<InputAction, KeyBinding>();
        private readonly Dictionary<InputAction, KeyBinding> _defaultBindings = new Dictionary<InputAction, KeyBinding>();
        private readonly HashSet<int> _reservedKeys = new HashSet<int>();
        private readonly List<InputPreset> _presets = new List<InputPreset>();

        public event Action<InputAction, KeyBinding, KeyBinding> OnBindingChanged;
        public event Action<InputPreset> OnPresetLoaded;

        public IReadOnlyDictionary<InputAction, KeyBinding> Bindings => _bindings;
        public IReadOnlyList<InputPreset> Presets => _presets;

        public InputRemapper()
        {
            InitializeDefaults();
        }

        /// <summary>设置绑定</summary>
        public RemapResult SetBinding(InputAction action, InputDevice device, int keyCode)
        {
            if (!_defaultBindings.ContainsKey(action))
                return RemapResult.InvalidAction;

            if (_reservedKeys.Contains(keyCode))
                return RemapResult.ReservedKey;

            // 冲突检测
            var newBinding = new KeyBinding(action, device, keyCode);
            InputAction? conflictAction = FindConflict(newBinding);
            if (conflictAction.HasValue)
                return RemapResult.Conflict;

            var oldBinding = _bindings.ContainsKey(action) ? _bindings[action] : default;
            _bindings[action] = newBinding;
            OnBindingChanged?.Invoke(action, oldBinding, newBinding);
            return RemapResult.Success;
        }

        /// <summary>强制绑定（忽略冲突）</summary>
        public void ForceBinding(InputAction action, InputDevice device, int keyCode)
        {
            var newBinding = new KeyBinding(action, device, keyCode);
            var oldBinding = _bindings.ContainsKey(action) ? _bindings[action] : default;
            _bindings[action] = newBinding;
            OnBindingChanged?.Invoke(action, oldBinding, newBinding);
        }

        /// <summary>交换两个动作的绑定</summary>
        public void SwapBindings(InputAction action1, InputAction action2)
        {
            if (!_bindings.ContainsKey(action1) || !_bindings.ContainsKey(action2)) return;

            var temp = _bindings[action1];
            _bindings[action1] = _bindings[action2];
            _bindings[action2] = temp;

            OnBindingChanged?.Invoke(action1, _bindings[action2], _bindings[action1]);
            OnBindingChanged?.Invoke(action2, _bindings[action1], _bindings[action2]);
        }

        /// <summary>重置为默认</summary>
        public void ResetToDefaults()
        {
            _bindings.Clear();
            foreach (var kv in _defaultBindings)
                _bindings[kv.Key] = kv.Value;
        }

        /// <summary>重置单个动作</summary>
        public void ResetBinding(InputAction action)
        {
            if (_defaultBindings.ContainsKey(action))
            {
                var old = _bindings.ContainsKey(action) ? _bindings[action] : default;
                _bindings[action] = _defaultBindings[action];
                OnBindingChanged?.Invoke(action, old, _bindings[action]);
            }
        }

        /// <summary>添加预设</summary>
        public void AddPreset(InputPreset preset)
        {
            if (preset == null) return;
            _presets.Add(preset);
        }

        /// <summary>加载预设</summary>
        public bool LoadPreset(string presetName)
        {
            var preset = _presets.Find(p => p.Name == presetName);
            if (preset == null) return false;

            _bindings.Clear();
            foreach (var kv in preset.Bindings)
                _bindings[kv.Key] = kv.Value;

            OnPresetLoaded?.Invoke(preset);
            return true;
        }

        /// <summary>保存当前为预设</summary>
        public InputPreset SaveAsPreset(string name)
        {
            var preset = new InputPreset(name);
            foreach (var kv in _bindings)
                preset.Bindings[kv.Key] = kv.Value;
            _presets.Add(preset);
            return preset;
        }

        /// <summary>查询绑定</summary>
        public KeyBinding GetBinding(InputAction action)
        {
            return _bindings.TryGetValue(action, out var binding) ? binding : default;
        }

        /// <summary>添加保留键</summary>
        public void AddReservedKey(int keyCode)
        {
            _reservedKeys.Add(keyCode);
        }

        /// <summary>冲突检测</summary>
        public InputAction? FindConflict(KeyBinding binding)
        {
            foreach (var kv in _bindings)
            {
                if (kv.Key == binding.Action) continue;
                if (kv.Value.Device == binding.Device && kv.Value.KeyCode == binding.KeyCode)
                    return kv.Key;
            }
            return null;
        }

        private void InitializeDefaults()
        {
            // WASD默认
            var defaults = new (InputAction action, InputDevice device, int keyCode)[]
            {
                (InputAction.MoveForward, InputDevice.Keyboard, 119),   // W
                (InputAction.MoveBackward, InputDevice.Keyboard, 115),  // S
                (InputAction.MoveLeft, InputDevice.Keyboard, 97),       // A
                (InputAction.MoveRight, InputDevice.Keyboard, 100),     // D
                (InputAction.Interact, InputDevice.Keyboard, 101),      // E
                (InputAction.UseItem, InputDevice.Mouse, 0),            // LMB
                (InputAction.Sprint, InputDevice.Keyboard, 304),        // LShift
                (InputAction.Crouch, InputDevice.Keyboard, 99),         // C
                (InputAction.Inventory, InputDevice.Keyboard, 105),     // I
                (InputAction.Map, InputDevice.Keyboard, 109),           // M
                (InputAction.Menu, InputDevice.Keyboard, 27),           // Escape
                (InputAction.VoicePushToTalk, InputDevice.Keyboard, 118), // V
                (InputAction.Flashlight, InputDevice.Keyboard, 116),    // T
                (InputAction.DetectAnomaly, InputDevice.Mouse, 1),      // RMB
            };

            foreach (var (action, device, keyCode) in defaults)
            {
                var binding = new KeyBinding(action, device, keyCode);
                _defaultBindings[action] = binding;
                _bindings[action] = binding;
            }
        }
    }
}
