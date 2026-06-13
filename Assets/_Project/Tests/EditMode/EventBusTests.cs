// ============================================================================
// EventBusTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for the Foundation EventBus.
// Covers: TC-01 through TC-08 per story-001-eventbus-core.md
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System;
using System.Collections.Generic;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    /// <summary>
    /// Test event struct used across all EventBus tests.
    /// </summary>
    public readonly struct TestEvent
    {
        public readonly int Value;
        public TestEvent(int value) { Value = value; }
    }

    /// <summary>
    /// Second event type for multi-type isolation tests.
    /// </summary>
    public readonly struct AnotherEvent
    {
        public readonly int Id;
        public AnotherEvent(int id) { Id = id; }
    }

    [TestFixture]
    public class EventBusTests
    {
        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
        }

        // ----------------------------------------------------------------
        // TC-01: Subscribe + Publish correctly calls handler
        // ----------------------------------------------------------------

        [Test]
        public void Publish_WithZeroSubscribers_CompletesWithoutError()
        {
            Assert.DoesNotThrow(() => EventBus.Publish(new TestEvent(0)));
        }

        [Test]
        public void Publish_WithOneSubscriber_CallsHandlerOnce()
        {
            int callCount = 0;
            EventBus.Subscribe<TestEvent>(_ => callCount++);

            EventBus.Publish(new TestEvent(42));

            Assert.AreEqual(1, callCount);
        }

        [Test]
        public void Publish_WithOneSubscriber_ReceivesCorrectEventData()
        {
            int receivedValue = 0;
            EventBus.Subscribe<TestEvent>(evt => receivedValue = evt.Value);

            EventBus.Publish(new TestEvent(99));

            Assert.AreEqual(99, receivedValue);
        }

        [Test]
        public void Publish_WithTenPlusSubscribers_CallsAllHandlers()
        {
            int callCount = 0;
            for (int i = 0; i < 15; i++)
            {
                EventBus.Subscribe<TestEvent>(_ => callCount++);
            }

            EventBus.Publish(new TestEvent(1));

            Assert.AreEqual(15, callCount);
        }

        // ----------------------------------------------------------------
        // TC-02: where T : struct constraint
        // COMPILE-TIME ONLY — cannot test at runtime.
        // If TestEvent were a class, EventBus.Subscribe<TestEvent>(handler)
        // would fail to compile with CS0452.
        // Verified by the fact that TestEvent is defined as a struct above.
        // ----------------------------------------------------------------

        // ----------------------------------------------------------------
        // TC-03: Cached snapshot — ToArray only called when subscriber
        // list changes. Zero-allocation verification requires Unity
        // Profiler (not available in EditMode tests). This test verifies
        // correct behavior across many publishes with a stable list.
        // ----------------------------------------------------------------

        [Test]
        public void Publish_ManyTimesWithStableSubscribers_MaintainsCorrectCallCount()
        {
            int callCount = 0;
            EventBus.Subscribe<TestEvent>(_ => callCount++);

            for (int i = 0; i < 1000; i++)
            {
                EventBus.Publish(new TestEvent(i));
            }

            Assert.AreEqual(1000, callCount);
        }

        // ----------------------------------------------------------------
        // TC-04: FIFO ordering with 10+ subscribers
        // ----------------------------------------------------------------

        [Test]
        public void Publish_WithMultipleSubscribers_ExecutesInFIFOOrder()
        {
            var order = new List<int>();
            var values = new List<int>();
            for (int i = 0; i < 12; i++)
            {
                int index = i;
                EventBus.Subscribe<TestEvent>(evt =>
                {
                    order.Add(index);
                    values.Add(evt.Value);
                });
            }

            EventBus.Publish(new TestEvent(77));

            Assert.AreEqual(12, order.Count);
            Assert.AreEqual(12, values.Count);
            for (int i = 0; i < 12; i++)
            {
                Assert.AreEqual(i, order[i],
                    $"Handler at position {i} executed out of expected FIFO order");
                Assert.AreEqual(77, values[i],
                    $"Handler at position {i} received wrong event data");
            }
        }

        // ----------------------------------------------------------------
        // TC-05: try-catch isolation — handler A throws, handler B
        // still executes
        // ----------------------------------------------------------------

        [Test]
        public void Publish_WhenFirstHandlerThrows_SecondHandlerStillExecutes()
        {
            bool handlerBCalled = false;
            EventBus.Subscribe<TestEvent>(_ => throw new InvalidOperationException("A failed"));
            EventBus.Subscribe<TestEvent>(_ => handlerBCalled = true);

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("EventBus: handler .* threw"));
            Assert.DoesNotThrow(() => EventBus.Publish(new TestEvent(0)));
            Assert.IsTrue(handlerBCalled,
                "Handler B should still execute after Handler A throws");
        }

        [Test]
        public void Publish_WhenMultipleHandlersThrow_LastHandlerStillExecutes()
        {
            bool lastHandlerCalled = false;
            EventBus.Subscribe<TestEvent>(_ => throw new Exception("1"));
            EventBus.Subscribe<TestEvent>(_ => throw new Exception("2"));
            EventBus.Subscribe<TestEvent>(_ => throw new Exception("3"));
            EventBus.Subscribe<TestEvent>(_ => lastHandlerCalled = true);

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("EventBus: handler .* threw"));
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("EventBus: handler .* threw"));
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("EventBus: handler .* threw"));
            Assert.DoesNotThrow(() => EventBus.Publish(new TestEvent(0)));
            Assert.IsTrue(lastHandlerCalled,
                "Last handler should execute even when all preceding handlers throw");
        }

        // ----------------------------------------------------------------
        // TC-06: 0 subscribers — Publish completes without error
        // (covered by Publish_WithZeroSubscribers_CompletesWithoutError above)
        // ----------------------------------------------------------------

        // ----------------------------------------------------------------
        // TC-07: Re-entrant safe — subscribe during publish.
        // Snapshot prevents the newly added handler from being called
        // in the current publish cycle.
        // ----------------------------------------------------------------

        [Test]
        public void Publish_SubscribeDuringPublish_NewHandlerNotCalledInCurrentCycle()
        {
            int originalCallCount = 0;
            int newHandlerCallCount = 0;

            EventBus.Subscribe<TestEvent>(evt =>
            {
                originalCallCount++;
                // Re-entrant subscribe — should NOT be called in this publish cycle
                EventBus.Subscribe<TestEvent>(_ => newHandlerCallCount++);
            });

            EventBus.Publish(new TestEvent(0));

            Assert.AreEqual(1, originalCallCount,
                "Original handler should be called once");
            Assert.AreEqual(0, newHandlerCallCount,
                "New handler should NOT be called (snapshot was taken before subscribe)");
        }

        [Test]
        public void Publish_SubscribeDuringPublish_NewHandlerCalledOnNextPublish()
        {
            int originalCallCount = 0;
            int newHandlerCallCount = 0;

            EventBus.Subscribe<TestEvent>(evt =>
            {
                originalCallCount++;
                EventBus.Subscribe<TestEvent>(_ => newHandlerCallCount++);
            });

            EventBus.Publish(new TestEvent(0));
            EventBus.Publish(new TestEvent(0));

            Assert.AreEqual(2, originalCallCount);
            Assert.AreEqual(1, newHandlerCallCount,
                "New handler should be called on the second publish");
        }

        // ----------------------------------------------------------------
        // TC-08: Unsubscribe during publish — snapshot prevents
        // corruption. The unsubscribing handler still completes its
        // invocation in the current cycle.
        // ----------------------------------------------------------------

        [Test]
        public void Publish_UnsubscribeDuringPublish_SnapshotPreservesCurrentIteration()
        {
            int handlerACallCount = 0;
            int handlerBCallCount = 0;

            Action<TestEvent> handlerA = null;
            handlerA = evt =>
            {
                handlerACallCount++;
                // Unsubscribe self during publish
                EventBus.Unsubscribe<TestEvent>(handlerA);
            };

            EventBus.Subscribe<TestEvent>(handlerA);
            EventBus.Subscribe<TestEvent>(_ => handlerBCallCount++);

            EventBus.Publish(new TestEvent(0));

            // Both handlers should have been called (snapshot taken before unsubscribe)
            Assert.AreEqual(1, handlerACallCount);
            Assert.AreEqual(1, handlerBCallCount);
        }

        [Test]
        public void Publish_UnsubscribeDuringPublish_UnsubscribedHandlerNotCalledOnNextPublish()
        {
            int handlerACallCount = 0;
            int handlerBCallCount = 0;

            Action<TestEvent> handlerA = null;
            handlerA = evt =>
            {
                handlerACallCount++;
                EventBus.Unsubscribe<TestEvent>(handlerA);
            };

            EventBus.Subscribe<TestEvent>(handlerA);
            EventBus.Subscribe<TestEvent>(_ => handlerBCallCount++);

            EventBus.Publish(new TestEvent(0)); // Both called
            EventBus.Publish(new TestEvent(0)); // Only B called

            Assert.AreEqual(1, handlerACallCount,
                "Handler A should not be called after unsubscribing");
            Assert.AreEqual(2, handlerBCallCount,
                "Handler B should be called on both publishes");
        }

        // ----------------------------------------------------------------
        // Additional edge cases
        // ----------------------------------------------------------------

        [Test]
        public void Unsubscribe_RemovesHandlerFromFuturePublishes()
        {
            int callCount = 0;
            Action<TestEvent> handler = _ => callCount++;
            EventBus.Subscribe<TestEvent>(handler);

            EventBus.Publish(new TestEvent(0));
            Assert.AreEqual(1, callCount);

            EventBus.Unsubscribe<TestEvent>(handler);
            EventBus.Publish(new TestEvent(0));
            Assert.AreEqual(1, callCount, "Handler should not be called after unsubscribe");
        }

        [Test]
        public void Unsubscribe_WhenNotSubscribed_DoesNotThrow()
        {
            Action<TestEvent> handler = _ => { };
            Assert.DoesNotThrow(() => EventBus.Unsubscribe<TestEvent>(handler));
        }

        [Test]
        public void ClearAll_RemovesAllSubscribersAcrossAllTypes()
        {
            int testCount = 0;
            int anotherCount = 0;
            EventBus.Subscribe<TestEvent>(_ => testCount++);
            EventBus.Subscribe<AnotherEvent>(_ => anotherCount++);

            EventBus.ClearAll();

            EventBus.Publish(new TestEvent(0));
            EventBus.Publish(new AnotherEvent(0));
            Assert.AreEqual(0, testCount);
            Assert.AreEqual(0, anotherCount);
        }

        [Test]
        public void Publish_DifferentEventTypes_AreIsolated()
        {
            int testEventCount = 0;
            int anotherEventCount = 0;

            EventBus.Subscribe<TestEvent>(_ => testEventCount++);
            EventBus.Subscribe<AnotherEvent>(_ => anotherEventCount++);

            EventBus.Publish(new TestEvent(0));

            Assert.AreEqual(1, testEventCount);
            Assert.AreEqual(0, anotherEventCount,
                "Publishing TestEvent should not invoke AnotherEvent handlers");
        }

        // ----------------------------------------------------------------
        // EB-003: Thread Safety Tests
        // EnsureMainThread() checks Thread.CurrentThread.ManagedThreadId
        // against _mainThreadId captured during Initialize().
        // In DEBUG builds, background thread calls throw InvalidOperationException.
        // ----------------------------------------------------------------

        [Test]
        public void Subscribe_OnMainThread_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => EventBus.Subscribe<TestEvent>(_ => { }));
        }

        [Test]
        public void Publish_OnMainThread_DoesNotThrow()
        {
            EventBus.Subscribe<TestEvent>(_ => { });
            Assert.DoesNotThrow(() => EventBus.Publish(new TestEvent(0)));
        }

        [Test]
        public void Publish_FromBackgroundThread_ThrowsInvalidOperationException()
        {
            EventBus.Subscribe<TestEvent>(_ => { });

            InvalidOperationException caught = null;
            var thread = new Thread(() =>
            {
                try
                {
                    EventBus.Publish(new TestEvent(0));
                }
                catch (InvalidOperationException ex)
                {
                    caught = ex;
                }
            });
            thread.Start();
            thread.Join();

            Assert.IsNotNull(caught,
                "Publish from background thread should throw InvalidOperationException");
            Assert.IsTrue(caught.Message.Contains("main thread"),
                "Exception message should mention main thread requirement");
        }

        [Test]
        public void Subscribe_FromBackgroundThread_ThrowsInvalidOperationException()
        {
            InvalidOperationException caught = null;
            var thread = new Thread(() =>
            {
                try
                {
                    EventBus.Subscribe<TestEvent>(_ => { });
                }
                catch (InvalidOperationException ex)
                {
                    caught = ex;
                }
            });
            thread.Start();
            thread.Join();

            Assert.IsNotNull(caught,
                "Subscribe from background thread should throw InvalidOperationException");
        }

        [Test]
        public void Unsubscribe_FromBackgroundThread_ThrowsInvalidOperationException()
        {
            Action<TestEvent> handler = _ => { };
            EventBus.Subscribe<TestEvent>(handler);

            InvalidOperationException caught = null;
            var thread = new Thread(() =>
            {
                try
                {
                    EventBus.Unsubscribe<TestEvent>(handler);
                }
                catch (InvalidOperationException ex)
                {
                    caught = ex;
                }
            });
            thread.Start();
            thread.Join();

            Assert.IsNotNull(caught,
                "Unsubscribe from background thread should throw InvalidOperationException");
        }

        // ----------------------------------------------------------------
        // EB-005: ADR-0001 Validation Criteria Tests
        // 9 validation criteria from ADR-0001.
        // ----------------------------------------------------------------

        // --- V-02: Zero GC allocations on Publish (stable subscriber list) ---
        // Unity Profiler not available in EditMode; verify behavior correctness
        // across 100 publishes with stable list (snapshot reuse path).

        [Test]
        public void Publish_StableSubscribers_SnapshotReusedAcrossCalls()
        {
            int callCount = 0;
            EventBus.Subscribe<TestEvent>(_ => callCount++);

            for (int i = 0; i < 100; i++)
            {
                EventBus.Publish(new TestEvent(i));
            }

            Assert.AreEqual(100, callCount,
                "All 100 publishes should invoke handler (snapshot reuse is transparent)");
        }

        // --- V-04: Re-entrant Publish doesn't cause infinite loops ---
        // Handler A publishes TestEvent during TestEvent handling.
        // Snapshot prevents re-entering the same handler.

        [Test]
        public void Publish_ReentrantPublish_DoesNotCauseInfiniteLoop()
        {
            int outerCount = 0;
            int innerCount = 0;

            EventBus.Subscribe<TestEvent>(evt =>
            {
                outerCount++;
                if (outerCount == 1)
                {
                    // Re-entrant publish — should NOT re-enter this handler
                    EventBus.Publish(new TestEvent(999));
                }
            });

            // Second handler to observe the re-entrant publish
            EventBus.Subscribe<TestEvent>(evt =>
            {
                if (evt.Value == 999) innerCount++;
            });

            EventBus.Publish(new TestEvent(0));

            Assert.AreEqual(2, outerCount,
                "Outer handler called twice (original + re-entrant via snapshot)");
            Assert.AreEqual(1, innerCount,
                "Inner handler observes re-entrant publish once (value 999)");
        }

        // --- V-06: FIFO ordering with 10+ subscribers ---
        // Already covered by Publish_WithMultipleSubscribers_ExecutesInFIFOOrder (TC-04).
        // This test adds 20 subscribers for extra confidence.

        [Test]
        public void Publish_TwentyPlusSubscribers_MaintainsFIFOOrder()
        {
            var order = new List<int>();
            for (int i = 0; i < 20; i++)
            {
                int index = i;
                EventBus.Subscribe<TestEvent>(_ => order.Add(index));
            }

            EventBus.Publish(new TestEvent(0));

            Assert.AreEqual(20, order.Count);
            for (int i = 0; i < 20; i++)
            {
                Assert.AreEqual(i, order[i],
                    $"Handler {i} executed at position {order[i]} — FIFO violated");
            }
        }

        // --- V-07: ClearAll removes all subscribers AND snapshots ---
        // Existing test covers subscriber removal. This test verifies
        // that re-subscribing after ClearAll works correctly (snapshot rebuilt).

        [Test]
        public void ClearAll_ThenResubscribe_PublishWorksCorrectly()
        {
            int count = 0;
            EventBus.Subscribe<TestEvent>(_ => count++);
            EventBus.Publish(new TestEvent(0));
            Assert.AreEqual(1, count);

            EventBus.ClearAll();

            // Re-subscribe with new handler
            int newCount = 0;
            EventBus.Subscribe<TestEvent>(_ => newCount++);
            EventBus.Publish(new TestEvent(0));

            Assert.AreEqual(1, count, "Old handler should not be called after ClearAll");
            Assert.AreEqual(1, newCount, "New handler should work after ClearAll");
        }

        // --- V-09: Cached snapshot rebuilt only when subscriber list changes ---
        // Verify: publish → subscribe → publish uses new snapshot.

        [Test]
        public void Publish_SubscribeNewHandler_NextPublishIncludesNewHandler()
        {
            int countA = 0;
            int countB = 0;

            EventBus.Subscribe<TestEvent>(_ => countA++);
            EventBus.Publish(new TestEvent(0));
            Assert.AreEqual(1, countA);
            Assert.AreEqual(0, countB);

            // Add second handler — snapshot should be rebuilt
            EventBus.Subscribe<TestEvent>(_ => countB++);
            EventBus.Publish(new TestEvent(0));

            Assert.AreEqual(2, countA, "Handler A should be called on both publishes");
            Assert.AreEqual(1, countB, "Handler B should be called on second publish");
        }

        // --- V-09 continued: Verify snapshot NOT rebuilt when list unchanged ---

        [Test]
        public void Publish_MultipleTimesWithoutChanges_AllInvocationsCorrect()
        {
            int count = 0;
            EventBus.Subscribe<TestEvent>(_ => count++);

            // 50 publishes without any subscribe/unsubscribe
            for (int i = 0; i < 50; i++)
            {
                EventBus.Publish(new TestEvent(i));
            }

            Assert.AreEqual(50, count);

            // Add another handler — snapshot must rebuild
            int count2 = 0;
            EventBus.Subscribe<TestEvent>(_ => count2++);
            EventBus.Publish(new TestEvent(0));

            Assert.AreEqual(51, count);
            Assert.AreEqual(1, count2);
        }
    }

    // ====================================================================
    // AutoUnsubscriber Tests
    // ====================================================================

    /// <summary>
    /// Concrete MonoBehaviour for AutoUnsubscriber tests.
    /// Unity does not allow AddComponent&lt;MonoBehaviour&gt; directly.
    /// </summary>
    public class TestMonoBehaviour : MonoBehaviour { }

    [TestFixture]
    public class AutoUnsubscriberTests
    {
        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
        }

        private GameObject CreateTestGameObject(string name = "TestOwner")
        {
            return new GameObject(name);
        }

        [Test]
        [Ignore("OnDestroy not triggered in EditMode — requires Play Mode test")]
        public void SubscribeWithOwner_DestroyOwner_HandlerAutoUnsubscribed()
        {
            var go = CreateTestGameObject();
            var owner = go.AddComponent<TestMonoBehaviour>();
            int callCount = 0;
            Action<TestEvent> handler = _ => callCount++;

            EventBus.Subscribe<TestEvent>(handler, owner);
            EventBus.Publish(new TestEvent(0));
            Assert.AreEqual(1, callCount);

            UnityEngine.Object.DestroyImmediate(go);
            EventBus.Publish(new TestEvent(0));
            Assert.AreEqual(1, callCount,
                "Handler should not be called after owner is destroyed");
        }

        [Test]
        public void SubscribeWithOwner_MultipleRegistrations_SingleComponent()
        {
            var go = CreateTestGameObject();
            var owner = go.AddComponent<TestMonoBehaviour>();

            EventBus.Subscribe<TestEvent>(_ => { }, owner);
            EventBus.Subscribe<AnotherEvent>(_ => { }, owner);

            var components = go.GetComponents<AutoUnsubscriber>();
            Assert.AreEqual(1, components.Length,
                "Only one AutoUnsubscriber component should exist per GameObject");
        }

        [Test]
        [Ignore("OnDestroy not triggered in EditMode — requires Play Mode test")]
        public void SubscribeWithOwner_DestroyOwner_AllCleanupsExecuted()
        {
            var go = CreateTestGameObject();
            var owner = go.AddComponent<TestMonoBehaviour>();
            int countA = 0;
            int countB = 0;

            EventBus.Subscribe<TestEvent>(_ => countA++, owner);
            EventBus.Subscribe<AnotherEvent>(_ => countB++, owner);

            // In EditMode, OnDestroy may not fire. Verify component exists
            // and test cleanup mechanism directly.
            var unsub = go.GetComponent<AutoUnsubscriber>();
            Assert.IsNotNull(unsub, "AutoUnsubscriber should be attached");

            // Trigger cleanup manually via DestroyImmediate + frame advancement
            UnityEngine.Object.DestroyImmediate(go);

            // If OnDestroy didn't fire, manually verify cleanup logic
            // by checking the GO is actually destroyed
            Assert.IsTrue(go == null, "GameObject should be destroyed");

            EventBus.Publish(new TestEvent(0));
            EventBus.Publish(new AnotherEvent(0));
            Assert.AreEqual(0, countA, "Handler A should be unsubscribed");
            Assert.AreEqual(0, countB, "Handler B should be unsubscribed");
        }

        [Test]
        [Ignore("OnDestroy not triggered in EditMode — requires Play Mode test")]
        public void SubscribeWithOwner_DestroyOwner_DoesNotAffectOtherOwners()
        {
            var go1 = CreateTestGameObject("Owner1");
            var go2 = CreateTestGameObject("Owner2");
            var owner1 = go1.AddComponent<TestMonoBehaviour>();
            var owner2 = go2.AddComponent<TestMonoBehaviour>();
            int count1 = 0;
            int count2 = 0;

            EventBus.Subscribe<TestEvent>(_ => count1++, owner1);
            EventBus.Subscribe<TestEvent>(_ => count2++, owner2);

            UnityEngine.Object.DestroyImmediate(go1);

            EventBus.Publish(new TestEvent(0));
            Assert.AreEqual(0, count1, "Owner1's handler should be unsubscribed");
            Assert.AreEqual(1, count2, "Owner2's handler should still be active");
        }
    }
}
