# Epic: Inventory System

> **Layer**: Core
> **GDD**: design/gdd/inventory-system.md
> **Architecture Module**: Core/InventorySystem
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories inventory-system`

## Overview

物品背包系统：6 格物品栏、物品存储/使用/丢弃、物品堆叠、物品类型定义（ScriptableObject）。

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|-----------------|-------------|
| — | 无专用 ADR | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-INV-001 | 6-slot inventory grid | — ⚠️ |
| TR-INV-002 | Item stacking (count per slot) | — ⚠️ |
| TR-INV-003 | Item use/drop actions | — ⚠️ |
| TR-INV-004 | Item type ScriptableObject definitions | — ⚠️ |

## Definition of Done

- InventoryManager.cs（背包管理：添加/移除/使用）
- InventorySlot.cs（单格数据）
- ItemData.cs（ScriptableObject 物品定义）
- EventBus 事件（InventorySlotChangedEvent）
- 单元测试：添加/移除/堆叠/溢出

## Next Step

Run `/create-stories inventory-system` to break this epic into implementable stories.
