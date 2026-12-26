using System.Threading;

namespace Polite.Tests.EventManagers;

/// <summary>
/// Verifies asynchronous <see cref="AsyncEvent{T}"/> thread policy behavior, including inline publication,
/// captured synchronization context posting with completion bridging, thread pool dispatch, and exception mapping.
/// </summary>
[TestClass]
public sealed class AsyncEventThreadPolicyTests
{
    [TestMethod]
    public async Task Subscribe_PublishThreadPolicy_AwaitsInlineCallback()
    {
        AsyncEvent<int> evt = new();
        int callbackThreadId = 0;
        int received = 0;
        using IUnsubscrible handle = evt.Subscribe(
            value =>
            {
                callbackThreadId = Environment.CurrentManagedThreadId;
                received = value;
                return Task.CompletedTask;
            },
            EventThreadPolicy.PublishThread);

        int publishThreadId = Environment.CurrentManagedThreadId;
        await evt.PublishAsync(1);

        Assert.AreEqual(1, received);
        Assert.AreEqual(publishThreadId, callbackThreadId);
    }

    [TestMethod]
    public async Task Subscribe_CurrentPolicy_WithoutContext_AwaitsCallbackDirectly()
    {
        AsyncEvent<int> evt = new();
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        bool callbackCompleted = false;
        IUnsubscrible handle;
        using (new SynchronizationContextScope(null))
        {
            handle = evt.Subscribe(
                async _ =>
                {
                    started.TrySetResult(true);
                    await release.Task.ConfigureAwait(false);
                    callbackCompleted = true;
                },
                EventThreadPolicy.Current);
        }

        using (handle)
        {
            ValueTask publish = evt.PublishAsync(1);
            await started.Task.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.IsFalse(publish.IsCompleted);
            Assert.IsFalse(callbackCompleted);

            release.TrySetResult(true);
            await publish;

            Assert.IsTrue(callbackCompleted);
        }
    }

    [TestMethod]
    public async Task Subscribe_CurrentPolicy_WithContext_PostsCallbackAndWaitsForCompletion()
    {
        AsyncEvent<int> evt = new();
        RecordingEventSynchronizationContext context = new();
        List<int> received = new();
        IUnsubscrible handle;
        using (new SynchronizationContextScope(context))
        {
            handle = evt.Subscribe(
                value =>
                {
                    received.Add(value);
                    return Task.CompletedTask;
                },
                EventThreadPolicy.Current);
        }

        using (handle)
        {
            ValueTask publish = evt.PublishAsync(5);

            Assert.AreEqual(0, received.Count);
            Assert.AreEqual(1, context.PostCount);
            Assert.AreEqual(1, context.PendingCount);
            Assert.IsFalse(publish.IsCompleted);

            context.RunNext();

            CollectionAssert.AreEqual(new[] { 5 }, received);
            await publish;
            Assert.IsTrue(publish.IsCompleted);
        }
    }

    [TestMethod]
    public async Task Subscribe_CurrentPolicy_WithContext_AwaitsAsynchronousCallback()
    {
        AsyncEvent<int> evt = new();
        RecordingEventSynchronizationContext context = new();
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        bool callbackCompleted = false;
        IUnsubscrible handle;
        using (new SynchronizationContextScope(context))
        {
            handle = evt.Subscribe(
                async _ =>
                {
                    await release.Task.ConfigureAwait(false);
                    callbackCompleted = true;
                },
                EventThreadPolicy.Current);
        }

        using (handle)
        {
            ValueTask publish = evt.PublishAsync(1);

            Assert.IsFalse(publish.IsCompleted);
            context.RunNext();
            Assert.IsFalse(publish.IsCompleted);
            Assert.IsFalse(callbackCompleted);

            release.TrySetResult(true);
            await publish;

            Assert.IsTrue(callbackCompleted);
        }
    }

    [TestMethod]
    public async Task Subscribe_CurrentPolicy_WithContext_CallbackExceptionFaultsPublish()
    {
        AsyncEvent<int> evt = new();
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
            ValueTask publish = evt.PublishAsync(1);
            context.RunNext();

            InvalidOperationException exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
                async () => await publish);

            Assert.AreEqual("callback failure", exception.Message);
        }
    }

    [TestMethod]
    public async Task Subscribe_CurrentPolicy_WithContext_FaultedTaskFaultsPublish()
    {
        AsyncEvent<int> evt = new();
        RecordingEventSynchronizationContext context = new();
        IUnsubscrible handle;
        using (new SynchronizationContextScope(context))
        {
            handle = evt.Subscribe(
                _ => Task.FromException(new InvalidOperationException("faulted task")),
                EventThreadPolicy.Current);
        }

        using (handle)
        {
            ValueTask publish = evt.PublishAsync(1);
            context.RunNext();

            InvalidOperationException exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
                async () => await publish);

            Assert.AreEqual("faulted task", exception.Message);
        }
    }

    [TestMethod]
    public async Task Subscribe_CurrentPolicy_WithContext_CanceledTaskCancelsPublish()
    {
        AsyncEvent<int> evt = new();
        RecordingEventSynchronizationContext context = new();
        IUnsubscrible handle;
        using (new SynchronizationContextScope(context))
        {
            handle = evt.Subscribe(
                _ => Task.FromCanceled(new CancellationToken(true)),
                EventThreadPolicy.Current);
        }

        using (handle)
        {
            ValueTask publish = evt.PublishAsync(1);
            context.RunNext();

            await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await publish);
        }
    }

    [TestMethod]
    public async Task Subscribe_CurrentPolicy_WithContext_OperationCanceledExceptionCancelsPublish()
    {
        AsyncEvent<int> evt = new();
        RecordingEventSynchronizationContext context = new();
        IUnsubscrible handle;
        using (new SynchronizationContextScope(context))
        {
            handle = evt.Subscribe(
                _ => throw new OperationCanceledException("cancelled"),
                EventThreadPolicy.Current);
        }

        using (handle)
        {
            ValueTask publish = evt.PublishAsync(1);
            context.RunNext();

            await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await publish);
        }
    }

    [TestMethod]
    public async Task Subscribe_CurrentPolicy_WithContext_PostsWhenPublishedFromAnotherThread()
    {
        AsyncEvent<int> evt = new();
        RecordingEventSynchronizationContext context = new();
        List<int> received = new();
        IUnsubscrible handle;
        using (new SynchronizationContextScope(context))
        {
            handle = evt.Subscribe(
                value =>
                {
                    received.Add(value);
                    return Task.CompletedTask;
                },
                EventThreadPolicy.Current);
        }

        using (handle)
        {
            ValueTask publish = default;
            await Task.Run(() =>
            {
                publish = evt.PublishAsync(11);
            });

            Assert.AreEqual(0, received.Count);
            Assert.AreEqual(1, context.PostCount);
            Assert.AreEqual(1, context.PendingCount);
            Assert.IsFalse(publish.IsCompleted);

            context.RunNext();
            await publish;
            CollectionAssert.AreEqual(new[] { 11 }, received);
        }
    }

    [TestMethod]
    public async Task Subscribe_CurrentPolicy_CapturesContextAtSubscriptionTime()
    {
        AsyncEvent<int> evt = new();
        RecordingEventSynchronizationContext subscribeContext = new();
        RecordingEventSynchronizationContext publishContext = new();
        List<int> received = new();
        IUnsubscrible handle;
        using (new SynchronizationContextScope(subscribeContext))
        {
            handle = evt.Subscribe(
                value =>
                {
                    received.Add(value);
                    return Task.CompletedTask;
                },
                EventThreadPolicy.Current);
        }

        using (handle)
        {
            ValueTask publish;
            using (new SynchronizationContextScope(publishContext))
            {
                publish = evt.PublishAsync(8);
            }

            Assert.AreEqual(1, subscribeContext.PostCount);
            Assert.AreEqual(0, publishContext.PostCount);
            Assert.AreEqual(0, received.Count);

            subscribeContext.RunNext();
            await publish;
            CollectionAssert.AreEqual(new[] { 8 }, received);
        }
    }

    [TestMethod]
    public async Task Subscribe_CurrentPolicy_WithoutCapturedContext_IgnoresPublishTimeContext()
    {
        AsyncEvent<int> evt = new();
        List<int> received = new();
        IUnsubscrible handle;
        using (new SynchronizationContextScope(null))
        {
            handle = evt.Subscribe(
                value =>
                {
                    received.Add(value);
                    return Task.CompletedTask;
                },
                EventThreadPolicy.Current);
        }

        using (handle)
        {
            RecordingEventSynchronizationContext publishContext = new();
            using (new SynchronizationContextScope(publishContext))
            {
                await evt.PublishAsync(9);
            }

            CollectionAssert.AreEqual(new[] { 9 }, received);
            Assert.AreEqual(0, publishContext.PostCount);
        }
    }

    [TestMethod]
    public async Task Subscribe_CurrentPolicy_PostThrows_FaultsPublishAndStopsDispatch()
    {
        AsyncEvent<int> evt = new();
        bool earlierCalled = false;
        using IUnsubscrible earlier = evt.Subscribe(
            _ =>
            {
                earlierCalled = true;
                return Task.CompletedTask;
            },
            EventThreadPolicy.PublishThread);
        IUnsubscrible thrower;
        using (new SynchronizationContextScope(new ThrowingEventSynchronizationContext()))
        {
            thrower = evt.Subscribe(_ => Task.CompletedTask, EventThreadPolicy.Current);
        }

        using (thrower)
        {
            InvalidOperationException exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
                async () => await evt.PublishAsync(1));

            Assert.AreEqual("post failed", exception.Message);
            Assert.IsFalse(earlierCalled);
        }
    }

    [TestMethod]
    public void Subscribe_CurrentPolicy_DiscardingContext_PublishNeverCompletes()
    {
        AsyncEvent<int> evt = new();
        int count = 0;
        IUnsubscrible handle;
        using (new SynchronizationContextScope(new DiscardingEventSynchronizationContext()))
        {
            handle = evt.Subscribe(
                _ =>
                {
                    count++;
                    return Task.CompletedTask;
                },
                EventThreadPolicy.Current);
        }

        using (handle)
        {
            ValueTask publish = evt.PublishAsync(1);

            Assert.AreEqual(0, count);
            Assert.IsFalse(publish.IsCompleted);
        }
    }

    [TestMethod]
    public async Task Subscribe_CurrentPolicy_InlineContext_AwaitsCallbackDuringPublish()
    {
        AsyncEvent<int> evt = new();
        int received = 0;
        IUnsubscrible handle;
        using (new SynchronizationContextScope(new InlineEventSynchronizationContext()))
        {
            handle = evt.Subscribe(
                value =>
                {
                    received = value;
                    return Task.CompletedTask;
                },
                EventThreadPolicy.Current);
        }

        using (handle)
        {
            await evt.PublishAsync(5);

            Assert.AreEqual(5, received);
        }
    }

    [TestMethod]
    public async Task Subscribe_CurrentPolicy_WithContext_PostsSubscribersSequentially()
    {
        AsyncEvent<int> evt = new();
        RecordingEventSynchronizationContext context = new();
        List<int> order = new();
        IUnsubscrible first;
        IUnsubscrible second;
        using (new SynchronizationContextScope(context))
        {
            first = evt.Subscribe(
                _ =>
                {
                    order.Add(1);
                    return Task.CompletedTask;
                },
                EventThreadPolicy.Current);
            second = evt.Subscribe(
                _ =>
                {
                    order.Add(2);
                    return Task.CompletedTask;
                },
                EventThreadPolicy.Current);
        }

        using (first)
        using (second)
        {
            ValueTask publish = evt.PublishAsync(0);

            Assert.AreEqual(1, context.PostCount);
            context.RunNext();
            Assert.IsTrue(SpinWait.SpinUntil(() => context.PostCount == 2, TimeSpan.FromSeconds(5)));
            CollectionAssert.AreEqual(new[] { 2 }, order);

            context.RunNext();
            await publish;
            CollectionAssert.AreEqual(new[] { 2, 1 }, order);
        }
    }

    [TestMethod]
    public async Task Subscribe_CurrentPolicy_WithContext_FaultedCallbackStopsLaterSubscribers()
    {
        AsyncEvent<int> evt = new();
        RecordingEventSynchronizationContext context = new();
        int normalCallCount = 0;
        IUnsubscrible normal;
        IUnsubscrible thrower;
        using (new SynchronizationContextScope(context))
        {
            normal = evt.Subscribe(
                _ =>
                {
                    normalCallCount++;
                    return Task.CompletedTask;
                },
                EventThreadPolicy.Current);
            thrower = evt.Subscribe(
                _ => Task.FromException(new InvalidOperationException("stop")),
                EventThreadPolicy.Current);
        }

        using (normal)
        using (thrower)
        {
            ValueTask publish = evt.PublishAsync(0);
            context.RunNext();

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () => await publish);
            Assert.AreEqual(0, normalCallCount);
            Assert.AreEqual(1, context.PostCount);
        }
    }

    [TestMethod]
    public async Task Subscribe_DefaultPolicy_IsCurrent()
    {
        AsyncEvent<int> evt = new();
        RecordingEventSynchronizationContext context = new();
        List<int> received = new();
        IUnsubscrible handle;
        using (new SynchronizationContextScope(context))
        {
            handle = evt.Subscribe(value =>
            {
                received.Add(value);
                return Task.CompletedTask;
            });
        }

        using (handle)
        {
            ValueTask publish = evt.PublishAsync(3);

            Assert.AreEqual(0, received.Count);
            Assert.AreEqual(1, context.PostCount);

            context.RunNext();
            await publish;
            CollectionAssert.AreEqual(new[] { 3 }, received);
        }
    }

    [TestMethod]
    public async Task Subscribe_NewThreadPolicy_InvokesCallbackOnThreadPool()
    {
        AsyncEvent<int> evt = new();
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int received = 0;
        bool callbackOnThreadPool = false;
        using IUnsubscrible handle = evt.Subscribe(
            value =>
            {
                received = value;
                callbackOnThreadPool = Thread.CurrentThread.IsThreadPoolThread;
                started.TrySetResult(true);
                release.Task.GetAwaiter().GetResult();
                return Task.CompletedTask;
            },
            EventThreadPolicy.NewThread);

        ValueTask publish = evt.PublishAsync(7);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.AreEqual(7, received);
        Assert.IsTrue(callbackOnThreadPool);
        Assert.IsFalse(publish.IsCompleted);

        release.TrySetResult(true);
        await publish;
    }

    [TestMethod]
    public async Task Subscribe_NewThreadPolicy_DoesNotAwaitAsyncCallbackCompletion()
    {
        AsyncEvent<int> evt = new();
        TaskCompletionSource<bool> callbackStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> callbackCompleted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using IUnsubscrible handle = evt.Subscribe(
            async _ =>
            {
                callbackStarted.TrySetResult(true);
                await release.Task.ConfigureAwait(false);
                callbackCompleted.TrySetResult(true);
            },
            EventThreadPolicy.NewThread);

        await evt.PublishAsync(1);
        await callbackStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.IsFalse(callbackCompleted.Task.IsCompleted);

        release.TrySetResult(true);
        await callbackCompleted.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [TestMethod]
    public async Task Subscribe_NewThreadPolicy_MultipleSubscribersAreAllInvoked()
    {
        AsyncEvent<int> evt = new();
        TaskCompletionSource<bool>[] completions =
        [
            new(TaskCreationOptions.RunContinuationsAsynchronously),
            new(TaskCreationOptions.RunContinuationsAsynchronously),
            new(TaskCreationOptions.RunContinuationsAsynchronously),
        ];
        List<IUnsubscrible> handles = new();
        for (int i = 0; i < completions.Length; i++)
        {
            TaskCompletionSource<bool> completion = completions[i];
            handles.Add(evt.Subscribe(
                _ =>
                {
                    completion.TrySetResult(true);
                    return Task.CompletedTask;
                },
                EventThreadPolicy.NewThread));
        }

        try
        {
            await evt.PublishAsync(1);
            await Task.WhenAll(completions.Select(completion => completion.Task))
                .WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            foreach (IUnsubscrible handle in handles)
            {
                handle.Dispose();
            }
        }
    }
}
