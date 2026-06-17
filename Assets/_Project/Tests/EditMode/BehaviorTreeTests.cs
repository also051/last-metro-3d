// ============================================================================
// BehaviorTreeTests — 行为树测试
// ============================================================================

using NUnit.Framework;
using LastMetro.Entities.BehaviorTree;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class BehaviorTreeTests
    {
        private BehaviorContext _ctx;

        [SetUp]
        public void SetUp()
        {
            _ctx = new BehaviorContext();
        }

        // ---- Context ----

        [Test]
        public void Context_SetGet_Works()
        {
            _ctx.Set("hp", 100);
            Assert.AreEqual(100, _ctx.Get<int>("hp"));
        }

        [Test]
        public void Context_GetMissing_ReturnsDefault()
        {
            Assert.AreEqual(0, _ctx.Get<int>("missing"));
        }

        [Test]
        public void Context_Has_ChecksKey()
        {
            Assert.IsFalse(_ctx.Has("x"));
            _ctx.Set("x", 1);
            Assert.IsTrue(_ctx.Has("x"));
        }

        [Test]
        public void Context_Remove_RemovesKey()
        {
            _ctx.Set("x", 1);
            _ctx.Remove("x");
            Assert.IsFalse(_ctx.Has("x"));
        }

        [Test]
        public void Context_Clear_RemovesAll()
        {
            _ctx.Set("a", 1);
            _ctx.Set("b", 2);
            _ctx.Clear();
            Assert.IsFalse(_ctx.Has("a"));
            Assert.IsFalse(_ctx.Has("b"));
        }

        [Test]
        public void Context_Overwrite_Works()
        {
            _ctx.Set("x", 1);
            _ctx.Set("x", 2);
            Assert.AreEqual(2, _ctx.Get<int>("x"));
        }

        // ---- SequenceNode ----

        [Test]
        public void Sequence_AllSuccess_ReturnsSuccess()
        {
            var seq = new SequenceNode();
            seq.AddChild(new ActionNode((c, d) => NodeStatus.Success));
            seq.AddChild(new ActionNode((c, d) => NodeStatus.Success));
            Assert.AreEqual(NodeStatus.Success, seq.Execute(_ctx, 0.016f));
        }

        [Test]
        public void Sequence_OneFails_ReturnsFailure()
        {
            var seq = new SequenceNode();
            seq.AddChild(new ActionNode((c, d) => NodeStatus.Success));
            seq.AddChild(new ActionNode((c, d) => NodeStatus.Failure));
            Assert.AreEqual(NodeStatus.Failure, seq.Execute(_ctx, 0.016f));
        }

        [Test]
        public void Sequence_Running_StopsAndReturns()
        {
            int callCount = 0;
            var seq = new SequenceNode();
            seq.AddChild(new ActionNode((c, d) => { callCount++; return NodeStatus.Running; }));
            seq.AddChild(new ActionNode((c, d) => { callCount++; return NodeStatus.Success; }));
            seq.Execute(_ctx, 0.016f);
            Assert.AreEqual(1, callCount);
        }

        [Test]
        public void Sequence_Empty_ReturnsSuccess()
        {
            var seq = new SequenceNode();
            Assert.AreEqual(NodeStatus.Success, seq.Execute(_ctx, 0.016f));
        }

        // ---- SelectorNode ----

        [Test]
        public void Selector_FirstSuccess_ReturnsSuccess()
        {
            var sel = new SelectorNode();
            sel.AddChild(new ActionNode((c, d) => NodeStatus.Success));
            sel.AddChild(new ActionNode((c, d) => NodeStatus.Failure));
            Assert.AreEqual(NodeStatus.Success, sel.Execute(_ctx, 0.016f));
        }

        [Test]
        public void Selector_FirstFails_TriesNext()
        {
            bool secondCalled = false;
            var sel = new SelectorNode();
            sel.AddChild(new ActionNode((c, d) => NodeStatus.Failure));
            sel.AddChild(new ActionNode((c, d) => { secondCalled = true; return NodeStatus.Success; }));
            sel.Execute(_ctx, 0.016f);
            Assert.IsTrue(secondCalled);
        }

        [Test]
        public void Selector_AllFail_ReturnsFailure()
        {
            var sel = new SelectorNode();
            sel.AddChild(new ActionNode((c, d) => NodeStatus.Failure));
            sel.AddChild(new ActionNode((c, d) => NodeStatus.Failure));
            Assert.AreEqual(NodeStatus.Failure, sel.Execute(_ctx, 0.016f));
        }

        [Test]
        public void Selector_Empty_ReturnsFailure()
        {
            var sel = new SelectorNode();
            Assert.AreEqual(NodeStatus.Failure, sel.Execute(_ctx, 0.016f));
        }

        // ---- InverterNode ----

        [Test]
        public void Inverter_Success_ReturnsFailure()
        {
            var inv = new InverterNode();
            inv.AddChild(new ActionNode((c, d) => NodeStatus.Success));
            Assert.AreEqual(NodeStatus.Failure, inv.Execute(_ctx, 0.016f));
        }

        [Test]
        public void Inverter_Failure_ReturnsSuccess()
        {
            var inv = new InverterNode();
            inv.AddChild(new ActionNode((c, d) => NodeStatus.Failure));
            Assert.AreEqual(NodeStatus.Success, inv.Execute(_ctx, 0.016f));
        }

        [Test]
        public void Inverter_Running_ReturnsRunning()
        {
            var inv = new InverterNode();
            inv.AddChild(new ActionNode((c, d) => NodeStatus.Running));
            Assert.AreEqual(NodeStatus.Running, inv.Execute(_ctx, 0.016f));
        }

        // ---- ConditionNode ----

        [Test]
        public void Condition_True_ReturnsSuccess()
        {
            var cond = new ConditionNode(c => true);
            Assert.AreEqual(NodeStatus.Success, cond.Execute(_ctx, 0.016f));
        }

        [Test]
        public void Condition_False_ReturnsFailure()
        {
            var cond = new ConditionNode(c => false);
            Assert.AreEqual(NodeStatus.Failure, cond.Execute(_ctx, 0.016f));
        }

        [Test]
        public void Condition_AccessContext()
        {
            _ctx.Set("hp", 50);
            var cond = new ConditionNode(c => c.Get<int>("hp") > 30);
            Assert.AreEqual(NodeStatus.Success, cond.Execute(_ctx, 0.016f));
        }

        // ---- ActionNode ----

        [Test]
        public void Action_ReturnsConfiguredStatus()
        {
            var action = new ActionNode((c, d) => NodeStatus.Success);
            Assert.AreEqual(NodeStatus.Success, action.Execute(_ctx, 0.016f));
        }

        [Test]
        public void Action_ReceivesDeltaTime()
        {
            float receivedDt = 0f;
            var action = new ActionNode((c, dt) => { receivedDt = dt; return NodeStatus.Success; });
            action.Execute(_ctx, 0.5f);
            Assert.AreEqual(0.5f, receivedDt);
        }

        [Test]
        public void Action_CanModifyContext()
        {
            var action = new ActionNode((c, d) =>
            {
                c.Set("result", 42);
                return NodeStatus.Success;
            });
            action.Execute(_ctx, 0.016f);
            Assert.AreEqual(42, _ctx.Get<int>("result"));
        }

        // ---- SucceederNode ----

        [Test]
        public void Succeeder_AlwaysReturnsSuccess()
        {
            var s = new SucceederNode();
            s.AddChild(new ActionNode((c, d) => NodeStatus.Failure));
            Assert.AreEqual(NodeStatus.Success, s.Execute(_ctx, 0.016f));
        }

        // ---- FailerNode ----

        [Test]
        public void Failer_AlwaysReturnsFailure()
        {
            var f = new FailerNode();
            f.AddChild(new ActionNode((c, d) => NodeStatus.Success));
            Assert.AreEqual(NodeStatus.Failure, f.Execute(_ctx, 0.016f));
        }

        // ---- ParallelNode ----

        [Test]
        public void Parallel_AllSuccess_ReturnsSuccess()
        {
            var par = new ParallelNode();
            par.AddChild(new ActionNode((c, d) => NodeStatus.Success));
            par.AddChild(new ActionNode((c, d) => NodeStatus.Success));
            Assert.AreEqual(NodeStatus.Success, par.Execute(_ctx, 0.016f));
        }

        [Test]
        public void Parallel_OneFails_ReturnsFailure()
        {
            var par = new ParallelNode();
            par.AddChild(new ActionNode((c, d) => NodeStatus.Success));
            par.AddChild(new ActionNode((c, d) => NodeStatus.Failure));
            Assert.AreEqual(NodeStatus.Failure, par.Execute(_ctx, 0.016f));
        }

        [Test]
        public void Parallel_Threshold_ReturnsSuccess()
        {
            var par = new ParallelNode(1); // 1个成功即可
            par.AddChild(new ActionNode((c, d) => NodeStatus.Success));
            par.AddChild(new ActionNode((c, d) => NodeStatus.Running));
            Assert.AreEqual(NodeStatus.Success, par.Execute(_ctx, 0.016f));
        }

        // ---- BehaviorTreeRunner ----

        [Test]
        public void Runner_Start_SetsRunning()
        {
            var runner = new BehaviorTreeRunner();
            runner.SetRoot(new ActionNode((c, d) => NodeStatus.Success));
            runner.Start();
            Assert.IsTrue(runner.IsRunning);
        }

        [Test]
        public void Runner_Tick_ReturnsStatus()
        {
            var runner = new BehaviorTreeRunner();
            runner.SetRoot(new ActionNode((c, d) => NodeStatus.Success));
            runner.Start();
            var status = runner.Tick(0.016f);
            Assert.AreEqual(NodeStatus.Success, status);
        }

        [Test]
        public void Runner_Completed_FiresEvent()
        {
            bool completed = false;
            var runner = new BehaviorTreeRunner();
            runner.SetRoot(new ActionNode((c, d) => NodeStatus.Success));
            runner.OnTreeCompleted += _ => completed = true;
            runner.Start();
            runner.Tick(0.016f);
            Assert.IsTrue(completed);
        }

        [Test]
        public void Runner_Running_ContinuesNextTick()
        {
            int tickCount = 0;
            var runner = new BehaviorTreeRunner();
            runner.SetRoot(new ActionNode((c, d) => { tickCount++; return NodeStatus.Running; }));
            runner.Start();
            runner.Tick(0.016f);
            runner.Tick(0.016f);
            Assert.AreEqual(2, tickCount);
        }

        [Test]
        public void Runner_Stop_ResetsState()
        {
            var runner = new BehaviorTreeRunner();
            runner.SetRoot(new ActionNode((c, d) => NodeStatus.Running));
            runner.Start();
            runner.Stop();
            Assert.IsFalse(runner.IsRunning);
        }

        [Test]
        public void Runner_Pause_StopsTicking()
        {
            int tickCount = 0;
            var runner = new BehaviorTreeRunner();
            runner.SetRoot(new ActionNode((c, d) => { tickCount++; return NodeStatus.Running; }));
            runner.Start();
            runner.Tick(0.016f);
            runner.Pause();
            runner.Tick(0.016f);
            Assert.AreEqual(1, tickCount);
        }

        [Test]
        public void Runner_Resume_ContinuesTicking()
        {
            int tickCount = 0;
            var runner = new BehaviorTreeRunner();
            runner.SetRoot(new ActionNode((c, d) => { tickCount++; return NodeStatus.Running; }));
            runner.Start();
            runner.Tick(0.016f);
            runner.Pause();
            runner.Resume();
            runner.Tick(0.016f);
            Assert.AreEqual(2, tickCount);
        }

        [Test]
        public void Runner_GetStats_ReturnsCorrectValues()
        {
            var root = new SequenceNode();
            root.AddChild(new ActionNode((c, d) => NodeStatus.Running));
            var runner = new BehaviorTreeRunner();
            runner.SetRoot(root);
            runner.Start();
            runner.Tick(0.016f);
            runner.Tick(0.016f);
            var (ticks, totalTime, nodeCount, depth) = runner.GetStats();
            Assert.AreEqual(2, ticks);
            Assert.AreEqual(0.032f, totalTime, 0.001f);
            Assert.AreEqual(2, nodeCount); // Sequence + Action
            Assert.AreEqual(2, depth);
        }

        [Test]
        public void Runner_Restart_ResetsAndStarts()
        {
            int count = 0;
            var runner = new BehaviorTreeRunner();
            runner.SetRoot(new ActionNode((c, d) => { count++; return NodeStatus.Success; }));
            runner.Start();
            runner.Tick(0.016f);
            runner.Restart();
            runner.Tick(0.016f);
            Assert.AreEqual(2, count);
        }

        // ---- EntityBehaviors ----

        [Test]
        public void WatcherBehavior_BuildsTree()
        {
            var tree = EntityBehaviors.BuildWatcher();
            Assert.IsNotNull(tree);
            Assert.IsTrue(tree.ChildCount > 0);
        }

        [Test]
        public void HunterBehavior_BuildsTree()
        {
            var tree = EntityBehaviors.BuildHunter();
            Assert.IsNotNull(tree);
            Assert.IsTrue(tree.ChildCount > 0);
        }

        [Test]
        public void MimicBehavior_BuildsTree()
        {
            var tree = EntityBehaviors.BuildMimic();
            Assert.IsNotNull(tree);
            Assert.IsTrue(tree.ChildCount > 0);
        }

        [Test]
        public void WatcherBehavior_RunsWithoutError()
        {
            var tree = EntityBehaviors.BuildWatcher();
            var runner = new BehaviorTreeRunner();
            runner.SetRoot(tree);
            runner.Start();
            _ctx.Set("perception", new PerceptionData());
            runner.SetContext(_ctx);
            runner.Tick(0.016f); // should not throw
            Assert.Pass();
        }

        [Test]
        public void BehaviorContext_StoresPerceptionData()
        {
            var perception = new PerceptionData
            {
                PlayerVisible = true,
                PlayerDistance = 5f,
                ThreatLevel = 0.8f
            };
            _ctx.Set("perception", perception);
            var loaded = _ctx.Get<PerceptionData>("perception");
            Assert.IsTrue(loaded.PlayerVisible);
            Assert.AreEqual(5f, loaded.PlayerDistance);
        }

        // ---- Node Name ----

        [Test]
        public void Node_DefaultName_IsClassName()
        {
            var node = new SelectorNode();
            Assert.AreEqual("SelectorNode", node.Name);
        }

        [Test]
        public void Node_CustomName_Works()
        {
            var node = new SelectorNode("MySelector");
            Assert.AreEqual("MySelector", node.Name);
        }

        // ---- AddChild / RemoveChild ----

        [Test]
        public void AddChild_IncreasesCount()
        {
            var parent = new SelectorNode();
            parent.AddChild(new ActionNode((c, d) => NodeStatus.Success));
            Assert.AreEqual(1, parent.ChildCount);
        }

        [Test]
        public void AddChild_Null_DoesNothing()
        {
            var parent = new SelectorNode();
            parent.AddChild(null);
            Assert.AreEqual(0, parent.ChildCount);
        }

        [Test]
        public void RemoveChild_DecreasesCount()
        {
            var parent = new SelectorNode();
            var child = new ActionNode((c, d) => NodeStatus.Success);
            parent.AddChild(child);
            parent.RemoveChild(child);
            Assert.AreEqual(0, parent.ChildCount);
        }

        [Test]
        public void ClearChildren_RemovesAll()
        {
            var parent = new SelectorNode();
            parent.AddChild(new ActionNode((c, d) => NodeStatus.Success));
            parent.AddChild(new ActionNode((c, d) => NodeStatus.Success));
            parent.ClearChildren();
            Assert.AreEqual(0, parent.ChildCount);
        }
    }
}
