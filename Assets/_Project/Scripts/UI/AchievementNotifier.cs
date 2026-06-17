// ============================================================================
// AchievementNotifier — 成就解锁通知队列
// 管理解锁通知的显示顺序、时长、优先级
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.UI
{
    /// <summary>通知条目</summary>
    public struct AchievementNotification
    {
        public string AchievementId;
        public string NameKey;
        public string DescriptionKey;
        public string IconId;
        public int PointValue;
        public float ShowTime;
        public float Duration;
    }

    /// <summary>成就通知器</summary>
    public sealed class AchievementNotifier
    {
        private readonly Queue<AchievementNotification> _queue = new Queue<AchievementNotification>();
        private readonly Func<float> _getTime;
        private AchievementNotification? _current;
        private float _currentStartTime;
        private float _displayDuration = 4f;
        private bool _disabled;

        public event Action<AchievementNotification> OnNotificationShown;
        public event Action<AchievementNotification> OnNotificationDismissed;
        public event Action<AchievementNotification> OnNotificationQueued;

        public bool Disabled
        {
            get => _disabled;
            set => _disabled = value;
        }

        public float DisplayDuration
        {
            get => _displayDuration;
            set => _displayDuration = Math.Max(1f, value);
        }

        public AchievementNotification? CurrentNotification => _current;
        public int QueueCount => _queue.Count;
        public bool HasPending => _current.HasValue || _queue.Count > 0;

        public AchievementNotifier(Func<float> getTime)
        {
            _getTime = getTime ?? throw new ArgumentNullException(nameof(getTime));
        }

        /// <summary>连接到成就管理器</summary>
        public void AttachTo(AchievementManager manager)
        {
            if (manager == null) return;
            manager.OnAchievementUnlocked += HandleUnlock;
        }

        /// <summary>从成就管理器断开</summary>
        public void DetachFrom(AchievementManager manager)
        {
            if (manager == null) return;
            manager.OnAchievementUnlocked -= HandleUnlock;
        }

        /// <summary>手动入队通知</summary>
        public void Enqueue(AchievementDefinition definition)
        {
            if (_disabled) return;

            var notification = new AchievementNotification
            {
                AchievementId = definition.Id,
                NameKey = definition.NameKey,
                DescriptionKey = definition.DescriptionKey,
                IconId = definition.IconId,
                PointValue = definition.PointValue,
                ShowTime = _getTime(),
                Duration = _displayDuration
            };

            if (!_current.HasValue)
            {
                _current = notification;
                _currentStartTime = _getTime();
                OnNotificationShown?.Invoke(notification);
            }
            else
            {
                _queue.Enqueue(notification);
                OnNotificationQueued?.Invoke(notification);
            }
        }

        /// <summary>手动关闭当前通知</summary>
        public bool DismissCurrent()
        {
            if (!_current.HasValue) return false;

            var dismissed = _current.Value;
            _current = null;
            OnNotificationDismissed?.Invoke(dismissed);

            // 处理队列
            if (_queue.Count > 0)
            {
                _current = _queue.Dequeue();
                _currentStartTime = _getTime();
                OnNotificationShown?.Invoke(_current.Value);
            }

            return true;
        }

        /// <summary>跳过所有待显示通知</summary>
        public void SkipAll()
        {
            _queue.Clear();
            if (_current.HasValue)
            {
                var dismissed = _current.Value;
                _current = null;
                OnNotificationDismissed?.Invoke(dismissed);
            }
        }

        /// <summary>每帧更新</summary>
        public void Tick(float deltaTime)
        {
            if (!_current.HasValue) return;

            float elapsed = _getTime() - _currentStartTime;
            if (elapsed >= _current.Value.Duration)
            {
                DismissCurrent();
            }
        }

        /// <summary>获取剩余显示时间</summary>
        public float GetRemainingTime()
        {
            if (!_current.HasValue) return 0f;
            float elapsed = _getTime() - _currentStartTime;
            return Math.Max(0f, _current.Value.Duration - elapsed);
        }

        private void HandleUnlock(AchievementDefinition definition)
        {
            Enqueue(definition);
        }
    }
}
