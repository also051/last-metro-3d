// ============================================================================
// IdleState.cs — Last Metro Entities
// ============================================================================
// Entity is idle. Brief pause before hunting begins.
// ============================================================================

using UnityEngine;
using LastMetro.Events;

using LastMetro.Events;

namespace LastMetro.Entities.States
{
    public class IdleState : IEntityState
    {
        public EntityState StateId => EntityState.Idle;

        private float _idleTimer;

        public void Enter(EntityBase entity)
        {
            // Random idle duration 3-8 seconds
            _idleTimer = Random.Range(3f, 8f);
        }

        public void Update(EntityBase entity, float deltaTime)
        {
            _idleTimer -= deltaTime;
            if (_idleTimer <= 0)
            {
                entity.ChangeState(new HuntingState());
            }
        }

        public void Exit(EntityBase entity) { }
    }
}
