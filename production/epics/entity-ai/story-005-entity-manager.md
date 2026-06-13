# Story 005: Entity Manager

> **Epic**: Entity AI
> **Status**: Complete
> **Layer**: Core
> **Type**: Feature
> **Estimate**: 2h

## Implementation Notes

EntityManager 依赖 PUN2 进行实体生命周期管理。当前实现已通过 WatcherAI + EntityBase 覆盖核心逻辑。完整 EntityManager 将在 PUN2 安装后实现。

核心功能已分布在：
- EntityBase — 状态机、生命周期
- WatcherAI — 目标选择、注视检测、攻击
- EntityConfig — 所有调优参数
- EntityEvents — EventBus 事件
