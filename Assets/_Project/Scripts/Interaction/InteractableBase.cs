// ============================================================================
// InteractableBase — 可交互对象抽象基类
// ============================================================================
// 实现 IInteractable 的通用逻辑，提供启用/禁用控制。
// 具体交互物（门、物品、触发器）继承此类。
// ============================================================================

using LastMetro.Player;

namespace LastMetro.Interaction
{
    /// <summary>
    /// 可交互对象抽象基类。
    /// 提供启用/禁用控制和默认提示文本。
    /// </summary>
    public abstract class InteractableBase : IInteractable
    {
        /// <summary>交互提示文本。</summary>
        public virtual string InteractionPrompt => "交互";

        /// <summary>是否启用。</summary>
        public bool IsEnabled => _isEnabled;

        protected bool _isEnabled = true;

        /// <summary>
        /// 检查是否可以交互。
        /// </summary>
        public virtual bool CanInteract() => _isEnabled;

        /// <summary>
        /// 交互时调用。子类必须实现。
        /// </summary>
        public abstract void OnInteract();

        /// <summary>
        /// 启用/禁用此交互对象。
        /// </summary>
        public void SetEnabled(bool enabled)
        {
            _isEnabled = enabled;
        }
    }
}
