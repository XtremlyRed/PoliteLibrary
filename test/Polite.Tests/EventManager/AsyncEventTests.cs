namespace Polite.Tests.EventManagers;

/// <summary>
/// Verifies asynchronous <see cref="AsyncEvent{T}"/> subscription, channel routing, sequential reverse-order
/// publication, snapshot semantics, unsubscription, and argument validation.
/// </summary>
[TestClass]
public sealed class AsyncEventTests
{
    [TestMethod]
    public async Task PublishAsync_WithNoSubscribers_CompletesWithoutError()
    {
        AsyncEvent<int> evt = new();

        await evt.PublishAsync(1);
        await evt.PublishAsync("channel", 2);

        int received = 0;
        using IUnsubscrible handle = evt.Subscribe(value =>
        {
            received = value;
            return Task.CompletedTask;
        });
        await evt.PublishAsync(3);
        Assert.AreEqual(3, received);
    }

    [TestMethod]
    public async Task Subscribe_CommonChannel_ReceivesPublishedValues()
    {
        AsyncEvent<string> evt = new();
        List<string> received = new();
        using IUnsubscrible handle = evt.Subscribe(value =>
        {
            received.Add(value);
            return Task.CompletedTask;
        });

        await evt.PublishAsync("first");
        await evt.PublishAsync("second");

        CollectionAssert.AreEqual(new[] { "first", "second" }, received);
    }

    [TestMethod]
    public async Task Subscribe_CommonChannel_AwaitsAsynchronousCallback()
    {
        AsyncEvent<int> evt = new();
        List<int> received = new();
        using IUnsubscrible handle = evt.Subscribe(async value =>
        {
            await Task.Yield();
            received.Add(value);
        });

        await evt.PublishAsync(1);
        await evt.PublishAsync(2);

        CollectionAssert.AreEqual(new[] { 1, 2 }, received);
    }

    [TestMethod]
    public async Task Subscribe_CommonChannel_DeliversNullPayloadForReferenceType()
    {
        AsyncEvent<string?> evt = new();
        string? received = "not-null";
        using IUnsubscrible handle = evt.Subscribe(value =>
        {
            received = value;
            return Task.CompletedTask;
        });

        await evt.PublishAsync(null);

        Assert.IsNull(received);
    }

    [TestMethod]
    public async Task PublishAsync_AwaitsSubscriberBeforeCompleting()
    {
        AsyncEvent<int> evt = new();
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        bool callbackCompleted = false;
        using IUnsubscrible handle = evt.Subscribe(async _ =>
        {
            started.TrySetResult(true);
            await release.Task.ConfigureAwait(false);
            callbackCompleted = true;
        });

        ValueTask publish = evt.PublishAsync(1);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.IsFalse(publish.IsCompleted);
        Assert.IsFalse(callbackCompleted);

        release.TrySetResult(true);
        await publish;

        Assert.IsTrue(callbackCompleted);
    }

    [TestMethod]
    public async Task Subscribe_NamedChannel_ReceivesOnlyMatchingChannelPublications()
    {
        AsyncEvent<int> evt = new();
        List<int> common = new();
        List<int> alpha = new();
        List<int> beta = new();
        using IUnsubscrible commonHandle = evt.Subscribe(value =>
        {
            common.Add(value);
            return Task.CompletedTask;
        });
        using IUnsubscrible alphaHandle = evt.Subscribe("alpha", value =>
        {
            alpha.Add(value);
            return Task.CompletedTask;
        });
        using IUnsubscrible betaHandle = evt.Subscribe("beta", value =>
        {
            beta.Add(value);
            return Task.CompletedTask;
        });

        await evt.PublishAsync(1);
        await evt.PublishAsync("alpha", 2);
        await evt.PublishAsync("beta", 3);
        await evt.PublishAsync("missing", 4);

        CollectionAssert.AreEqual(new[] { 1 }, common);
        CollectionAssert.AreEqual(new[] { 2 }, alpha);
        CollectionAssert.AreEqual(new[] { 3 }, beta);
    }

    [TestMethod]
    public async Task Subscribe_NamedChannel_IsCaseSensitive()
    {
        AsyncEvent<int> evt = new();
        List<string> received = new();
        using IUnsubscrible lowerHandle = evt.Subscribe("alpha", value =>
        {
            received.Add($"lower:{value}");
            return Task.CompletedTask;
        });
        using IUnsubscrible upperHandle = evt.Subscribe("Alpha", value =>
        {
            received.Add($"upper:{value}");
            return Task.CompletedTask;
        });

        await evt.PublishAsync("alpha", 1);
        await evt.PublishAsync("Alpha", 2);

        CollectionAssert.AreEqual(new[] { "lower:1", "upper:2" }, received);
    }

    [TestMethod]
    public async Task Subscribe_EmptyChannelName_IsDistinctFromCommonChannel()
    {
        AsyncEvent<int> evt = new();
        List<int> common = new();
        List<int> empty = new();
        using IUnsubscrible commonHandle = evt.Subscribe(value =>
        {
            common.Add(value);
            return Task.CompletedTask;
        });
        using IUnsubscrible emptyHandle = evt.Subscribe(string.Empty, value =>
        {
            empty.Add(value);
            return Task.CompletedTask;
        });

        await evt.PublishAsync(1);
        await evt.PublishAsync(string.Empty, 2);

        CollectionAssert.AreEqual(new[] { 1 }, common);
        CollectionAssert.AreEqual(new[] { 2 }, empty);
    }

    [TestMethod]
    public async Task PublishAsync_InvokesSubscribersInReverseSubscriptionOrder()
    {
        AsyncEvent<int> evt = new();
        List<int> order = new();
        using IUnsubscrible first = evt.Subscribe(_ =>
        {
            order.Add(1);
            return Task.CompletedTask;
        });
        using IUnsubscrible second = evt.Subscribe(_ =>
        {
            order.Add(2);
            return Task.CompletedTask;
        });
        using IUnsubscrible third = evt.Subscribe(_ =>
        {
            order.Add(3);
            return Task.CompletedTask;
        });

        await evt.PublishAsync(0);

        CollectionAssert.AreEqual(new[] { 3, 2, 1 }, order);
    }

    [TestMethod]
    public async Task PublishAsync_NamedChannel_InvokesSubscribersInReverseSubscriptionOrder()
    {
        AsyncEvent<int> evt = new();
        List<int> order = new();
        using IUnsubscrible first = evt.Subscribe("channel", _ =>
        {
            order.Add(1);
            return Task.CompletedTask;
        });
        using IUnsubscrible second = evt.Subscribe("channel", _ =>
        {
            order.Add(2);
            return Task.CompletedTask;
        });
        using IUnsubscrible third = evt.Subscribe("channel", _ =>
        {
            order.Add(3);
            return Task.CompletedTask;
        });

        await evt.PublishAsync("channel", 0);

        CollectionAssert.AreEqual(new[] { 3, 2, 1 }, order);
    }

    [TestMethod]
    public async Task PublishAsync_AwaitsSubscribersSequentiallyInReverseOrder()
    {
        AsyncEvent<int> evt = new();
        List<string> trace = new();
        TaskCompletionSource<bool> firstStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> releaseFirst = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using IUnsubscrible first = evt.Subscribe(async _ =>
        {
            firstStarted.TrySetResult(true);
            await releaseFirst.Task.ConfigureAwait(false);
            trace.Add("first");
        });
        using IUnsubscrible second = evt.Subscribe(async _ =>
        {
            await Task.Yield();
            trace.Add("second");
        });

        ValueTask publish = evt.PublishAsync(1);
        await firstStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        CollectionAssert.AreEqual(new[] { "second" }, trace);
        Assert.IsFalse(publish.IsCompleted);

        releaseFirst.TrySetResult(true);
        await publish;

        CollectionAssert.AreEqual(new[] { "second", "first" }, trace);
    }

    [TestMethod]
    public async Task Subscribe_DuplicateCallback_CreatesIndependentSubscriptions()
    {
        AsyncEvent<int> evt = new();
        int count = 0;
        Func<int, Task> callback = _ =>
        {
            Interlocked.Increment(ref count);
            return Task.CompletedTask;
        };
        IUnsubscrible first = evt.Subscribe(callback);
        IUnsubscrible second = evt.Subscribe(callback);

        await evt.PublishAsync(0);
        Assert.AreEqual(2, count);

        first.Unsubscribe();
        await evt.PublishAsync(0);
        Assert.AreEqual(3, count);

        second.Unsubscribe();
        await evt.PublishAsync(0);
        Assert.AreEqual(3, count);
    }

    [TestMethod]
    public async Task Unsubscribe_StopsFutureNotifications()
    {
        AsyncEvent<int> evt = new();
        int count = 0;
        IUnsubscrible handle = evt.Subscribe(_ =>
        {
            count++;
            return Task.CompletedTask;
        });

        await evt.PublishAsync(1);
        handle.Unsubscribe();
        await evt.PublishAsync(2);

        Assert.AreEqual(1, count);
    }

    [TestMethod]
    public async Task Dispose_StopsFutureNotifications()
    {
        AsyncEvent<int> evt = new();
        int count = 0;
        IUnsubscrible handle = evt.Subscribe(_ =>
        {
            count++;
            return Task.CompletedTask;
        });

        await evt.PublishAsync(1);
        handle.Dispose();
        await evt.PublishAsync(2);

        Assert.AreEqual(1, count);
    }

    [TestMethod]
    public async Task Unsubscribe_IsIdempotentAndDoesNotAffectOtherSubscribers()
    {
        AsyncEvent<int> evt = new();
        int firstCount = 0;
        int secondCount = 0;
        IUnsubscrible first = evt.Subscribe(_ =>
        {
            firstCount++;
            return Task.CompletedTask;
        });
        using IUnsubscrible second = evt.Subscribe(_ =>
        {
            secondCount++;
            return Task.CompletedTask;
        });

        first.Unsubscribe();
        first.Unsubscribe();
        first.Dispose();
        await evt.PublishAsync(1);

        Assert.AreEqual(0, firstCount);
        Assert.AreEqual(1, secondCount);
    }

    [TestMethod]
    public async Task Dispose_ThenUnsubscribe_IsNoOp()
    {
        AsyncEvent<int> evt = new();
        int count = 0;
        IUnsubscrible handle = evt.Subscribe(_ =>
        {
            count++;
            return Task.CompletedTask;
        });

        handle.Dispose();
        handle.Unsubscribe();
        handle.Dispose();
        await evt.PublishAsync(1);

        Assert.AreEqual(0, count);
    }

    [TestMethod]
    public async Task Unsubscribe_AllSubscribersFromNamedChannel_AllowsChannelReuse()
    {
        AsyncEvent<int> evt = new();
        List<int> first = new();
        List<int> second = new();
        IUnsubscrible firstHandle = evt.Subscribe("channel", value =>
        {
            first.Add(value);
            return Task.CompletedTask;
        });
        firstHandle.Unsubscribe();
        using IUnsubscrible secondHandle = evt.Subscribe("channel", value =>
        {
            second.Add(value);
            return Task.CompletedTask;
        });

        await evt.PublishAsync("channel", 5);
        Assert.AreEqual(0, first.Count);
        CollectionAssert.AreEqual(new[] { 5 }, second);

        firstHandle.Dispose();
        await evt.PublishAsync("channel", 6);
        CollectionAssert.AreEqual(new[] { 5, 6 }, second);
    }

    [TestMethod]
    public async Task PublishAsync_SubscribingDuringPublish_DoesNotInvokeNewSubscriberUntilNextPublish()
    {
        AsyncEvent<int> evt = new();
        List<string> calls = new();
        IUnsubscrible? lateHandle = null;
        using IUnsubscrible first = evt.Subscribe(value =>
        {
            calls.Add($"first:{value}");
            lateHandle ??= evt.Subscribe(lateValue =>
            {
                calls.Add($"late:{lateValue}");
                return Task.CompletedTask;
            });
            return Task.CompletedTask;
        });

        await evt.PublishAsync(1);
        CollectionAssert.AreEqual(new[] { "first:1" }, calls);

        await evt.PublishAsync(2);
        CollectionAssert.AreEqual(new[] { "first:1", "late:2", "first:2" }, calls);
        lateHandle?.Dispose();
    }

    [TestMethod]
    public async Task PublishAsync_UnsubscribingDuringPublish_DoesNotCancelCurrentSnapshot()
    {
        AsyncEvent<int> evt = new();
        List<string> calls = new();
        IUnsubscrible? firstHandle = null;
        firstHandle = evt.Subscribe(value =>
        {
            calls.Add($"first:{value}");
            return Task.CompletedTask;
        });
        using IUnsubscrible second = evt.Subscribe(value =>
        {
            calls.Add($"second:{value}");
            firstHandle!.Unsubscribe();
            return Task.CompletedTask;
        });

        await evt.PublishAsync(1);
        CollectionAssert.AreEqual(new[] { "second:1", "first:1" }, calls);

        await evt.PublishAsync(2);
        CollectionAssert.AreEqual(new[] { "second:1", "first:1", "second:2" }, calls);
    }

    [TestMethod]
    public async Task PublishAsync_CallbackUnsubscribingItself_StopsFutureNotifications()
    {
        AsyncEvent<int> evt = new();
        int count = 0;
        IUnsubscrible? handle = null;
        handle = evt.Subscribe(_ =>
        {
            count++;
            handle!.Unsubscribe();
            return Task.CompletedTask;
        });

        await evt.PublishAsync(1);
        await evt.PublishAsync(2);

        Assert.AreEqual(1, count);
    }

    [TestMethod]
    public async Task PublishAsync_WhenSubscriberThrows_PropagatesExceptionAndStopsDispatch()
    {
        AsyncEvent<int> evt = new();
        List<string> calls = new();
        using IUnsubscrible first = evt.Subscribe(_ =>
        {
            calls.Add("first");
            return Task.CompletedTask;
        }, EventThreadPolicy.PublishThread);
        IUnsubscrible second = evt.Subscribe(
            _ => throw new InvalidOperationException("boom"),
            EventThreadPolicy.PublishThread);
        using IUnsubscrible third = evt.Subscribe(_ =>
        {
            calls.Add("third");
            return Task.CompletedTask;
        }, EventThreadPolicy.PublishThread);

        InvalidOperationException exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            async () => await evt.PublishAsync(1));

        Assert.AreEqual("boom", exception.Message);
        CollectionAssert.AreEqual(new[] { "third" }, calls);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () => await evt.PublishAsync(2));
        second.Unsubscribe();
        await evt.PublishAsync(3);
        CollectionAssert.AreEqual(new[] { "third", "third", "third", "first" }, calls);
    }

    [TestMethod]
    public async Task PublishAsync_WhenSubscriberReturnsFaultedTask_PropagatesException()
    {
        AsyncEvent<int> evt = new();
        using IUnsubscrible handle = evt.Subscribe(
            _ => Task.FromException(new InvalidOperationException("faulted")),
            EventThreadPolicy.PublishThread);

        InvalidOperationException exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            async () => await evt.PublishAsync(1));

        Assert.AreEqual("faulted", exception.Message);
    }

    [TestMethod]
    public async Task PublishAsync_WhenSubscriberReturnsCanceledTask_PropagatesCancellationAndStopsDispatch()
    {
        AsyncEvent<int> evt = new();
        List<string> calls = new();
        using IUnsubscrible first = evt.Subscribe(_ =>
        {
            calls.Add("first");
            return Task.CompletedTask;
        }, EventThreadPolicy.PublishThread);
        using IUnsubscrible second = evt.Subscribe(
            _ => Task.FromCanceled(new CancellationToken(true)),
            EventThreadPolicy.PublishThread);

        await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await evt.PublishAsync(1));

        CollectionAssert.AreEqual(Array.Empty<string>(), calls);
    }

    [TestMethod]
    public async Task PublishAsync_WhenSubscriberThrowsOperationCanceledException_PropagatesIt()
    {
        AsyncEvent<int> evt = new();
        using IUnsubscrible handle = evt.Subscribe(
            _ => throw new OperationCanceledException("cancelled"),
            EventThreadPolicy.PublishThread);

        OperationCanceledException exception = await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            async () => await evt.PublishAsync(1));

        Assert.AreEqual("cancelled", exception.Message);
    }

    [TestMethod]
    public void PublishAsync_NullChannel_ThrowsArgumentNullException()
    {
        AsyncEvent<int> evt = new();

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() =>
        {
            _ = evt.PublishAsync(null!, 1);
        });

        Assert.AreEqual("channel", exception.ParamName);
    }

    [TestMethod]
    public void Subscribe_NullChannel_ThrowsArgumentNullException()
    {
        AsyncEvent<int> evt = new();
        Func<int, Task> callback = _ => Task.CompletedTask;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => evt.Subscribe(null!, callback));

        Assert.AreEqual("channel", exception.ParamName);
    }

    [TestMethod]
    public void Subscribe_NullCallback_ThrowsArgumentNullException()
    {
        AsyncEvent<int> evt = new();

        ArgumentNullException common = Assert.ThrowsExactly<ArgumentNullException>(
            () => evt.Subscribe((Func<int, Task>)null!));
        ArgumentNullException named = Assert.ThrowsExactly<ArgumentNullException>(
            () => evt.Subscribe("channel", null!));
        ArgumentNullException both = Assert.ThrowsExactly<ArgumentNullException>(
            () => evt.Subscribe((string)null!, (Func<int, Task>)null!));

        Assert.AreEqual("subscribe", common.ParamName);
        Assert.AreEqual("subscribe", named.ParamName);
        Assert.AreEqual("channel", both.ParamName);
    }

    [TestMethod]
    public void Subscribe_InvalidThreadPolicy_ThrowsArgumentOutOfRangeException()
    {
        AsyncEvent<int> evt = new();
        EventThreadPolicy[] invalidPolicies =
        [
            (EventThreadPolicy)(-1),
            (EventThreadPolicy)3,
            (EventThreadPolicy)int.MaxValue,
        ];

        foreach (EventThreadPolicy policy in invalidPolicies)
        {
            ArgumentOutOfRangeException common = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => evt.Subscribe(_ => Task.CompletedTask, policy));
            ArgumentOutOfRangeException named = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => evt.Subscribe("channel", _ => Task.CompletedTask, policy));

            Assert.AreEqual("policy", common.ParamName);
            Assert.AreEqual(policy, common.ActualValue);
            Assert.AreEqual("policy", named.ParamName);
            Assert.AreEqual(policy, named.ActualValue);
        }
    }

    [TestMethod]
    public void Subscribe_NullCallbackWithInvalidPolicy_ThrowsForCallbackFirst()
    {
        AsyncEvent<int> evt = new();

        ArgumentNullException common = Assert.ThrowsExactly<ArgumentNullException>(
            () => evt.Subscribe((Func<int, Task>)null!, (EventThreadPolicy)(-1)));
        ArgumentNullException channel = Assert.ThrowsExactly<ArgumentNullException>(
            () => evt.Subscribe((string)null!, _ => Task.CompletedTask, (EventThreadPolicy)(-1)));

        Assert.AreEqual("subscribe", common.ParamName);
        Assert.AreEqual("channel", channel.ParamName);
    }
}
