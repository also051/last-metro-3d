// ============================================================================
// IInventoryAdapter.cs — Last Metro Player
// ============================================================================
// Interface for inventory operations.  InventoryManager depends on this
// for item lookup; tests use mocks with in-memory definitions.
// ============================================================================

using System.Collections.Generic;

namespace LastMetro.Player
{
    /// <summary>
    /// Adapter for looking up item definitions.
    /// In production, backed by ScriptableObject database;
    /// in tests, backed by in-memory dictionary.
    /// </summary>
    public interface IItemProvider
    {
        /// <summary>
        /// Get item definition by ID. Returns null if not found.
        /// </summary>
        ItemDefinition GetItem(string itemId);

        /// <summary>
        /// Check if an item ID is valid.
        /// </summary>
        bool HasItem(string itemId);
    }

    /// <summary>
    /// Adapter for item use effects.  Decouples InventoryManager
    /// from specific effect implementations.
    /// </summary>
    public interface IItemUseHandler
    {
        /// <summary>
        /// Execute an item's use effect. Returns true if the item was consumed.
        /// </summary>
        bool ExecuteUse(string effectId, int userActorId);
    }
}
