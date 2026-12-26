namespace Polite.Tests.EventManagers;

/// <summary>
/// Verifies <see cref="Unsubscrible"/> list-based unsubscription handles, including argument validation,
/// reference-based removal, idempotency, and concurrent disposal behavior.
/// </summary>
[TestClass]
public sealed class UnsubscribleTests
{
    [TestMethod]
    public void Constructor_NullEventMaps_ThrowsArgumentNullException()
    {
        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => new Unsubscrible(null!, new object()));

        Assert.AreEqual("eventMaps", exception.ParamName);
    }

    [TestMethod]
    public void Constructor_NullEvent_ThrowsArgumentNullException()
    {
        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => new Unsubscrible(new List<object>(), null!));

        Assert.AreEqual("event", exception.ParamName);
    }

    [TestMethod]
    public void ImplementsExpectedInterfaces()
    {
        object handle = new Unsubscrible(new List<object>(), new object());

        Assert.IsInstanceOfType<IUnsubscrible>(handle);
        Assert.IsInstanceOfType<IDisposable>(handle);
    }

    [TestMethod]
    public void Unsubscribe_RemovesMatchingEntryFromList()
    {
        object target = new();
        object other = new();
        List<object> eventMaps = [target, other];
        IUnsubscrible handle = new Unsubscrible(eventMaps, target);

        handle.Unsubscribe();

        Assert.AreEqual(1, eventMaps.Count);
        Assert.AreSame(other, eventMaps[0]);
    }

    [TestMethod]
    public void Dispose_RemovesMatchingEntryFromList()
    {
        object target = new();
        object other = new();
        List<object> eventMaps = [other, target];
        IUnsubscrible handle = new Unsubscrible(eventMaps, target);

        handle.Dispose();

        Assert.AreEqual(1, eventMaps.Count);
        Assert.AreSame(other, eventMaps[0]);
    }

    [TestMethod]
    public void Unsubscribe_RemovesOnlyFirstMatchingReference()
    {
        object target = new();
        object other = new();
        List<object> eventMaps = [target, other, target];
        IUnsubscrible handle = new Unsubscrible(eventMaps, target);

        handle.Unsubscribe();

        Assert.AreEqual(2, eventMaps.Count);
        CollectionAssert.AreEqual(new[] { other, target }, eventMaps);
    }

    [TestMethod]
    public void Unsubscribe_LeavesOtherEntriesInOrder()
    {
        object first = new();
        object target = new();
        object second = new();
        object third = new();
        List<object> eventMaps = [first, target, second, third];
        IUnsubscrible handle = new Unsubscrible(eventMaps, target);

        handle.Unsubscribe();

        CollectionAssert.AreEqual(new[] { first, second, third }, eventMaps);
    }

    [TestMethod]
    public void Unsubscribe_DoesNotRemoveEqualButDifferentReference()
    {
        EventPayload target = new("value");
        EventPayload equalButDistinct = new("value");
        List<object> eventMaps = [target, equalButDistinct];
        IUnsubscrible handle = new Unsubscrible(eventMaps, target);

        handle.Unsubscribe();

        Assert.AreEqual(1, eventMaps.Count);
        Assert.AreSame(equalButDistinct, eventMaps[0]);
    }

    [TestMethod]
    public void Unsubscribe_WhenEntryNotPresent_DoesNothing()
    {
        object first = new();
        object second = new();
        List<object> eventMaps = [first, second];
        IUnsubscrible handle = new Unsubscrible(eventMaps, new object());

        handle.Unsubscribe();

        CollectionAssert.AreEqual(new[] { first, second }, eventMaps);
    }

    [TestMethod]
    public void Unsubscribe_OnEmptyList_DoesNothing()
    {
        List<object> eventMaps = [];
        IUnsubscrible handle = new Unsubscrible(eventMaps, new object());

        handle.Unsubscribe();

        Assert.AreEqual(0, eventMaps.Count);
    }

    [TestMethod]
    public void Unsubscribe_UsesCurrentListContentsAtDisposalTime()
    {
        object target = new();
        List<object> eventMaps = [];
        IUnsubscrible handle = new Unsubscrible(eventMaps, target);
        eventMaps.Add(target);

        handle.Unsubscribe();

        Assert.AreEqual(0, eventMaps.Count);
    }

    [TestMethod]
    public void Unsubscribe_IsIdempotent()
    {
        object target = new();
        List<object> eventMaps = [target];
        IUnsubscrible handle = new Unsubscrible(eventMaps, target);

        handle.Unsubscribe();
        eventMaps.Add(target);
        handle.Unsubscribe();

        Assert.AreEqual(1, eventMaps.Count);
        Assert.AreSame(target, eventMaps[0]);
    }

    [TestMethod]
    public void Dispose_ThenUnsubscribe_IsNoOp()
    {
        object target = new();
        List<object> eventMaps = [target];
        IUnsubscrible handle = new Unsubscrible(eventMaps, target);

        handle.Dispose();
        eventMaps.Add(target);
        handle.Unsubscribe();
        handle.Dispose();

        Assert.AreEqual(1, eventMaps.Count);
        Assert.AreSame(target, eventMaps[0]);
    }

    [TestMethod]
    public void Unsubscribe_ThenDispose_IsNoOp()
    {
        object target = new();
        List<object> eventMaps = [target];
        IUnsubscrible handle = new Unsubscrible(eventMaps, target);

        handle.Unsubscribe();
        eventMaps.Add(target);
        handle.Dispose();

        Assert.AreEqual(1, eventMaps.Count);
        Assert.AreSame(target, eventMaps[0]);
    }

    [TestMethod]
    public async Task Unsubscribe_ConcurrentCalls_RemoveEntryOnlyOnce()
    {
        object target = new();
        object other = new();
        List<object> eventMaps = [target, other, target];
        IUnsubscrible handle = new Unsubscrible(eventMaps, target);

        Task[] tasks = Enumerable.Range(0, 16)
            .Select(_ => Task.Run(() => handle.Unsubscribe()))
            .ToArray();
        await Task.WhenAll(tasks);

        Assert.AreEqual(2, eventMaps.Count);
        Assert.IsTrue(eventMaps.Contains(other));
        Assert.IsTrue(eventMaps.Contains(target));
    }
}
