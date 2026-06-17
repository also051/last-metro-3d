# INTERACT-004: Integration with StationRuntime

**Sprint**: 7
**Priority**: Must Have
**Estimate**: 1.5h
**Status**: Ready

## Goal

将交互系统集成到 StationRuntime，使交互物与站点生成、谜题、异常系统联动。

## Context

InteractionManager 需要与 StationRuntime 协调：
- 谜题交互通过 PuzzleBase
- 异常交互通过 AnomalySystem
- 门/开关影响房间连通性

## Acceptance Criteria

- [ ] StationRuntime 持有 InteractionManager
- [ ] PuzzleInteractable — 包装 PuzzleBase 为可交互对象
- [ ] AnomalyInteractable — 包装 AnomalyInstance 为可交互对象
- [ ] 集成测试通过

## Design

```csharp
// StationRuntime 新增
public InteractionManager Interactions { get; private set; }

// 在 Initialize 中创建
Interactions = new InteractionManager();

// PuzzleInteractable — 将 PuzzleBase 包装为可交互
public class PuzzleInteractable : InteractableBase
{
    private readonly PuzzleBase _puzzle;
    public override string InteractionPrompt => _puzzle.State switch
    {
        PuzzleState.Available => "开始解谜",
        PuzzleState.InProgress => "继续解谜",
        _ => "谜题"
    };
    public override void OnInteract() => _puzzle.StartInteraction(0);
}
```

## Test Cases

1. StationRuntime_HasInteractionManager — 有交互管理器
2. InitializeMultiFloor_CreatesInteractions — 多楼层初始化创建交互
3. PuzzleInteractable_CanInteract_WhenAvailable — 可用时可交互
4. PuzzleInteractable_CannotInteract_WhenSolved — 已解时不可交互
5. PuzzleInteractable_OnInteract_StartsPuzzle — 交互开始谜题
6. AnomalyInteractable_CanInteract_WhenActive — 激活时可交互
7. AnomalyInteractable_OnInteract_Detects — 交互检测异常
