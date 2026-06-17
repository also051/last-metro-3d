// ============================================================================
// BehaviorNode — 行为树节点基类
// 支持选择/序列/条件/动作节点，纯逻辑无Unity依赖
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Entities.BehaviorTree
{
    /// <summary>节点执行状态</summary>
    public enum NodeStatus
    {
        Running,    // 执行中
        Success,    // 成功
        Failure     // 失败
    }

    /// <summary>节点类型</summary>
    public enum NodeType
    {
        Selector,       // 选择（OR）— 任一子节点成功即成功
        Sequence,       // 序列（AND）— 全部子节点成功才成功
        Inverter,       // 反转 — 反转子节点结果
        Repeater,       // 重复 — 重复执行子节点N次
        Succeeder,      // 必成功 — 总是返回成功
        Failer,         // 必失败 — 总是返回失败
        RandomSelector, // 随机选择 — 随机顺序尝试子节点
        Parallel,       // 并行 — 同时执行所有子节点
        Condition,      // 条件 — 检查条件
        Action          // 动作 — 执行动作
    }

    /// <summary>行为树上下文（共享数据）</summary>
    public sealed class BehaviorContext
    {
        private readonly Dictionary<string, object> _data = new Dictionary<string, object>();

        public void Set<T>(string key, T value) => _data[key] = value;

        public T Get<T>(string key)
        {
            return _data.TryGetValue(key, out var value) && value is T typed ? typed : default;
        }

        public bool Has(string key) => _data.ContainsKey(key);

        public void Remove(string key) => _data.Remove(key);

        public void Clear() => _data.Clear();
    }

    /// <summary>行为树节点基类</summary>
    public abstract class BehaviorNode
    {
        protected readonly List<BehaviorNode> Children = new List<BehaviorNode>();
        private string _name;
        private NodeType _type;

        public string Name
        {
            get => _name ?? GetType().Name;
            set => _name = value;
        }

        public NodeType Type => _type;
        public IReadOnlyList<BehaviorNode> ChildNodes => Children;
        public int ChildCount => Children.Count;

        protected BehaviorNode(NodeType type, string name = null)
        {
            _type = type;
            _name = name;
        }

        /// <summary>添加子节点</summary>
        public BehaviorNode AddChild(BehaviorNode child)
        {
            if (child != null)
                Children.Add(child);
            return this;
        }

        /// <summary>移除子节点</summary>
        public bool RemoveChild(BehaviorNode child)
        {
            return Children.Remove(child);
        }

        /// <summary>清除子节点</summary>
        public void ClearChildren()
        {
            Children.Clear();
        }

        /// <summary>执行节点</summary>
        public abstract NodeStatus Execute(BehaviorContext context, float deltaTime);

        /// <summary>重置节点状态</summary>
        public virtual void Reset() { }

        /// <summary>重置所有子节点</summary>
        public virtual void ResetAll()
        {
            Reset();
            for (int i = 0; i < Children.Count; i++)
                Children[i].ResetAll();
        }
    }

    // ==== 组合节点 ====

    /// <summary>选择节点（OR）— 任一子节点成功即成功</summary>
    public sealed class SelectorNode : BehaviorNode
    {
        private int _currentIndex;

        public SelectorNode(string name = null) : base(NodeType.Selector, name) { }

        public override NodeStatus Execute(BehaviorContext context, float deltaTime)
        {
            for (; _currentIndex < Children.Count; _currentIndex++)
            {
                var status = Children[_currentIndex].Execute(context, deltaTime);
                if (status == NodeStatus.Running)
                    return NodeStatus.Running;
                if (status == NodeStatus.Success)
                {
                    _currentIndex = 0;
                    return NodeStatus.Success;
                }
            }
            _currentIndex = 0;
            return NodeStatus.Failure;
        }

        public override void Reset() => _currentIndex = 0;
    }

    /// <summary>序列节点（AND）— 全部子节点成功才成功</summary>
    public sealed class SequenceNode : BehaviorNode
    {
        private int _currentIndex;

        public SequenceNode(string name = null) : base(NodeType.Sequence, name) { }

        public override NodeStatus Execute(BehaviorContext context, float deltaTime)
        {
            for (; _currentIndex < Children.Count; _currentIndex++)
            {
                var status = Children[_currentIndex].Execute(context, deltaTime);
                if (status == NodeStatus.Running)
                    return NodeStatus.Running;
                if (status == NodeStatus.Failure)
                {
                    _currentIndex = 0;
                    return NodeStatus.Failure;
                }
            }
            _currentIndex = 0;
            return NodeStatus.Success;
        }

        public override void Reset() => _currentIndex = 0;
    }

    /// <summary>反转节点 — 反转子节点结果</summary>
    public sealed class InverterNode : BehaviorNode
    {
        public InverterNode(string name = null) : base(NodeType.Inverter, name) { }

        public override NodeStatus Execute(BehaviorContext context, float deltaTime)
        {
            if (Children.Count == 0) return NodeStatus.Failure;

            var status = Children[0].Execute(context, deltaTime);
            return status switch
            {
                NodeStatus.Success => NodeStatus.Failure,
                NodeStatus.Failure => NodeStatus.Success,
                _ => NodeStatus.Running
            };
        }
    }

    /// <summary>重复节点 — 重复执行子节点N次</summary>
    public sealed class RepeaterNode : BehaviorNode
    {
        private readonly int _maxRepeats;
        private int _currentRepeat;

        public RepeaterNode(int maxRepeats, string name = null) : base(NodeType.Repeater, name)
        {
            _maxRepeats = maxRepeats; // 0=无限
        }

        public override NodeStatus Execute(BehaviorContext context, float deltaTime)
        {
            if (Children.Count == 0) return NodeStatus.Failure;

            var status = Children[0].Execute(context, deltaTime);
            if (status == NodeStatus.Running)
                return NodeStatus.Running;

            _currentRepeat++;
            if (_maxRepeats > 0 && _currentRepeat >= _maxRepeats)
            {
                _currentRepeat = 0;
                return NodeStatus.Success;
            }

            Children[0].Reset();
            return NodeStatus.Running;
        }

        public override void Reset() => _currentRepeat = 0;
    }

    /// <summary>必成功节点</summary>
    public sealed class SucceederNode : BehaviorNode
    {
        public SucceederNode(string name = null) : base(NodeType.Succeeder, name) { }

        public override NodeStatus Execute(BehaviorContext context, float deltaTime)
        {
            if (Children.Count > 0)
                Children[0].Execute(context, deltaTime);
            return NodeStatus.Success;
        }
    }

    /// <summary>必失败节点</summary>
    public sealed class FailerNode : BehaviorNode
    {
        public FailerNode(string name = null) : base(NodeType.Failer, name) { }

        public override NodeStatus Execute(BehaviorContext context, float deltaTime)
        {
            if (Children.Count > 0)
                Children[0].Execute(context, deltaTime);
            return NodeStatus.Failure;
        }
    }

    /// <summary>随机选择节点 — 随机顺序尝试子节点</summary>
    public sealed class RandomSelectorNode : BehaviorNode
    {
        private readonly List<int> _order = new List<int>();
        private int _currentIndex;

        public RandomSelectorNode(string name = null) : base(NodeType.RandomSelector, name) { }

        public override NodeStatus Execute(BehaviorContext context, float deltaTime)
        {
            if (_order.Count != Children.Count)
                ShuffleOrder();

            for (; _currentIndex < _order.Count; _currentIndex++)
            {
                var status = Children[_order[_currentIndex]].Execute(context, deltaTime);
                if (status == NodeStatus.Running)
                    return NodeStatus.Running;
                if (status == NodeStatus.Success)
                {
                    _currentIndex = 0;
                    return NodeStatus.Success;
                }
            }
            _currentIndex = 0;
            return NodeStatus.Failure;
        }

        public override void Reset()
        {
            _currentIndex = 0;
            _order.Clear();
        }

        private void ShuffleOrder()
        {
            _order.Clear();
            for (int i = 0; i < Children.Count; i++)
                _order.Add(i);
            // Fisher-Yates shuffle
            var rng = new System.Random();
            for (int i = _order.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (_order[i], _order[j]) = (_order[j], _order[i]);
            }
        }
    }

    /// <summary>并行节点 — 同时执行所有子节点</summary>
    public sealed class ParallelNode : BehaviorNode
    {
        private readonly int _successThreshold;

        public ParallelNode(int successThreshold = -1, string name = null) : base(NodeType.Parallel, name)
        {
            _successThreshold = successThreshold; // -1=全部成功
        }

        public override NodeStatus Execute(BehaviorContext context, float deltaTime)
        {
            int successCount = 0;
            int failureCount = 0;
            int threshold = _successThreshold > 0 ? _successThreshold : Children.Count;

            for (int i = 0; i < Children.Count; i++)
            {
                var status = Children[i].Execute(context, deltaTime);
                if (status == NodeStatus.Success) successCount++;
                else if (status == NodeStatus.Failure) failureCount++;
            }

            if (successCount >= threshold)
                return NodeStatus.Success;
            if (failureCount > Children.Count - threshold)
                return NodeStatus.Failure;

            return NodeStatus.Running;
        }
    }

    // ==== 叶子节点 ====

    /// <summary>条件节点 — 委托条件检查</summary>
    public sealed class ConditionNode : BehaviorNode
    {
        private readonly Func<BehaviorContext, bool> _condition;

        public ConditionNode(Func<BehaviorContext, bool> condition, string name = null)
            : base(NodeType.Condition, name)
        {
            _condition = condition ?? throw new ArgumentNullException(nameof(condition));
        }

        public override NodeStatus Execute(BehaviorContext context, float deltaTime)
        {
            return _condition(context) ? NodeStatus.Success : NodeStatus.Failure;
        }
    }

    /// <summary>动作节点 — 委托动作执行</summary>
    public sealed class ActionNode : BehaviorNode
    {
        private readonly Func<BehaviorContext, float, NodeStatus> _action;

        public ActionNode(Func<BehaviorContext, float, NodeStatus> action, string name = null)
            : base(NodeType.Action, name)
        {
            _action = action ?? throw new ArgumentNullException(nameof(action));
        }

        public override NodeStatus Execute(BehaviorContext context, float deltaTime)
        {
            return _action(context, deltaTime);
        }
    }
}
