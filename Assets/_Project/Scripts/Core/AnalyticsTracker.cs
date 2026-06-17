// ============================================================================
// AnalyticsTracker — 数据分析追踪器
// 事件记录、会话管理、数据聚合、上报抽象
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Core
{
    /// <summary>事件类别</summary>
    public enum AnalyticsCategory
    {
        Gameplay,       // 核心玩法
        Progression,    // 进度/解锁
        Social,         // 社交/多人
        Performance,    // 性能数据
        Error,          // 错误/异常
        UI,             // UI交互
        Session         // 会话生命周期
    }

    /// <summary>分析事件</summary>
    public struct AnalyticsEvent
    {
        public string Name;
        public AnalyticsCategory Category;
        public float Timestamp;
        public Dictionary<string, string> StringParams;
        public Dictionary<string, float> FloatParams;
        public Dictionary<string, int> IntParams;

        public AnalyticsEvent(string name, AnalyticsCategory category, float timestamp)
        {
            Name = name;
            Category = category;
            Timestamp = timestamp;
            StringParams = new Dictionary<string, string>();
            FloatParams = new Dictionary<string, float>();
            IntParams = new Dictionary<string, int>();
        }

        public void SetString(string key, string value) => StringParams[key] = value;
        public void SetFloat(string key, float value) => FloatParams[key] = value;
        public void SetInt(string key, int value) => IntParams[key] = value;
    }

    /// <summary>会话数据</summary>
    public struct SessionData
    {
        public string SessionId;
        public float StartTime;
        public float EndTime;
        public float Duration;
        public int EventCount;
        public int DeathCount;
        public int RoomsVisited;
        public int AnomaliesDetected;
        public int PuzzlesSolved;
        public float Score;
        public string EndReason; // "completed", "failed", "quit"
    }

    /// <summary>数据上报接口</summary>
    public interface IAnalyticsBackend
    {
        void SendEvent(AnalyticsEvent evt);
        void SendSessionStart(SessionData session);
        void SendSessionEnd(SessionData session);
        void Flush();
    }

    /// <summary>分析追踪器</summary>
    public sealed class AnalyticsTracker
    {
        private readonly List<AnalyticsEvent> _eventBuffer = new List<AnalyticsEvent>();
        private readonly List<IAnalyticsBackend> _backends = new List<IAnalyticsBackend>();
        private readonly Func<float> _getTime;
        private SessionData _currentSession;
        private bool _enabled = true;
        private int _maxBufferSize = 1000;
        private float _autoFlushInterval = 60f;
        private float _lastFlushTime;

        public event Action<AnalyticsEvent> OnEventTracked;
        public event Action<SessionData> OnSessionStarted;
        public event Action<SessionData> OnSessionEnded;

        public bool Enabled
        {
            get => _enabled;
            set => _enabled = value;
        }

        public string CurrentSessionId => _currentSession.SessionId;
        public int BufferedEventCount => _eventBuffer.Count;
        public int BackendCount => _backends.Count;

        public AnalyticsTracker(Func<float> getTime)
        {
            _getTime = getTime ?? throw new ArgumentNullException(nameof(getTime));
        }

        // ---- 后端管理 ----

        /// <summary>注册上报后端</summary>
        public void AddBackend(IAnalyticsBackend backend)
        {
            if (backend != null)
                _backends.Add(backend);
        }

        /// <summary>移除上报后端</summary>
        public bool RemoveBackend(IAnalyticsBackend backend)
        {
            return _backends.Remove(backend);
        }

        // ---- 会话管理 ----

        /// <summary>开始会话</summary>
        public string StartSession()
        {
            if (!_enabled) return null;

            _currentSession = new SessionData
            {
                SessionId = Guid.NewGuid().ToString("N"),
                StartTime = _getTime(),
                EventCount = 0
            };

            SendToBackends(evt => evt.SendSessionStart(_currentSession));
            OnSessionStarted?.Invoke(_currentSession);
            return _currentSession.SessionId;
        }

        /// <summary>结束会话</summary>
        public void EndSession(string reason = "quit")
        {
            if (string.IsNullOrEmpty(_currentSession.SessionId)) return;

            _currentSession.EndTime = _getTime();
            _currentSession.Duration = _currentSession.EndTime - _currentSession.StartTime;
            _currentSession.EndReason = reason;

            SendToBackends(evt => evt.SendSessionEnd(_currentSession));
            OnSessionEnded?.Invoke(_currentSession);
            Flush();

            _currentSession = default;
        }

        // ---- 事件追踪 ----

        /// <summary>追踪事件</summary>
        public void Track(string eventName, AnalyticsCategory category = AnalyticsCategory.Gameplay)
        {
            if (!_enabled) return;

            var evt = new AnalyticsEvent(eventName, category, _getTime());
            BufferEvent(evt);
        }

        /// <summary>追踪带参数的事件</summary>
        public void Track(string eventName, AnalyticsCategory category, Action<AnalyticsEvent> configure)
        {
            if (!_enabled) return;

            var evt = new AnalyticsEvent(eventName, category, _getTime());
            configure?.Invoke(evt);
            BufferEvent(evt);
        }

        /// <summary>追踪游戏事件快捷方法</summary>
        public void TrackGameplay(string eventName, string paramKey = null, string paramValue = null)
        {
            Track(eventName, AnalyticsCategory.Gameplay, evt =>
            {
                if (paramKey != null) evt.SetString(paramKey, paramValue);
            });
        }

        /// <summary>追踪错误</summary>
        public void TrackError(string errorName, string message)
        {
            Track(errorName, AnalyticsCategory.Error, evt =>
            {
                evt.SetString("message", message);
            });
        }

        /// <summary>追踪性能指标</summary>
        public void TrackPerformance(string metricName, float value)
        {
            Track(metricName, AnalyticsCategory.Performance, evt =>
            {
                evt.SetFloat("value", value);
            });
        }

        // ---- 会话统计更新 ----

        /// <summary>记录玩家死亡</summary>
        public void RecordDeath()
        {
            _currentSession.DeathCount++;
        }

        /// <summary>记录房间访问</summary>
        public void RecordRoomVisited()
        {
            _currentSession.RoomsVisited++;
        }

        /// <summary>记录异常检测</summary>
        public void RecordAnomalyDetected()
        {
            _currentSession.AnomaliesDetected++;
        }

        /// <summary>记录解谜完成</summary>
        public void RecordPuzzleSolved()
        {
            _currentSession.PuzzlesSolved++;
        }

        /// <summary>设置当前分数</summary>
        public void SetScore(float score)
        {
            _currentSession.Score = score;
        }

        // ---- 缓冲与上报 ----

        /// <summary>手动刷新缓冲区</summary>
        public void Flush()
        {
            if (_eventBuffer.Count == 0) return;

            for (int i = 0; i < _eventBuffer.Count; i++)
            {
                SendToBackends(backend => backend.SendEvent(_eventBuffer[i]));
            }
            _eventBuffer.Clear();
            SendToBackends(backend => backend.Flush());
            _lastFlushTime = _getTime();
        }

        /// <summary>每帧更新</summary>
        public void Tick(float deltaTime)
        {
            if (!_enabled) return;

            float now = _getTime();
            if (now - _lastFlushTime >= _autoFlushInterval)
            {
                Flush();
            }
        }

        /// <summary>设置缓冲区大小</summary>
        public void SetMaxBufferSize(int size)
        {
            _maxBufferSize = Math.Max(1, size);
        }

        /// <summary>设置自动刷新间隔</summary>
        public void SetAutoFlushInterval(float seconds)
        {
            _autoFlushInterval = Math.Max(1f, seconds);
        }

        /// <summary>获取当前会话数据</summary>
        public SessionData GetCurrentSession() => _currentSession;

        /// <summary>获取缓冲区中的事件</summary>
        public IReadOnlyList<AnalyticsEvent> GetBufferedEvents() => _eventBuffer;

        /// <summary>清空缓冲区（不发送）</summary>
        public void ClearBuffer()
        {
            _eventBuffer.Clear();
        }

        // ---- 内部 ----

        private void BufferEvent(AnalyticsEvent evt)
        {
            _eventBuffer.Add(evt);
            _currentSession.EventCount++;
            OnEventTracked?.Invoke(evt);

            if (_eventBuffer.Count >= _maxBufferSize)
                Flush();
        }

        private void SendToBackends(Action<IAnalyticsBackend> action)
        {
            for (int i = 0; i < _backends.Count; i++)
            {
                try
                {
                    action(_backends[i]);
                }
                catch (Exception)
                {
                    // 后端异常不应中断游戏
                }
            }
        }
    }
}
