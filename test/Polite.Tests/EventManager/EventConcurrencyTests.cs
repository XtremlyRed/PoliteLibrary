namespace Polite.Tests.EventManagers;

/// <summary>
/// Verifies thread-safety of event subscription, publication, and unsubscription under concurrent access for both
/// synchronous and asynchronous event implementations.
/// </summary>
[TestClass]
public sealed class EventConcurrencyTests
{
    [TestMethod]
    public async Task Event_ConcurrentSubscribePublishUnsubscribe_IsThreadSafe()
    {
        Event<int> evt = new();
        int callbackCount = 0;

        Task[] tasks = Enumerable.Range(0, 64)
            .Select(index => Task.Run(() =>
            {
                IUnsubscrible handle = evt.Subscribe(
                    _ => Interlocked.Increment(ref callbackCount),
                    EventThreadPolicy.PublishThread);
                evt.Publish(index);
                handle.Unsubscribe();
            }))
            .ToArray();

        await Task.WhenAll(tasks);

        int countAfterDisposal = Volatile.Read(ref callbackCount);
        evt.Publish(-1);
        Assert.AreEqual(countAfterDisposal, Volatile.Read(ref callbackCount));
    }

    [TestMethod]
    public async Task Event_ConcurrentSubscribe_AllSubscribersReceiveNextPublication()
    {
        Event<int> evt = new();
        int callbackCount = 0;
        IUnsubscrible[] handles = await Task.WhenAll(
            Enumerable.Range(0, 64).Select(_ => Task.Run(() => evt.Subscribe(
                _ => Interlocked.Increment(ref callbackCount),
                EventThreadPolicy.PublishThread))));

        try
        {
            evt.Publish(1);

            Assert.AreEqual(64, Volatile.Read(ref callbackCount));
        }
        finally
        {
            foreach (IUnsubscrible handle in handles)
            {
                handle.Dispose();
            }
        }
    }

    [TestMethod]
    public async Task Event_ConcurrentPublish_EachSubscriberReceivesEveryPublication()
    {
        Event<int> evt = new();
        int callbackCount = 0;
        using IUnsubscrible handle = evt.Subscribe(
            _ => Interlocked.Increment(ref callbackCount),
            EventThreadPolicy.PublishThread);

        Task[] publishers = Enumerable.Range(0, 32)
            .Select(_ => Task.Run(() =>
            {
                for (int i = 0; i < 10; i++)
                {
                    evt.Publish(i);
                }
            }))
            .ToArray();

        await Task.WhenAll(publishers);

        Assert.AreEqual(320, Volatile.Read(ref callbackCount));
    }

    [TestMethod]
    public async Task AsyncEvent_ConcurrentSubscribePublishUnsubscribe_IsThreadSafe()
    {
        AsyncEvent<int> evt = new();
        int callbackCount = 0;

        Task[] tasks = Enumerable.Range(0, 64)
            .Select(index => Task.Run(async () =>
            {
                IUnsubscrible handle = evt.Subscribe(
                    _ =>
                    {
                        Interlocked.Increment(ref callbackCount);
                        return Task.CompletedTask;
                    },
                    EventThreadPolicy.PublishThread);
                await evt.PublishAsync(index);
                handle.Unsubscribe();
            }))
            .ToArray();

        await Task.WhenAll(tasks);

        int countAfterDisposal = Volatile.Read(ref callbackCount);
        await evt.PublishAsync(-1);
        Assert.AreEqual(countAfterDisposal, Volatile.Read(ref callbackCount));
    }

    [TestMethod]
    public async Task AsyncEvent_ConcurrentPublish_EachSubscriberReceivesEveryPublication()
    {
        AsyncEvent<int> evt = new();
        int callbackCount = 0;
        using IUnsubscrible handle = evt.Subscribe(
            _ =>
            {
                Interlocked.Increment(ref callbackCount);
                return Task.CompletedTask;
            },
            EventThreadPolicy.PublishThread);

        Task[] publishers = Enumerable.Range(0, 32)
            .Select(_ => Task.Run(async () =>
            {
                for (int i = 0; i < 10; i++)
                {
                    await evt.PublishAsync(i);
                }
            }))
            .ToArray();

        await Task.WhenAll(publishers);

        Assert.AreEqual(320, Volatile.Read(ref callbackCount));
    }
}
