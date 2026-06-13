// ============================================================================
// IInteractable.cs — Last Metro Player
// ============================================================================
// Interface for interactable objects. PlayerController raycasts to find
// objects implementing this interface.
// ADR-0005: Player Movement — interaction layer.
// ============================================================================

namespace LastMetro.Player
{
    public interface IInteractable
    {
        /// <summary>
        /// Display text for the interaction prompt (e.g., "Press E to read").
        /// </summary>
        string InteractionPrompt { get; }

        /// <summary>
        /// Called when the player interacts with this object.
        /// </summary>
        void OnInteract();
    }
}
