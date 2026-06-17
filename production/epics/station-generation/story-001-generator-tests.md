# STATION-001: FloorGenerator + RoomTemplateRegistry Tests

**Sprint**: 6
**Priority**: Must Have
**Estimate**: 2h
**Status**: Ready

## Goal

为 FloorGenerator 和 RoomTemplateRegistry 编写全面的单元测试，确保多楼层生成逻辑正确。

## Context

FloorGenerator 和 RoomTemplateRegistry 是多楼层站点生成的核心，但目前没有测试覆盖。StationValidator 有测试但仅通过 GenerateValidLayout 间接测试。需要直接测试生成器的各种场景。

## Acceptance Criteria

- [ ] FloorGeneratorTests.cs — 至少 15 个测试
- [ ] RoomTemplateRegistryTests.cs — 至少 10 个测试
- [ ] StationValidatorTests 已有 15 个测试（保持通过）

## Test Cases — FloorGenerator

1. Generate_DefaultConfig_ReturnsLayout — 默认配置生成有效布局
2. Generate_Deterministic_SameSeedProducesSameResult — 相同种子产生相同结果
3. Generate_DifferentSeeds_ProduceDifferentResults — 不同种子产生不同结果
4. Generate_CorrectFloorCount — 楼层数量正确
5. Generate_EachFloorHasRooms — 每层都有房间
6. Generate_EachFloorHasEntranceAndExit — 每层有入口和出口
7. Generate_RoomsConnectedWithinFloor — 同层房间连通
8. Generate_FloorsConnectedByStairwell — 跨楼层楼梯连接存在
9. Generate_GlobalStartAndExitSet — 全局入口和出口已设置
10. Generate_RoomCountWithinConfig — 房间数在配置范围内
11. Generate_NoOverlappingRooms — 无房间重叠
12. Generate_ShopAndSafeRoomPlaced — 商店和安全房已放置（配置启用时）
13. Generate_AnomalyChancesSet — 异常概率已设置
14. Generate_SafeZoneRoomsHaveZeroAnomaly — 安全区房间异常概率为0
15. Generate_SmallGrid_StillProducesValidLayout — 小网格仍能生成有效布局
16. Generate_LargeGrid_ProducesMoreRooms — 大网格产生更多房间

## Test Cases — RoomTemplateRegistry

1. Register_SingleTemplate_CanRetrieve — 注册单个模板可检索
2. Register_DuplicateId_ThrowsOrOverwrites — 重复ID处理
3. Unregister_ExistingTemplate_Removes — 移除已存在模板
4. Unregister_NonExisting_NoError — 移除不存在的模板无错误
5. GetByType_FiltersCorrectly — 按类型过滤正确
6. GetForFloor_RespectsFloorConstraints — 楼层约束正确
7. GetByTag_FiltersCorrectly — 按标签过滤正确
8. SelectRandom_RespectsWeights — 加权随机正确
9. Validate_ReturnsIssuesForInvalidData — 无效数据返回问题
10. Clear_RemovesAll — 清空所有模板

## Technical Notes

- 使用 `RoomTemplateRegistry` 构造函数注入到 `FloorGenerator`
- 测试 `FloorGenerationConfig.Default` 作为基准配置
- 注意 `RoomInstance` 是 mutable struct，测试中注意值语义
