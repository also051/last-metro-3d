# Epic: Post-Processing Manager

> **Layer**: Foundation
> **GDD**: design/gdd/post-processing.md
> **Architecture Module**: Foundation/PostProcessingManager
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories post-processing`

## Overview

实现单全局 Volume + 代码驱动参数的后处理系统。11 个效果通道、max-value 混合、smoothstep 过渡、dirty-flag 优化。崩溃状态作为优先级 100 的特殊覆盖。

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|-----------------|-------------|
| ADR-0008: Post-Processing Blending | 单 Volume + max-value + smoothstep + dirty-flag | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-POST-001 | Single global Volume | ADR-0008 ✅ |
| TR-POST-003 | 11 effect channels | ADR-0008 ✅ |
| TR-POST-009 | <2ms/frame budget | ADR-0008 ✅ |
| TR-POST-016 | Singleton architecture | ADR-0008 ✅ |

## Definition of Done

- PostProcessingManager.cs（单例，源注册，dirty-flag 更新）
- EffectSource.cs（数据类：sourceId, priority, channel intensities）
- PostProcessChannel.cs（11 通道枚举）
- ChannelTransition.cs（per-channel smoothstep 插值状态）
- Collapse shader（自定义 URP Renderer Feature）
- 性能测试：<2.0ms/frame

## Next Step

Run `/create-stories post-processing` to break this epic into implementable stories.
