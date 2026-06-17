# STATION-004: StationRuntime Multi-Floor Wiring

**Sprint**: 6
**Priority**: Must Have
**Estimate**: 2h
**Status**: Ready

## Goal

更新 StationRuntime 使其使用 FloorGenerator 生成多楼层布局，并集成 StationValidator 验证生成结果。

## Context

StationRuntime 目前使用单楼层 StationGenerator。需要切换到 FloorGenerator，并在生成后自动验证布局。

## Acceptance Criteria

- [ ] StationRuntime 使用 FloorGenerator 生成多楼层布局
- [ ] 生成后自动调用 StationValidator 验证
- [ ] 验证失败时回退或重试
- [ ] 支持单楼层向后兼容
- [ ] 所有现有 StationRuntimeTests 通过
- [ ] 新增多楼层运行时测试

## Design

```csharp
namespace LastMetro.Core
{
    public class StationRuntime
    {
        // 新增：多楼层生成
        public void InitializeMultiFloor(FloorGenerationConfig config, RoomTemplateRegistry registry)
        {
            var generator = new FloorGenerator(registry);
            var layout = generator.Generate(config);
            var validator = new StationValidator();
            var result = validator.Validate(layout);

            if (!result.IsValid)
                throw new System.InvalidOperationException(
                    $"生成的布局无效: {string.Join("; ", result.Issues)}");

            _multiFloorLayout = layout;
            _currentFloor = 0;

            // 通过适配器初始化子系统
            var stationLayout = MultiFloorAdapter.ToStationLayout(layout);
            Initialize(stationLayout); // 复用现有初始化逻辑
        }

        // 新增：楼层切换
        public void MoveToFloor(int floorIndex) { ... }

        // 新增：获取当前楼层
        public int CurrentFloor { get; }

        // 新增：获取多楼层布局
        public MultiFloorLayout MultiFloorLayout { get; }
    }
}
```

## Test Cases

1. InitializeMultiFloor_ValidConfig_CreatesLayout — 有效配置创建布局
2. InitializeMultiFloor_InvalidConfig_ThrowsOnValidation — 无效配置验证失败
3. InitializeMultiFloor_AllSystemsInitialized — 所有子系统初始化
4. MoveToFloor_ValidFloor_ChangesCurrentFloor — 楼层切换正确
5. MoveToFloor_InvalidFloor_Throws — 无效楼层抛异常
6. InitializeMultiFloor_PreservesDeterminism — 保留确定性（同种子同结果）
7. Initialize_BackwardCompatible_StillWorks — 单楼层初始化仍可用
8. InitializeMultiFloor_AnomalySystemPopulated — 异常系统已填充
9. InitializeMultiFloor_RuleSystemActivated — 规则系统已激活

## Technical Notes

- StationRuntime 在 LastMetro.Core 程序集
- 需要添加对 LastMetro.Station 的 asmdef 引用（如果还没有）
- 保持 `Initialize(StationConfig)` 方法不变，向后兼容
- StationValidator 验证失败应该在开发阶段暴露问题，生产环境可配置重试
