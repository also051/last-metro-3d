// ============================================================================
// SubtitleManager — 字幕管理系统
// 负责字幕显示、队列管理、样式配置
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Foundation;

namespace LastMetro.UI
{
    /// <summary>字幕条目</summary>
    public struct SubtitleEntry : IEquatable<SubtitleEntry>
    {
        public int Id;
        public string SpeakerName;
        public string Text;
        public float Duration;
        public float Elapsed;
        public SubtitlePriority Priority;
        public bool IsExpired => Elapsed >= Duration;

        public bool Equals(SubtitleEntry other)
        {
            return Id == other.Id;
        }

        public override bool Equals(object obj) => obj is SubtitleEntry e && Equals(e);
        public override int GetHashCode() => Id;
    }

    /// <summary>字幕优先级</summary>
    public enum SubtitlePriority
    {
        Low = 0,       // 环境音描述
        Normal = 1,    // 普通对话
        High = 2,      // 重要剧情
        Critical = 3   // 系统警告
    }

    /// <summary>字幕样式配置</summary>
    public struct SubtitleStyle
    {
        public float FontSize;
        public float BackgroundOpacity;
        public bool ShowSpeakerName;
        public bool ShowBackground;

        public static SubtitleStyle Default => new SubtitleStyle
        {
            FontSize = 24f,
            BackgroundOpacity = 0.6f,
            ShowSpeakerName = true,
            ShowBackground = true
        };
    }

    /// <summary>字幕管理器</summary>
    public sealed class SubtitleManager
    {
        private readonly List<SubtitleEntry> _activeSubtitles = new List<SubtitleEntry>();
        private readonly Queue<SubtitleEntry> _queue = new Queue<SubtitleEntry>();
        private readonly Func<float> _getTime;
        private SubtitleStyle _style = SubtitleStyle.Default;
        private bool _enabled = true;
        private int _nextId;
        private int _maxActive = 3;

        public event Action<IReadOnlyList<SubtitleEntry>> OnSubtitlesChanged;
        public event Action<SubtitleStyle> OnStyleChanged;
        public event Action<bool> OnEnabledChanged;

        public bool Enabled
        {
            get => _enabled;
            set
            {
                if (_enabled == value) return;
                _enabled = value;
                if (!_enabled) ClearAll();
                OnEnabledChanged?.Invoke(_enabled);
            }
        }

        public int MaxActive
        {
            get => _maxActive;
            set => _maxActive = Math.Max(1, value);
        }

        public SubtitleStyle Style
        {
            get => _style;
            set
            {
                _style = value;
                OnStyleChanged?.Invoke(_style);
            }
        }

        public IReadOnlyList<SubtitleEntry> ActiveSubtitles => _activeSubtitles;

        public SubtitleManager(Func<float> getTime)
        {
            _getTime = getTime ?? throw new ArgumentNullException(nameof(getTime));
        }

        /// <summary>添加字幕</summary>
        public int Add(string speakerName, string text, float duration, SubtitlePriority priority = SubtitlePriority.Normal)
        {
            if (!_enabled || string.IsNullOrEmpty(text)) return -1;

            var entry = new SubtitleEntry
            {
                Id = _nextId++,
                SpeakerName = speakerName,
                Text = text,
                Duration = Math.Max(0.5f, duration),
                Elapsed = 0f,
                Priority = priority
            };

            if (_activeSubtitles.Count >= _maxActive)
            {
                // 替换最低优先级
                int lowestIdx = FindLowestPriorityIndex();
                if (lowestIdx >= 0 && _activeSubtitles[lowestIdx].Priority < priority)
                {
                    _activeSubtitles[lowestIdx] = entry;
                }
                else
                {
                    _queue.Enqueue(entry);
                }
            }
            else
            {
                _activeSubtitles.Add(entry);
            }

            OnSubtitlesChanged?.Invoke(_activeSubtitles);
            return entry.Id;
        }

        /// <summary>移除字幕</summary>
        public bool Remove(int id)
        {
            for (int i = 0; i < _activeSubtitles.Count; i++)
            {
                if (_activeSubtitles[i].Id == id)
                {
                    _activeSubtitles.RemoveAt(i);
                    ProcessQueue();
                    OnSubtitlesChanged?.Invoke(_activeSubtitles);
                    return true;
                }
            }
            return false;
        }

        /// <summary>清除所有字幕</summary>
        public void ClearAll()
        {
            _activeSubtitles.Clear();
            _queue.Clear();
            OnSubtitlesChanged?.Invoke(_activeSubtitles);
        }

        /// <summary>每帧更新（由UI层调用）</summary>
        public void Tick(float deltaTime)
        {
            if (!_enabled || _activeSubtitles.Count == 0) return;

            bool changed = false;
            for (int i = _activeSubtitles.Count - 1; i >= 0; i--)
            {
                var entry = _activeSubtitles[i];
                entry.Elapsed += deltaTime;
                _activeSubtitles[i] = entry;

                if (entry.IsExpired)
                {
                    _activeSubtitles.RemoveAt(i);
                    changed = true;
                }
            }

            if (changed)
            {
                ProcessQueue();
                OnSubtitlesChanged?.Invoke(_activeSubtitles);
            }
        }

        private void ProcessQueue()
        {
            while (_queue.Count > 0 && _activeSubtitles.Count < _maxActive)
            {
                _activeSubtitles.Add(_queue.Dequeue());
            }
        }

        private int FindLowestPriorityIndex()
        {
            if (_activeSubtitles.Count == 0) return -1;

            int lowest = 0;
            for (int i = 1; i < _activeSubtitles.Count; i++)
            {
                if (_activeSubtitles[i].Priority < _activeSubtitles[lowest].Priority)
                    lowest = i;
            }
            return lowest;
        }
    }
}
