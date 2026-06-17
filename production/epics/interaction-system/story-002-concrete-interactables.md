# INTERACT-002: Concrete Interactables

**Sprint**: 7
**Priority**: Must Have
**Estimate**: 2h
**Status**: Ready

## Goal

实现具体可交互对象：门/开关、物品拾取、NPC 对话触发。

## Context

InteractableBase 提供基类。需要具体实现来覆盖常见游戏交互场景。

## Acceptance Criteria

- [ ] DoorInteractable.cs — 门开关交互
- [ ] PickupInteractable.cs — 物品拾取
- [ ] TriggerInteractable.cs — 触发器（对话、事件）
- [ ] ConcreteInteractableTests.cs — 至少 10 个测试

## Design

```csharp
// 门 — 开/关状态切换
public class DoorInteractable : InteractableBase
{
    public bool IsOpen { get; }
    public void Toggle();
    public override string InteractionPrompt => IsOpen ? "关门" : "开门";
}

// 物品拾取
public class PickupInteractable : InteractableBase
{
    public string ItemId { get; }
    public int Quantity { get; }
    public override string InteractionPrompt => $"拾取 {ItemId}";
    // OnInteract publishes ItemPickedUpEvent
}

// 触发器
public class TriggerInteractable : InteractableBase
{
    public string TriggerId { get; }
    public bool OneShot { get; set; }
    public override string InteractionPrompt => "调查";
    // OnInteract publishes InteractionTriggeredEvent
}
```

## Test Cases

1. Door_Toggle_ChangesState — 切换状态
2. Door_Closed_PromptSaysOpen — 关门时提示"开门"
3. Door_Open_PromptSaysClosed — 开门时提示"关门"
4. Door_Disabled_CannotInteract — 禁用时不可交互
5. Pickup_OnInteract_PublishesEvent — 拾取发布事件
6. Pickup_OnInteract_DisablesAfterPickup — 拾取后禁用
7. Trigger_OnInteract_PublishesEvent — 触发发布事件
8. Trigger_OneShot_DisablesAfterFirst — 一次性触发后禁用
9. Trigger_MultiShot_CanTriggerAgain — 多次触发可重复
10. All_HavePrompts — 所有都有提示文本
