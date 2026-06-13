// ============================================================================
// PlayerConfig.cs — Last Metro Player
// ============================================================================
// ScriptableObject containing all player controller tuning parameters.
// Create via Assets → Create → LastMetro → PlayerConfig.
// ADR-0005: Player Movement — configuration layer.
// ============================================================================

using UnityEngine;

namespace LastMetro.Player
{
    [CreateAssetMenu(fileName = "PlayerConfig", menuName = "LastMetro/PlayerConfig")]
    public class PlayerConfig : ScriptableObject
    {
        // ================================================================
        // Movement Speeds (m/s)
        // ================================================================

        [Header("Movement")]
        [Tooltip("Default walk speed")]
        public float WalkSpeed = 3.5f;

        [Tooltip("Sprint speed (hold Shift)")]
        public float SprintSpeed = 5.5f;

        [Tooltip("Crouch walk speed")]
        public float CrouchWalkSpeed = 2.0f;

        [Tooltip("Forced walk speed (stamina exhausted)")]
        public float ForcedWalkSpeed = 2.0f;

        // ================================================================
        // Stamina
        // ================================================================

        [Header("Stamina")]
        [Tooltip("Maximum stamina value")]
        public float MaxStamina = 100f;

        [Tooltip("Stamina drain per second while sprinting")]
        public float StaminaDrainRate = 15f;

        [Tooltip("Stamina recovery per second when idle")]
        public float StaminaRecoveryIdle = 20f;

        [Tooltip("Stamina recovery per second when walking")]
        public float StaminaRecoveryWalk = 5f;

        [Tooltip("Seconds before sprint allowed after exhaustion")]
        public float StaminaExhaustionCooldown = 3f;

        // ================================================================
        // Camera
        // ================================================================

        [Header("Camera")]
        [Tooltip("Mouse sensitivity multiplier")]
        public float MouseSensitivity = 2.0f;

        [Tooltip("Minimum pitch angle (looking down)")]
        public float PitchMin = -85f;

        [Tooltip("Maximum pitch angle (looking up)")]
        public float PitchMax = 85f;

        [Tooltip("Camera smoothing speed (higher = snappier)")]
        public float CameraSmooth = 12f;

        // ================================================================
        // Head Bob
        // ================================================================

        [Header("Head Bob")]
        [Tooltip("Enable head bob effect")]
        public bool HeadBobEnabled = true;

        [Tooltip("Head bob vertical amplitude (meters)")]
        public float HeadBobAmplitude = 0.02f;

        [Tooltip("Head bob frequency (Hz)")]
        public float HeadBobFrequency = 2.0f;

        // ================================================================
        // Collision
        // ================================================================

        [Header("Collision")]
        [Tooltip("CharacterController height when standing")]
        public float StandingHeight = 1.8f;

        [Tooltip("CharacterController height when crouching")]
        public float CrouchHeight = 1.0f;

        [Tooltip("Seconds to transition between standing/crouching")]
        public float CrouchTransitionTime = 0.2f;

        [Tooltip("CharacterController radius")]
        public float ControllerRadius = 0.3f;

        // ================================================================
        // Interaction
        // ================================================================

        [Header("Interaction")]
        [Tooltip("Interaction raycast range (meters)")]
        public float InteractionRange = 2.5f;

        // ================================================================
        // Frame Safety
        // ================================================================

        [Header("Frame Safety")]
        [Tooltip("Maximum delta time clamp (prevents physics explosion)")]
        public float MaxFrameTime = 0.05f;

        // ================================================================
        // Noise
        // ================================================================

        [Header("Noise")]
        [Tooltip("Noise level when walking (0=silent, 1=loud)")]
        public float NoiseWalking = 0.3f;

        [Tooltip("Noise level when sprinting")]
        public float NoiseSprinting = 1.0f;

        [Tooltip("Noise level when crouch-walking")]
        public float NoiseCrouchWalking = 0.1f;

        [Tooltip("Noise level when forced walking")]
        public float NoiseForcedWalk = 0.8f;
    }
}
