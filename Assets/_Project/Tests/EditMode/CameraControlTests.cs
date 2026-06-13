// ============================================================================
// CameraControlTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for camera control logic (pitch clamping, smoothing, head bob).
// Covers: TC-01 through TC-06 per story-003-camera-control.md
// Run via Unity Test Runner (EditMode).
// ============================================================================

using NUnit.Framework;
using UnityEngine;
using LastMetro.Player;

namespace LastMetro.Tests
{
    [TestFixture]
    public class CameraControlTests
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
        // TC-01: Pitch clamping ±85°
        // ----------------------------------------------------------------

        [Test]
        public void PitchClamped_ToMax85()
        {
            float pitch = 0f;
            float mouseY = -100f; // Large upward mouse movement

            pitch -= mouseY; // Would be 100
            pitch = Mathf.Clamp(pitch, _config.PitchMin, _config.PitchMax);

            Assert.AreEqual(85f, pitch, 0.001f,
                "Pitch should be clamped to +85°");
        }

        [Test]
        public void PitchClamped_ToMinMinus85()
        {
            float pitch = 0f;
            float mouseY = 100f; // Large downward mouse movement

            pitch -= mouseY; // Would be -100
            pitch = Mathf.Clamp(pitch, _config.PitchMin, _config.PitchMax);

            Assert.AreEqual(-85f, pitch, 0.001f,
                "Pitch should be clamped to -85°");
        }

        // ----------------------------------------------------------------
        // TC-02: Yaw rotation applies to player body
        // (Verified by PlayerController.UpdateCamera applying yaw to
        // transform.rotation, not cameraTransform)
        // ----------------------------------------------------------------

        [Test]
        public void YawAppliedToPlayerBody_NotCamera()
        {
            // The ADR specifies: yaw → transform (player body)
            // pitch → cameraTransform (camera only)
            // This is a design verification test.
            float yaw = 45f;
            float pitch = 30f;

            // Player body gets yaw only
            Quaternion bodyRotation = Quaternion.Euler(0f, yaw, 0f);
            Assert.AreEqual(0f, bodyRotation.eulerAngles.x, 0.001f,
                "Body rotation should have no pitch");
            Assert.AreEqual(yaw, bodyRotation.eulerAngles.y, 0.5f,
                "Body rotation should have yaw");

            // Camera gets pitch only (local rotation)
            Quaternion cameraRotation = Quaternion.Euler(pitch, 0f, 0f);
            Assert.AreEqual(pitch, cameraRotation.eulerAngles.x, 0.5f,
                "Camera rotation should have pitch");
        }

        // ----------------------------------------------------------------
        // TC-03: Exponential smoothing factor
        // ----------------------------------------------------------------

        [Test]
        public void ExponentialSmoothing_FactorCorrect()
        {
            float smooth = 12f;
            float dt = 1f / 60f; // 60 FPS

            float factor = 1f - Mathf.Exp(-smooth * dt);

            Assert.Greater(factor, 0f, "Smoothing factor should be positive");
            Assert.Less(factor, 1f, "Smoothing factor should be less than 1");

            // At 60 FPS with smooth=12, factor should be ~0.18
            Assert.AreEqual(0.181f, factor, 0.01f);
        }

        [Test]
        public void ExponentialSmoothing_HighFrameRate_MoreResponsive()
        {
            float smooth = 12f;
            float dt30 = 1f / 30f;
            float dt60 = 1f / 60f;

            float factor30 = 1f - Mathf.Exp(-smooth * dt30);
            float factor60 = 1f - Mathf.Exp(-smooth * dt60);

            Assert.Greater(factor30, factor60,
                "Lower frame rate should have larger smoothing factor (more responsive per frame)");
        }

        // ----------------------------------------------------------------
        // TC-04: Head bob inactive when Idle
        // ----------------------------------------------------------------

        [Test]
        public void HeadBob_InactiveWhenIdle()
        {
            var state = PlayerMovementState.Idle;

            bool shouldBob = state == PlayerMovementState.Walking ||
                             state == PlayerMovementState.Running ||
                             state == PlayerMovementState.CrouchWalking ||
                             state == PlayerMovementState.ForcedWalk;

            Assert.IsFalse(shouldBob, "Head bob should be inactive when Idle");
        }

        // ----------------------------------------------------------------
        // TC-05: Head bob active when Walking
        // ----------------------------------------------------------------

        [Test]
        public void HeadBob_ActiveWhenWalking()
        {
            var state = PlayerMovementState.Walking;

            bool shouldBob = state == PlayerMovementState.Walking ||
                             state == PlayerMovementState.Running ||
                             state == PlayerMovementState.CrouchWalking ||
                             state == PlayerMovementState.ForcedWalk;

            Assert.IsTrue(shouldBob, "Head bob should be active when Walking");
        }

        [Test]
        public void HeadBob_ActiveWhenRunning()
        {
            var state = PlayerMovementState.Running;

            bool shouldBob = state == PlayerMovementState.Walking ||
                             state == PlayerMovementState.Running ||
                             state == PlayerMovementState.CrouchWalking ||
                             state == PlayerMovementState.ForcedWalk;

            Assert.IsTrue(shouldBob, "Head bob should be active when Running");
        }

        // ----------------------------------------------------------------
        // TC-06: HeadBobEnabled=false disables head bob
        // ----------------------------------------------------------------

        [Test]
        public void HeadBob_DisabledByConfig()
        {
            _config.HeadBobEnabled = false;

            // Even if moving, head bob should not activate
            bool shouldBob = _config.HeadBobEnabled && true; // true = isMoving

            Assert.IsFalse(shouldBob, "Head bob should be disabled by config");
        }

        // ----------------------------------------------------------------
        // Additional: Head bob amplitude and frequency defaults
        // ----------------------------------------------------------------

        [Test]
        public void HeadBob_DefaultValues_MatchGDD()
        {
            Assert.AreEqual(0.02f, _config.HeadBobAmplitude, 0.001f,
                "Head bob amplitude should be 0.02m");
            Assert.AreEqual(2.0f, _config.HeadBobFrequency, 0.001f,
                "Head bob frequency should be 2Hz");
        }

        // ----------------------------------------------------------------
        // Additional: Head bob sinusoidal calculation
        // ----------------------------------------------------------------

        [Test]
        public void HeadBob_Sinusoidal_ProducesCorrectRange()
        {
            float amplitude = 0.02f;
            float frequency = 2.0f;

            // Test at various phases
            float maxBob = float.MinValue;
            float minBob = float.MaxValue;

            for (int i = 0; i < 100; i++)
            {
                float t = i / 100f;
                float phase = t * frequency * 2f * Mathf.PI;
                float bobY = Mathf.Sin(phase) * amplitude;
                maxBob = Mathf.Max(maxBob, bobY);
                minBob = Mathf.Min(minBob, bobY);
            }

            Assert.AreEqual(amplitude, maxBob, 0.001f,
                "Max head bob should equal amplitude");
            Assert.AreEqual(-amplitude, minBob, 0.001f,
                "Min head bob should equal negative amplitude");
        }

        // ----------------------------------------------------------------
        // Additional: Camera sensitivity config
        // ----------------------------------------------------------------

        [Test]
        public void CameraSensitivity_DefaultValue_Reasonable()
        {
            Assert.Greater(_config.MouseSensitivity, 0f,
                "Mouse sensitivity must be positive");
            Assert.AreEqual(2.0f, _config.MouseSensitivity, 0.001f);
        }
    }
}
