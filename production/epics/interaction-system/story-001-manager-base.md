# INTERACT-001: InteractionManager + InteractableBase

**Sprint**: 7
**Priority**: Must Have
**Estimate**: 2h
**Status**: Ready

## Goal

创建集中式交互管理器和可交互对象基类，替代 PlayerController 中嵌入的交互逻辑。

## Context

PlayerController 已有射线检测和 IInteractable 接口，但逻辑分散。需要一个独立的 InteractionManager 来集中管理交互检测、优先级排序、输入分发。

## Acceptance Criteria

- [ ] InteractionManager.cs — 集中交互管理
- [ ] InteractableBase.cs — 可交互对象抽象基类
- [ ] InteractionManagerTests.cs — 至少 12 个测试
- [ ] 与现有 IInteractable 接口兼容

## Design

```csharp
namespace LastMetro.Station
{
    /// <summary>
    /// 集中管理交互检测和分发。
    /// 替代 PlayerController 中的交互逻辑。
    /// </summary>
    public class InteractionManager
    {
        // 当前检测到的可交互目标
        public IInteractable CurrentTarget { get; }
        public bool HasTarget { get; }

        // 注册/注销可交互对象
        public void Register(IInteractable interactable);
        public void Unregister(IInteractable interactable);

        // 每帧更新（从 PlayerController 调用）
        public void UpdateDetection(Vector3 origin, Vector3 direction, float range);

        // 尝试交互
        public bool TryInteract(int playerActorId);

        // 查询
        public IReadOnlyList<IInteractable> GetAllInRange(Vector3 position, float range);
    }

    /// <summary>
    /// 可交互对象抽象基类。
    /// 实现 IInteractable 的通用逻辑。
    /// </summary>
    public abstract class InteractableBase : IInteractable
    {
        public virtual string InteractionPrompt => "交互";
        public virtual bool CanInteract() => _isEnabled;
        public abstract void OnInteract();

        protected bool _isEnabled = true;
        public void SetEnabled(bool enabled) => _isEnabled = enabled;
    }
}
```

## Test Cases

1. Register_Single_CanFind — 注册后可找到
2. Unregister_Removes — 注销后不可找到
3. UpdateDetection_FindsTarget — 射线检测找到目标
4. UpdateDetection_NoTarget_Clears — 无目标时清除
5. TryInteract_WithTarget_Succeeds — 有目标时交互成功
6. TryInteract_NoTarget_ReturnsFalse — 无目标时返回 false
7. TryInteract_Disabled_ReturnsFalse — 禁用时返回 false
8. GetAllInRange_FiltersCorrectly — 范围过滤正确
9. CurrentTarget_UpdatesOnDetection — 检测后更新当前目标
10. Register_Null_NoError — 注册 null 无错误
11. Unregister_NonExisting_NoError — 注销不存在的无错误
12. InteractableBase_Default_CanInteract — 基类默认可交互
