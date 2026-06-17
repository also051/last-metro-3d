// ============================================================================
// ItemDefinition.cs — Last Metro Player
// ============================================================================
// Item type definitions and data structures for the inventory system.
// ============================================================================

using System;

namespace LastMetro.Player
{
    /// <summary>
    /// Item categories.
    /// </summary>
    public enum ItemType
    {
        Consumable = 0,  // Medicine, food, batteries
        Tool = 1,        // Flashlight, lockpick, wrench
        Key = 2,         // Keycards, keys
        Quest = 3,       // Story items
        Miscellaneous = 4
    }

    /// <summary>
    /// Item use target.
    /// </summary>
    public enum ItemUseTarget
    {
        Self = 0,      // Affects the user (heal, sanity)
        Nearby = 1,    // Affects nearby area (light, noise)
        Object = 2,    // Used on an object (lockpick, keycard)
        None = 3       // Cannot be used (quest items)
    }

    /// <summary>
    /// Defines an item's static properties (data-driven via ScriptableObject).
    /// </summary>
    [Serializable]
    public class ItemDefinition
    {
        public string ItemId;
        public string DisplayName;
        public string Description;
        public ItemType Type;
        public ItemUseTarget UseTarget;
        public int MaxStackSize = 1;
        public bool IsUsable;
        public bool IsDroppable = true;
        public int MaxUses = 1; // -1 = infinite
        public float UseCooldown;
        public string IconId;
        public string UseEffectId; // Maps to ItemEffect handler
    }

    /// <summary>
    /// Runtime item instance in inventory (stack-aware).
    /// </summary>
    [Serializable]
    public class ItemStack
    {
        public string ItemId;
        public int Count;
        public int RemainingUses; // -1 = infinite

        public ItemStack(string itemId, int count = 1, int maxUses = 1)
        {
            ItemId = itemId;
            Count = count;
            RemainingUses = maxUses;
        }

        /// <summary>
        /// Whether this stack can accept more of the same item.
        /// </summary>
        public bool CanStack => Count < int.MaxValue;

        public override string ToString() => $"{ItemId} x{Count}";
    }

    /// <summary>
    /// Result of an inventory operation.
    /// </summary>
    public enum InventoryResult
    {
        Success,
        Full,
        NotFound,
        InvalidItem,
        NotStackable,
        OnCooldown,
        NoUsesLeft,
        NotDroppable,
        InvalidSlot
    }

    /// <summary>
    /// Inventory slot data (slot index + item stack, may be empty).
    /// </summary>
    [Serializable]
    public class InventorySlot
    {
        public int Index;
        public ItemStack Stack;

        public bool IsEmpty => Stack == null || Stack.Count <= 0;

        public InventorySlot(int index)
        {
            Index = index;
            Stack = null;
        }
    }
}
