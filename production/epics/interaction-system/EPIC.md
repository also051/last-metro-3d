# Epic: Interaction System

> **Layer**: Core
> **GDD**: design/gdd/interaction-system.md
> **Architecture Module**: Core/InteractionSystem
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories interaction-system`

## Overview

玩家与世界的交互系统：射线检测 + 交互范围 + IInteractable 接口。支持物品拾取、门开启、NPC 对话、谜题触发。

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|-----------------|-------------|
| — | 无专用 ADR | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-INT-001 | Raycast-based interaction detection | — ⚠️ |
| TR-INT-002 | IInteractable interface | — ⚠️ |
| TR-INT-003 | Interaction range configuration | — ⚠️ |
| TR-INT-004 | Hold-to-interact for some interactions | — ⚠️ |

## Definition Of Done

- InteractionSystem.cs（射线检测 + 范围检查）
- IInteractable.cs（接口定义）
- InteractPrompt（UI 提示组件）
- 支持 Click 和 Hold 两种交互模式
- 单元测试：交互检测、范围验证

## Next Step

Run `/create-stories interaction-system` to break this epic into implementable stories.
