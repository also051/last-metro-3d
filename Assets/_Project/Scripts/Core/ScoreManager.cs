// ============================================================================
// ScoreManager — 评分管理器
// 分数计算、评分等级、加成倍率、排名
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Core
{
    /// <summary>评分等级</summary>
    public enum ScoreGrade
    {
        D = 0,
        C = 1,
        B = 2,
        A = 3,
        S = 4,
        SPlus = 5
    }

    /// <summary>分数来源</summary>
    public enum ScoreSource
    {
        AnomalyDetected,
        PuzzleSolved,
        RoomExplored,
        FloorCleared,
        EntityEvaded,
        ItemCollected,
        RuleFollowed,
        SpeedBonus,
        NoDeathBonus,
        TeamworkBonus
    }

    /// <summary>分数倍率</summary>
    public struct ScoreMultiplier
    {
        public string Id;
        public string NameKey;
        public float Multiplier;
        public float Duration;   // 0=永久
        public float StartTime;

        public bool IsActive(float currentTime)
        {
            return Duration <= 0f || (currentTime - StartTime) < Duration;
        }
    }

    /// <summary>分数记录条目</summary>
    public struct ScoreEntry
    {
        public ScoreSource Source;
        public int BasePoints;
        public int FinalPoints;
        public float MultiplierUsed;
        public string Reason;
        public float Timestamp;
    }

    /// <summary>运行评分数据</summary>
    public struct RunScoreData
    {
        public int TotalScore;
        public int BaseScore;
        public float AverageMultiplier;
        public ScoreGrade Grade;
        public int AnomaliesDetected;
        public int PuzzlesSolved;
        public int RoomsExplored;
        public int FloorsCleared;
        public int Deaths;
        public float CompletionTime;
        public int ScoreEntries;
    }

    /// <summary>评分管理器</summary>
    public sealed class ScoreManager
    {
        private readonly List<ScoreEntry> _entries = new List<ScoreEntry>();
        private readonly List<ScoreMultiplier> _activeMultipliers = new List<ScoreMultiplier>();
        private readonly Func<float> _getTime;
        private int _totalScore;
        private int _baseScore;
        private float _multiplierSum;
        private int _multiplierCount;

        // 统计
        private int _anomaliesDetected;
        private int _puzzlesSolved;
        private int _roomsExplored;
        private int _floorsCleared;
        private int _deaths;
        private float _runStartTime;

        // 评分阈值
        private int _sPlusThreshold = 10000;
        private int _sThreshold = 8000;
        private int _aThreshold = 6000;
        private int _bThreshold = 4000;
        private int _cThreshold = 2000;

        public event Action<int, int> OnScoreChanged;      // oldScore, newScore
        public event Action<ScoreGrade> OnGradeChanged;
        public event Action<ScoreEntry> OnScoreAwarded;
        public event Action<ScoreMultiplier> OnMultiplierAdded;

        public int TotalScore => _totalScore;
        public int BaseScore => _baseScore;
        public ScoreGrade CurrentGrade => CalculateGrade(_totalScore);
        public IReadOnlyList<ScoreEntry> Entries => _entries;
        public IReadOnlyList<ScoreMultiplier> ActiveMultipliers => _activeMultipliers;

        public ScoreManager(Func<float> getTime)
        {
            _getTime = getTime ?? throw new ArgumentNullException(nameof(getTime));
        }

        // ---- 配置 ----

        /// <summary>设置评分阈值</summary>
        public void SetGradeThresholds(int c, int b, int a, int s, int sPlus)
        {
            _cThreshold = c;
            _bThreshold = b;
            _aThreshold = a;
            _sThreshold = s;
            _sPlusThreshold = sPlus;
        }

        // ---- 分数操作 ----

        /// <summary>奖励分数</summary>
        public int AwardScore(ScoreSource source, int basePoints, string reason = null)
        {
            float multiplier = GetTotalMultiplier();
            int finalPoints = (int)(basePoints * multiplier);

            var entry = new ScoreEntry
            {
                Source = source,
                BasePoints = basePoints,
                FinalPoints = finalPoints,
                MultiplierUsed = multiplier,
                Reason = reason,
                Timestamp = _getTime()
            };

            _entries.Add(entry);
            _baseScore += basePoints;
            _multiplierSum += multiplier;
            _multiplierCount++;

            int oldScore = _totalScore;
            _totalScore += finalPoints;

            // 更新统计
            switch (source)
            {
                case ScoreSource.AnomalyDetected: _anomaliesDetected++; break;
                case ScoreSource.PuzzleSolved: _puzzlesSolved++; break;
                case ScoreSource.RoomExplored: _roomsExplored++; break;
                case ScoreSource.FloorCleared: _floorsCleared++; break;
            }

            OnScoreChanged?.Invoke(oldScore, _totalScore);
            OnScoreAwarded?.Invoke(entry);

            ScoreGrade newGrade = CurrentGrade;
            OnGradeChanged?.Invoke(newGrade);

            return finalPoints;
        }

        /// <summary>扣除分数</summary>
        public int DeductScore(int points, string reason = null)
        {
            int oldScore = _totalScore;
            _totalScore = Math.Max(0, _totalScore - points);

            _entries.Add(new ScoreEntry
            {
                Source = ScoreSource.RuleFollowed,
                BasePoints = -points,
                FinalPoints = -points,
                MultiplierUsed = 1f,
                Reason = reason,
                Timestamp = _getTime()
            });

            OnScoreChanged?.Invoke(oldScore, _totalScore);
            return points;
        }

        /// <summary>记录死亡</summary>
        public void RecordDeath()
        {
            _deaths++;
        }

        /// <summary>设置运行开始时间</summary>
        public void SetRunStartTime(float time)
        {
            _runStartTime = time;
        }

        // ---- 倍率 ----

        /// <summary>添加临时倍率</summary>
        public void AddMultiplier(string id, string nameKey, float multiplier, float duration)
        {
            var mult = new ScoreMultiplier
            {
                Id = id,
                NameKey = nameKey,
                Multiplier = multiplier,
                Duration = duration,
                StartTime = _getTime()
            };
            _activeMultipliers.Add(mult);
            OnMultiplierAdded?.Invoke(mult);
        }

        /// <summary>添加永久倍率</summary>
        public void AddPermanentMultiplier(string id, string nameKey, float multiplier)
        {
            AddMultiplier(id, nameKey, multiplier, 0f);
        }

        /// <summary>移除倍率</summary>
        public bool RemoveMultiplier(string id)
        {
            return _activeMultipliers.RemoveAll(m => m.Id == id) > 0;
        }

        /// <summary>获取当前总倍率</summary>
        public float GetTotalMultiplier()
        {
            float total = 1f;
            float now = _getTime();
            for (int i = _activeMultipliers.Count - 1; i >= 0; i--)
            {
                if (_activeMultipliers[i].IsActive(now))
                    total *= _activeMultipliers[i].Multiplier;
                else
                    _activeMultipliers.RemoveAt(i);
            }
            return total;
        }

        // ---- 评分等级 ----

        /// <summary>计算等级</summary>
        public ScoreGrade CalculateGrade(int score)
        {
            if (score >= _sPlusThreshold) return ScoreGrade.SPlus;
            if (score >= _sThreshold) return ScoreGrade.S;
            if (score >= _aThreshold) return ScoreGrade.A;
            if (score >= _bThreshold) return ScoreGrade.B;
            if (score >= _cThreshold) return ScoreGrade.C;
            return ScoreGrade.D;
        }

        /// <summary>获取等级进度 0-1</summary>
        public float GetGradeProgress(int score)
        {
            ScoreGrade grade = CalculateGrade(score);
            int currentThreshold = GetThreshold(grade);
            int nextThreshold = GetThreshold(grade + 1);

            if (nextThreshold <= currentThreshold) return 1f;
            return (float)(score - currentThreshold) / (nextThreshold - currentThreshold);
        }

        // ---- 查询 ----

        /// <summary>获取运行评分数据</summary>
        public RunScoreData GetRunScoreData()
        {
            float completionTime = _getTime() - _runStartTime;
            float avgMult = _multiplierCount > 0 ? _multiplierSum / _multiplierCount : 1f;

            return new RunScoreData
            {
                TotalScore = _totalScore,
                BaseScore = _baseScore,
                AverageMultiplier = avgMult,
                Grade = CurrentGrade,
                AnomaliesDetected = _anomaliesDetected,
                PuzzlesSolved = _puzzlesSolved,
                RoomsExplored = _roomsExplored,
                FloorsCleared = _floorsCleared,
                Deaths = _deaths,
                CompletionTime = completionTime,
                ScoreEntries = _entries.Count
            };
        }

        /// <summary>按来源获取分数统计</summary>
        public Dictionary<ScoreSource, int> GetScoreBySource()
        {
            var result = new Dictionary<ScoreSource, int>();
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (!result.ContainsKey(e.Source))
                    result[e.Source] = 0;
                result[e.Source] += e.FinalPoints;
            }
            return result;
        }

        // ---- 重置 ----

        /// <summary>重置运行数据</summary>
        public void ResetRun()
        {
            _entries.Clear();
            _activeMultipliers.Clear();
            _totalScore = 0;
            _baseScore = 0;
            _multiplierSum = 0;
            _multiplierCount = 0;
            _anomaliesDetected = 0;
            _puzzlesSolved = 0;
            _roomsExplored = 0;
            _floorsCleared = 0;
            _deaths = 0;
        }

        // ---- 内部 ----

        private int GetThreshold(ScoreGrade grade)
        {
            return grade switch
            {
                ScoreGrade.D => 0,
                ScoreGrade.C => _cThreshold,
                ScoreGrade.B => _bThreshold,
                ScoreGrade.A => _aThreshold,
                ScoreGrade.S => _sThreshold,
                ScoreGrade.SPlus => _sPlusThreshold,
                _ => 0
            };
        }
    }
}
