// ============================================================================
// SanitySystemTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for SanitySystem per-player sanity management.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using NUnit.Framework;
using LastMetro.Core;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class SanitySystemTests
    {
        private SanitySystem _sanity;
        private float _mockTime;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _mockTime = 0f;
            _sanity = new SanitySystem(playerActorId: 1,
                getTime: () => _mockTime,
                drainMultiplier: () => 1f);
        }

        // ----------------------------------------------------------------
        // TC-01: Initial sanity is 100
        // ----------------------------------------------------------------

        [Test]
        public void InitialSanity_Is100()
        {
            Assert.AreEqual(100f, _sanity.Current, 0.01f);
            Assert.AreEqual(SanityTier.Normal, _sanity.Tier);
        }

        // ----------------------------------------------------------------
        // TC-02: Anomaly drain
        // ----------------------------------------------------------------

        [Test]
        public void OnAnomaly_DrainsSanity()
        {
            _sanity.OnAnomaly();
            Assert.Less(_sanity.Current, 100f);
        }

        // ----------------------------------------------------------------
        // TC-03: Darkness drain per second
        // ----------------------------------------------------------------

        [Test]
        public void OnDarkness_DrainsOverTime()
        {
            _sanity.OnDarkness(1f); // 1 second
            Assert.Less(_sanity.Current, 100f);
        }

        // ----------------------------------------------------------------
        // TC-04: Entity proximity drain
        // ----------------------------------------------------------------

        [Test]
        public void OnEntityProximity_DrainsSanity()
        {
            _sanity.OnEntityProximity();
            Assert.Less(_sanity.Current, 100f);
        }

        // ----------------------------------------------------------------
        // TC-05: Player death drain
        // ----------------------------------------------------------------

        [Test]
        public void OnPlayerDeath_DrainsSanity()
        {
            float before = _sanity.Current;
            _sanity.OnPlayerDeath();
            Assert.Less(_sanity.Current, before - 20f);
        }

        // ----------------------------------------------------------------
        // TC-06: Rule violation drain
        // ----------------------------------------------------------------

        [Test]
        public void OnRuleViolation_DrainsSanity()
        {
            _sanity.OnRuleViolation();
            Assert.Less(_sanity.Current, 100f);
        }

        // ----------------------------------------------------------------
        // TC-07: Safe zone recovery
        // ----------------------------------------------------------------

        [Test]
        public void OnSafeZone_RecoversSanity()
        {
            _sanity.SetSanity(50f);
            _sanity.OnSafeZone(1f); // 1 second
            Assert.Greater(_sanity.Current, 50f);
        }

        // ----------------------------------------------------------------
        // TC-08: Puzzle solved recovery
        // ----------------------------------------------------------------

        [Test]
        public void OnPuzzleSolved_RecoversSanity()
        {
            _sanity.SetSanity(50f);
            _sanity.OnPuzzleSolved();
            Assert.Greater(_sanity.Current, 50f);
        }

        // ----------------------------------------------------------------
        // TC-09: Item recovery
        // ----------------------------------------------------------------

        [Test]
        public void OnItemRecovery_RecoversSanity()
        {
            _sanity.SetSanity(50f);
            _sanity.OnItemRecovery();
            Assert.Greater(_sanity.Current, 50f);
        }

        // ----------------------------------------------------------------
        // TC-10: Tier transitions
        // ----------------------------------------------------------------

        [Test]
        public void TierTransitions_Correct()
        {
            _sanity.SetSanity(75f);
            Assert.AreEqual(SanityTier.Normal, _sanity.Tier);

            _sanity.SetSanity(60f);
            Assert.AreEqual(SanityTier.Alert, _sanity.Tier);

            _sanity.SetSanity(40f);
            Assert.AreEqual(SanityTier.Panic, _sanity.Tier);

            _sanity.SetSanity(20f);
            Assert.AreEqual(SanityTier.Edge, _sanity.Tier);

            _sanity.SetSanity(5f);
            Assert.AreEqual(SanityTier.Collapsed, _sanity.Tier);
        }

        // ----------------------------------------------------------------
        // TC-11: Tier change publishes event
        // ----------------------------------------------------------------

        [Test]
        public void TierChange_PublishesEvent()
        {
            SanityTierChangedEvent received = default;
            EventBus.Subscribe<SanityTierChangedEvent>(evt => received = evt);

            _sanity.SetSanity(60f); // Normal → Alert

            Assert.AreEqual(SanityTier.Normal, received.OldTier);
            Assert.AreEqual(SanityTier.Alert, received.NewTier);
            Assert.AreEqual(1, received.PlayerActorId);
        }

        // ----------------------------------------------------------------
        // TC-12: Sanity change publishes event
        // ----------------------------------------------------------------

        [Test]
        public void SanityChange_PublishesEvent()
        {
            SanityChangedEvent received = default;
            EventBus.Subscribe<SanityChangedEvent>(evt => received = evt);

            _sanity.OnAnomaly();

            Assert.AreEqual(100f, received.OldSanity, 0.01f);
            Assert.Less(received.NewSanity, 100f);
            Assert.Less(received.Delta, 0f);
        }

        // ----------------------------------------------------------------
        // TC-13: Sanity clamped at 0
        // ----------------------------------------------------------------

        [Test]
        public void Sanity_ClampedAtZero()
        {
            _sanity.SetSanity(0f);
            _sanity.OnAnomaly(); // should not go below 0
            Assert.GreaterOrEqual(_sanity.Current, 0f);
        }

        // ----------------------------------------------------------------
        // TC-14: Sanity clamped at 100
        // ----------------------------------------------------------------

        [Test]
        public void Sanity_ClampedAt100()
        {
            _sanity.SetSanity(100f);
            _sanity.OnSafeZone(100f); // should not exceed 100
            Assert.LessOrEqual(_sanity.Current, 100f);
        }

        // ----------------------------------------------------------------
        // TC-15: Normalized sanity
        // ----------------------------------------------------------------

        [Test]
        public void Normalized_ReturnsCorrectRange()
        {
            _sanity.SetSanity(50f);
            Assert.AreEqual(0.5f, _sanity.Normalized, 0.01f);

            _sanity.SetSanity(0f);
            Assert.AreEqual(0f, _sanity.Normalized, 0.01f);

            _sanity.SetSanity(100f);
            Assert.AreEqual(1f, _sanity.Normalized, 0.01f);
        }

        // ----------------------------------------------------------------
        // TC-16: IsCritical
        // ----------------------------------------------------------------

        [Test]
        public void IsCritical_CorrectForTiers()
        {
            _sanity.SetSanity(75f);
            Assert.IsFalse(_sanity.IsCritical);

            _sanity.SetSanity(20f);
            Assert.IsTrue(_sanity.IsCritical);

            _sanity.SetSanity(5f);
            Assert.IsTrue(_sanity.IsCritical);
        }

        // ----------------------------------------------------------------
        // TC-17: IsCollapsed
        // ----------------------------------------------------------------

        [Test]
        public void IsCollapsed_CorrectForTiers()
        {
            _sanity.SetSanity(20f);
            Assert.IsFalse(_sanity.IsCollapsed);

            _sanity.SetSanity(5f);
            Assert.IsTrue(_sanity.IsCollapsed);
        }

        // ----------------------------------------------------------------
        // TC-18: Drain multiplier scales drain
        // ----------------------------------------------------------------

        [Test]
        public void DrainMultiplier_ScalesDrain()
        {
            var normalSanity = new SanitySystem(1, () => _mockTime, () => 1f);
            var hardSanity = new SanitySystem(2, () => _mockTime, () => 2f);

            normalSanity.OnAnomaly();
            hardSanity.OnAnomaly();

            float normalDrain = 100f - normalSanity.Current;
            float hardDrain = 100f - hardSanity.Current;

            Assert.Less(normalDrain, hardDrain);
        }

        // ----------------------------------------------------------------
        // TC-19: Penalty cooldown prevents spam
        // ----------------------------------------------------------------

        [Test]
        public void PenaltyCooldown_PreventsSpam()
        {
            int penaltyCount = 0;
            EventBus.Subscribe<SanityPenaltyEvent>(_ => penaltyCount++);

            // Drop to Panic tier
            _sanity.SetSanity(40f);

            // Multiple drains in quick succession
            _sanity.OnAnomaly();
            _sanity.OnAnomaly();
            _sanity.OnAnomaly();

            // Should only fire one penalty (cooldown = 5s)
            Assert.LessOrEqual(penaltyCount, 1);
        }

        // ----------------------------------------------------------------
        // TC-20: SanitySource enum values
        // ----------------------------------------------------------------

        [Test]
        public void SanitySource_HasExpectedValues()
        {
            Assert.AreEqual(8, System.Enum.GetValues(typeof(SanitySource)).Length);
        }
    }
}
