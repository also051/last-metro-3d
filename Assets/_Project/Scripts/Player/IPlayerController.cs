// ============================================================================
// IPlayerController.cs — Last Metro Player
// ============================================================================
// Interface for player controller abstraction. Enables testing and
// downstream system access without tight coupling.
// ADR-0005: Player Movement — interface contract.
// ============================================================================

using System;
using UnityEngine;

namespace LastMetro.Player
{
    public interface IPlayerController
    {
        PlayerMovementState CurrentMovementState { get; }
        float CurrentStamina { get; }
        float NoiseLevel { get; }
        bool IsGrounded { get; }
        bool IsInteracting { get; }
        Transform CameraTransform { get; }
        Vector3 Velocity { get; }

        void DisableControls();
        void EnableControls();
        void ForceCrouch();
        void ForceStand();

        event Action<PlayerMovementState> OnStateChanged;
        event Action<float> OnStaminaChanged;
        event Action OnStaminaExhausted;
    }
}
