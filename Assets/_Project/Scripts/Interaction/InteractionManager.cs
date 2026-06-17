// ============================================================================
// InteractionManager — 交互管理器
// ============================================================================
// 集中管理交互检测和分发。替代 PlayerController 中的交互逻辑。
// 支持射线检测、目标优先级、启用/禁用控制。
// ============================================================================

using System.Collections.Generic;
using LastMetro.Player;
using UnityEngine;

namespace LastMetro.Interaction
{
    /// <summary>
    /// 集中管理交互检测和分发。
    /// </summary>
    public class InteractionManager
    {
        /// <summary>当前检测到的可交互目标。</summary>
        public IInteractable CurrentTarget { get; private set; }

        /// <summary>是否有可交互目标。</summary>
        public bool HasTarget => CurrentTarget != null;

        private readonly HashSet<IInteractable> _registered = new HashSet<IInteractable>();

        // ----------------------------------------------------------------
        // 注册/注销
        // ----------------------------------------------------------------

        /// <summary>
        /// 注册一个可交互对象。注册后才会被射线检测发现。
        /// </summary>
        public void Register(IInteractable interactable)
        {
            if (interactable == null) return;
            _registered.Add(interactable);
        }

        /// <summary>
        /// 注销一个可交互对象。
        /// </summary>
        public void Unregister(IInteractable interactable)
        {
            if (interactable == null) return;
            _registered.Remove(interactable);

            // 如果注销的是当前目标，清除
            if (CurrentTarget == interactable)
                CurrentTarget = null;
        }

        // ----------------------------------------------------------------
        // 检测
        // ----------------------------------------------------------------

        /// <summary>
        /// 更新交互检测。每帧从 PlayerController 调用。
        /// 使用射线检测查找最近的可交互对象。
        /// </summary>
        public void UpdateDetection(Vector3 origin, Vector3 direction, float range)
        {
            IInteractable bestTarget = null;
            float bestDistance = range;

            // 遍历所有注册的可交互对象，找最近的
            foreach (var interactable in _registered)
            {
                // 跳过不可交互的
                if (interactable is InteractableBase ib && !ib.CanInteract())
                    continue;

                // 简化：基于距离检测（实际项目用射线）
                // 这里假设可交互对象是 MonoBehaviour
                if (interactable is MonoBehaviour mb && mb != null)
                {
                    Vector3 toTarget = mb.transform.position - origin;
                    float distance = toTarget.magnitude;

                    if (distance <= range && distance < bestDistance)
                    {
                        // 检查方向（可选，FOV 检查）
                        float angle = Vector3.Angle(direction, toTarget);
                        if (angle < 60f) // 60度 FOV
                        {
                            bestTarget = interactable;
                            bestDistance = distance;
                        }
                    }
                }
            }

            CurrentTarget = bestTarget;
        }

        /// <summary>
        /// 直接设置当前目标（用于测试或非射线场景）。
        /// </summary>
        public void SetTarget(IInteractable target)
        {
            CurrentTarget = target;
        }

        // ----------------------------------------------------------------
        // 交互
        // ----------------------------------------------------------------

        /// <summary>
        /// 尝试与当前目标交互。
        /// </summary>
        public bool TryInteract(int playerActorId = 0)
        {
            if (CurrentTarget == null) return false;

            // 检查是否可交互
            if (CurrentTarget is InteractableBase ib && !ib.CanInteract())
                return false;

            CurrentTarget.OnInteract();
            return true;
        }

        // ----------------------------------------------------------------
        // 查询
        // ----------------------------------------------------------------

        /// <summary>
        /// 获取指定范围内的所有可交互对象。
        /// </summary>
        public List<IInteractable> GetAllInRange(Vector3 position, float range)
        {
            var result = new List<IInteractable>();

            foreach (var interactable in _registered)
            {
                if (interactable is InteractableBase ib && !ib.CanInteract())
                    continue;

                if (interactable is MonoBehaviour mb && mb != null)
                {
                    float distance = Vector3.Distance(position, mb.transform.position);
                    if (distance <= range)
                        result.Add(interactable);
                }
            }

            return result;
        }

        /// <summary>
        /// 获取已注册的可交互对象数量。
        /// </summary>
        public int RegisteredCount => _registered.Count;
    }
}
