// ============================================================================
// DespawnState.cs — Last Metro Entities
// ============================================================================
// Entity is despawning. Plays despawn effect, then deactivates.
// ============================================================================

using UnityEngine;
using LastMetro.Events;
using LastMetro.Events.Entity;
using LastMetro.Foundation;

namespace LastMetro.Entities.States
{
    public class DespawnState : IEntityState
    {
        public EntityState StateId => EntityState.Despawn;

        private float _despawnTimer;

        public void Enter(EntityBase entity)
        {
            _despawnTimer = 1.0f; // Despawn effect duration
            EventBus.Publish(new EntityDespawnedEvent(entity.EntityId));
        }

        public void Update(EntityBase entity, float deltaTime)
        {
            _despawnTimer -= deltaTime;
            if (_despawnTimer <= 0)
            {
                entity.Deactivate();
            }
        }

        public void Exit(EntityBase entity) { }
    }
}
