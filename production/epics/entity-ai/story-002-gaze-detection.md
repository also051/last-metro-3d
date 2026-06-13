# Story 002: Gaze Detection

> **Epic**: Entity AI
> **Status**: Complete
> **Layer**: Core
> **Type**: Feature
> **Estimate**: 2h

## Acceptance Criteria

- [x] `Entities/GazeDetection.cs` 存在
- [x] 三层过滤：距离 → FOV 锥体 → 射线遮挡
- [x] 可配置 FOV（默认60°）、最大距离（30m）
- [x] 蹲伏 FOV 缩小（40°）
- [x] 纯 C# 逻辑，不依赖 Unity 物理
- [x] `EditMode/GazeDetectionTests.cs` 存在且测试通过

## Implementation Notes

| 文件 | 说明 |
|------|------|
| `Entities/GazeDetection.cs` | 静态类：IsLookingAt, GetCosHalfFOV, IsInFOVCone |
| `Entities/GazeDetectionTests.cs` | 13个测试 |

设计：使用 RaycastProvider 委托实现可测试的遮挡检测。
