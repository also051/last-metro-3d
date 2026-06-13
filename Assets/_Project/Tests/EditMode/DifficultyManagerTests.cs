// ============================================================================
// DifficultyManagerTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for DifficultyManager scaling logic.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using NUnit.Framework;
using LastMetro.Core;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class DifficultyManagerTests
    {
        private DifficultyManager _diff;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _diff = new DifficultyManager();
        }

        // ----------------------------------------------------------------
        // TC-01: Initial tier is Easy
        // ----------------------------------------------------------------

        [Test]
        public void InitialTier_IsEasy()
        {
            Assert.AreEqual(DifficultyTier.Easy, _diff.CurrentTier);
        }

        // ----------------------------------------------------------------
        // TC-02: SetFloor changes tier
        // ----------------------------------------------------------------

        [Test]
        public void SetFloor_ChangesTier()
        {
            _diff.SetFloor(0);
            Assert.AreEqual(DifficultyTier.Easy, _diff.CurrentTier);

            _diff.SetFloor(3);
            Assert.AreEqual(DifficultyTier.Normal, _diff.CurrentTier);

            _diff.SetFloor(6);
            Assert.AreEqual(DifficultyTier.Hard, _diff.CurrentTier);

            _diff.SetFloor(9);
            Assert.AreEqual(DifficultyTier.Nightmare, _diff.CurrentTier);
        }

        // ----------------------------------------------------------------
        // TC-03: SetFloor publishes event on tier change
        // ----------------------------------------------------------------

        [Test]
        public void SetFloor_PublishesEvent_OnTierChange()
        {
            DifficultyChangedEvent received = default;
            EventBus.Subscribe<DifficultyChangedEvent>(evt => received = evt);

            _diff.SetFloor(3);

            Assert.AreEqual(DifficultyTier.Easy, received.OldTier);
            Assert.AreEqual(DifficultyTier.Normal, received.NewTier);
        }

        [Test]
        public void SetFloor_NoEvent_SameTier()
        {
            int eventCount = 0;
            EventBus.Subscribe<DifficultyChangedEvent>(_ => eventCount++);

            _diff.SetFloor(1);
            _diff.SetFloor(2);

            Assert.AreEqual(0, eventCount);
        }

        // ----------------------------------------------------------------
        // TC-04: Entity speed scales with floor
        // ----------------------------------------------------------------

        [Test]
        public void EntitySpeed_ScalesWithFloor()
        {
            _diff.SetFloor(0);
            float speed0 = _diff.GetEntitySpeedMultiplier();

            _diff.SetFloor(5);
            float speed5 = _diff.GetEntitySpeedMultiplier();

            Assert.Less(speed0, speed5);
        }

        // ----------------------------------------------------------------
        // TC-05: Anomaly intensity scales with floor
        // ----------------------------------------------------------------

        [Test]
        public void AnomalyIntensity_ScalesWithFloor()
        {
            _diff.SetFloor(0);
            float a0 = _diff.GetAnomalyIntensity();

            _diff.SetFloor(10);
            float a10 = _diff.GetAnomalyIntensity();

            Assert.Less(a0, a10);
            Assert.LessOrEqual(a10, 1.0f);
        }

        // ----------------------------------------------------------------
        // TC-06: Multipliers are capped
        // ----------------------------------------------------------------

        [Test]
        public void Multipliers_AreCapped()
        {
            _diff.SetFloor(100);

            Assert.LessOrEqual(_diff.GetEntitySpeedMultiplier(), 2.5f);
            Assert.LessOrEqual(_diff.GetAnomalyIntensity(), 1.0f);
            Assert.LessOrEqual(_diff.GetEntityCountMultiplier(), 3.0f);
            Assert.LessOrEqual(_diff.GetPuzzleComplexityMultiplier(), 2.0f);
            Assert.LessOrEqual(_diff.GetSanityDrainMultiplier(), 2.5f);
            Assert.LessOrEqual(_diff.GetResourceScarcityMultiplier(), 2.0f);
        }

        // ----------------------------------------------------------------
        // TC-07: Performance factor adjustment
        // ----------------------------------------------------------------

        [Test]
        public void UpdatePerformance_AdjustsFactor()
        {
            // Good performance (no deaths, many resolved)
            _diff.UpdatePerformance(deaths: 0, anomaliesResolved: 10, puzzlesSolved: 5);
            float goodFactor = _diff.PerformanceFactor;

            // Bad performance (many deaths, few resolved)
            _diff.UpdatePerformance(deaths: 5, anomaliesResolved: 0, puzzlesSolved: 0);
            float badFactor = _diff.PerformanceFactor;

            Assert.Less(goodFactor, badFactor);
        }

        // ----------------------------------------------------------------
        // TC-08: Performance factor is clamped
        // ----------------------------------------------------------------

        [Test]
        public void UpdatePerformance_Clamped()
        {
            _diff.UpdatePerformance(deaths: 100, anomaliesResolved: 0, puzzlesSolved: 0);
            Assert.LessOrEqual(_diff.PerformanceFactor, 1.5f);

            _diff.UpdatePerformance(deaths: 0, anomaliesResolved: 100, puzzlesSolved: 100);
            Assert.GreaterOrEqual(_diff.PerformanceFactor, 0.5f);
        }

        // ----------------------------------------------------------------
        // TC-09: Tier thresholds
        // ----------------------------------------------------------------

        [Test]
        public void TierThresholds_Correct()
        {
            Assert.AreEqual(0, DifficultyManager.GetTierFloorThreshold(DifficultyTier.Easy));
            Assert.AreEqual(3, DifficultyManager.GetTierFloorThreshold(DifficultyTier.Normal));
            Assert.AreEqual(6, DifficultyManager.GetTierFloorThreshold(DifficultyTier.Hard));
            Assert.AreEqual(9, DifficultyManager.GetTierFloorThreshold(DifficultyTier.Nightmare));
        }

        // ----------------------------------------------------------------
        // TC-10: Tier names
        // ----------------------------------------------------------------

        [Test]
        public void TierNames_Correct()
        {
            Assert.AreEqual("简单", DifficultyManager.GetTierName(DifficultyTier.Easy));
            Assert.AreEqual("正常", DifficultyManager.GetTierName(DifficultyTier.Normal));
            Assert.AreEqual("困难", DifficultyManager.GetTierName(DifficultyTier.Hard));
            Assert.AreEqual("噩梦", DifficultyManager.GetTierName(DifficultyTier.Nightmare));
            Assert.AreEqual("自定义", DifficultyManager.GetTierName(DifficultyTier.Custom));
        }

        // ----------------------------------------------------------------
        // TC-11: DifficultyTier enum values
        // ----------------------------------------------------------------

        [Test]
        public void DifficultyTier_HasExpectedValues()
        {
            Assert.AreEqual(5, System.Enum.GetValues(typeof(DifficultyTier)).Length);
        }

        // ----------------------------------------------------------------
        // TC-12: Overall multiplier is average
        // ----------------------------------------------------------------

        [Test]
        public void OverallMultiplier_IsReasonable()
        {
            _diff.SetFloor(5);
            float overall = _diff.GetOverallMultiplier();
            Assert.Greater(overall, 1.0f);
            Assert.Less(overall, 3.0f);
        }
    }
}
