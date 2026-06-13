// ============================================================================
// FrozenState.cs — Last Metro Entities
// ============================================================================
// Entity is frozen (being watched). Stops all movement.
// Transitions back to Hunting when no longer watched.
// ============================================================================

using LastMetro.Events;

using LastMetro.Events;

namespace LastMetro.Entities.States
{
    public class FrozenState : IEntityState
    {
        public EntityState StateId => EntityState.Frozen;

        public void Enter(EntityBase entity)
        {
            // Stop movement (NavMeshAgent.isStopped = true)
        }

        public void Update(EntityBase entity, float deltaTime)
        {
            // Check if still being watched (handled by WatcherAI)
            // If not watched, transition to Hunting
        }

        public void Exit(EntityBase entity)
        {
            // Resume movement (NavMeshAgent.isStopped = false)
        }
    }
}
