namespace Polite.Tests.EventManagers;

/// <summary>
/// Verifies <see cref="EventManager"/> event lookup, instance identity, type isolation, manager isolation,
/// and thread-safe on-demand event creation for synchronous and asynchronous events.
/// </summary>
[TestClass]
public sealed class EventManagerTests
{
    [TestMethod]
    public void EventManager_ImplementsIEventManager()
    {
        IEventManager manager = new EventManager();

        Assert.IsInstanceOfType<EventManager>(manager);
        Assert.IsNotNull(manager.GetEvent<int>());
        Assert.IsNotNull(manager.GetAsyncEvent<int>());
    }

    [TestMethod]
    public void GetEvent_RepeatedCallsForSameType_ReturnSameInstance()
    {
        EventManager manager = new();

        IEvent<EventPayload> first = manager.GetEvent<EventPayload>();
        IEvent<EventPayload> second = manager.GetEvent<EventPayload>();

        Assert.AreSame(first, second);
        Assert.IsInstanceOfType<Event<EventPayload>>(first);
    }

    [TestMethod]
    public void GetEvent_DifferentTypes_ReturnDistinctInstances()
    {
        EventManager manager = new();

        AssertAllDistinct(
            manager.GetEvent<int>(),
            manager.GetEvent<long>(),
            manager.GetEvent<string>(),
            manager.GetEvent<int?>(),
            manager.GetEvent<EventPayload>(),
            manager.GetEvent<OtherEventPayload>());
    }

    [TestMethod]
    public void GetAsyncEvent_RepeatedCallsForSameType_ReturnSameInstance()
    {
        EventManager manager = new();

        IAsyncEvent<EventPayload> first = manager.GetAsyncEvent<EventPayload>();
        IAsyncEvent<EventPayload> second = manager.GetAsyncEvent<EventPayload>();

        Assert.AreSame(first, second);
        Assert.IsInstanceOfType<AsyncEvent<EventPayload>>(first);
    }

    [TestMethod]
    public void GetAsyncEvent_DifferentTypes_ReturnDistinctInstances()
    {
        EventManager manager = new();

        AssertAllDistinct(
            manager.GetAsyncEvent<int>(),
            manager.GetAsyncEvent<long>(),
            manager.GetAsyncEvent<string>(),
            manager.GetAsyncEvent<int?>(),
            manager.GetAsyncEvent<EventPayload>(),
            manager.GetAsyncEvent<OtherEventPayload>());
    }

    [TestMethod]
    public void EventThreadPolicy_Values_AreStable()
    {
        Assert.AreEqual(0, (int)EventThreadPolicy.Current);
        Assert.AreEqual(1, (int)EventThreadPolicy.PublishThread);
        Assert.AreEqual(2, (int)EventThreadPolicy.NewThread);
    }

    [TestMethod]
    public void GetEventAndGetAsyncEvent_ForSameType_ReturnIndependentInstances()
    {
        EventManager manager = new();

        IEvent<EventPayload> syncEvent = manager.GetEvent<EventPayload>();
        IAsyncEvent<EventPayload> asyncEvent = manager.GetAsyncEvent<EventPayload>();

        Assert.AreNotSame<object>(syncEvent, asyncEvent);
        Assert.AreSame(syncEvent, manager.GetEvent<EventPayload>());
        Assert.AreSame(asyncEvent, manager.GetAsyncEvent<EventPayload>());
    }

    [TestMethod]
    public void DifferentManagers_ReturnDistinctEventInstances()
    {
        EventManager first = new();
        EventManager second = new();

        Assert.AreNotSame(first.GetEvent<EventPayload>(), second.GetEvent<EventPayload>());
        Assert.AreNotSame(first.GetAsyncEvent<EventPayload>(), second.GetAsyncEvent<EventPayload>());
        Assert.AreSame(first.GetEvent<EventPayload>(), first.GetEvent<EventPayload>());
        Assert.AreSame(first.GetAsyncEvent<EventPayload>(), first.GetAsyncEvent<EventPayload>());
    }

    [TestMethod]
    public void GetEvent_SharedReferencesObserveSameSubscriptions()
    {
        EventManager manager = new();
        IEvent<int> firstReference = manager.GetEvent<int>();
        IEvent<int> secondReference = manager.GetEvent<int>();
        int received = 0;
        using IUnsubscrible handle = firstReference.Subscribe(value => received = value);

        secondReference.Publish(42);

        Assert.AreEqual(42, received);
    }

    [TestMethod]
    public void DifferentManagers_HaveIndependentSynchronousSubscriptions()
    {
        EventManager first = new();
        EventManager second = new();
        int firstCount = 0;
        using IUnsubscrible handle = first.GetEvent<int>().Subscribe(_ => firstCount++);

        second.GetEvent<int>().Publish(1);
        Assert.AreEqual(0, firstCount);

        first.GetEvent<int>().Publish(2);
        Assert.AreEqual(1, firstCount);
    }

    [TestMethod]
    public async Task DifferentManagers_HaveIndependentAsynchronousSubscriptions()
    {
        EventManager first = new();
        EventManager second = new();
        int firstCount = 0;
        using IUnsubscrible handle = first.GetAsyncEvent<int>().Subscribe(_ =>
        {
            firstCount++;
            return Task.CompletedTask;
        });

        await second.GetAsyncEvent<int>().PublishAsync(1);
        Assert.AreEqual(0, firstCount);

        await first.GetAsyncEvent<int>().PublishAsync(2);
        Assert.AreEqual(1, firstCount);
    }

    [TestMethod]
    public void SynchronousEventsOfDifferentTypes_AreIsolated()
    {
        EventManager manager = new();
        int intCount = 0;
        int stringCount = 0;
        using IUnsubscrible intHandle = manager.GetEvent<int>().Subscribe(_ => intCount++);
        using IUnsubscrible stringHandle = manager.GetEvent<string>().Subscribe(_ => stringCount++);

        manager.GetEvent<int>().Publish(1);
        manager.GetEvent<string>().Publish("first");
        manager.GetEvent<int>().Publish(2);

        Assert.AreEqual(2, intCount);
        Assert.AreEqual(1, stringCount);
    }

    [TestMethod]
    public async Task AsynchronousEventsOfDifferentTypes_AreIsolated()
    {
        EventManager manager = new();
        int intCount = 0;
        int stringCount = 0;
        using IUnsubscrible intHandle = manager.GetAsyncEvent<int>().Subscribe(_ =>
        {
            intCount++;
            return Task.CompletedTask;
        });
        using IUnsubscrible stringHandle = manager.GetAsyncEvent<string>().Subscribe(_ =>
        {
            stringCount++;
            return Task.CompletedTask;
        });

        await manager.GetAsyncEvent<int>().PublishAsync(1);
        await manager.GetAsyncEvent<string>().PublishAsync("first");
        await manager.GetAsyncEvent<int>().PublishAsync(2);

        Assert.AreEqual(2, intCount);
        Assert.AreEqual(1, stringCount);
    }

    [TestMethod]
    public async Task SynchronousAndAsynchronousEventsForSameType_AreIsolated()
    {
        EventManager manager = new();
        int syncCount = 0;
        int asyncCount = 0;
        using IUnsubscrible syncHandle = manager.GetEvent<int>().Subscribe(_ => syncCount++);
        using IUnsubscrible asyncHandle = manager.GetAsyncEvent<int>().Subscribe(_ =>
        {
            asyncCount++;
            return Task.CompletedTask;
        });

        manager.GetEvent<int>().Publish(1);
        Assert.AreEqual(1, syncCount);
        Assert.AreEqual(0, asyncCount);

        await manager.GetAsyncEvent<int>().PublishAsync(2);
        Assert.AreEqual(1, syncCount);
        Assert.AreEqual(1, asyncCount);
    }

    [TestMethod]
    public async Task GetEvent_ConcurrentCalls_ReturnSameInstance()
    {
        EventManager manager = new();

        IEvent<EventPayload>[] events = await Task.WhenAll(
            Enumerable.Range(0, 64).Select(_ => Task.Run(() => manager.GetEvent<EventPayload>())));

        Assert.IsTrue(events.All(item => ReferenceEquals(item, events[0])));
    }

    [TestMethod]
    public async Task GetAsyncEvent_ConcurrentCalls_ReturnSameInstance()
    {
        EventManager manager = new();

        IAsyncEvent<EventPayload>[] events = await Task.WhenAll(
            Enumerable.Range(0, 64).Select(_ => Task.Run(() => manager.GetAsyncEvent<EventPayload>())));

        Assert.IsTrue(events.All(item => ReferenceEquals(item, events[0])));
    }

    private static void AssertAllDistinct(params object[] instances)
    {
        for (int i = 0; i < instances.Length; i++)
        {
            for (int j = i + 1; j < instances.Length; j++)
            {
                Assert.AreNotSame(instances[i], instances[j]);
            }
        }
    }
}
