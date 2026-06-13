# Story 004: Watcher AI

> **Epic**: Entity AI
> **Status**: Complete
> **Layer**: Core
> **Type**: Feature
> **Estimate**: 3h

## Acceptance Criteria

- [x] `Entities/WatcherAI.cs` 存在
- [x] 继承 EntityBase
- [x] 目标选择：最近玩家，2秒重评估
- [x] 攻击检测：距离≤1.5m + Hunting 状态
- [x] 生成点选择：过滤距离、可见性、最远回退
- [x] NavMesh 集成（INavigationAdapter 可测试）
- [x] 异常强度速度缩放
- [x] `EditMode/WatcherAITests.cs` 存在且测试通过

## Implementation Notes

| 文件 | 说明 |
|------|------|
| `Entities/WatcherAI.cs` | Watcher AI（~250行） |
| `Entities/INavigationAdapter.cs` | NavMesh 抽象接口 |
| `Tests/EditMode/WatcherAITests.cs` | 10个测试 |
