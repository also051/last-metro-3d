# Story 006: Entity AI Tests

> **Epic**: Entity AI
> **Status**: Complete
> **Layer**: Core
> **Type**: Integration
> **Estimate**: 1h

## Implementation Notes

测试分布在4个文件中，共62个测试：

| 文件 | 测试数 | 覆盖范围 |
|------|--------|----------|
| `EntityConfigTests.cs` | 22 | 默认值、速度缩放、FOV、事件构造、枚举 |
| `GazeDetectionTests.cs` | 13 | 距离、FOV、遮挡、蹲伏、边界情况 |
| `EntityStateMachineTests.cs` | 17 | 状态转换、Enter/Exit、EventBus、生命周期 |
| `WatcherAITests.cs` | 10 | 目标选择、攻击检测、生成点、强度缩放 |
