// ============================================================================
// MockItemProvider.cs — Last Metro Tests
// ============================================================================
// Mock implementations of IItemProvider and IItemUseHandler for tests.
// ============================================================================

using System.Collections.Generic;
using LastMetro.Player;

namespace LastMetro.Tests.EditMode.InventoryTests
{
    /// <summary>
    /// In-memory item provider for testing.
    /// </summary>
    public class MockItemProvider : IItemProvider
    {
        public Dictionary<string, ItemDefinition> Items = new Dictionary<string, ItemDefinition>();

        public ItemDefinition GetItem(string itemId)
        {
            return Items.TryGetValue(itemId, out var def) ? def : null;
        }

        public bool HasItem(string itemId)
        {
            return Items.ContainsKey(itemId);
        }

        /// <summary>
        /// Register a test item with defaults.
        /// </summary>
        public void Register(string id, string name = null, ItemType type = ItemType.Miscellaneous,
            int maxStack = 10, bool usable = false, int maxUses = 1, float cooldown = 0f,
            bool droppable = true, string effectId = null)
        {
            Items[id] = new ItemDefinition
            {
                ItemId = id,
                DisplayName = name ?? id,
                Type = type,
                MaxStackSize = maxStack,
                IsUsable = usable,
                MaxUses = maxUses,
                UseCooldown = cooldown,
                IsDroppable = droppable,
                UseEffectId = effectId
            };
        }

        /// <summary>
        /// Register common test items.
        /// </summary>
        public void RegisterDefaults()
        {
            Register("battery", "Battery", ItemType.Consumable, maxStack: 5, usable: true, maxUses: 1, effectId: "recharge_light");
            Register("medicine", "Medicine", ItemType.Consumable, maxStack: 3, usable: true, maxUses: 1, effectId: "heal");
            Register("keycard_a", "Keycard A", ItemType.Key, maxStack: 1, usable: false);
            Register("flashlight", "Flashlight", ItemType.Tool, maxStack: 1, usable: true, maxUses: -1, cooldown: 0.5f, effectId: "toggle_light");
            Register("note", "Note", ItemType.Quest, maxStack: 1, usable: false, droppable: false);
            Register("coin", "Coin", ItemType.Miscellaneous, maxStack: 99);
        }

        public void Reset()
        {
            Items.Clear();
        }
    }

    /// <summary>
    /// Mock use handler that tracks calls and optionally consumes items.
    /// </summary>
    public class MockItemUseHandler : IItemUseHandler
    {
        public List<(string effectId, int actorId)> Calls = new List<(string, int)>();
        public bool ShouldConsume = false;
        public bool LastResult = true;

        public bool ExecuteUse(string effectId, int userActorId)
        {
            Calls.Add((effectId, userActorId));
            return ShouldConsume;
        }

        public void Reset()
        {
            Calls.Clear();
            ShouldConsume = false;
            LastResult = true;
        }
    }
}
