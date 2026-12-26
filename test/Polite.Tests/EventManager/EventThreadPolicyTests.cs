using System.Collections.Concurrent;
using System.Threading;

namespace Polite.Tests.EventManagers;

/// <summary>
/// Verifies synchronous <see cref="Event{T}"/> thread policy behavior, including inline publication, captured
/// synchronization context posting, thread pool queueing, and exception propagation rules.
/// </summary>
[TestClass]
public sealed class EventThreadPolicyTests
{
    [TestMethod]
    public void Subscribe_PublishThreadPolicy_InvokesInlineOnPublishingThread()
    {
        Event<int> evt = new();
        bool invoked = false;
        int? callbackThreadId = null;
        using IUnsubscrible handle = evt.Subscribe(
            _ =>
            {
                invoked = true;
                callbackThreadId = Environment.CurrentManagedThreadId;
            },
            EventThreadPolicy.PublishThread);

        int publishThreadId = Environment.CurrentManagedThreadId;
        evt.Publish(1);

        Assert.IsTrue(invoked);
        Assert.AreEqual(publishThreadId, callbackThreadId);
    }

    [TestMethod]
    public void Subscribe_CurrentPolicy_WithoutContext_InvokesInlineOnPublishingThread()
    {
        Event<int> evt = new();
        bool invoked = false;
        int? callbackThreadId = null;
        IUnsubscrible handle;
        using (new SynchronizationContextScope(null))
        {
            handle = evt.Subscribe(
                _ =>
                {
                    invoked = true;
                    callbackThreadId = Environment.CurrentManagedThreadId;
                },
                EventThreadPolicy.Current);
        }

        using (handle)
        {
            int publishThreadId = Environment.CurrentManagedThreadId;
            evt.Publish(1);

            Assert.IsTrue(invoked);
            Assert.AreEqual(publishThreadId, callbackThreadId);
        }
    }

    [TestMethod]
    public void Subscribe_CurrentPolicy_WithoutContext_PropagatesInlineException()
    {
        Event<int> evt = new();
        bool laterCalled = false;
        using (new SynchronizationContextScope(null))
        {
            using IUnsubscrible later = evt.Subscribe(_ => laterCalled = true, EventThreadPolicy.Current);
            using IUnsubscrible thrower = evt.Subscribe(
                _ => throw new InvalidOperationException("inline failure"),
                EventThreadPolicy.Current);

            InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(() => evt.Publish(1));

            Assert.AreEqual("inline failure", exception.Message);
            Assert.IsFalse(laterCalled);
        }
    }

    [TestMethod]
    public void Subscribe_DefaultPolicy_IsCurrent()
    {
        Event<int> evt = new();
        RecordingEventSynchronizationContext context = new();
        List<int> received = new();
        IUnsubscrible handle;
        using (new SynchronizationContextScope(context))
        {
            handle = evt.Subscribe(received.Add);
        }

        using (handle)
        {
            evt.Publish(3);

            Assert.AreEqual(0, received.Count);
            Assert.AreEqual(1, context.PostCount);
            Assert.AreEqual(1, context.PendingCount);

            context.RunNext();
            CollectionAssert.AreEqual(new[] { 3 }, received);
        }
    }

    [TestMethod]
    public void Subscribe_CurrentPolicy_WithContext_PostsCallbackInsteadOfInvokingInline()
    {
        Event<int> evt = new();
        RecordingEventSynchronizationContext context = new();
        List<int> received = new();
        IUnsubscrible handle;
        using (new SynchronizationContextScope(context))
        {
            handle = evt.Subscribe(received.Add, EventThreadPolicy.Current);
        }

        using (handle)
        {
            evt.Publish(7);

            Assert.AreEqual(0, received.Count);
            Assert.AreEqual(1, context.PostCount);
            Assert.AreEqual(1, context.PendingCount);

            context.RunNext();
            CollectionAssert.AreEqual(new[] { 7 }, received);
            Assert.AreEqual(0, context.PendingCount);
        }
    }

    [TestMethod]
    public async Task Subscribe_CurrentPolicy_WithContext_PostsWhenPublishedFromAnotherThread()
    {
        Event<int> evt = new();
        RecordingEventSynchronizationContext context = new();
        List<int> received = new();
        IUnsubscrible handle;
        using (new SynchronizationContextScope(context))
        {
            handle = evt.Subscribe(received.Add, EventThreadPolicy.Current);
        }

        using (handle)
        {
            await Task.Run(() => evt.Publish(11));

            Assert.AreEqual(0, received.Count);
            Assert.AreEqual(1, context.PostCount);
            Assert.AreEqual(1, context.PendingCount);

            context.RunNext();
            CollectionAssert.AreEqual(new[] { 11 }, received);
        }
    }

    [TestMethod]
    public void Subscribe_CurrentPolicy_CapturesContextAtSubscriptionTime()
    {
        Event<int> evt = new();
        RecordingEventSynchronizationContext subscribeContext = new();
        RecordingEventSynchronizationContext publishContext = new();
        List<int> received = new();
        IUnsubscrible handle;
        using (new SynchronizationContextScope(subscribeContext))
        {
            handle = evt.Subscribe(received.Add, EventThreadPolicy.Current);
        }

        using (handle)
        {
            using (new SynchronizationContextScope(publishContext))
            {
                evt.Publish(8);
            }

            Assert.AreEqual(1, subscribeContext.PostCount);
            Assert.AreEqual(0, publishContext.PostCount);
            Assert.AreEqual(0, received.Count);

            subscribeContext.RunNext();
            CollectionAssert.AreEqual(new[] { 8 }, received);
        }
    }

    [TestMethod]
    public void Subscribe_CurrentPolicy_WithoutCapturedContext_IgnoresPublishTimeContext()
    {
        Event<int> evt = new();
        List<int> received = new();
        IUnsubscrible handle;
        using (new SynchronizationContextScope(null))
        {
            handle = evt.Subscribe(received.Add, EventThreadPolicy.Current);
        }

        using (handle)
        {
            RecordingEventSynchronizationContext publishContext = new();
            using (new SynchronizationContextScope(publishContext))
            {
                evt.Publish(9);
            }

            CollectionAssert.AreEqual(new[] { 9 }, received);
            Assert.AreEqual(0, publishContext.PostCount);
        }
    }

    [TestMethod]
    public void Subscribe_CurrentPolicy_PostThrows_PropagatesExceptionAndStopsDispatch()
    {
        Event<int> evt = new();
        bool earlierCalled = false;
        using IUnsubscrible earlier = evt.Subscribe(_ => earlierCalled = true, EventThreadPolicy.PublishThread);
        IUnsubscrible thrower;
        using (new SynchronizationContextScope(new ThrowingEventSynchronizationContext()))
        {
            thrower = evt.Subscribe(_ => { }, EventThreadPolicy.Current);
        }

        using (thrower)
        {
            InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(() => evt.Publish(1));

            Assert.AreEqual("post failed", exception.Message);
            Assert.IsFalse(earlierCalled);
        }
    }

    [TestMethod]
    public void Subscribe_CurrentPolicy_DiscardingContext_NeverInvokesCallback()
    {
        Event<int> evt = new();
        int count = 0;
        IUnsubscrible handle;
        using (new SynchronizationContextScope(new DiscardingEventSynchronizationContext()))
        {
            handle = evt.Subscribe(_ => count++, EventThreadPolicy.Current);
        }

        using (handle)
        {
            evt.Publish(1);

            Assert.AreEqual(0, count);
        }
    }

    [TestMethod]
    public void Subscribe_CurrentPolicy_InlineContext_InvokesDuringPublish()
    {
        Event<int> evt = new();
        List<int> received = new();
        IUnsubscrible handle;
        using (new SynchronizationContextScope(new InlineEventSynchronizationContext()))
        {
            handle = evt.Subscribe(received.Add, EventThreadPolicy.Current);
        }

        using (handle)
        {
            evt.Publish(5);

            CollectionAssert.AreEqual(new[] { 5 }, received);
        }
    }

    [TestMethod]
    public void Subscribe_CurrentPolicy_PostedCallbackExceptionOccursWhenContextRunsCallback()
    {
        Event<int> evt = new();
        RecordingEventSynchronizationContext context = new();
        IUnsubscrible handle;
        using (new SynchronizationContextScope(context))
        {
            handle = evt.Subscribe(
                _ => throw new InvalidOperationException("callback failure"),
                EventThreadPolicy.Current);
        }

        using (handle)
        {
            evt.Publish(1);
            Assert.AreEqual(1, context.PostCount);

            InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(() => context.RunNext());

            Assert.AreEqual("callback failure", exception.Message);
        }
    }

    [TestMethod]
    public void Subscribe_NewThreadPolicy_QueuesCallbackAndDoesNotBlockPublish()
    {
        Event<int> evt = new();
        using ManualResetEventSlim entered = new(false);
        using ManualResetEventSlim release = new(false);
        int received = 0;
        int callbackThreadId = 0;
        TaskCompletionSource<bool> completed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using IUnsubscrible handle = evt.Subscribe(
            value =>
            {
                received = value;
                callbackThreadId = Environment.CurrentManagedThreadId;
                entered.Set();
                release.Wait(TimeSpan.FromSeconds(5));
                completed.TrySetResult(true);
            },
            EventThreadPolicy.NewThread);

        int publishThreadId = Environment.CurrentManagedThreadId;
        evt.Publish(42);

        Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(5)));
        Assert.AreEqual(42, received);
        Assert.AreNotEqual(publishThreadId, callbackThreadId);
        Assert.IsFalse(completed.Task.IsCompleted);

        release.Set();
        Assert.IsTrue(completed.Task.Wait(TimeSpan.FromSeconds(5)));
    }

    [TestMethod]
    public void Subscribe_NewThreadPolicy_InvokesAllQueuedSubscribers()
    {
        Event<int> evt = new();
        ConcurrentBag<int> values = new();
        using CountdownEvent countdown = new(3);
        using IUnsubscrible first = evt.Subscribe(
            value =>
            {
                values.Add(value);
                countdown.Signal();
            },
            EventThreadPolicy.NewThread);
        using IUnsubscrible second = evt.Subscribe(
            value =>
            {
                values.Add(value);
                countdown.Signal();
            },
            EventThreadPolicy.NewThread);
        using IUnsubscrible third = evt.Subscribe(
            value =>
            {
                values.Add(value);
                countdown.Signal();
            },
            EventThreadPolicy.NewThread);

        evt.Publish(5);

        Assert.IsTrue(countdown.Wait(TimeSpan.FromSeconds(5)));
        Assert.AreEqual(3, values.Count);
        Assert.IsTrue(values.All(value => value == 5));
    }

    [TestMethod]
    public void Subscribe_NewThreadPolicy_UnsubscribeDoesNotCancelQueuedCallback()
    {
        Event<int> evt = new();
        using ManualResetEventSlim started = new(false);
        using ManualResetEventSlim release = new(false);
        int callCount = 0;
        TaskCompletionSource<bool> completed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        IUnsubscrible handle = evt.Subscribe(
            _ =>
            {
                Interlocked.Increment(ref callCount);
                started.Set();
                release.Wait(TimeSpan.FromSeconds(5));
                completed.TrySetResult(true);
            },
            EventThreadPolicy.NewThread);

        evt.Publish(1);
        Assert.IsTrue(started.Wait(TimeSpan.FromSeconds(5)));
        handle.Unsubscribe();
        Assert.IsFalse(completed.Task.IsCompleted);

        release.Set();
        Assert.IsTrue(completed.Task.Wait(TimeSpan.FromSeconds(5)));
        Assert.AreEqual(1, callCount);
    }
}
