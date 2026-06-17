// ============================================================================
// LeaderboardManager — 排行榜管理器
// 本地排行榜、排名计算、历史记录、最佳成绩
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Core
{
    /// <summary>排行榜条目</summary>
    public struct LeaderboardEntry : IEquatable<LeaderboardEntry>
    {
        public string PlayerName;
        public int Score;
        public ScoreGrade Grade;
        public float CompletionTime;
        public int Deaths;
        public int Floor;
        public float Timestamp;
        public Dictionary<string, string> ExtraData;

        public bool Equals(LeaderboardEntry other)
        {
            return PlayerName == other.PlayerName && Score == other.Score && Timestamp == other.Timestamp;
        }

        public override bool Equals(object obj) => obj is LeaderboardEntry e && Equals(e);
        public override int GetHashCode() => HashCode.Combine(PlayerName, Score, Timestamp);
    }

    /// <summary>排序方式</summary>
    public enum LeaderboardSort
    {
        ScoreDescending,
        TimeAscending,
        GradeDescending
    }

    /// <summary>排行榜管理器</summary>
    public sealed class LeaderboardManager
    {
        private readonly List<LeaderboardEntry> _entries = new List<LeaderboardEntry>();
        private readonly Dictionary<string, LeaderboardEntry> _bestScores = new Dictionary<string, LeaderboardEntry>();
        private readonly int _maxEntries;
        private LeaderboardSort _sortMode = LeaderboardSort.ScoreDescending;

        public event Action<LeaderboardEntry> OnEntryAdded;
        public event Action<LeaderboardEntry> OnNewBestScore;
        public event Action OnLeaderboardUpdated;

        public int EntryCount => _entries.Count;
        public LeaderboardSort SortMode
        {
            get => _sortMode;
            set => _sortMode = value;
        }

        public LeaderboardManager(int maxEntries = 100)
        {
            _maxEntries = Math.Max(1, maxEntries);
        }

        // ---- 添加 ----

        /// <summary>添加排行榜条目</summary>
        public bool AddEntry(LeaderboardEntry entry)
        {
            _entries.Add(entry);
            SortEntries();

            // 修剪超出条目
            while (_entries.Count > _maxEntries)
                _entries.RemoveAt(_entries.Count - 1);

            OnEntryAdded?.Invoke(entry);

            // 检查是否为最佳成绩
            string key = entry.PlayerName ?? "default";
            if (!_bestScores.TryGetValue(key, out var best) || IsBetter(entry, best))
            {
                _bestScores[key] = entry;
                OnNewBestScore?.Invoke(entry);
            }

            OnLeaderboardUpdated?.Invoke();
            return true;
        }

        /// <summary>从评分数据创建并添加条目</summary>
        public bool AddFromRunScore(string playerName, RunScoreData scoreData)
        {
            var entry = new LeaderboardEntry
            {
                PlayerName = playerName,
                Score = scoreData.TotalScore,
                Grade = scoreData.Grade,
                CompletionTime = scoreData.CompletionTime,
                Deaths = scoreData.Deaths,
                Floor = scoreData.FloorsCleared,
                Timestamp = 0f // 由外部设置
            };
            return AddEntry(entry);
        }

        // ---- 查询 ----

        /// <summary>获取排行榜（排序后）</summary>
        public IReadOnlyList<LeaderboardEntry> GetEntries()
        {
            return _entries;
        }

        /// <summary>获取前N名</summary>
        public List<LeaderboardEntry> GetTopEntries(int count)
        {
            var result = new List<LeaderboardEntry>();
            for (int i = 0; i < Math.Min(count, _entries.Count); i++)
                result.Add(_entries[i]);
            return result;
        }

        /// <summary>获取指定玩家的排名</summary>
        public int GetPlayerRank(string playerName)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].PlayerName == playerName)
                    return i + 1;
            }
            return -1;
        }

        /// <summary>获取指定玩家的最佳成绩</summary>
        public LeaderboardEntry? GetBestScore(string playerName)
        {
            string key = playerName ?? "default";
            return _bestScores.TryGetValue(key, out var best) ? best : (LeaderboardEntry?)null;
        }

        /// <summary>获取指定等级的条目</summary>
        public List<LeaderboardEntry> GetByGrade(ScoreGrade grade)
        {
            var result = new List<LeaderboardEntry>();
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Grade == grade)
                    result.Add(_entries[i]);
            }
            return result;
        }

        /// <summary>获取最高分</summary>
        public int GetHighScore()
        {
            return _entries.Count > 0 ? _entries[0].Score : 0;
        }

        /// <summary>获取统计信息</summary>
        public (int totalEntries, int highScore, float avgScore, float avgTime) GetStats()
        {
            if (_entries.Count == 0)
                return (0, 0, 0f, 0f);

            int totalScore = 0;
            float totalTime = 0f;
            int highScore = 0;

            for (int i = 0; i < _entries.Count; i++)
            {
                totalScore += _entries[i].Score;
                totalTime += _entries[i].CompletionTime;
                if (_entries[i].Score > highScore)
                    highScore = _entries[i].Score;
            }

            return (_entries.Count, highScore, (float)totalScore / _entries.Count, totalTime / _entries.Count);
        }

        // ---- 管理 ----

        /// <summary>清除排行榜</summary>
        public void Clear()
        {
            _entries.Clear();
            _bestScores.Clear();
            OnLeaderboardUpdated?.Invoke();
        }

        /// <summary>移除指定条目</summary>
        public bool RemoveEntry(int index)
        {
            if (index < 0 || index >= _entries.Count) return false;
            _entries.RemoveAt(index);
            OnLeaderboardUpdated?.Invoke();
            return true;
        }

        /// <summary>导出为可序列化列表</summary>
        public List<LeaderboardEntry> Export()
        {
            return new List<LeaderboardEntry>(_entries);
        }

        /// <summary>从列表导入</summary>
        public void Import(List<LeaderboardEntry> entries)
        {
            if (entries == null) return;
            _entries.Clear();
            _entries.AddRange(entries);
            SortEntries();
            RebuildBestScores();
            OnLeaderboardUpdated?.Invoke();
        }

        // ---- 内部 ----

        private void SortEntries()
        {
            _entries.Sort((a, b) =>
            {
                int cmp = _sortMode switch
                {
                    LeaderboardSort.ScoreDescending => b.Score.CompareTo(a.Score),
                    LeaderboardSort.TimeAscending => a.CompletionTime.CompareTo(b.CompletionTime),
                    LeaderboardSort.GradeDescending => ((int)b.Grade).CompareTo((int)a.Grade),
                    _ => b.Score.CompareTo(a.Score)
                };
                if (cmp != 0) return cmp;
                return b.Score.CompareTo(a.Score); // 次排序：分数降序
            });
        }

        private bool IsBetter(LeaderboardEntry a, LeaderboardEntry b)
        {
            return _sortMode switch
            {
                LeaderboardSort.ScoreDescending => a.Score > b.Score,
                LeaderboardSort.TimeAscending => a.CompletionTime < b.CompletionTime,
                LeaderboardSort.GradeDescending => (int)a.Grade > (int)b.Grade,
                _ => a.Score > b.Score
            };
        }

        private void RebuildBestScores()
        {
            _bestScores.Clear();
            for (int i = 0; i < _entries.Count; i++)
            {
                string key = _entries[i].PlayerName ?? "default";
                if (!_bestScores.TryGetValue(key, out var best) || IsBetter(_entries[i], best))
                    _bestScores[key] = _entries[i];
            }
        }
    }
}
