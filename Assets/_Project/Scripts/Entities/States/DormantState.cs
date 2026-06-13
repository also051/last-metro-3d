// ============================================================================
// DormantState.cs — Last Metro Entities
// ============================================================================
// Entity is inactive. Waiting for activation signal.
// ============================================================================

using LastMetro.Events;

using LastMetro.Events;

namespace LastMetro.Entities.States
{
    public class DormantState : IEntityState
    {
        public EntityState StateId => EntityState.Dormant;

        public void Enter(EntityBase entity) { }

        public void Update(EntityBase entity, float deltaTime) { }

        public void Exit(EntityBase entity) { }
    }
}
