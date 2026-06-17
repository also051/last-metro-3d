// ============================================================================
// RunConfigTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for RunConfig and FloorConfig.
// ============================================================================

using NUnit.Framework;
using LastMetro.Core;

namespace LastMetro.Tests
{
    [TestFixture]
    public class RunConfigTests
    {
        // ----------------------------------------------------------------
        // TC-01: Standard config is valid
        // ----------------------------------------------------------------

        [Test]
        public void CreateStandard_IsValid()
        {
            var config = RunConfig.CreateStandard();
            Assert.IsTrue(config.IsValid());
            Assert.AreEqual(10, config.MaxFloors);
            Assert.AreEqual(100f, config.StartingSanity);
            Assert.IsFalse(config.InfiniteMode);
        }

        // ----------------------------------------------------------------
        // TC-02: Infinite config
        // ----------------------------------------------------------------

        [Test]
        public void CreateInfinite_IsValid()
        {
            var config = RunConfig.CreateInfinite();
            Assert.IsTrue(config.IsValid());
            Assert.IsTrue(config.InfiniteMode);
            Assert.AreEqual(0, config.MaxFloors);
        }

        [Test]
        public void CreateInfinite_GetEffectiveMaxFloors_ReturnsMaxInt()
        {
            var config = RunConfig.CreateInfinite();
            Assert.AreEqual(int.MaxValue, config.GetEffectiveMaxFloors());
        }

        // ----------------------------------------------------------------
        // TC-03: Easy config
        // ----------------------------------------------------------------

        [Test]
        public void CreateEasy_IsValid()
        {
            var config = RunConfig.CreateEasy();
            Assert.IsTrue(config.IsValid());
            Assert.AreEqual(5, config.MaxFloors);
            Assert.AreEqual(120f, config.StartingSanity);
            Assert.AreEqual(0.7f, config.DifficultyMultiplier, 0.01f);
        }

        // ----------------------------------------------------------------
        // TC-04: Invalid configs
        // ----------------------------------------------------------------

        [Test]
        public void IsValid_ZeroMaxFloors_NotInfinite_ReturnsFalse()
        {
            var config = new RunConfig { MaxFloors = 0, InfiniteMode = false };
            Assert.IsFalse(config.IsValid());
        }

        [Test]
        public void IsValid_NegativeSanity_ReturnsFalse()
        {
            var config = new RunConfig { StartingSanity = -1f };
            Assert.IsFalse(config.IsValid());
        }

        [Test]
        public void IsValid_ZeroMultiplier_ReturnsFalse()
        {
            var config = new RunConfig { DifficultyMultiplier = 0f };
            Assert.IsFalse(config.IsValid());
        }

        // ----------------------------------------------------------------
        // TC-05: GetEffectiveMaxFloors
        // ----------------------------------------------------------------

        [Test]
        public void GetEffectiveMaxFloors_Standard_ReturnsMaxFloors()
        {
            var config = RunConfig.CreateStandard();
            Assert.AreEqual(10, config.GetEffectiveMaxFloors());
        }

        // ----------------------------------------------------------------
        // TC-06: FloorConfig factory methods
        // ----------------------------------------------------------------

        [Test]
        public void FloorConfig_CreateNormal()
        {
            var config = FloorConfig.CreateNormal(5);
            Assert.AreEqual(5, config.FloorIndex);
            Assert.AreEqual(FloorType.Normal, config.Type);
            Assert.IsFalse(config.IsCheckpoint);
        }

        [Test]
        public void FloorConfig_CreateAnomaly()
        {
            var config = FloorConfig.CreateAnomaly(3);
            Assert.AreEqual(FloorType.Anomaly, config.Type);
        }

        [Test]
        public void FloorConfig_CreateSafe()
        {
            var config = FloorConfig.CreateSafe(6);
            Assert.AreEqual(FloorType.Safe, config.Type);
            Assert.IsTrue(config.IsCheckpoint);
        }

        [Test]
        public void FloorConfig_CreateBoss()
        {
            var config = FloorConfig.CreateBoss(9);
            Assert.AreEqual(FloorType.Boss, config.Type);
        }

        // ----------------------------------------------------------------
        // TC-07: Checkpoint interval
        // ----------------------------------------------------------------

        [Test]
        public void CreateNormal_CheckpointEvery3Floors()
        {
            Assert.IsTrue(FloorConfig.CreateNormal(0).IsCheckpoint);
            Assert.IsFalse(FloorConfig.CreateNormal(1).IsCheckpoint);
            Assert.IsFalse(FloorConfig.CreateNormal(2).IsCheckpoint);
            Assert.IsTrue(FloorConfig.CreateNormal(3).IsCheckpoint);
        }

        // ----------------------------------------------------------------
        // TC-08: Custom config validation
        // ----------------------------------------------------------------

        [Test]
        public void IsValid_ZeroSafeInterval_ReturnsFalse()
        {
            var config = new RunConfig
            {
                MaxFloors = 10,
                StartingSanity = 100f,
                SafeFloorInterval = 0,
                DifficultyMultiplier = 1f
            };
            Assert.IsFalse(config.IsValid());
        }
    }
}
