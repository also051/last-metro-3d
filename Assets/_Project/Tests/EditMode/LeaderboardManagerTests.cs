// ============================================================================
// LeaderboardManagerTests — 排行榜管理器测试
// ============================================================================

using NUnit.Framework;
using System.Collections.Generic;
using LastMetro.Core;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class LeaderboardManagerTests
    {
        private LeaderboardManager _leaderboard;

        [SetUp]
        public void SetUp()
        {
            _leaderboard = new LeaderboardManager(50);
        }

        private LeaderboardEntry CreateEntry(string name, int score, ScoreGrade grade = ScoreGrade.B, float time = 120f)
        {
            return new LeaderboardEntry
            {
                PlayerName = name,
                Score = score,
                Grade = grade,
                CompletionTime = time,
                Deaths = 0,
                Timestamp = 0f
            };
        }

        [Test]
        public void AddEntry_IncreasesCount()
        {
            _leaderboard.AddEntry(CreateEntry("Alice", 1000));
            Assert.AreEqual(1, _leaderboard.EntryCount);
        }

        [Test]
        public void AddEntry_FiresEvent()
        {
            string addedName = null;
            _leaderboard.OnEntryAdded += e => addedName = e.PlayerName;
            _leaderboard.AddEntry(CreateEntry("Alice", 1000));
            Assert.AreEqual("Alice", addedName);
        }

        [Test]
        public void AddEntry_FiresUpdated()
        {
            bool fired = false;
            _leaderboard.OnLeaderboardUpdated += () => fired = true;
            _leaderboard.AddEntry(CreateEntry("Alice", 1000));
            Assert.IsTrue(fired);
        }

        [Test]
        public void AddEntry_SortedByScore()
        {
            _leaderboard.AddEntry(CreateEntry("Alice", 1000));
            _leaderboard.AddEntry(CreateEntry("Bob", 2000));
            _leaderboard.AddEntry(CreateEntry("Charlie", 1500));
            var entries = _leaderboard.GetEntries();
            Assert.AreEqual("Bob", entries[0].PlayerName);
            Assert.AreEqual("Charlie", entries[1].PlayerName);
            Assert.AreEqual("Alice", entries[2].PlayerName);
        }

        [Test]
        public void AddEntry_MaxEntries_Trims()
        {
            var lb = new LeaderboardManager(3);
            lb.AddEntry(CreateEntry("A", 100));
            lb.AddEntry(CreateEntry("B", 200));
            lb.AddEntry(CreateEntry("C", 300));
            lb.AddEntry(CreateEntry("D", 400));
            Assert.AreEqual(3, lb.EntryCount);
        }

        [Test]
        public void GetTopEntries_ReturnsCorrectCount()
        {
            for (int i = 0; i < 10; i++)
                _leaderboard.AddEntry(CreateEntry($"P{i}", i * 100));
            Assert.AreEqual(5, _leaderboard.GetTopEntries(5).Count);
        }

        [Test]
        public void GetPlayerRank_ReturnsCorrectRank()
        {
            _leaderboard.AddEntry(CreateEntry("Alice", 3000));
            _leaderboard.AddEntry(CreateEntry("Bob", 1000));
            _leaderboard.AddEntry(CreateEntry("Charlie", 2000));
            Assert.AreEqual(1, _leaderboard.GetPlayerRank("Alice"));
            Assert.AreEqual(3, _leaderboard.GetPlayerRank("Bob"));
        }

        [Test]
        public void GetPlayerRank_NotFound_ReturnsNegative()
        {
            Assert.AreEqual(-1, _leaderboard.GetPlayerRank("Unknown"));
        }

        [Test]
        public void BestScore_Tracked()
        {
            _leaderboard.AddEntry(CreateEntry("Alice", 1000));
            _leaderboard.AddEntry(CreateEntry("Alice", 2000));
            var best = _leaderboard.GetBestScore("Alice");
            Assert.AreEqual(2000, best.Value.Score);
        }

        [Test]
        public void BestScore_FiresEvent()
        {
            bool fired = false;
            _leaderboard.OnNewBestScore += _ => fired = true;
            _leaderboard.AddEntry(CreateEntry("Alice", 1000));
            Assert.IsTrue(fired);
        }

        [Test]
        public void BestScore_DoesNotFireForLowerScore()
        {
            _leaderboard.AddEntry(CreateEntry("Alice", 2000));
            int fireCount = 0;
            _leaderboard.OnNewBestScore += _ => fireCount++;
            _leaderboard.AddEntry(CreateEntry("Alice", 1000));
            Assert.AreEqual(0, fireCount);
        }

        [Test]
        public void GetBestScore_NotFound_ReturnsNull()
        {
            Assert.IsNull(_leaderboard.GetBestScore("Unknown"));
        }

        [Test]
        public void GetByGrade_FiltersCorrectly()
        {
            _leaderboard.AddEntry(CreateEntry("A", 1000, ScoreGrade.A));
            _leaderboard.AddEntry(CreateEntry("B", 2000, ScoreGrade.S));
            _leaderboard.AddEntry(CreateEntry("C", 500, ScoreGrade.A));
            Assert.AreEqual(2, _leaderboard.GetByGrade(ScoreGrade.A).Count);
        }

        [Test]
        public void GetHighScore_ReturnsMax()
        {
            _leaderboard.AddEntry(CreateEntry("A", 1000));
            _leaderboard.AddEntry(CreateEntry("B", 3000));
            _leaderboard.AddEntry(CreateEntry("C", 2000));
            Assert.AreEqual(3000, _leaderboard.GetHighScore());
        }

        [Test]
        public void GetHighScore_Empty_ReturnsZero()
        {
            Assert.AreEqual(0, _leaderboard.GetHighScore());
        }

        [Test]
        public void GetStats_ReturnsCorrectValues()
        {
            _leaderboard.AddEntry(CreateEntry("A", 1000, ScoreGrade.B, 60f));
            _leaderboard.AddEntry(CreateEntry("B", 2000, ScoreGrade.A, 120f));
            var (total, highScore, avgScore, avgTime) = _leaderboard.GetStats();
            Assert.AreEqual(2, total);
            Assert.AreEqual(2000, highScore);
            Assert.AreEqual(1500, avgScore, 1);
            Assert.AreEqual(90f, avgTime, 1);
        }

        [Test]
        public void GetStats_Empty_ReturnsZeros()
        {
            var (total, highScore, avgScore, avgTime) = _leaderboard.GetStats();
            Assert.AreEqual(0, total);
            Assert.AreEqual(0, highScore);
        }

        [Test]
        public void SortMode_ScoreDescending()
        {
            _leaderboard.SortMode = LeaderboardSort.ScoreDescending;
            _leaderboard.AddEntry(CreateEntry("A", 1000));
            _leaderboard.AddEntry(CreateEntry("B", 3000));
            Assert.AreEqual("B", _leaderboard.GetEntries()[0].PlayerName);
        }

        [Test]
        public void SortMode_TimeAscending()
        {
            _leaderboard.SortMode = LeaderboardSort.TimeAscending;
            _leaderboard.AddEntry(CreateEntry("A", 1000, ScoreGrade.B, 180f));
            _leaderboard.AddEntry(CreateEntry("B", 3000, ScoreGrade.B, 60f));
            Assert.AreEqual("B", _leaderboard.GetEntries()[0].PlayerName);
        }

        [Test]
        public void Clear_RemovesAll()
        {
            _leaderboard.AddEntry(CreateEntry("A", 1000));
            _leaderboard.Clear();
            Assert.AreEqual(0, _leaderboard.EntryCount);
        }

        [Test]
        public void RemoveEntry_RemovesAtIndex()
        {
            _leaderboard.AddEntry(CreateEntry("A", 1000));
            _leaderboard.AddEntry(CreateEntry("B", 2000));
            _leaderboard.RemoveEntry(0);
            Assert.AreEqual(1, _leaderboard.EntryCount);
        }

        [Test]
        public void RemoveEntry_InvalidIndex_ReturnsFalse()
        {
            Assert.IsFalse(_leaderboard.RemoveEntry(-1));
            Assert.IsFalse(_leaderboard.RemoveEntry(5));
        }

        [Test]
        public void Export_Import_RoundTrips()
        {
            _leaderboard.AddEntry(CreateEntry("A", 1000));
            _leaderboard.AddEntry(CreateEntry("B", 2000));
            var exported = _leaderboard.Export();

            var newLb = new LeaderboardManager();
            newLb.Import(exported);
            Assert.AreEqual(2, newLb.EntryCount);
            Assert.AreEqual("B", newLb.GetEntries()[0].PlayerName);
        }

        [Test]
        public void Import_Null_DoesNothing()
        {
            _leaderboard.Import(null);
            Assert.AreEqual(0, _leaderboard.EntryCount);
        }

        [Test]
        public void AddFromRunScore_CreatesEntry()
        {
            var scoreData = new RunScoreData
            {
                TotalScore = 1500,
                Grade = ScoreGrade.A,
                CompletionTime = 90f,
                Deaths = 2,
                FloorsCleared = 3
            };
            _leaderboard.AddFromRunScore("Alice", scoreData);
            Assert.AreEqual(1, _leaderboard.EntryCount);
            Assert.AreEqual("Alice", _leaderboard.GetEntries()[0].PlayerName);
        }
    }
}
