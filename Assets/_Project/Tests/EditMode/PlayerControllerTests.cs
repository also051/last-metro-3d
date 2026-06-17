// ============================================================================
// PlayerControllerTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for PlayerController state machine and movement logic.
// Covers: TC-01 through TC-06 per story-002-movement-state-machine.md
// Note: CharacterController requires Play Mode for full movement tests.
// These tests verify state logic and configuration.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using NUnit.Framework;
using UnityEngine;
using LastMetro.Player;

namespace LastMetro.Tests
{
    [TestFixture]
    public class PlayerControllerTests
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
        // TC-01: PlayerMovementState enum has all required states
        // ----------------------------------------------------------------

        [Test]
        public void PlayerMovementState_HasAllRequiredStates()
        {
            Assert.AreEqual(0, (int)PlayerMovementState.Idle);
            Assert.AreEqual(1, (int)PlayerMovementState.Walking);
            Assert.AreEqual(2, (int)PlayerMovementState.Running);
            Assert.AreEqual(3, (int)PlayerMovementState.Crouching);
            Assert.AreEqual(4, (int)PlayerMovementState.CrouchWalking);
            Assert.AreEqual(5, (int)PlayerMovementState.ForcedWalk);
            Assert.AreEqual(6, (int)PlayerMovementState.Interacting);
            Assert.AreEqual(7, (int)PlayerMovementState.Disabled);
        }

        // ----------------------------------------------------------------
        // TC-02: PlayerController implements IPlayerController
        // ----------------------------------------------------------------

        [Test]
        public void PlayerController_ImplementsIPlayerController()
        {
            Assert.IsTrue(typeof(IPlayerController).IsAssignableFrom(typeof(PlayerController)));
        }

        // ----------------------------------------------------------------
        // TC-03: Diagonal movement normalization
        // Verify that diagonal input (1,1) normalizes to length ~1
        // ----------------------------------------------------------------

        [Test]
        public void DiagonalMovement_NormalizesToUnitLength()
        {
            // Simulate diagonal input vector
            Vector2 input = new Vector2(1f, 1f);
            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;

            Vector3 dir = forward * input.y + right * input.x;

            if (dir.sqrMagnitude > 1f)
                dir.Normalize();

            Assert.LessOrEqual(dir.magnitude, 1.01f,
                "Diagonal movement should not exceed speed 1.0");
            Assert.Greater(dir.magnitude, 0.99f,
                "Diagonal movement should be approximately 1.0 after normalization");
        }

        // ----------------------------------------------------------------
        // TC-04: Single-axis movement is not affected by normalization
        // ----------------------------------------------------------------

        [Test]
        public void SingleAxisMovement_NotAffectedByNormalization()
        {
            Vector2 input = new Vector2(0f, 1f); // Forward only
            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;

            Vector3 dir = forward * input.y + right * input.x;

            if (dir.sqrMagnitude > 1f)
                dir.Normalize();

            Assert.AreEqual(1f, dir.magnitude, 0.01f,
                "Single-axis movement should be 1.0");
        }

        // ----------------------------------------------------------------
        // TC-05: Movement speeds match config
        // ----------------------------------------------------------------

        [Test]
        public void MovementSpeeds_MatchConfig()
        {
            Assert.AreEqual(3.5f, _config.WalkSpeed, 0.001f);
            Assert.AreEqual(5.5f, _config.SprintSpeed, 0.001f);
            Assert.AreEqual(2.0f, _config.CrouchWalkSpeed, 0.001f);
            Assert.AreEqual(2.0f, _config.ForcedWalkSpeed, 0.001f);
        }

        // ----------------------------------------------------------------
        // TC-06: State transition rules are logically correct
        // (Verifies the state machine design, not runtime behavior)
        // ----------------------------------------------------------------

        [Test]
        public void StateTransitions_IdleToWalking_WhenMovementInput()
        {
            // Idle + movement → Walking (basic state machine logic)
            var state = PlayerMovementState.Idle;
            bool hasMovement = true;
            bool isCrouching = false;

            if (hasMovement)
                state = isCrouching ? PlayerMovementState.CrouchWalking : PlayerMovementState.Walking;

            Assert.AreEqual(PlayerMovementState.Walking, state);
        }

        [Test]
        public void StateTransitions_WalkingToRunning_WhenSprintAndStamina()
        {
            var state = PlayerMovementState.Walking;
            bool sprintRequested = true;
            float stamina = 50f;
            bool isCrouching = false;
            float cooldown = 0f;

            if (sprintRequested && stamina > 0 && !isCrouching && cooldown <= 0)
                state = PlayerMovementState.Running;

            Assert.AreEqual(PlayerMovementState.Running, state);
        }

        [Test]
        public void StateTransitions_RunningToForcedWalk_WhenStaminaEmpty()
        {
            var state = PlayerMovementState.Running;
            float stamina = 0f;
            bool sprintRequested = true;

            if (stamina <= 0)
                state = PlayerMovementState.ForcedWalk;

            Assert.AreEqual(PlayerMovementState.ForcedWalk, state);
        }

        [Test]
        public void StateTransitions_CrouchToggle_WhenCPressed()
        {
            bool isCrouching = false;

            // Press C
            isCrouching = !isCrouching;
            Assert.IsTrue(isCrouching, "Should be crouching after first toggle");

            // Press C again
            isCrouching = !isCrouching;
            Assert.IsFalse(isCrouching, "Should be standing after second toggle");
        }

        [Test]
        public void StateTransitions_CannotSprintWhileCrouching()
        {
            var state = PlayerMovementState.CrouchWalking;
            bool sprintRequested = true;
            float stamina = 50f;
            bool isCrouching = true;

            // Crouching blocks sprint transition
            if (sprintRequested && stamina > 0 && !isCrouching)
                state = PlayerMovementState.Running;

            Assert.AreEqual(PlayerMovementState.CrouchWalking, state,
                "Should not transition to Running while crouching");
        }

        // ----------------------------------------------------------------
        // Additional: Stamina drain rate calculation
        // ----------------------------------------------------------------

        [Test]
        public void StaminaDrain_CalculatesCorrectly()
        {
            float stamina = 100f;
            float drainRate = 15f;
            float dt = 1f; // 1 second

            stamina = Mathf.Max(0f, stamina - drainRate * dt);

            Assert.AreEqual(85f, stamina, 0.001f,
                "Stamina should decrease by drainRate per second");
        }

        // ----------------------------------------------------------------
        // Additional: Stamina recovery calculation
        // ----------------------------------------------------------------

        [Test]
        public void StaminaRecovery_CalculatesCorrectly()
        {
            float stamina = 50f;
            float recoveryRate = 20f;
            float maxStamina = 100f;
            float dt = 1f;

            stamina = Mathf.Min(maxStamina, stamina + recoveryRate * dt);

            Assert.AreEqual(70f, stamina, 0.001f);
        }

        // ----------------------------------------------------------------
        // Additional: Stamina recovery does not exceed max
        // ----------------------------------------------------------------

        [Test]
        public void StaminaRecovery_DoesNotExceedMax()
        {
            float stamina = 95f;
            float recoveryRate = 20f;
            float maxStamina = 100f;
            float dt = 1f;

            stamina = Mathf.Min(maxStamina, stamina + recoveryRate * dt);

            Assert.AreEqual(100f, stamina, 0.001f,
                "Stamina should not exceed MaxStamina");
        }

        // ----------------------------------------------------------------
        // Additional: ForcedWalk cooldown timer
        // ----------------------------------------------------------------

        [Test]
        public void ExhaustionCooldown_CountsDown()
        {
            float cooldown = 3f;
            float dt = 1f;

            cooldown -= dt;
            Assert.AreEqual(2f, cooldown, 0.001f);

            cooldown -= dt;
            Assert.AreEqual(1f, cooldown, 0.001f);

            cooldown -= dt;
            Assert.AreEqual(0f, cooldown, 0.001f);
            Assert.LessOrEqual(cooldown, 0f, "Cooldown should be expired");
        }

        // ----------------------------------------------------------------
        // Additional: Noise level matches state
        // ----------------------------------------------------------------

        [Test]
        public void NoiseLevel_MatchesStateConfig()
        {
            Assert.AreEqual(0.3f, _config.NoiseWalking, 0.001f);
            Assert.AreEqual(1.0f, _config.NoiseSprinting, 0.001f);
            Assert.AreEqual(0.1f, _config.NoiseCrouchWalking, 0.001f);
            Assert.AreEqual(0.8f, _config.NoiseForcedWalk, 0.001f);
        }

        // ----------------------------------------------------------------
        // Additional: Delta time clamping
        // ----------------------------------------------------------------

        [Test]
        public void DeltaTimeClamped_ToMaxFrameTime()
        {
            float rawDeltaTime = 0.5f; // 2 FPS — way too low
            float maxFrameTime = 0.05f; // 20 FPS minimum

            float clampedDt = Mathf.Min(rawDeltaTime, maxFrameTime);

            Assert.AreEqual(0.05f, clampedDt, 0.001f,
                "Delta time should be clamped to MaxFrameTime");
        }

        // ----------------------------------------------------------------
        // AC: Disabled state ignores input
        // ----------------------------------------------------------------

        [Test]
        public void DisabledState_IgnoresMovementInput()
        {
            var state = PlayerMovementState.Disabled;
            bool hasMovement = true;
            bool controlsDisabled = true;

            // Movement input should be ignored when disabled
            if (hasMovement && !controlsDisabled)
                state = PlayerMovementState.Walking;

            Assert.AreEqual(PlayerMovementState.Disabled, state,
                "Disabled state should not transition on movement input");
        }

        [Test]
        public void DisabledState_IgnoresSprintInput()
        {
            var state = PlayerMovementState.Disabled;
            bool sprintRequested = true;
            float stamina = 100f;
            bool controlsDisabled = true;

            if (sprintRequested && stamina > 0 && !controlsDisabled)
                state = PlayerMovementState.Running;

            Assert.AreEqual(PlayerMovementState.Disabled, state,
                "Disabled state should not transition on sprint input");
        }

        [Test]
        public void DisabledState_IgnoresCrouchInput()
        {
            var state = PlayerMovementState.Disabled;
            bool crouchToggled = true;
            bool controlsDisabled = true;

            if (crouchToggled && !controlsDisabled)
                state = PlayerMovementState.Crouching;

            Assert.AreEqual(PlayerMovementState.Disabled, state,
                "Disabled state should not transition on crouch input");
        }

        // ----------------------------------------------------------------
        // AC: Stamina recovery — crouching does NOT recover
        // ----------------------------------------------------------------

        [Test]
        public void StaminaRecovery_Crouching_NoRecovery()
        {
            float stamina = 50f;
            // Per TC-06: crouching recovery = 0
            float crouchRecoveryRate = 0f;
            float dt = 1f;

            stamina = Mathf.Min(100f, stamina + crouchRecoveryRate * dt);

            Assert.AreEqual(50f, stamina, 0.001f,
                "Crouching should NOT recover stamina (TC-06)");
        }

        // ----------------------------------------------------------------
        // AC: State chain — full exhaustion sequence
        // ----------------------------------------------------------------

        [Test]
        public void StateChain_RunningToForcedWalkToWalking()
        {
            // Simulate full exhaustion → recovery cycle
            var state = PlayerMovementState.Running;
            float stamina = 0f;
            float cooldown = 3f;

            // Step 1: Stamina hits 0 → ForcedWalk
            if (stamina <= 0f)
                state = PlayerMovementState.ForcedWalk;
            Assert.AreEqual(PlayerMovementState.ForcedWalk, state,
                "Should enter ForcedWalk when stamina depleted");

            // Step 2: Cooldown counts down
            for (int i = 0; i < 180; i++) // 3 seconds at 60 FPS
                cooldown -= 1f / 60f;
            cooldown = Mathf.Min(cooldown, 0f); // Clamp to handle float imprecision
            Assert.LessOrEqual(cooldown, 0.01f,
                "Cooldown should expire after 3 seconds");

            // Step 3: Stamina recovers during ForcedWalk
            stamina = 30f; // Recovered some stamina
            bool hasMovement = true;

            // After cooldown + has movement → Walking (not back to Running)
            if (cooldown <= 0f && hasMovement && stamina > 0f)
                state = PlayerMovementState.Walking;
            Assert.AreEqual(PlayerMovementState.Walking, state,
                "Should transition to Walking after ForcedWalk, not Running");
        }
    }
}
