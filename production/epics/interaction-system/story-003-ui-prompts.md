# INTERACT-003: Interaction UI Prompts

**Sprint**: 7
**Priority**: Should Have
**Estimate**: 1.5h
**Status**: Ready

## Goal

交互提示 UI 系统 — 显示"按 E 交互"等提示文本。

## Context

InteractionManager 检测到目标后需要显示 UI 提示。纯逻辑层，不涉及 UGUI 渲染。

## Acceptance Criteria

- [ ] InteractionPromptData.cs — 提示数据结构
- [ ] InteractionUIManager.cs — 提示状态管理
- [ ] InteractionUITests.cs — 至少 6 个测试

## Design

```csharp
public readonly struct InteractionPromptData
{
    public readonly string PromptText;
    public readonly string ActionKey; // "E", "F", etc.
    public readonly bool IsVisible;
}

public class InteractionUIManager
{
    public InteractionPromptData CurrentPrompt { get; }
    public bool IsVisible { get; }

    // 由 InteractionManager 调用
    public void ShowPrompt(string text, string actionKey = "E");
    public void HidePrompt();
    public void UpdateFromTarget(IInteractable target);
}
```

## Test Cases

1. ShowPrompt_SetsVisible — 显示后可见
2. HidePrompt_ClearsVisible — 隐藏后不可见
3. UpdateFromTarget_WithTarget_ShowsPrompt — 有目标时显示
4. UpdateFromTarget_NoTarget_HidesPrompt — 无目标时隐藏
5. ShowPrompt_SetsText — 设置文本正确
6. CurrentPrompt_Default_Invisible — 默认不可见
