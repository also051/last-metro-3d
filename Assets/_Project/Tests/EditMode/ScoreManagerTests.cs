// ============================================================================
// ScoreManagerTests — 评分管理器测试
// ============================================================================

using NUnit.Framework;
using LastMetro.Core;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class ScoreManagerTests
    {
        private float _time;
        private ScoreManager _score;

        [SetUp]
        public void SetUp()
        {
            _time = 100f;
            _score = new ScoreManager(() => _time);
        }

        // ---- 分数操作 ----

        [Test]
        public void AwardScore_IncreasesTotal()
        {
            _score.AwardScore(ScoreSource.AnomalyDetected, 100);
            Assert.AreEqual(100, _score.TotalScore);
        }

        [Test]
        public void AwardScore_FiresEvent()
        {
            int? oldScore = null, newScore = null;
            _score.OnScoreChanged += (o, n) => { oldScore = o; newScore = n; };
            _score.AwardScore(ScoreSource.AnomalyDetected, 100);
            Assert.AreEqual(0, oldScore);
            Assert.AreEqual(100, newScore);
        }

        [Test]
        public void AwardScore_FiresScoreAwarded()
        {
            ScoreSource? awardedSource = null;
            _score.OnScoreAwarded += e => awardedSource = e.Source;
            _score.AwardScore(ScoreSource.PuzzleSolved, 50);
            Assert.AreEqual(ScoreSource.PuzzleSolved, awardedSource);
        }

        [Test]
        public void AwardScore_Accumulates()
        {
            _score.AwardScore(ScoreSource.AnomalyDetected, 100);
            _score.AwardScore(ScoreSource.PuzzleSolved, 50);
            Assert.AreEqual(150, _score.TotalScore);
        }

        [Test]
        public void AwardScore_WithMultiplier_AppliesMultiplier()
        {
            _score.AddPermanentMultiplier("test", "test", 2f);
            _score.AwardScore(ScoreSource.AnomalyDetected, 100);
            Assert.AreEqual(200, _score.TotalScore);
        }

        [Test]
        public void DeductScore_DecreasesTotal()
        {
            _score.AwardScore(ScoreSource.AnomalyDetected, 200);
            _score.DeductScore(50);
            Assert.AreEqual(150, _score.TotalScore);
        }

        [Test]
        public void DeductScore_CannotGoBelowZero()
        {
            _score.AwardScore(ScoreSource.AnomalyDetected, 100);
            _score.DeductScore(200);
            Assert.AreEqual(0, _score.TotalScore);
        }

        [Test]
        public void RecordDeath_TracksDeaths()
        {
            _score.RecordDeath();
            _score.RecordDeath();
            var data = _score.GetRunScoreData();
            Assert.AreEqual(2, data.Deaths);
        }

        // ---- 倍率 ----

        [Test]
        public void AddPermanentMultiplier_AffectsScore()
        {
            _score.AddPermanentMultiplier("double", "2x", 2f);
            _score.AwardScore(ScoreSource.AnomalyDetected, 100);
            Assert.AreEqual(200, _score.TotalScore);
        }

        [Test]
        public void AddTemporaryMultiplier_ExpiresAfterDuration()
        {
            _score.AddMultiplier("temp", "temp", 3f, 5f);
            _time += 6f; // expired
            _score.AwardScore(ScoreSource.AnomalyDetected, 100);
            Assert.AreEqual(100, _score.TotalScore);
        }

        [Test]
        public void AddTemporaryMultiplier_ActiveWithinDuration()
        {
            _score.AddMultiplier("temp", "temp", 3f, 10f);
            _time += 3f; // still active
            _score.AwardScore(ScoreSource.AnomalyDetected, 100);
            Assert.AreEqual(300, _score.TotalScore);
        }

        [Test]
        public void MultipleMultipliers_StackMultiplicatively()
        {
            _score.AddPermanentMultiplier("a", "a", 2f);
            _score.AddPermanentMultiplier("b", "b", 1.5f);
            _score.AwardScore(ScoreSource.AnomalyDetected, 100);
            Assert.AreEqual(300, _score.TotalScore);
        }

        [Test]
        public void RemoveMultiplier_RemovesEffect()
        {
            _score.AddPermanentMultiplier("test", "test", 2f);
            _score.RemoveMultiplier("test");
            _score.AwardScore(ScoreSource.AnomalyDetected, 100);
            Assert.AreEqual(100, _score.TotalScore);
        }

        [Test]
        public void GetTotalMultiplier_ReturnsProduct()
        {
            _score.AddPermanentMultiplier("a", "a", 2f);
            _score.AddPermanentMultiplier("b", "b", 3f);
            Assert.AreEqual(6f, _score.GetTotalMultiplier(), 0.01f);
        }

        [Test]
        public void OnMultiplierAdded_Fires()
        {
            ScoreMultiplier? added = null;
            _score.OnMultiplierAdded += m => added = m;
            _score.AddPermanentMultiplier("test", "test", 2f);
            Assert.IsNotNull(added);
        }

        // ---- 等级 ----

        [Test]
        public void CalculateGrade_ReturnsCorrectGrade()
        {
            _score.SetGradeThresholds(2000, 4000, 6000, 8000, 10000);
            Assert.AreEqual(ScoreGrade.D, _score.CalculateGrade(0));
            Assert.AreEqual(ScoreGrade.C, _score.CalculateGrade(2000));
            Assert.AreEqual(ScoreGrade.B, _score.CalculateGrade(4000));
            Assert.AreEqual(ScoreGrade.A, _score.CalculateGrade(6000));
            Assert.AreEqual(ScoreGrade.S, _score.CalculateGrade(8000));
            Assert.AreEqual(ScoreGrade.SPlus, _score.CalculateGrade(10000));
        }

        [Test]
        public void CurrentGrade_UpdatesWithScore()
        {
            _score.SetGradeThresholds(50, 100, 200, 500, 1000);
            Assert.AreEqual(ScoreGrade.D, _score.CurrentGrade);
            _score.AwardScore(ScoreSource.AnomalyDetected, 100);
            Assert.AreEqual(ScoreGrade.B, _score.CurrentGrade);
        }

        [Test]
        public void GetGradeProgress_ReturnsCorrectRatio()
        {
            _score.SetGradeThresholds(0, 100, 200, 300, 400);
            float progress = _score.GetGradeProgress(150);
            Assert.AreEqual(0.5f, progress, 0.01f);
        }

        [Test]
        public void OnGradeChanged_Fires()
        {
            ScoreGrade? changedTo = null;
            _score.OnGradeChanged += g => changedTo = g;
            _score.SetGradeThresholds(0, 50, 100, 200, 500);
            _score.AwardScore(ScoreSource.AnomalyDetected, 100);
            Assert.AreEqual(ScoreGrade.A, changedTo);
        }

        // ---- 查询 ----

        [Test]
        public void GetRunScoreData_ReturnsCorrectValues()
        {
            _score.SetRunStartTime(50f);
            _time = 150f;
            _score.AwardScore(ScoreSource.AnomalyDetected, 100);
            _score.AwardScore(ScoreSource.PuzzleSolved, 50);
            _score.RecordDeath();
            var data = _score.GetRunScoreData();
            Assert.AreEqual(150, data.TotalScore);
            Assert.AreEqual(150, data.BaseScore);
            Assert.AreEqual(2, data.ScoreEntries);
            Assert.AreEqual(1, data.Deaths);
            Assert.AreEqual(100f, data.CompletionTime, 0.1f);
        }

        [Test]
        public void GetScoreBySource_GroupsCorrectly()
        {
            _score.AwardScore(ScoreSource.AnomalyDetected, 100);
            _score.AwardScore(ScoreSource.PuzzleSolved, 50);
            _score.AwardScore(ScoreSource.AnomalyDetected, 80);
            var bySource = _score.GetScoreBySource();
            Assert.AreEqual(180, bySource[ScoreSource.AnomalyDetected]);
            Assert.AreEqual(50, bySource[ScoreSource.PuzzleSolved]);
        }

        // ---- 重置 ----

        [Test]
        public void ResetRun_ClearsAll()
        {
            _score.AwardScore(ScoreSource.AnomalyDetected, 100);
            _score.RecordDeath();
            _score.AddPermanentMultiplier("test", "test", 2f);
            _score.ResetRun();
            Assert.AreEqual(0, _score.TotalScore);
            Assert.AreEqual(0, _score.Entries.Count);
            Assert.AreEqual(0, _score.ActiveMultipliers.Count);
        }
    }
}
