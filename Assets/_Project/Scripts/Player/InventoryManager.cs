// ============================================================================
// InventoryManager.cs — Last Metro Player
// ============================================================================
// Manages player inventory: fixed slot count, stack-based storage,
// item add/remove/use/move operations.  Uses IItemProvider for data
// lookup and IItemUseHandler for use effects.
//
// Design:
//   - Fixed slots (default 8), each holds one ItemStack
//   - Auto-stacks when adding identical items
//   - Cooldown tracking per item
//   - Injectable time source for testability
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Foundation;

namespace LastMetro.Player
{
    /// <summary>
    /// Manages a fixed-size inventory with stack-based item storage.
    /// </summary>
    public class InventoryManager
    {
        private readonly int _slotCount;
        private readonly IItemProvider _itemProvider;
        private readonly IItemUseHandler _useHandler;
        private readonly InventorySlot[] _slots;
        private readonly Dictionary<string, float> _cooldowns = new Dictionary<string, float>();
        private readonly Func<float> _timeSource;

        public InventoryManager(int slotCount, IItemProvider itemProvider,
            IItemUseHandler useHandler = null, Func<float> timeSource = null)
        {
            if (slotCount <= 0) throw new ArgumentOutOfRangeException(nameof(slotCount));
            _slotCount = slotCount;
            _itemProvider = itemProvider ?? throw new ArgumentNullException(nameof(itemProvider));
            _useHandler = useHandler;
            _timeSource = timeSource ?? (() => UnityEngine.Time.time);

            _slots = new InventorySlot[slotCount];
            for (int i = 0; i < slotCount; i++)
                _slots[i] = new InventorySlot(i);
        }

        // ── Properties ───────────────────────────────────────────────

        public int SlotCount => _slotCount;

        public int UsedSlotCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _slotCount; i++)
                    if (!_slots[i].IsEmpty) count++;
                return count;
            }
        }

        public bool IsFull => UsedSlotCount >= _slotCount;

        // ── Slot access ──────────────────────────────────────────────

        /// <summary>
        /// Get slot by index. Returns null if out of range.
        /// </summary>
        public InventorySlot GetSlot(int index)
        {
            if (index < 0 || index >= _slotCount) return null;
            return _slots[index];
        }

        /// <summary>
        /// Get all slots as read-only list.
        /// </summary>
        public IReadOnlyList<InventorySlot> GetAllSlots()
        {
            return Array.AsReadOnly(_slots);
        }

        // ── Add item ─────────────────────────────────────────────────

        /// <summary>
        /// Add items to inventory. Auto-stacks with existing stacks first.
        /// Returns the result and how many were actually added.
        /// </summary>
        public (InventoryResult result, int added) AddItem(string itemId, int count = 1)
        {
            if (count <= 0) return (InventoryResult.InvalidItem, 0);

            var def = _itemProvider.GetItem(itemId);
            if (def == null) return (InventoryResult.InvalidItem, 0);

            int remaining = count;
            int firstAddedSlot = -1;

            // Phase 1: stack into existing slots
            for (int i = 0; i < _slotCount && remaining > 0; i++)
            {
                if (_slots[i].IsEmpty) continue;
                if (_slots[i].Stack.ItemId != itemId) continue;
                if (_slots[i].Stack.Count >= def.MaxStackSize) continue;

                int canAdd = Math.Min(remaining, def.MaxStackSize - _slots[i].Stack.Count);
                _slots[i].Stack.Count += canAdd;
                remaining -= canAdd;
                if (firstAddedSlot < 0) firstAddedSlot = i;

                EventBus.Publish(new ItemAddedEvent(itemId, canAdd, i));
            }

            // Phase 2: fill empty slots
            for (int i = 0; i < _slotCount && remaining > 0; i++)
            {
                if (!_slots[i].IsEmpty) continue;

                int toAdd = Math.Min(remaining, def.MaxStackSize);
                _slots[i].Stack = new ItemStack(itemId, toAdd, def.MaxUses);
                remaining -= toAdd;
                if (firstAddedSlot < 0) firstAddedSlot = i;

                EventBus.Publish(new ItemAddedEvent(itemId, toAdd, i));
            }

            int totalAdded = count - remaining;
            if (totalAdded > 0)
                EventBus.Publish(new InventoryChangedEvent(UsedSlotCount, _slotCount));

            if (remaining > 0)
                return (InventoryResult.Full, totalAdded);

            return (InventoryResult.Success, totalAdded);
        }

        // ── Remove item ──────────────────────────────────────────────

        /// <summary>
        /// Remove items from inventory by item ID. Removes from earliest slots first.
        /// </summary>
        public (InventoryResult result, int removed) RemoveItem(string itemId, int count = 1,
            bool wasDropped = false)
        {
            if (count <= 0) return (InventoryResult.InvalidItem, 0);

            int remaining = count;

            for (int i = 0; i < _slotCount && remaining > 0; i++)
            {
                if (_slots[i].IsEmpty) continue;
                if (_slots[i].Stack.ItemId != itemId) continue;

                int toRemove = Math.Min(remaining, _slots[i].Stack.Count);
                _slots[i].Stack.Count -= toRemove;
                remaining -= toRemove;

                EventBus.Publish(new ItemRemovedEvent(itemId, toRemove, i, wasDropped));

                if (_slots[i].Stack.Count <= 0)
                    _slots[i].Stack = null;
            }

            int totalRemoved = count - remaining;
            if (totalRemoved > 0)
                EventBus.Publish(new InventoryChangedEvent(UsedSlotCount, _slotCount));

            if (remaining > 0)
                return (InventoryResult.NotFound, totalRemoved);

            return (InventoryResult.Success, totalRemoved);
        }

        /// <summary>
        /// Remove item from a specific slot.
        /// </summary>
        public InventoryResult RemoveFromSlot(int slotIndex, int count = 1, bool wasDropped = false)
        {
            if (slotIndex < 0 || slotIndex >= _slotCount) return InventoryResult.InvalidSlot;
            if (_slots[slotIndex].IsEmpty) return InventoryResult.NotFound;
            if (count <= 0 || count > _slots[slotIndex].Stack.Count) return InventoryResult.InvalidItem;

            string itemId = _slots[slotIndex].Stack.ItemId;
            _slots[slotIndex].Stack.Count -= count;

            EventBus.Publish(new ItemRemovedEvent(itemId, count, slotIndex, wasDropped));

            if (_slots[slotIndex].Stack.Count <= 0)
                _slots[slotIndex].Stack = null;

            EventBus.Publish(new InventoryChangedEvent(UsedSlotCount, _slotCount));
            return InventoryResult.Success;
        }

        // ── Use item ─────────────────────────────────────────────────

        /// <summary>
        /// Use an item from a specific slot. Returns the result.
        /// </summary>
        public InventoryResult UseItem(int slotIndex, int userActorId)
        {
            if (slotIndex < 0 || slotIndex >= _slotCount) return InventoryResult.InvalidSlot;
            if (_slots[slotIndex].IsEmpty) return InventoryResult.NotFound;

            var stack = _slots[slotIndex].Stack;
            var def = _itemProvider.GetItem(stack.ItemId);
            if (def == null) return InventoryResult.InvalidItem;
            if (!def.IsUsable) return InventoryResult.InvalidItem;

            // Check cooldown
            if (def.UseCooldown > 0f)
            {
                if (_cooldowns.TryGetValue(stack.ItemId, out float lastUse))
                {
                    float elapsed = _timeSource() - lastUse;
                    if (elapsed < def.UseCooldown)
                        return InventoryResult.OnCooldown;
                }
            }

            // Check uses remaining
            if (stack.RemainingUses >= 0 && stack.RemainingUses <= 0)
                return InventoryResult.NoUsesLeft;

            // Execute use effect
            bool consumed = false;
            if (_useHandler != null)
                consumed = _useHandler.ExecuteUse(def.UseEffectId, userActorId);

            // Track cooldown
            if (def.UseCooldown > 0f)
                _cooldowns[stack.ItemId] = _timeSource();

            // Consume use
            if (stack.RemainingUses > 0)
            {
                stack.RemainingUses--;
                if (stack.RemainingUses <= 0)
                {
                    stack.Count--;
                    if (stack.Count <= 0)
                        _slots[slotIndex].Stack = null;
                }
            }
            else if (consumed)
            {
                // Infinite uses but effect consumed the item
                stack.Count--;
                if (stack.Count <= 0)
                    _slots[slotIndex].Stack = null;
            }

            EventBus.Publish(new ItemUsedEvent(stack.ItemId, slotIndex, userActorId, true));
            EventBus.Publish(new InventoryChangedEvent(UsedSlotCount, _slotCount));
            return InventoryResult.Success;
        }

        // ── Move item ────────────────────────────────────────────────

        /// <summary>
        /// Move item from one slot to another. Swaps if target is occupied
        /// with a different item.
        /// </summary>
        public InventoryResult MoveItem(int fromSlot, int toSlot)
        {
            if (fromSlot < 0 || fromSlot >= _slotCount) return InventoryResult.InvalidSlot;
            if (toSlot < 0 || toSlot >= _slotCount) return InventoryResult.InvalidSlot;
            if (fromSlot == toSlot) return InventoryResult.Success;

            var from = _slots[fromSlot];
            var to = _slots[toSlot];

            if (from.IsEmpty) return InventoryResult.NotFound;

            // Try stacking
            if (!to.IsEmpty && to.Stack.ItemId == from.Stack.ItemId)
            {
                var def = _itemProvider.GetItem(from.Stack.ItemId);
                int maxStack = def?.MaxStackSize ?? 1;
                int canAdd = Math.Min(from.Stack.Count, maxStack - to.Stack.Count);

                if (canAdd > 0)
                {
                    to.Stack.Count += canAdd;
                    from.Stack.Count -= canAdd;
                    if (from.Stack.Count <= 0)
                        from.Stack = null;
                }

                EventBus.Publish(new ItemMovedEvent(from.Stack?.ItemId ?? to.Stack.ItemId, fromSlot, toSlot));
                return InventoryResult.Success;
            }

            // Swap
            var temp = to.Stack;
            to.Stack = from.Stack;
            from.Stack = temp;

            string movedId = to.Stack.ItemId;
            EventBus.Publish(new ItemMovedEvent(movedId, fromSlot, toSlot));
            return InventoryResult.Success;
        }

        // ── Query ────────────────────────────────────────────────────

        /// <summary>
        /// Count total items of a given ID across all slots.
        /// </summary>
        public int CountItem(string itemId)
        {
            int total = 0;
            for (int i = 0; i < _slotCount; i++)
            {
                if (_slots[i].IsEmpty) continue;
                if (_slots[i].Stack.ItemId == itemId)
                    total += _slots[i].Stack.Count;
            }
            return total;
        }

        /// <summary>
        /// Check if inventory contains at least count of an item.
        /// </summary>
        public bool HasItem(string itemId, int count = 1)
        {
            return CountItem(itemId) >= count;
        }

        /// <summary>
        /// Find first slot index containing the given item, or -1.
        /// </summary>
        public int FindSlot(string itemId)
        {
            for (int i = 0; i < _slotCount; i++)
            {
                if (_slots[i].IsEmpty) continue;
                if (_slots[i].Stack.ItemId == itemId) return i;
            }
            return -1;
        }

        /// <summary>
        /// Get remaining cooldown for an item (0 if not on cooldown).
        /// </summary>
        public float GetCooldown(string itemId)
        {
            if (!_cooldowns.TryGetValue(itemId, out float lastUse)) return 0f;
            var def = _itemProvider.GetItem(itemId);
            if (def == null) return 0f;
            float elapsed = _timeSource() - lastUse;
            return Math.Max(0f, def.UseCooldown - elapsed);
        }

        // ── Bulk operations ──────────────────────────────────────────

        /// <summary>
        /// Clear the entire inventory.
        /// </summary>
        public void Clear()
        {
            for (int i = 0; i < _slotCount; i++)
                _slots[i].Stack = null;
            _cooldowns.Clear();
            EventBus.Publish(new InventoryChangedEvent(0, _slotCount));
        }

        /// <summary>
        /// Restore inventory from saved stacks (e.g., after loading).
        /// </summary>
        public void RestoreFromStacks(List<ItemStack> stacks)
        {
            Clear();
            if (stacks == null) return;

            for (int i = 0; i < Math.Min(stacks.Count, _slotCount); i++)
            {
                if (stacks[i] != null && stacks[i].Count > 0)
                    _slots[i].Stack = stacks[i];
            }

            EventBus.Publish(new InventoryChangedEvent(UsedSlotCount, _slotCount));
        }

        /// <summary>
        /// Export current inventory as a list for saving.
        /// </summary>
        public List<ItemStack> ExportStacks()
        {
            var stacks = new List<ItemStack>(_slotCount);
            for (int i = 0; i < _slotCount; i++)
                stacks.Add(_slots[i].Stack);
            return stacks;
        }
    }
}
