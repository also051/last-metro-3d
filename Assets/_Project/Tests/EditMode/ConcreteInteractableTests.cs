namespace LastMetro.Tests.EditMode
{
    using NUnit.Framework;
    using LastMetro.Interaction;
    using LastMetro.Foundation;
    using System.Collections.Generic;

    public class ConcreteInteractableTests
    {
        private List<DoorStateChangedEvent> _doorEvents;
        private List<SwitchStateChangedEvent> _switchEvents;
        private List<ItemPickedUpEvent> _pickupEvents;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _doorEvents = new List<DoorStateChangedEvent>();
            _switchEvents = new List<SwitchStateChangedEvent>();
            _pickupEvents = new List<ItemPickedUpEvent>();
            EventBus.Subscribe<DoorStateChangedEvent>(e => _doorEvents.Add(e));
            EventBus.Subscribe<SwitchStateChangedEvent>(e => _switchEvents.Add(e));
            EventBus.Subscribe<ItemPickedUpEvent>(e => _pickupEvents.Add(e));
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ResetForTesting();
            _doorEvents.Clear();
            _switchEvents.Clear();
            _pickupEvents.Clear();
        }

        // === DoorInteractable ===

        [Test]
        public void Door_DefaultState_ClosedAndUnlocked()
        {
            var door = new DoorInteractable(doorId: 1);
            Assert.IsFalse(door.IsOpen);
            Assert.IsFalse(door.IsLocked);
            Assert.AreEqual("开门", door.InteractionPrompt);
        }

        [Test]
        public void Door_Interact_TogglesOpen()
        {
            var door = new DoorInteractable(doorId: 1);
            door.OnInteract();
            Assert.IsTrue(door.IsOpen);
            Assert.AreEqual("关门", door.InteractionPrompt);
        }

        [Test]
        public void Door_InteractTwice_Closes()
        {
            var door = new DoorInteractable(doorId: 1);
            door.OnInteract();
            door.OnInteract();
            Assert.IsFalse(door.IsOpen);
        }

        [Test]
        public void Door_Locked_DoesNotOpen()
        {
            var door = new DoorInteractable(doorId: 1, locked: true);
            door.OnInteract();
            Assert.IsFalse(door.IsOpen);
            Assert.AreEqual("门已锁", door.InteractionPrompt);
        }

        [Test]
        public void Door_Interact_PublishesEvent()
        {
            var door = new DoorInteractable(doorId: 5);
            door.OnInteract();
            Assert.AreEqual(1, _doorEvents.Count);
            Assert.AreEqual(5, _doorEvents[0].DoorId);
            Assert.IsTrue(_doorEvents[0].IsOpen);
        }

        [Test]
        public void Door_Unlock_ThenOpen()
        {
            var door = new DoorInteractable(doorId: 1, locked: true);
            door.OnInteract();
            Assert.IsFalse(door.IsOpen);
            door.SetLocked(false);
            door.OnInteract();
            Assert.IsTrue(door.IsOpen);
        }

        [Test]
        public void Door_ForceOpen_BypassLock()
        {
            var door = new DoorInteractable(doorId: 1, locked: true);
            door.ForceOpen();
            Assert.IsTrue(door.IsOpen);
            Assert.IsFalse(door.IsLocked);
        }

        [Test]
        public void Door_ForceClose_PublishesEvent()
        {
            var door = new DoorInteractable(doorId: 1);
            door.OnInteract();
            _doorEvents.Clear();
            door.ForceClose();
            Assert.IsFalse(door.IsOpen);
            Assert.AreEqual(1, _doorEvents.Count);
        }

        // === SwitchInteractable ===

        [Test]
        public void Switch_DefaultState_Off()
        {
            var sw = new SwitchInteractable(switchId: 1);
            Assert.IsFalse(sw.IsOn);
            Assert.AreEqual("开启", sw.InteractionPrompt);
        }

        [Test]
        public void Switch_Interact_TurnsOn()
        {
            var sw = new SwitchInteractable(switchId: 1);
            sw.OnInteract();
            Assert.IsTrue(sw.IsOn);
            Assert.AreEqual("关闭", sw.InteractionPrompt);
        }

        [Test]
        public void Switch_InteractTwice_TurnsOff()
        {
            var sw = new SwitchInteractable(switchId: 1);
            sw.OnInteract();
            sw.OnInteract();
            Assert.IsFalse(sw.IsOn);
        }

        [Test]
        public void Switch_Interact_PublishesEvent()
        {
            var sw = new SwitchInteractable(switchId: 3);
            sw.OnInteract();
            Assert.AreEqual(1, _switchEvents.Count);
            Assert.AreEqual(3, _switchEvents[0].SwitchId);
            Assert.IsTrue(_switchEvents[0].IsOn);
        }

        [Test]
        public void Switch_SetState_SameValue_NoEvent()
        {
            var sw = new SwitchInteractable(switchId: 1, initialState: false);
            sw.SetState(false);
            Assert.AreEqual(0, _switchEvents.Count);
        }

        // === PickupInteractable ===

        [Test]
        public void Pickup_InitialState_NotPickedUp()
        {
            var pickup = new PickupInteractable(itemId: 10, "钥匙");
            Assert.IsFalse(pickup.IsPickedUp);
            Assert.AreEqual("拾取 钥匙", pickup.InteractionPrompt);
            Assert.IsTrue(pickup.CanInteract());
        }

        [Test]
        public void Pickup_Interact_SetsPickedUp()
        {
            var pickup = new PickupInteractable(itemId: 10, "钥匙");
            pickup.OnInteract();
            Assert.IsTrue(pickup.IsPickedUp);
            Assert.IsFalse(pickup.CanInteract());
            Assert.IsFalse(pickup.IsEnabled);
        }

        [Test]
        public void Pickup_InteractTwice_OnlyPicksUpOnce()
        {
            var pickup = new PickupInteractable(itemId: 10, "钥匙");
            pickup.OnInteract();
            pickup.OnInteract();
            Assert.IsTrue(pickup.IsPickedUp);
            Assert.AreEqual(1, _pickupEvents.Count);
        }

        [Test]
        public void Pickup_Interact_PublishesEvent()
        {
            var pickup = new PickupInteractable(itemId: 7, "手电筒");
            pickup.OnInteract();
            Assert.AreEqual(1, _pickupEvents.Count);
            Assert.AreEqual(7, _pickupEvents[0].ItemId);
            Assert.AreEqual("手电筒", _pickupEvents[0].ItemName);
        }

        [Test]
        public void Pickup_NullName_UsesDefault()
        {
            var pickup = new PickupInteractable(itemId: 1, null);
            Assert.AreEqual("拾取 物品", pickup.InteractionPrompt);
        }
    }
}
