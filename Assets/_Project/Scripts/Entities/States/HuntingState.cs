// ============================================================================
// HuntingState.cs — Last Metro Entities
// ============================================================================
// Entity is actively hunting. Moves toward target player.
// Transitions to Frozen when being watched.
// Transitions to Attacking when close enough.
// ============================================================================

using UnityEngine;
using LastMetro.Events;

using LastMetro.Events;

namespace LastMetro.Entities.States
{
    public class HuntingState : IEntityState
    {
        public EntityState StateId => EntityState.Hunting;

        public void Enter(EntityBase entity)
        {
            // Resume movement
        }

        public void Update(EntityBase entity, float deltaTime)
        {
            // Check attack range
            float distance = entity.GetDistanceToTarget();
            if (distance <= 2.0f) // Attack range
            {
                entity.ChangeState(new AttackingState());
                return;
            }

            // Move toward target (handled by WatcherAI subclass)
        }

        public void Exit(EntityBase entity) { }
    }
}
