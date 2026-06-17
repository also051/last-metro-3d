// ============================================================================
// InventoryManagerTests.cs — Last Metro Tests
// ============================================================================
// Tests for InventoryManager: add/remove/use/move/stack/restore/export.
// ============================================================================

using System;
using NUnit.Framework;
using LastMetro.Player;
using System.Collections.Generic;

namespace LastMetro.Tests.EditMode.InventoryTests
{
    [TestFixture]
    public class InventoryManagerTests
    {
        private MockItemProvider _provider;
        private MockItemUseHandler _useHandler;
        private float _mockTime;
        private InventoryManager _inv;

        [SetUp]
        public void SetUp()
        {
            _provider = new MockItemProvider();
            _provider.RegisterDefaults();
            _useHandler = new MockItemUseHandler();
            _mockTime = 100f;
            _inv = new InventoryManager(8, _provider, _useHandler, () => _mockTime);
        }

        // ── Initial state ────────────────────────────────────────────

        [Test]
        public void Initial_SlotCount()
        {
            Assert.AreEqual(8, _inv.SlotCount);
        }

        [Test]
        public void Initial_UsedSlots_IsZero()
        {
            Assert.AreEqual(0, _inv.UsedSlotCount);
        }

        [Test]
        public void Initial_IsFull_False()
        {
            Assert.IsFalse(_inv.IsFull);
        }

        [Test]
        public void Constructor_ZeroSlots_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new InventoryManager(0, _provider));
        }

        [Test]
        public void Constructor_NullProvider_Throws()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new InventoryManager(8, null));
        }

        // ── Add item ─────────────────────────────────────────────────

        [Test]
        public void AddItem_SingleItem_Success()
        {
            var (result, added) = _inv.AddItem("battery");
            Assert.AreEqual(InventoryResult.Success, result);
            Assert.AreEqual(1, added);
            Assert.AreEqual(1, _inv.UsedSlotCount);
        }

        [Test]
        public void AddItem_MultipleItems_StacksInOneSlot()
        {
            _inv.AddItem("battery", 3);
            Assert.AreEqual(1, _inv.UsedSlotCount);
            Assert.AreEqual(3, _inv.GetSlot(0).Stack.Count);
        }

        [Test]
        public void AddItem_ExceedsMaxStack_SpillsToNextSlot()
        {
            // Battery max stack = 5
            _inv.AddItem("battery", 7);
            Assert.AreEqual(2, _inv.UsedSlotCount);
            Assert.AreEqual(5, _inv.GetSlot(0).Stack.Count);
            Assert.AreEqual(2, _inv.GetSlot(1).Stack.Count);
        }

        [Test]
        public void AddItem_StacksIntoExistingSlot()
        {
            _inv.AddItem("battery", 3);
            _inv.AddItem("battery", 2);
            Assert.AreEqual(1, _inv.UsedSlotCount);
            Assert.AreEqual(5, _inv.GetSlot(0).Stack.Count);
        }

        [Test]
        public void AddItem_InvalidItem_ReturnsInvalid()
        {
            var (result, added) = _inv.AddItem("nonexistent");
            Assert.AreEqual(InventoryResult.InvalidItem, result);
            Assert.AreEqual(0, added);
        }

        [Test]
        public void AddItem_ZeroCount_ReturnsInvalid()
        {
            var (result, _) = _inv.AddItem("battery", 0);
            Assert.AreEqual(InventoryResult.InvalidItem, result);
        }

        [Test]
        public void AddItem_FullInventory_ReturnsFull()
        {
            // Fill all 8 slots with different quest items (stack=1)
            _provider.Register("q1", type: ItemType.Quest, maxStack: 1);
            _provider.Register("q2", type: ItemType.Quest, maxStack: 1);
            _provider.Register("q3", type: ItemType.Quest, maxStack: 1);
            _provider.Register("q4", type: ItemType.Quest, maxStack: 1);
            _provider.Register("q5", type: ItemType.Quest, maxStack: 1);
            _provider.Register("q6", type: ItemType.Quest, maxStack: 1);
            _provider.Register("q7", type: ItemType.Quest, maxStack: 1);
            _provider.Register("q8", type: ItemType.Quest, maxStack: 1);

            for (int i = 1; i <= 8; i++)
                _inv.AddItem($"q{i}");

            Assert.IsTrue(_inv.IsFull);
            var (result, _) = _inv.AddItem("battery");
            Assert.AreEqual(InventoryResult.Full, result);
        }

        [Test]
        public void AddItem_FullPartialAdd_ReturnsPartialCount()
        {
            // Fill 7 slots, leave 1 empty
            for (int i = 1; i <= 7; i++)
            {
                _provider.Register($"q{i}", type: ItemType.Quest, maxStack: 1);
                _inv.AddItem($"q{i}");
            }

            // Battery max stack = 5, only 1 slot left → can add 5
            var (result, added) = _inv.AddItem("battery", 10);
            Assert.AreEqual(InventoryResult.Full, result);
            Assert.AreEqual(5, added);
        }

        // ── Remove item ──────────────────────────────────────────────

        [Test]
        public void RemoveItem_ExistingItem_Success()
        {
            _inv.AddItem("battery", 3);
            var (result, removed) = _inv.RemoveItem("battery", 2);
            Assert.AreEqual(InventoryResult.Success, result);
            Assert.AreEqual(2, removed);
            Assert.AreEqual(1, _inv.CountItem("battery"));
        }

        [Test]
        public void RemoveItem_RemovesEntireStack_ClearsSlot()
        {
            _inv.AddItem("battery", 3);
            _inv.RemoveItem("battery", 3);
            Assert.AreEqual(0, _inv.UsedSlotCount);
        }

        [Test]
        public void RemoveItem_AcrossMultipleSlots()
        {
            // Battery max stack = 5
            _inv.AddItem("battery", 7); // fills slot0=5, slot1=2
            var (result, removed) = _inv.RemoveItem("battery", 6);
            Assert.AreEqual(InventoryResult.Success, result);
            Assert.AreEqual(6, removed);
            Assert.AreEqual(1, _inv.CountItem("battery"));
        }

        [Test]
        public void RemoveItem_NotFound_ReturnsNotFound()
        {
            var (result, removed) = _inv.RemoveItem("battery");
            Assert.AreEqual(InventoryResult.NotFound, result);
            Assert.AreEqual(0, removed);
        }

        [Test]
        public void RemoveItem_PartialNotFound_ReturnsPartial()
        {
            _inv.AddItem("battery", 2);
            var (result, removed) = _inv.RemoveItem("battery", 5);
            Assert.AreEqual(InventoryResult.NotFound, result);
            Assert.AreEqual(2, removed);
        }

        [Test]
        public void RemoveFromSlot_Success()
        {
            _inv.AddItem("battery", 3);
            var result = _inv.RemoveFromSlot(0, 2);
            Assert.AreEqual(InventoryResult.Success, result);
            Assert.AreEqual(1, _inv.GetSlot(0).Stack.Count);
        }

        [Test]
        public void RemoveFromSlot_EntireStack()
        {
            _inv.AddItem("battery", 1);
            _inv.RemoveFromSlot(0, 1);
            Assert.IsTrue(_inv.GetSlot(0).IsEmpty);
        }

        [Test]
        public void RemoveFromSlot_InvalidSlot()
        {
            Assert.AreEqual(InventoryResult.InvalidSlot, _inv.RemoveFromSlot(-1));
            Assert.AreEqual(InventoryResult.InvalidSlot, _inv.RemoveFromSlot(8));
        }

        [Test]
        public void RemoveFromSlot_EmptySlot()
        {
            Assert.AreEqual(InventoryResult.NotFound, _inv.RemoveFromSlot(0));
        }

        [Test]
        public void RemoveFromSlot_InvalidCount()
        {
            _inv.AddItem("battery", 2);
            Assert.AreEqual(InventoryResult.InvalidItem, _inv.RemoveFromSlot(0, 0));
            Assert.AreEqual(InventoryResult.InvalidItem, _inv.RemoveFromSlot(0, 5));
        }

        // ── Use item ─────────────────────────────────────────────────

        [Test]
        public void UseItem_Success()
        {
            _inv.AddItem("battery");
            var result = _inv.UseItem(0, 1);
            Assert.AreEqual(InventoryResult.Success, result);
            Assert.AreEqual(1, _useHandler.Calls.Count);
            Assert.AreEqual("recharge_light", _useHandler.Calls[0].effectId);
        }

        [Test]
        public void UseItem_ConsumesOnUse()
        {
            _inv.AddItem("battery");
            _inv.UseItem(0, 1);
            Assert.IsTrue(_inv.GetSlot(0).IsEmpty);
        }

        [Test]
        public void UseItem_InfiniteUses_NotConsumed()
        {
            // Flashlight has maxUses=-1 (infinite)
            _inv.AddItem("flashlight");
            _inv.UseItem(0, 1);
            Assert.IsFalse(_inv.GetSlot(0).IsEmpty);
            Assert.AreEqual("flashlight", _inv.GetSlot(0).Stack.ItemId);
        }

        [Test]
        public void UseItem_Cooldown_PreventsUse()
        {
            // Flashlight cooldown = 0.5s
            _inv.AddItem("flashlight");
            _inv.UseItem(0, 1);
            var result = _inv.UseItem(0, 1);
            Assert.AreEqual(InventoryResult.OnCooldown, result);
        }

        [Test]
        public void UseItem_CooldownExpires_AllowsUse()
        {
            _inv.AddItem("flashlight");
            _inv.UseItem(0, 1);
            _mockTime += 0.6f;
            var result = _inv.UseItem(0, 1);
            Assert.AreEqual(InventoryResult.Success, result);
        }

        [Test]
        public void UseItem_EmptySlot_ReturnsNotFound()
        {
            Assert.AreEqual(InventoryResult.NotFound, _inv.UseItem(0, 1));
        }

        [Test]
        public void UseItem_InvalidSlot()
        {
            Assert.AreEqual(InventoryResult.InvalidSlot, _inv.UseItem(-1, 1));
            Assert.AreEqual(InventoryResult.InvalidSlot, _inv.UseItem(8, 1));
        }

        [Test]
        public void UseItem_NotUsable_ReturnsInvalid()
        {
            _inv.AddItem("keycard_a");
            Assert.AreEqual(InventoryResult.InvalidItem, _inv.UseItem(0, 1));
        }

        [Test]
        public void UseItem_MultipleUses_CountsDown()
        {
            // Register item with 3 uses
            _provider.Register("multitool", usable: true, maxUses: 3, maxStack: 1, effectId: "use_tool");
            _inv.AddItem("multitool");

            _inv.UseItem(0, 1);
            Assert.AreEqual(2, _inv.GetSlot(0).Stack.RemainingUses);

            _inv.UseItem(0, 1);
            Assert.AreEqual(1, _inv.GetSlot(0).Stack.RemainingUses);

            _inv.UseItem(0, 1);
            // All uses consumed → slot cleared
            Assert.IsTrue(_inv.GetSlot(0).IsEmpty);
        }

        [Test]
        public void UseItem_NoHandler_DoesNotCrash()
        {
            var inv = new InventoryManager(8, _provider, timeSource: () => _mockTime);
            inv.AddItem("battery");
            var result = inv.UseItem(0, 1);
            Assert.AreEqual(InventoryResult.Success, result);
        }

        // ── Move item ────────────────────────────────────────────────

        [Test]
        public void MoveItem_Swap()
        {
            _inv.AddItem("battery");
            _inv.AddItem("medicine");

            _inv.MoveItem(0, 1);

            Assert.AreEqual("medicine", _inv.GetSlot(0).Stack.ItemId);
            Assert.AreEqual("battery", _inv.GetSlot(1).Stack.ItemId);
        }

        [Test]
        public void MoveItem_Stack()
        {
            _inv.AddItem("battery", 2);
            _inv.AddItem("battery", 1);

            // Slot0=2, Slot1=1. Move slot1→slot0
            _inv.MoveItem(1, 0);

            Assert.AreEqual(3, _inv.GetSlot(0).Stack.Count);
            Assert.IsTrue(_inv.GetSlot(1).IsEmpty);
        }

        [Test]
        public void MoveItem_PartialStack()
        {
            // Battery max stack=5
            _inv.AddItem("battery", 3);
            _inv.AddItem("battery", 3); // slot0=3, slot1=3

            _inv.MoveItem(1, 0); // slot0 can take 2 more (max=5)

            Assert.AreEqual(5, _inv.GetSlot(0).Stack.Count);
            Assert.AreEqual(1, _inv.GetSlot(1).Stack.Count);
        }

        [Test]
        public void MoveItem_EmptySource_ReturnsNotFound()
        {
            Assert.AreEqual(InventoryResult.NotFound, _inv.MoveItem(0, 1));
        }

        [Test]
        public void MoveItem_InvalidSlot()
        {
            Assert.AreEqual(InventoryResult.InvalidSlot, _inv.MoveItem(-1, 0));
            Assert.AreEqual(InventoryResult.InvalidSlot, _inv.MoveItem(0, 9));
        }

        [Test]
        public void MoveItem_SameSlot_Success()
        {
            _inv.AddItem("battery");
            Assert.AreEqual(InventoryResult.Success, _inv.MoveItem(0, 0));
        }

        // ── Query ────────────────────────────────────────────────────

        [Test]
        public void CountItem_ReturnsTotalAcrossSlots()
        {
            _inv.AddItem("battery", 3);
            _inv.AddItem("battery", 4); // stacks, 1 slot
            Assert.AreEqual(7, _inv.CountItem("battery"));
        }

        [Test]
        public void CountItem_NoneFound_ReturnsZero()
        {
            Assert.AreEqual(0, _inv.CountItem("battery"));
        }

        [Test]
        public void HasItem_True()
        {
            _inv.AddItem("battery", 3);
            Assert.IsTrue(_inv.HasItem("battery", 2));
            Assert.IsTrue(_inv.HasItem("battery", 3));
            Assert.IsFalse(_inv.HasItem("battery", 4));
        }

        [Test]
        public void FindSlot_ReturnsFirstSlot()
        {
            _inv.AddItem("medicine");
            _inv.AddItem("battery");
            Assert.AreEqual(0, _inv.FindSlot("medicine"));
            Assert.AreEqual(1, _inv.FindSlot("battery"));
            Assert.AreEqual(-1, _inv.FindSlot("keycard_a"));
        }

        [Test]
        public void GetCooldown_ReturnsRemainingTime()
        {
            _inv.AddItem("flashlight");
            _inv.UseItem(0, 1);
            float cd = _inv.GetCooldown("flashlight");
            Assert.Greater(cd, 0f);
            Assert.LessOrEqual(cd, 0.5f);
        }

        [Test]
        public void GetCooldown_NoCooldown_ReturnsZero()
        {
            _inv.AddItem("battery");
            Assert.AreEqual(0f, _inv.GetCooldown("battery"));
        }

        // ── Bulk operations ──────────────────────────────────────────

        [Test]
        public void Clear_EmptiesAllSlots()
        {
            _inv.AddItem("battery", 5);
            _inv.AddItem("medicine", 2);
            _inv.Clear();

            Assert.AreEqual(0, _inv.UsedSlotCount);
        }

        [Test]
        public void RestoreFromStacks_RestoresInventory()
        {
            var stacks = new List<ItemStack>
            {
                new ItemStack("battery", 3),
                new ItemStack("medicine", 1),
                null,
                new ItemStack("flashlight", 1)
            };

            _inv.RestoreFromStacks(stacks);

            Assert.AreEqual(3, _inv.UsedSlotCount);
            Assert.AreEqual(3, _inv.GetSlot(0).Stack.Count);
            Assert.AreEqual("medicine", _inv.GetSlot(1).Stack.ItemId);
            Assert.IsTrue(_inv.GetSlot(2).IsEmpty);
            Assert.AreEqual("flashlight", _inv.GetSlot(3).Stack.ItemId);
        }

        [Test]
        public void RestoreFromStacks_ClearsExisting()
        {
            _inv.AddItem("battery", 5);
            _inv.RestoreFromStacks(new List<ItemStack> { new ItemStack("coin", 1) });

            Assert.AreEqual(1, _inv.UsedSlotCount);
            Assert.AreEqual("coin", _inv.GetSlot(0).Stack.ItemId);
        }

        [Test]
        public void RestoreFromStacks_NullList_ClearsAll()
        {
            _inv.AddItem("battery");
            _inv.RestoreFromStacks(null);
            Assert.AreEqual(0, _inv.UsedSlotCount);
        }

        [Test]
        public void ExportStacks_PreservesState()
        {
            _inv.AddItem("battery", 3);
            _inv.AddItem("medicine", 1);

            var exported = _inv.ExportStacks();

            Assert.AreEqual(8, exported.Count);
            Assert.AreEqual(3, exported[0].Count);
            Assert.AreEqual("medicine", exported[1].ItemId);
            Assert.IsNull(exported[2]);
        }

        [Test]
        public void ExportRestore_Roundtrip()
        {
            _inv.AddItem("battery", 3);
            _inv.AddItem("medicine", 2);
            _inv.AddItem("flashlight");

            var exported = _inv.ExportStacks();
            var inv2 = new InventoryManager(8, _provider, _useHandler, () => _mockTime);
            inv2.RestoreFromStacks(exported);

            Assert.AreEqual(3, inv2.UsedSlotCount);
            Assert.AreEqual(3, inv2.CountItem("battery"));
            Assert.AreEqual(2, inv2.CountItem("medicine"));
            Assert.AreEqual(1, inv2.CountItem("flashlight"));
        }
    }
}
