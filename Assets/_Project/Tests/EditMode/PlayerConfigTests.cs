// ============================================================================
// PlayerConfigTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for PlayerConfig ScriptableObject.
// Covers: TC-01 through TC-03 per story-001-player-config.md
// Run via Unity Test Runner (EditMode).
// ============================================================================

using NUnit.Framework;
using UnityEngine;
using LastMetro.Player;

namespace LastMetro.Tests
{
    [TestFixture]
    public class PlayerConfigTests
    {
        // ----------------------------------------------------------------
        // TC-01: PlayerConfig can be created via ScriptableObject.CreateInstance
        // ----------------------------------------------------------------

        [Test]
        public void PlayerConfig_CanBeCreated()
        {
            var config = ScriptableObject.CreateInstance<PlayerConfig>();
            Assert.IsNotNull(config);
        }

        // ----------------------------------------------------------------
        // TC-02: Default values match GDD specification
        // ----------------------------------------------------------------

        [Test]
        public void PlayerConfig_DefaultMovementSpeeds_MatchGDD()
        {
            var config = ScriptableObject.CreateInstance<PlayerConfig>();

            Assert.AreEqual(3.5f, config.WalkSpeed, 0.001f, "Walk speed should be 3.5 m/s");
            Assert.AreEqual(5.5f, config.SprintSpeed, 0.001f, "Sprint speed should be 5.5 m/s");
            Assert.AreEqual(2.0f, config.CrouchWalkSpeed, 0.001f, "Crouch speed should be 2.0 m/s");
            Assert.AreEqual(2.0f, config.ForcedWalkSpeed, 0.001f, "ForcedWalk speed should be 2.0 m/s");
        }

        [Test]
        public void PlayerConfig_DefaultStaminaValues_MatchGDD()
        {
            var config = ScriptableObject.CreateInstance<PlayerConfig>();

            Assert.AreEqual(100f, config.MaxStamina, 0.001f);
            Assert.AreEqual(15f, config.StaminaDrainRate, 0.001f);
            Assert.AreEqual(20f, config.StaminaRecoveryIdle, 0.001f);
            Assert.AreEqual(5f, config.StaminaRecoveryWalk, 0.001f);
            Assert.AreEqual(3f, config.StaminaExhaustionCooldown, 0.001f);
        }

        [Test]
        public void PlayerConfig_DefaultCameraValues_MatchGDD()
        {
            var config = ScriptableObject.CreateInstance<PlayerConfig>();

            Assert.AreEqual(-85f, config.PitchMin, 0.001f);
            Assert.AreEqual(85f, config.PitchMax, 0.001f);
            Assert.AreEqual(2.0f, config.MouseSensitivity, 0.001f);
            Assert.AreEqual(12f, config.CameraSmooth, 0.001f);
        }

        [Test]
        public void PlayerConfig_DefaultHeadBobValues_MatchGDD()
        {
            var config = ScriptableObject.CreateInstance<PlayerConfig>();

            Assert.IsTrue(config.HeadBobEnabled);
            Assert.AreEqual(0.02f, config.HeadBobAmplitude, 0.001f);
            Assert.AreEqual(2.0f, config.HeadBobFrequency, 0.001f);
        }

        [Test]
        public void PlayerConfig_DefaultCollisionValues_MatchGDD()
        {
            var config = ScriptableObject.CreateInstance<PlayerConfig>();

            Assert.AreEqual(1.8f, config.StandingHeight, 0.001f);
            Assert.AreEqual(1.0f, config.CrouchHeight, 0.001f);
            Assert.AreEqual(0.2f, config.CrouchTransitionTime, 0.001f);
        }

        [Test]
        public void PlayerConfig_DefaultInteractionRange_MatchGDD()
        {
            var config = ScriptableObject.CreateInstance<PlayerConfig>();

            Assert.AreEqual(2.5f, config.InteractionRange, 0.001f);
        }

        // ----------------------------------------------------------------
        // TC-03: All fields are serializable (ScriptableObject works)
        // ----------------------------------------------------------------

        [Test]
        public void PlayerConfig_FieldsCanBeModified()
        {
            var config = ScriptableObject.CreateInstance<PlayerConfig>();

            config.WalkSpeed = 5.0f;
            config.MaxStamina = 200f;
            config.HeadBobEnabled = false;

            Assert.AreEqual(5.0f, config.WalkSpeed, 0.001f);
            Assert.AreEqual(200f, config.MaxStamina, 0.001f);
            Assert.IsFalse(config.HeadBobEnabled);
        }

        // ----------------------------------------------------------------
        // Additional: Noise levels have sensible defaults
        // ----------------------------------------------------------------

        [Test]
        public void PlayerConfig_DefaultNoiseLevels_MatchGDD()
        {
            var config = ScriptableObject.CreateInstance<PlayerConfig>();

            Assert.AreEqual(0.3f, config.NoiseWalking, 0.001f);
            Assert.AreEqual(1.0f, config.NoiseSprinting, 0.001f);
            Assert.AreEqual(0.1f, config.NoiseCrouchWalking, 0.001f);
            Assert.AreEqual(0.8f, config.NoiseForcedWalk, 0.001f);
        }

        // ----------------------------------------------------------------
        // Additional: MaxFrameTime has sensible default
        // ----------------------------------------------------------------

        [Test]
        public void PlayerConfig_MaxFrameTime_DefaultIsReasonable()
        {
            var config = ScriptableObject.CreateInstance<PlayerConfig>();

            Assert.Greater(config.MaxFrameTime, 0f, "MaxFrameTime must be positive");
            Assert.LessOrEqual(config.MaxFrameTime, 0.1f, "MaxFrameTime should be <= 100ms");
        }
    }
}
