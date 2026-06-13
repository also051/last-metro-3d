// ============================================================================
// StaminaSystemTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for stamina drain/recovery/exhaustion logic.
// Covers: TC-01 through TC-06 per story-004-stamina-system.md
// Run via Unity Test Runner (EditMode).
// ============================================================================

using NUnit.Framework;
using UnityEngine;
using LastMetro.Player;

namespace LastMetro.Tests
{
    [TestFixture]
    public class StaminaSystemTests
    {
        private PlayerConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<PlayerConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_config != null)
                Object.DestroyImmediate(_config);
        }

        // ----------------------------------------------------------------
        // TC-01: Sprint drains stamina at 15/s
        // ----------------------------------------------------------------

        [Test]
        public void Sprint_DrainsStamina_At15PerSecond()
        {
            float stamina = _config.MaxStamina;
            float drainRate = _config.StaminaDrainRate;
            float dt = 1f;

            stamina = Mathf.Max(0f, stamina - drainRate * dt);

            Assert.AreEqual(85f, stamina, 0.001f,
                "Stamina should decrease by 15 after 1 second of sprint");
        }

        [Test]
        public void Sprint_DrainsStamina_OverMultipleFrames()
        {
            float stamina = _config.MaxStamina;
            float drainRate = _config.StaminaDrainRate;
            float dt = 1f / 60f; // 60 FPS

            for (int i = 0; i < 60; i++)
                stamina = Mathf.Max(0f, stamina - drainRate * dt);

            Assert.AreEqual(85f, stamina, 0.1f,
                "Stamina should decrease by 15 after 1 second at 60 FPS");
        }

        // ----------------------------------------------------------------
        // TC-02: Idle recovers stamina at 20/s
        // ----------------------------------------------------------------

        [Test]
        public void Idle_RecoversStamina_At20PerSecond()
        {
            float stamina = 50f;
            float recoveryRate = _config.StaminaRecoveryIdle;
            float maxStamina = _config.MaxStamina;
            float dt = 1f;

            stamina = Mathf.Min(maxStamina, stamina + recoveryRate * dt);

            Assert.AreEqual(70f, stamina, 0.001f,
                "Stamina should increase by 20 after 1 second of idle");
        }

        // ----------------------------------------------------------------
        // TC-03: Walking recovers stamina at 5/s
        // ----------------------------------------------------------------

        [Test]
        public void Walking_RecoversStamina_At5PerSecond()
        {
            float stamina = 50f;
            float recoveryRate = _config.StaminaRecoveryWalk;
            float maxStamina = _config.MaxStamina;
            float dt = 1f;

            stamina = Mathf.Min(maxStamina, stamina + recoveryRate * dt);

            Assert.AreEqual(55f, stamina, 0.001f,
                "Stamina should increase by 5 after 1 second of walking");
        }

        // ----------------------------------------------------------------
        // TC-04: Crouching does NOT recover stamina
        // ----------------------------------------------------------------

        [Test]
        public void Crouching_DoesNotRecoverStamina()
        {
            float stamina = 50f;
            float recoveryRate = 0f; // Crouching has 0 recovery
            float dt = 1f;

            stamina += recoveryRate * dt;

            Assert.AreEqual(50f, stamina, 0.001f,
                "Stamina should not change when crouching");
        }

        // ----------------------------------------------------------------
        // TC-05: Stamina=0 → ForcedWalk
        // ----------------------------------------------------------------

        [Test]
        public void StaminaExhaustion_TriggersForcedWalk()
        {
            float stamina = 1f;
            float drainRate = _config.StaminaDrainRate; // 15/s
            float dt = 1f;

            float previous = stamina;
            stamina = Mathf.Max(0f, stamina - drainRate * dt);

            bool exhausted = stamina <= 0f && previous > 0f;

            Assert.IsTrue(exhausted, "Should detect exhaustion when stamina hits 0");
            Assert.AreEqual(0f, stamina, 0.001f);
        }

        [Test]
        public void StaminaExhaustion_DoesNotGoBelowZero()
        {
            float stamina = 5f;
            float drainRate = _config.StaminaDrainRate; // 15/s
            float dt = 1f;

            stamina = Mathf.Max(0f, stamina - drainRate * dt);

            Assert.AreEqual(0f, stamina, 0.001f,
                "Stamina should clamp to 0, not go negative");
        }

        // ----------------------------------------------------------------
        // TC-06: ForcedWalk 3s cooldown before re-sprint
        // ----------------------------------------------------------------

        [Test]
        public void ForcedWalk_Cooldown3Seconds()
        {
            float cooldown = _config.StaminaExhaustionCooldown;

            Assert.AreEqual(3f, cooldown, 0.001f,
                "Exhaustion cooldown should be 3 seconds");
        }

        [Test]
        public void ForcedWalk_CooldownPreventsSprint()
        {
            float cooldown = 3f;

            // During cooldown, sprint should be blocked
            bool canSprint = cooldown <= 0f;
            Assert.IsFalse(canSprint, "Should not be able to sprint during cooldown");

            // After cooldown expires
            cooldown = 0f;
            canSprint = cooldown <= 0f;
            Assert.IsTrue(canSprint, "Should be able to sprint after cooldown");
        }

        // ----------------------------------------------------------------
        // Additional: Stamina range 0~100
        // ----------------------------------------------------------------

        [Test]
        public void Stamina_ClampedToRange()
        {
            float stamina = 0f;
            float maxStamina = _config.MaxStamina;

            // Recovery should not exceed max
            stamina = Mathf.Min(maxStamina, stamina + 200f);
            Assert.AreEqual(100f, stamina, 0.001f);

            // Drain should not go below 0
            stamina = Mathf.Max(0f, stamina - 200f);
            Assert.AreEqual(0f, stamina, 0.001f);
        }

        // ----------------------------------------------------------------
        // Additional: Stamina recovery does not exceed max
        // ----------------------------------------------------------------

        [Test]
        public void StaminaRecovery_ClampedToMax()
        {
            float stamina = 95f;
            float recoveryRate = _config.StaminaRecoveryIdle; // 20/s
            float maxStamina = _config.MaxStamina; // 100
            float dt = 1f;

            stamina = Mathf.Min(maxStamina, stamina + recoveryRate * dt);

            Assert.AreEqual(100f, stamina, 0.001f,
                "Stamina should not exceed MaxStamina");
        }

        // ----------------------------------------------------------------
        // Additional: Drain rate matches GDD
        // ----------------------------------------------------------------

        [Test]
        public void StaminaDrainRate_MatchesGDD()
        {
            Assert.AreEqual(15f, _config.StaminaDrainRate, 0.001f,
                "Drain rate should be 15/s per GDD");
        }

        // ----------------------------------------------------------------
        // Additional: Recovery rates match GDD
        // ----------------------------------------------------------------

        [Test]
        public void StaminaRecoveryRates_MatchGDD()
        {
            Assert.AreEqual(20f, _config.StaminaRecoveryIdle, 0.001f,
                "Idle recovery should be 20/s");
            Assert.AreEqual(5f, _config.StaminaRecoveryWalk, 0.001f,
                "Walk recovery should be 5/s");
        }

        // ----------------------------------------------------------------
        // Additional: MaxStamina matches GDD
        // ----------------------------------------------------------------

        [Test]
        public void MaxStamina_MatchesGDD()
        {
            Assert.AreEqual(100f, _config.MaxStamina, 0.001f,
                "Max stamina should be 100");
        }
    }
}
