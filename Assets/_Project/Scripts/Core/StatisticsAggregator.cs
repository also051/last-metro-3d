// ============================================================================
// StatisticsAggregator — 统计聚合器
// 聚合多维度玩家统计数据：计数器、均值、最大值、分布
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Core
{
    /// <summary>统计类型</summary>
    public enum StatType
    {
        Counter,    // 累计计数
        Gauge,      // 当前值（可增可减）
        Timer,      // 计时器
        Distribution // 数值分布
    }

    /// <summary>单项统计</summary>
    public struct StatEntry
    {
        public string Key;
        public StatType Type;
        public long Count;
        public double Sum;
        public double Min;
        public double Max;
        public double LastValue;
        public float FirstRecordedTime;
        public float LastRecordedTime;

        public double Average => Count > 0 ? Sum / Count : 0;
    }

    /// <summary>统计快照</summary>
    public struct StatsSnapshot
    {
        public Dictionary<string, StatEntry> Entries;
        public float SnapshotTime;
        public int TotalEvents;
    }

    /// <summary>统计聚合器</summary>
    public sealed class StatisticsAggregator
    {
        private readonly Dictionary<string, StatEntry> _stats = new Dictionary<string, StatEntry>();
        private readonly Func<float> _getTime;
        private int _totalEvents;

        public event Action<string, StatEntry> OnStatUpdated;
        public event Action<StatsSnapshot> OnSnapshotTaken;

        public int StatCount => _stats.Count;
        public int TotalEvents => _totalEvents;

        public StatisticsAggregator(Func<float> getTime)
        {
            _getTime = getTime ?? throw new ArgumentNullException(nameof(getTime));
        }

        // ---- 计数器 ----

        /// <summary>递增计数器</summary>
        public void Increment(string key, long amount = 1)
        {
            float now = _getTime();
            var entry = GetOrCreate(key, StatType.Counter, now);
            entry.Count += amount;
            entry.Sum += amount;
            entry.LastValue = amount;
            entry.LastRecordedTime = now;
            _stats[key] = entry;
            _totalEvents++;
            OnStatUpdated?.Invoke(key, entry);
        }

        /// <summary>设置计数器值</summary>
        public void SetCounter(string key, long value)
        {
            float now = _getTime();
            var entry = GetOrCreate(key, StatType.Counter, now);
            long delta = value - entry.Count;
            entry.Count = value;
            entry.Sum += delta;
            entry.LastValue = delta;
            entry.LastRecordedTime = now;
            _stats[key] = entry;
            _totalEvents++;
            OnStatUpdated?.Invoke(key, entry);
        }

        // ---- 仪表 ----

        /// <summary>设置仪表值</summary>
        public void SetGauge(string key, double value)
        {
            float now = _getTime();
            var entry = GetOrCreate(key, StatType.Gauge, now);
            entry.LastValue = value;
            entry.Count++;
            entry.Sum += value;
            if (value < entry.Min) entry.Min = value;
            if (value > entry.Max) entry.Max = value;
            entry.LastRecordedTime = now;
            _stats[key] = entry;
            _totalEvents++;
            OnStatUpdated?.Invoke(key, entry);
        }

        // ---- 计时器 ----

        /// <summary>记录计时值</summary>
        public void RecordTiming(string key, double durationMs)
        {
            float now = _getTime();
            var entry = GetOrCreate(key, StatType.Timer, now);
            entry.Count++;
            entry.Sum += durationMs;
            if (durationMs < entry.Min) entry.Min = durationMs;
            if (durationMs > entry.Max) entry.Max = durationMs;
            entry.LastValue = durationMs;
            entry.LastRecordedTime = now;
            _stats[key] = entry;
            _totalEvents++;
            OnStatUpdated?.Invoke(key, entry);
        }

        // ---- 分布 ----

        /// <summary>记录分布值</summary>
        public void RecordValue(string key, double value)
        {
            float now = _getTime();
            var entry = GetOrCreate(key, StatType.Distribution, now);
            entry.Count++;
            entry.Sum += value;
            if (value < entry.Min) entry.Min = value;
            if (value > entry.Max) entry.Max = value;
            entry.LastValue = value;
            entry.LastRecordedTime = now;
            _stats[key] = entry;
            _totalEvents++;
            OnStatUpdated?.Invoke(key, entry);
        }

        // ---- 查询 ----

        /// <summary>获取统计条目</summary>
        public StatEntry? GetStat(string key)
        {
            return _stats.TryGetValue(key, out var entry) ? entry : (StatEntry?)null;
        }

        /// <summary>获取计数器值</summary>
        public long GetCounter(string key)
        {
            return _stats.TryGetValue(key, out var entry) ? entry.Count : 0;
        }

        /// <summary>获取均值</summary>
        public double GetAverage(string key)
        {
            return _stats.TryGetValue(key, out var entry) ? entry.Average : 0;
        }

        /// <summary>获取最大值</summary>
        public double GetMax(string key)
        {
            return _stats.TryGetValue(key, out var entry) ? entry.Max : double.MinValue;
        }

        /// <summary>获取最小值</summary>
        public double GetMin(string key)
        {
            return _stats.TryGetValue(key, out var entry) ? entry.Min : double.MaxValue;
        }

        /// <summary>获取所有统计键</summary>
        public List<string> GetAllKeys()
        {
            return new List<string>(_stats.Keys);
        }

        /// <summary>获取快照</summary>
        public StatsSnapshot GetSnapshot()
        {
            return new StatsSnapshot
            {
                Entries = new Dictionary<string, StatEntry>(_stats),
                SnapshotTime = _getTime(),
                TotalEvents = _totalEvents
            };
        }

        /// <summary>按类别获取统计</summary>
        public Dictionary<string, StatEntry> GetByPrefix(string prefix)
        {
            var result = new Dictionary<string, StatEntry>();
            foreach (var kv in _stats)
            {
                if (kv.Key.StartsWith(prefix, StringComparison.Ordinal))
                    result[kv.Key] = kv.Value;
            }
            return result;
        }

        // ---- 管理 ----

        /// <summary>重置指定统计</summary>
        public void Reset(string key)
        {
            _stats.Remove(key);
        }

        /// <summary>重置所有统计</summary>
        public void ResetAll()
        {
            _stats.Clear();
            _totalEvents = 0;
        }

        /// <summary>导出为可序列化格式</summary>
        public Dictionary<string, StatEntry> Export()
        {
            return new Dictionary<string, StatEntry>(_stats);
        }

        /// <summary>从导出数据导入</summary>
        public void Import(Dictionary<string, StatEntry> data)
        {
            if (data == null) return;
            foreach (var kv in data)
                _stats[kv.Key] = kv.Value;
        }

        private StatEntry GetOrCreate(string key, StatType type, float now)
        {
            if (_stats.TryGetValue(key, out var existing))
                return existing;

            return new StatEntry
            {
                Key = key,
                Type = type,
                Min = double.MaxValue,
                Max = double.MinValue,
                FirstRecordedTime = now,
                LastRecordedTime = now
            };
        }
    }
}
