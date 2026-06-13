# Epic: Player Controller

> **Layer**: Core
> **GDD**: design/gdd/player-controller.md
> **Architecture Module**: Core/PlayerController
> **Status**: In Progress — Sprint 2
> **Stories**: 6 stories created, PC-001 through PC-006

## Overview

实现第一人称玩家控制器：CharacterController 移动、视角控制、冲刺/蹲伏状态机、耐力系统、相机平滑。客户端权威位置（responsive controls > anti-cheat in co-op PvE）。

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|-----------------|-------------|
| ADR-0005: Player Movement | CharacterController + 手动重力 + 指数平滑相机 | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-PC-001 | CharacterController vs Rigidbody | ADR-0005 ✅ |
| TR-PC-009 | Camera smoothing math (exponential) | ADR-0005 ✅ |
| TR-PC-018 | Delta time clamping (maxFrameTime) | ADR-0005 ✅ |
| TR-PC-021 | Multiplayer sync (client-authoritative) | ADR-0005 ✅ |

## Definition of Done

- PlayerController.cs（状态机：Idle/Walking/Running/Crouching/Disabled）
- 相机控制（指数平滑, maxPitch 限制）
- 耐力系统（消耗/恢复）
- CharacterController 配置（高度动态调整）
- Physics.IgnoreCollision 与 NavMeshAgent
- 单元测试：状态转换、耐力计算、相机夹紧

## Next Step

Run `/create-stories player-controller` to break this epic into implementable stories.
