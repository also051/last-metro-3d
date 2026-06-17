// ============================================================================
// RunResultExporterTests.cs — Last Metro Tests
// ============================================================================
// Tests for RunResultExporter: SaveData export, summary generation,
// grade calculation, and new record detection.
// ============================================================================

using NUnit.Framework;
using LastMetro.Core;

namespace LastMetro.Tests.EditMode.GameFlowTests
{
    [TestFixture]
    public class RunResultExporterTests
    {
        private RunManager _runManager;
        private SanitySystem _sanitySystem;
        private RunResultExporter _exporter;

        [SetUp]
        public void SetUp()
        {
            _runManager = new RunManager();
            _sanitySystem = new SanitySystem(1);
            _exporter = new RunResultExporter(_runManager, _sanitySystem);
        }

        // ── Grade calculation ────────────────────────────────────────

        [Test]
        public void CalculateGrade_S()
        {
            Assert.AreEqual("S", RunResultExporter.CalculateGrade(5000, 0, 5));
            Assert.AreEqual("S", RunResultExporter.CalculateGrade(6000, 0, 10));
        }

        [Test]
        public void CalculateGrade_A()
        {
            Assert.AreEqual("A", RunResultExporter.CalculateGrade(3000, 0, 3));
            Assert.AreEqual("A", RunResultExporter.CalculateGrade(4000, 1, 4));
        }

        [Test]
        public void CalculateGrade_B()
        {
            Assert.AreEqual("B", RunResultExporter.CalculateGrade(1500, 2, 2));
            Assert.AreEqual("B", RunResultExporter.CalculateGrade(2000, 3, 3));
        }

        [Test]
        public void CalculateGrade_C()
        {
            Assert.AreEqual("C", RunResultExporter.CalculateGrade(500, 5, 1));
            Assert.AreEqual("C", RunResultExporter.CalculateGrade(1000, 10, 1));
        }

        [Test]
        public void CalculateGrade_D()
        {
            Assert.AreEqual("D", RunResultExporter.CalculateGrade(100, 5, 1));
            Assert.AreEqual("D", RunResultExporter.CalculateGrade(0, 0, 0));
        }

        [Test]
        public void CalculateGrade_S_RequiresNoDeathsAndFloor5()
        {
            // High score but deaths → A, not S
            Assert.AreEqual("A", RunResultExporter.CalculateGrade(5000, 1, 5));
            // High score, no deaths, low floor → A, not S
            Assert.AreEqual("A", RunResultExporter.CalculateGrade(5000, 0, 3));
        }

        // ── Summary generation ───────────────────────────────────────

        [Test]
        public void GenerateSummary_DefaultGrade_D()
        {
            var summary = _exporter.GenerateSummary();
            Assert.AreEqual("D", summary.Grade);
        }

        [Test]
        public void GenerateSummary_WithSaveData_ChecksRecords()
        {
            // Set current run data higher than saved records
            _runManager.Data.FloorIndex = 5;
            _runManager.Data.Score = 500;

            var saveData = new SaveData
            {
                Persistent = new PersistentSaveData
                {
                    BestFloor = 2,
                    BestScore = 100,
                    TotalRuns = 5
                }
            };

            var summary = _exporter.GenerateSummary(saveData);
            Assert.IsTrue(summary.IsNewBestFloor);   // 5 > 2
            Assert.IsTrue(summary.IsNewBestScore);    // 500 > 100
            Assert.AreEqual(6, summary.TotalRuns);
        }

        [Test]
        public void GenerateSummary_NoSaveData_MarksAllNew()
        {
            var summary = _exporter.GenerateSummary(null);
            Assert.IsTrue(summary.IsNewBestFloor);
            Assert.IsTrue(summary.IsNewBestScore);
            Assert.AreEqual(1, summary.TotalRuns);
        }

        [Test]
        public void GenerateSummary_FinalSanity_FromSanitySystem()
        {
            var summary = _exporter.GenerateSummary();
            Assert.AreEqual(_sanitySystem.Current, summary.FinalSanity, 0.01f);
        }

        // ── Export to SaveData ───────────────────────────────────────

        [Test]
        public void ExportToSaveData_CreatesNewData()
        {
            var data = _exporter.ExportToSaveData();
            Assert.IsNotNull(data);
            Assert.IsNotNull(data.CurrentRun);
            Assert.IsNotNull(data.Persistent);
            Assert.IsNotNull(data.Statistics);
        }

        [Test]
        public void ExportToSaveData_IncrementsTotalRuns()
        {
            var data = _exporter.ExportToSaveData();
            Assert.AreEqual(1, data.Persistent.TotalRuns);

            data = _exporter.ExportToSaveData(data);
            Assert.AreEqual(2, data.Persistent.TotalRuns);
        }

        [Test]
        public void ExportToSaveData_PreservesElapsedTime()
        {
            _runManager.Data.ElapsedTime = 123.4f;
            var data = _exporter.ExportToSaveData();
            Assert.AreEqual(123.4f, data.CurrentRun.ElapsedTime, 0.01f);
            Assert.AreEqual(123.4f, data.Statistics.TotalPlayTime, 0.01f);
        }

        [Test]
        public void ExportToSaveData_PreservesScore()
        {
            _runManager.Data.Score = 500;
            var data = _exporter.ExportToSaveData();
            Assert.AreEqual(500, data.CurrentRun.Score);
            Assert.AreEqual(500, data.Persistent.BestScore);
        }

        [Test]
        public void ExportToSaveData_UpdatesBestFloor()
        {
            _runManager.Data.FloorIndex = 5;
            var data = _exporter.ExportToSaveData();
            Assert.AreEqual(5, data.Persistent.BestFloor);

            // Lower floor doesn't overwrite
            _runManager.Data.FloorIndex = 3;
            data = _exporter.ExportToSaveData(data);
            Assert.AreEqual(5, data.Persistent.BestFloor);
        }

        [Test]
        public void ExportToSaveData_AccumulatesStatistics()
        {
            _runManager.Data.ElapsedTime = 100f;
            _runManager.Data.PlayerDeaths = 3;
            var data = _exporter.ExportToSaveData();

            _runManager.Data.ElapsedTime = 200f;
            _runManager.Data.PlayerDeaths = 2;
            data = _exporter.ExportToSaveData(data);

            Assert.AreEqual(300f, data.Statistics.TotalPlayTime, 0.01f);
            Assert.AreEqual(5, data.Statistics.TotalDeaths);
        }
    }
}
