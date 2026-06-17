// ============================================================================
// EntityBehaviors — 预定义实体行为模式
// Watcher/Hunter/Mimic的行为树构建器
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Entities.BehaviorTree
{
    /// <summary>感知数据</summary>
    public struct PerceptionData
    {
        public bool PlayerVisible;
        public float PlayerDistance;
        public float PlayerNoiseLevel;
        public bool PlayerLookingAtEntity;
        public float TimeSinceLastSeen;
        public int PlayerCount;
        public bool IsInDarkArea;
        public float ThreatLevel; // 0-1
    }

    /// <summary>实体行为状态</summary>
    public enum EntityBehaviorState
    {
        Dormant,
        Patrolling,
        Investigating,
        Chasing,
        Fleeing,
        Hiding,
        Mimicking
    }

    /// <summary>实体行为构建器</summary>
    public static class EntityBehaviors
    {
        /// <summary>构建Watcher行为树</summary>
        /// <summary>Watcher：巡逻→发现→注视→警告→追击</summary>
        public static BehaviorNode BuildWatcher()
        {
            var root = new SelectorNode("Watcher Root");

            // 优先级1：追击玩家
            root.AddChild(BuildChaseBranch());

            // 优先级2：调查异常
            root.AddChild(BuildInvestigateBranch());

            // 优先级3：巡逻
            root.AddChild(BuildPatrolBranch());

            return root;
        }

        /// <summary>构建Hunter行为树</summary>
        /// <summary>Hunter：潜伏→锁定→伏击→追击</summary>
        public static BehaviorNode BuildHunter()
        {
            var root = new SelectorNode("Hunter Root");

            // 优先级1：伏击
            root.AddChild(BuildAmbushBranch());

            // 优先级2：追击
            root.AddChild(BuildChaseBranch());

            // 优先级3：潜伏
            root.AddChild(BuildLurkBranch());

            return root;
        }

        /// <summary>构建Mimic行为树</summary>
        /// <summary>Mimic：伪装→模仿→引诱→攻击</summary>
        public static BehaviorNode BuildMimic()
        {
            var root = new SelectorNode("Mimic Root");

            // 优先级1：攻击暴露后的追击
            root.AddChild(BuildChaseBranch());

            // 优先级2：模仿/引诱
            root.AddChild(BuildMimicBranch());

            // 优先级3：伪装等待
            root.AddChild(BuildDisguiseBranch());

            return root;
        }

        // ---- 子树构建 ----

        private static BehaviorNode BuildChaseBranch()
        {
            var seq = new SequenceNode("Chase");
            // 条件：玩家可见且距离近
            seq.AddChild(new ConditionNode(ctx =>
            {
                var p = ctx.Get<PerceptionData>("perception");
                return p.PlayerVisible && p.PlayerDistance < 15f;
            }, "Player Nearby"));
            // 动作：追击
            seq.AddChild(new ActionNode((ctx, dt) =>
            {
                ctx.Set("behavior_state", EntityBehaviorState.Chasing);
                ctx.Set("target_position", ctx.Get<object>("player_position"));
                return NodeStatus.Running;
            }, "Chase Player"));
            return seq;
        }

        private static BehaviorNode BuildInvestigateBranch()
        {
            var seq = new SequenceNode("Investigate");
            seq.AddChild(new ConditionNode(ctx =>
            {
                var p = ctx.Get<PerceptionData>("perception");
                return p.PlayerNoiseLevel > 0.3f && !p.PlayerVisible;
            }, "Heard Noise"));
            seq.AddChild(new ActionNode((ctx, dt) =>
            {
                ctx.Set("behavior_state", EntityBehaviorState.Investigating);
                return NodeStatus.Running;
            }, "Investigate Source"));
            return seq;
        }

        private static BehaviorNode BuildPatrolBranch()
        {
            var seq = new SequenceNode("Patrol");
            seq.AddChild(new ActionNode((ctx, dt) =>
            {
                ctx.Set("behavior_state", EntityBehaviorState.Patrolling);
                return NodeStatus.Running;
            }, "Patrol"));
            return seq;
        }

        private static BehaviorNode BuildAmbushBranch()
        {
            var seq = new SequenceNode("Ambush");
            seq.AddChild(new ConditionNode(ctx =>
            {
                var p = ctx.Get<PerceptionData>("perception");
                return p.PlayerDistance < 5f && p.TimeSinceLastSeen < 3f;
            }, "Player Close Recently"));
            seq.AddChild(new ActionNode((ctx, dt) =>
            {
                ctx.Set("behavior_state", EntityBehaviorState.Chasing);
                return NodeStatus.Success;
            }, "Ambush Attack"));
            return seq;
        }

        private static BehaviorNode BuildLurkBranch()
        {
            var seq = new SequenceNode("Lurk");
            seq.AddChild(new ConditionNode(ctx =>
            {
                var p = ctx.Get<PerceptionData>("perception");
                return p.IsInDarkArea;
            }, "In Dark Area"));
            seq.AddChild(new ActionNode((ctx, dt) =>
            {
                ctx.Set("behavior_state", EntityBehaviorState.Hiding);
                return NodeStatus.Running;
            }, "Lurk"));
            return seq;
        }

        private static BehaviorNode BuildMimicBranch()
        {
            var seq = new SequenceNode("Mimic");
            seq.AddChild(new ConditionNode(ctx =>
            {
                var p = ctx.Get<PerceptionData>("perception");
                return p.PlayerDistance < 10f && !p.PlayerLookingAtEntity;
            }, "Player Nearby Not Looking"));
            seq.AddChild(new ActionNode((ctx, dt) =>
            {
                ctx.Set("behavior_state", EntityBehaviorState.Mimicking);
                return NodeStatus.Running;
            }, "Mimic Player"));
            return seq;
        }

        private static BehaviorNode BuildDisguiseBranch()
        {
            var seq = new SequenceNode("Disguise");
            seq.AddChild(new ActionNode((ctx, dt) =>
            {
                ctx.Set("behavior_state", EntityBehaviorState.Dormant);
                return NodeStatus.Running;
            }, "Wait Disguised"));
            return seq;
        }
    }
}
