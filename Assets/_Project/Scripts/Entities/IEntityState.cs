// ============================================================================
// IEntityState.cs — Last Metro Entities
// ============================================================================
// State interface for entity state machine (State Pattern).
// Each state encapsulates its own Enter/Update/Exit logic.
// ============================================================================

using LastMetro.Events;

namespace LastMetro.Entities
{
    /// <summary>
    /// Entity state interface. State Pattern implementation.
    /// Each state (Dormant, Spawning, Idle, etc.) implements this.
    /// </summary>
    public interface IEntityState
    {
        /// <summary>Called once when entering this state.</summary>
        void Enter(EntityBase entity);

        /// <summary>Called every frame while in this state.</summary>
        void Update(EntityBase entity, float deltaTime);

        /// <summary>Called once when exiting this state.</summary>
        void Exit(EntityBase entity);

        /// <summary>The EntityState enum value this state represents.</summary>
        EntityState StateId { get; }
    }
}
