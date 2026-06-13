// ============================================================================
// AttackingState.cs — Last Metro Entities
// ============================================================================
// Entity is attacking. Plays attack animation, then despawns.
// ============================================================================

using UnityEngine;
using LastMetro.Events;

using LastMetro.Events;

namespace LastMetro.Entities.States
{
    public class AttackingState : IEntityState
    {
        public EntityState StateId => EntityState.Attacking;

        private float _attackTimer;

        public void Enter(EntityBase entity)
        {
            _attackTimer = 0.5f; // Attack animation duration
        }

        public void Update(EntityBase entity, float deltaTime)
        {
            _attackTimer -= deltaTime;
            if (_attackTimer <= 0)
            {
                entity.ChangeState(new DespawnState());
            }
        }

        public void Exit(EntityBase entity) { }
    }
}
