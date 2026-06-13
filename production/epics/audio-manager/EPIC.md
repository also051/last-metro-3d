# Epic: Audio Manager

> **Layer**: Foundation
> **GDD**: design/gdd/audio-management.md
> **Architecture Module**: Foundation/AudioManager
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories audio-manager`

## Overview

实现 AudioManager 门面，封装 FMOD 运行时。8 总线层次结构、5 全局参数、7 快照、FMOD bank 加载策略。TerrorDirector 直接调用 IAudioManager.SetGlobalParameter（10Hz，不经 EventBus）。

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|-----------------|-------------|
| ADR-0004: FMOD Integration | AudioManager 门面 + 8 总线 + 5 全局参数 + bank 加载 | MEDIUM |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-AUDIO-001 | FMOD bus hierarchy | ADR-0004 ✅ |
| TR-AUDIO-002 | 5 global parameters (TensionLevel, AnomalyIntensity, etc.) | ADR-0004 ✅ |
| TR-AUDIO-003 | Bank loading strategy (essential sync, large async) | ADR-0004 ✅ |
| TR-AUDIO-004 | TerrorDirector direct parameter calls at 10Hz | ADR-0004 ✅ |

## Definition of Done

- AudioManager.cs（IAudioManager 实现）
- FMOD 总线初始化（8 bus hierarchy）
- 全局参数管理（5 参数）
- 快照管理（7 快照）
- Bank 加载策略（essential sync, large async, streaming on-demand）
- 接口定义 IAudioManager
- 集成测试：总线路由、参数设置、bank 加载

## Next Step

Run `/create-stories audio-manager` to break this epic into implementable stories.
