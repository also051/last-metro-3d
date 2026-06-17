// ============================================================================
// InventoryEvents.cs — Last Metro Player
// ============================================================================
// Inventory event structs for cross-system communication via EventBus.
// ============================================================================

namespace LastMetro.Player
{
    /// <summary>
    /// Published when an item is added to inventory.
    /// </summary>
    public readonly struct ItemAddedEvent
    {
        public readonly string ItemId;
        public readonly int Count;
        public readonly int SlotIndex;

        public ItemAddedEvent(string itemId, int count, int slotIndex)
        {
            ItemId = itemId;
            Count = count;
            SlotIndex = slotIndex;
        }
    }

    /// <summary>
    /// Published when an item is removed from inventory.
    /// </summary>
    public readonly struct ItemRemovedEvent
    {
        public readonly string ItemId;
        public readonly int Count;
        public readonly int SlotIndex;
        public readonly bool WasDropped;

        public ItemRemovedEvent(string itemId, int count, int slotIndex, bool wasDropped)
        {
            ItemId = itemId;
            Count = count;
            SlotIndex = slotIndex;
            WasDropped = wasDropped;
        }
    }

    /// <summary>
    /// Published when an item is used.
    /// </summary>
    public readonly struct ItemUsedEvent
    {
        public readonly string ItemId;
        public readonly int SlotIndex;
        public readonly int UserActorId;
        public readonly bool Success;

        public ItemUsedEvent(string itemId, int slotIndex, int userActorId, bool success)
        {
            ItemId = itemId;
            SlotIndex = slotIndex;
            UserActorId = userActorId;
            Success = success;
        }
    }

    /// <summary>
    /// Published when an item is moved between slots.
    /// </summary>
    public readonly struct ItemMovedEvent
    {
        public readonly string ItemId;
        public readonly int FromSlot;
        public readonly int ToSlot;

        public ItemMovedEvent(string itemId, int fromSlot, int toSlot)
        {
            ItemId = itemId;
            FromSlot = fromSlot;
            ToSlot = toSlot;
        }
    }

    /// <summary>
    /// Published when inventory state changes (bulk update).
    /// </summary>
    public readonly struct InventoryChangedEvent
    {
        public readonly int UsedSlots;
        public readonly int TotalSlots;

        public InventoryChangedEvent(int usedSlots, int totalSlots)
        {
            UsedSlots = usedSlots;
            TotalSlots = totalSlots;
        }
    }
}
