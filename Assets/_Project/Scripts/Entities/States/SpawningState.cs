// ============================================================================
// SpawningState.cs — Last Metro Entities
// ============================================================================
// Entity is spawning. Plays spawn animation, then transitions to Idle.
// ============================================================================

using LastMetro.Events;

using LastMetro.Events;

namespace LastMetro.Entities.States
{
    public class SpawningState : IEntityState
    {
        public EntityState StateId => EntityState.Spawning;

        private float _spawnTimer;

        public void Enter(EntityBase entity)
        {
            _spawnTimer = 1.0f; // Spawn animation duration
        }

        public void Update(EntityBase entity, float deltaTime)
        {
            _spawnTimer -= deltaTime;
            if (_spawnTimer <= 0)
            {
                entity.ChangeState(new IdleState());
            }
        }

        public void Exit(EntityBase entity) { }
    }
}
