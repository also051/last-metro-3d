// ============================================================================
// StationConfigTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for StationConfig validation and clamping.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using LastMetro.Station;

namespace LastMetro.Tests
{
    [TestFixture]
    public class StationConfigTests
    {
        private StationConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<StationConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        // ----------------------------------------------------------------
        // TC-01: Default config is valid
        // ----------------------------------------------------------------

        [Test]
        public void DefaultConfig_IsValid()
        {
            var issues = _config.Validate();
            Assert.AreEqual(0, issues.Count, $"Default config has issues: {string.Join(", ", issues)}");
        }

        // ----------------------------------------------------------------
        // TC-02: Default values match expected
        // ----------------------------------------------------------------

        [Test]
        public void DefaultValues_AreCorrect()
        {
            Assert.AreEqual("未命名站台", _config.stationName);
            Assert.AreEqual(StationType.Transfer, _config.stationType);
            Assert.AreEqual(StationTheme.Modern, _config.theme);
            Assert.AreEqual(15, _config.gridWidth);
            Assert.AreEqual(15, _config.gridHeight);
            Assert.AreEqual(8, _config.roomCount);
            Assert.AreEqual(1.5f, _config.corridorWidth, 0.01f);
            Assert.AreEqual(0.5f, _config.anomalyIntensity, 0.01f);
            Assert.AreEqual(0.3f, _config.puzzleDensity, 0.01f);
            Assert.AreEqual(1.0f, _config.entitySpawnRate, 0.01f);
            Assert.AreEqual(4, _config.maxEntities);
            Assert.AreEqual(0.3f, _config.ambientLightLevel, 0.01f);
            Assert.AreEqual(0, _config.seed);
        }

        // ----------------------------------------------------------------
        // TC-03: Empty name is invalid
        // ----------------------------------------------------------------

        [Test]
        public void EmptyName_IsInvalid()
        {
            _config.stationName = "";
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("站台名称不能为空"));
        }

        [Test]
        public void WhitespaceName_IsInvalid()
        {
            _config.stationName = "   ";
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("站台名称不能为空"));
        }

        // ----------------------------------------------------------------
        // TC-04: Long name is invalid
        // ----------------------------------------------------------------

        [Test]
        public void LongName_IsInvalid()
        {
            _config.stationName = new string('测', 21);
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("不能超过20个字符"));
        }

        [Test]
        public void NameAt20Chars_IsValid()
        {
            _config.stationName = new string('测', 20);
            var issues = _config.Validate();
            Assert.AreEqual(0, issues.Count);
        }

        // ----------------------------------------------------------------
        // TC-05: Grid dimensions validation
        // ----------------------------------------------------------------

        [Test]
        public void GridWidthTooSmall_IsInvalid()
        {
            _config.gridWidth = 4;
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("网格宽度"));
        }

        [Test]
        public void GridWidthTooLarge_IsInvalid()
        {
            _config.gridWidth = 31;
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("网格宽度"));
        }

        [Test]
        public void GridHeightTooSmall_IsInvalid()
        {
            _config.gridHeight = 4;
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("网格高度"));
        }

        [Test]
        public void GridHeightTooLarge_IsInvalid()
        {
            _config.gridHeight = 31;
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("网格高度"));
        }

        // ----------------------------------------------------------------
        // TC-06: Room count validation
        // ----------------------------------------------------------------

        [Test]
        public void RoomCountTooLow_IsInvalid()
        {
            _config.roomCount = 2;
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("房间数量必须在3-20"));
        }

        [Test]
        public void RoomCountTooHigh_IsInvalid()
        {
            _config.roomCount = 21;
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("房间数量必须在3-20"));
        }

        // ----------------------------------------------------------------
        // TC-07: Room count exceeds grid capacity
        // ----------------------------------------------------------------

        [Test]
        public void RoomCountExceedsGridCapacity_IsInvalid()
        {
            _config.gridWidth = 5;
            _config.gridHeight = 5; // 25 cells / 4 = max 6 rooms
            _config.roomCount = 7;
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("超过网格容量"));
        }

        // ----------------------------------------------------------------
        // TC-08: Corridor width validation
        // ----------------------------------------------------------------

        [Test]
        public void CorridorWidthTooLow_IsInvalid()
        {
            _config.corridorWidth = 0.5f;
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("走廊宽度"));
        }

        [Test]
        public void CorridorWidthTooHigh_IsInvalid()
        {
            _config.corridorWidth = 3.5f;
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("走廊宽度"));
        }

        // ----------------------------------------------------------------
        // TC-09: Gameplay range validation
        // ----------------------------------------------------------------

        [Test]
        public void AnomalyIntensityOutOfRange_IsInvalid()
        {
            _config.anomalyIntensity = 1.5f;
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("异常强度"));
        }

        [Test]
        public void PuzzleDensityOutOfRange_IsInvalid()
        {
            _config.puzzleDensity = -0.1f;
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("解谜密度"));
        }

        [Test]
        public void EntitySpawnRateOutOfRange_IsInvalid()
        {
            _config.entitySpawnRate = 0.05f;
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("实体生成速率"));
        }

        [Test]
        public void MaxEntitiesOutOfRange_IsInvalid()
        {
            _config.maxEntities = 0;
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("最大实体数"));
        }

        // ----------------------------------------------------------------
        // TC-10: Ambient light validation
        // ----------------------------------------------------------------

        [Test]
        public void AmbientLightOutOfRange_IsInvalid()
        {
            _config.ambientLightLevel = -0.1f;
            var issues = _config.Validate();
            Assert.That(issues, Has.Some.Contains("环境光照"));
        }

        // ----------------------------------------------------------------
        // TC-11: ClampToValid fixes bad values
        // ----------------------------------------------------------------

        [Test]
        public void ClampToValid_FixesBadValues()
        {
            _config.gridWidth = 2;
            _config.gridHeight = 50;
            _config.roomCount = 1;
            _config.anomalyIntensity = 2f;
            _config.entitySpawnRate = 0.01f;

            bool changed = _config.ClampToValid();

            Assert.IsTrue(changed);
            Assert.AreEqual(5, _config.gridWidth);
            Assert.AreEqual(30, _config.gridHeight);
            Assert.AreEqual(3, _config.roomCount);
            Assert.AreEqual(1f, _config.anomalyIntensity, 0.01f);
            Assert.AreEqual(0.1f, _config.entitySpawnRate, 0.01f);
        }

        [Test]
        public void ClampToValid_NoChange_WhenValid()
        {
            bool changed = _config.ClampToValid();
            Assert.IsFalse(changed);
        }

        // ----------------------------------------------------------------
        // TC-12: ClampToValid fixes room count vs grid capacity
        // ----------------------------------------------------------------

        [Test]
        public void ClampToValid_ReducesRoomCount_WhenGridTooSmall()
        {
            _config.gridWidth = 5;
            _config.gridHeight = 5;
            _config.roomCount = 10; // max = 25/4 = 6

            _config.ClampToValid();

            Assert.LessOrEqual(_config.roomCount, 6);
        }

        // ----------------------------------------------------------------
        // TC-13: IsValid property
        // ----------------------------------------------------------------

        [Test]
        public void IsValid_ReturnsTrue_WhenValid()
        {
            Assert.IsTrue(_config.IsValid);
        }

        [Test]
        public void IsValid_ReturnsFalse_WhenInvalid()
        {
            _config.stationName = "";
            Assert.IsFalse(_config.IsValid);
        }

        // ----------------------------------------------------------------
        // TC-14: GridArea computed property
        // ----------------------------------------------------------------

        [Test]
        public void GridArea_CalculatesCorrectly()
        {
            _config.gridWidth = 10;
            _config.gridHeight = 20;
            Assert.AreEqual(200, _config.GridArea);
        }

        // ----------------------------------------------------------------
        // TC-15: EstimatedCoverage is between 0 and 1
        // ----------------------------------------------------------------

        [Test]
        public void EstimatedCoverage_IsInValidRange()
        {
            float coverage = _config.EstimatedCoverage;
            Assert.GreaterOrEqual(coverage, 0f);
            Assert.LessOrEqual(coverage, 1f);
        }

        // ----------------------------------------------------------------
        // TC-16: ToString includes key info
        // ----------------------------------------------------------------

        [Test]
        public void ToString_IncludesKeyInfo()
        {
            _config.stationName = "测试站";
            string str = _config.ToString();
            Assert.That(str, Does.Contain("测试站"));
            Assert.That(str, Does.Contain("Transfer"));
            Assert.That(str, Does.Contain("Modern"));
        }

        // ----------------------------------------------------------------
        // TC-17: Multiple simultaneous issues
        // ----------------------------------------------------------------

        [Test]
        public void Validate_MultipleIssues_ReturnsAll()
        {
            _config.stationName = "";
            _config.gridWidth = 2;
            _config.roomCount = 50;
            _config.anomalyIntensity = 2f;

            var issues = _config.Validate();
            Assert.GreaterOrEqual(issues.Count, 3);
        }

        // ----------------------------------------------------------------
        // TC-18: StationType enum has all expected values
        // ----------------------------------------------------------------

        [Test]
        public void StationType_HasExpectedValues()
        {
            Assert.AreEqual(4, System.Enum.GetValues(typeof(StationType)).Length);
            Assert.IsTrue(System.Enum.IsDefined(typeof(StationType), StationType.Transfer));
            Assert.IsTrue(System.Enum.IsDefined(typeof(StationType), StationType.Terminal));
            Assert.IsTrue(System.Enum.IsDefined(typeof(StationType), StationType.Abandoned));
            Assert.IsTrue(System.Enum.IsDefined(typeof(StationType), StationType.Underground));
        }

        // ----------------------------------------------------------------
        // TC-19: StationTheme enum has all expected values
        // ----------------------------------------------------------------

        [Test]
        public void StationTheme_HasExpectedValues()
        {
            Assert.AreEqual(4, System.Enum.GetValues(typeof(StationTheme)).Length);
            Assert.IsTrue(System.Enum.IsDefined(typeof(StationTheme), StationTheme.Modern));
            Assert.IsTrue(System.Enum.IsDefined(typeof(StationTheme), StationTheme.Retro));
            Assert.IsTrue(System.Enum.IsDefined(typeof(StationTheme), StationTheme.Abandoned));
            Assert.IsTrue(System.Enum.IsDefined(typeof(StationTheme), StationTheme.Horror));
        }

        // ----------------------------------------------------------------
        // TC-20: Seed can be set for deterministic generation
        // ----------------------------------------------------------------

        [Test]
        public void Seed_CanBeSetAndRetrieved()
        {
            _config.seed = 12345;
            Assert.AreEqual(12345, _config.seed);
        }

        // ----------------------------------------------------------------
        // TC-21: All StationTypes can be assigned
        // ----------------------------------------------------------------

        [Test]
        public void AllStationTypes_CanBeAssigned()
        {
            foreach (StationType type in System.Enum.GetValues(typeof(StationType)))
            {
                _config.stationType = type;
                Assert.AreEqual(type, _config.stationType);
            }
        }

        // ----------------------------------------------------------------
        // TC-22: All StationThemes can be assigned
        // ----------------------------------------------------------------

        [Test]
        public void AllStationThemes_CanBeAssigned()
        {
            foreach (StationTheme theme in System.Enum.GetValues(typeof(StationTheme)))
            {
                _config.theme = theme;
                Assert.AreEqual(theme, _config.theme);
            }
        }
    }
}
