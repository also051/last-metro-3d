// ============================================================================
// BehaviorTreeRunner — 行为树运行器
// 管理行为树生命周期、调试、黑板数据
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Entities.BehaviorTree
{
    /// <summary>行为树状态</summary>
    public enum BehaviorTreeState
    {
        Inactive,
        Running,
        Paused,
        Completed
    }

    /// <summary>行为树运行器</summary>
    public sealed class BehaviorTreeRunner
    {
        private BehaviorNode _root;
        private BehaviorContext _context;
        private BehaviorTreeState _state;
        private NodeStatus _lastStatus;
        private int _tickCount;
        private float _totalTime;

        public event Action<NodeStatus> OnTreeCompleted;
        public event Action<NodeStatus> OnNodeTick;

        public BehaviorTreeState State => _state;
        public NodeStatus LastStatus => _lastStatus;
        public BehaviorContext Context => _context;
        public BehaviorNode Root => _root;
        public int TickCount => _tickCount;

        public BehaviorTreeRunner()
        {
            _context = new BehaviorContext();
            _state = BehaviorTreeState.Inactive;
        }

        // ---- 配置 ----

        /// <summary>设置根节点</summary>
        public void SetRoot(BehaviorNode root)
        {
            _root = root;
        }

        /// <summary>获取上下文</summary>
        public BehaviorContext GetContext() => _context;

        /// <summary>设置上下文</summary>
        public void SetContext(BehaviorContext context)
        {
            _context = context ?? new BehaviorContext();
        }

        // ---- 生命周期 ----

        /// <summary>启动行为树</summary>
        public void Start()
        {
            if (_root == null) return;
            _state = BehaviorTreeState.Running;
            _tickCount = 0;
            _totalTime = 0f;
            _root.ResetAll();
        }

        /// <summary>暂停</summary>
        public void Pause()
        {
            if (_state == BehaviorTreeState.Running)
                _state = BehaviorTreeState.Paused;
        }

        /// <summary>恢复</summary>
        public void Resume()
        {
            if (_state == BehaviorTreeState.Paused)
                _state = BehaviorTreeState.Running;
        }

        /// <summary>停止并重置</summary>
        public void Stop()
        {
            _state = BehaviorTreeState.Inactive;
            _root?.ResetAll();
        }

        // ---- 执行 ----

        /// <summary>每帧更新</summary>
        public NodeStatus Tick(float deltaTime)
        {
            if (_state != BehaviorTreeState.Running || _root == null)
                return NodeStatus.Failure;

            _tickCount++;
            _totalTime += deltaTime;

            _lastStatus = _root.Execute(_context, deltaTime);
            OnNodeTick?.Invoke(_lastStatus);

            if (_lastStatus != NodeStatus.Running)
            {
                _state = BehaviorTreeState.Completed;
                OnTreeCompleted?.Invoke(_lastStatus);
            }

            return _lastStatus;
        }

        /// <summary>重新开始</summary>
        public void Restart()
        {
            _root?.ResetAll();
            Start();
        }

        // ---- 查询 ----

        /// <summary>是否正在运行</summary>
        public bool IsRunning => _state == BehaviorTreeState.Running;

        /// <summary>是否已完成</summary>
        public bool IsCompleted => _state == BehaviorTreeState.Completed;

        /// <summary>获取树深度</summary>
        public int GetTreeDepth()
        {
            return _root != null ? GetNodeDepth(_root) : 0;
        }

        /// <summary>获取节点总数</summary>
        public int GetNodeCount()
        {
            return _root != null ? CountNodes(_root) : 0;
        }

        /// <summary>获取运行统计</summary>
        public (int ticks, float totalTime, int nodeCount, int depth) GetStats()
        {
            return (_tickCount, _totalTime, GetNodeCount(), GetTreeDepth());
        }

        // ---- 内部 ----

        private int GetNodeDepth(BehaviorNode node)
        {
            if (node.ChildCount == 0) return 1;
            int maxChild = 0;
            for (int i = 0; i < node.ChildCount; i++)
            {
                int depth = GetNodeDepth(node.ChildNodes[i]);
                if (depth > maxChild) maxChild = depth;
            }
            return maxChild + 1;
        }

        private int CountNodes(BehaviorNode node)
        {
            int count = 1;
            for (int i = 0; i < node.ChildCount; i++)
                count += CountNodes(node.ChildNodes[i]);
            return count;
        }
    }
}
