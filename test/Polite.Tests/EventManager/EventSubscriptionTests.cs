namespace Polite.Tests.EventManagers;

/// <summary>
/// Verifies synchronous <see cref="Event{T}"/> subscription, channel routing, reverse-order dispatch, snapshot
/// semantics, unsubscription, and argument validation.
/// </summary>
[TestClass]
public sealed class EventSubscriptionTests
{
    [TestMethod]
    public void Publish_WithNoSubscribers_CompletesWithoutError()
    {
        Event<int> evt = new();

        evt.Publish(1);
        evt.Publish("channel", 2);

        int received = 0;
        using IUnsubscrible handle = evt.Subscribe(value => received = value);
        evt.Publish(3);
        Assert.AreEqual(3, received);
    }

    [TestMethod]
    public void Subscribe_CommonChannel_ReceivesPublishedValues()
    {
        Event<string> evt = new();
        List<string> received = new();
        using IUnsubscrible handle = evt.Subscribe(received.Add);

        evt.Publish("first");
        evt.Publish("second");

        CollectionAssert.AreEqual(new[] { "first", "second" }, received);
    }

    [TestMethod]
    public void Subscribe_CommonChannel_DeliversNullPayloadForReferenceType()
    {
        Event<string?> evt = new();
        string? received = "not-null";
        using IUnsubscrible handle = evt.Subscribe(value => received = value);

        evt.Publish(null);

        Assert.IsNull(received);
    }

    [TestMethod]
    public void Subscribe_NamedChannel_ReceivesOnlyMatchingChannelPublications()
    {
        Event<int> evt = new();
        List<int> common = new();
        List<int> alpha = new();
        List<int> beta = new();
        using IUnsubscrible commonHandle = evt.Subscribe(common.Add);
        using IUnsubscrible alphaHandle = evt.Subscribe("alpha", alpha.Add);
        using IUnsubscrible betaHandle = evt.Subscribe("beta", beta.Add);

        evt.Publish(1);
        evt.Publish("alpha", 2);
        evt.Publish("beta", 3);
        evt.Publish("missing", 4);

        CollectionAssert.AreEqual(new[] { 1 }, common);
        CollectionAssert.AreEqual(new[] { 2 }, alpha);
        CollectionAssert.AreEqual(new[] { 3 }, beta);
    }

    [TestMethod]
    public void Subscribe_NamedChannel_IsCaseSensitive()
    {
        Event<int> evt = new();
        List<string> received = new();
        using IUnsubscrible lowerHandle = evt.Subscribe("alpha", value => received.Add($"lower:{value}"));
        using IUnsubscrible upperHandle = evt.Subscribe("Alpha", value => received.Add($"upper:{value}"));

        evt.Publish("alpha", 1);
        evt.Publish("Alpha", 2);

        CollectionAssert.AreEqual(new[] { "lower:1", "upper:2" }, received);
    }

    [TestMethod]
    public void Subscribe_EmptyChannelName_IsDistinctFromCommonChannel()
    {
        Event<int> evt = new();
        List<int> common = new();
        List<int> empty = new();
        using IUnsubscrible commonHandle = evt.Subscribe(common.Add);
        using IUnsubscrible emptyHandle = evt.Subscribe(string.Empty, empty.Add);

        evt.Publish(1);
        evt.Publish(string.Empty, 2);

        CollectionAssert.AreEqual(new[] { 1 }, common);
        CollectionAssert.AreEqual(new[] { 2 }, empty);
    }

    [TestMethod]
    public void Publish_InvokesSubscribersInReverseSubscriptionOrder()
    {
        Event<int> evt = new();
        List<int> order = new();
        using IUnsubscrible first = evt.Subscribe(_ => order.Add(1));
        using IUnsubscrible second = evt.Subscribe(_ => order.Add(2));
        using IUnsubscrible third = evt.Subscribe(_ => order.Add(3));

        evt.Publish(0);

        CollectionAssert.AreEqual(new[] { 3, 2, 1 }, order);
    }

    [TestMethod]
    public void Publish_NamedChannel_InvokesSubscribersInReverseSubscriptionOrder()
    {
        Event<int> evt = new();
        List<int> order = new();
        using IUnsubscrible first = evt.Subscribe("channel", _ => order.Add(1));
        using IUnsubscrible second = evt.Subscribe("channel", _ => order.Add(2));
        using IUnsubscrible third = evt.Subscribe("channel", _ => order.Add(3));

        evt.Publish("channel", 0);

        CollectionAssert.AreEqual(new[] { 3, 2, 1 }, order);
    }

    [TestMethod]
    public void Subscribe_DuplicateCallback_CreatesIndependentSubscriptions()
    {
        Event<int> evt = new();
        int count = 0;
        Action<int> callback = _ => count++;
        IUnsubscrible first = evt.Subscribe(callback);
        IUnsubscrible second = evt.Subscribe(callback);

        evt.Publish(0);
        Assert.AreEqual(2, count);

        first.Unsubscribe();
        evt.Publish(0);
        Assert.AreEqual(3, count);

        second.Unsubscribe();
        evt.Publish(0);
        Assert.AreEqual(3, count);
    }

    [TestMethod]
    public void Unsubscribe_StopsFutureNotifications()
    {
        Event<int> evt = new();
        int count = 0;
        IUnsubscrible handle = evt.Subscribe(_ => count++);

        evt.Publish(1);
        handle.Unsubscribe();
        evt.Publish(2);

        Assert.AreEqual(1, count);
    }

    [TestMethod]
    public void Dispose_StopsFutureNotifications()
    {
        Event<int> evt = new();
        int count = 0;
        IUnsubscrible handle = evt.Subscribe(_ => count++);

        evt.Publish(1);
        handle.Dispose();
        evt.Publish(2);

        Assert.AreEqual(1, count);
    }

    [TestMethod]
    public void Unsubscribe_IsIdempotentAndDoesNotAffectOtherSubscribers()
    {
        Event<int> evt = new();
        int firstCount = 0;
        int secondCount = 0;
        IUnsubscrible first = evt.Subscribe(_ => firstCount++);
        using IUnsubscrible second = evt.Subscribe(_ => secondCount++);

        first.Unsubscribe();
        first.Unsubscribe();
        first.Dispose();
        evt.Publish(1);

        Assert.AreEqual(0, firstCount);
        Assert.AreEqual(1, secondCount);
    }

    [TestMethod]
    public void Dispose_ThenUnsubscribe_IsNoOp()
    {
        Event<int> evt = new();
        int count = 0;
        IUnsubscrible handle = evt.Subscribe(_ => count++);

        handle.Dispose();
        handle.Unsubscribe();
        handle.Dispose();
        evt.Publish(1);

        Assert.AreEqual(0, count);
    }

    [TestMethod]
    public void Unsubscribe_AllSubscribersFromNamedChannel_AllowsChannelReuse()
    {
        Event<int> evt = new();
        List<int> first = new();
        List<int> second = new();
        IUnsubscrible firstHandle = evt.Subscribe("channel", first.Add);
        firstHandle.Unsubscribe();
        using IUnsubscrible secondHandle = evt.Subscribe("channel", second.Add);

        evt.Publish("channel", 5);
        Assert.AreEqual(0, first.Count);
        CollectionAssert.AreEqual(new[] { 5 }, second);

        firstHandle.Dispose();
        evt.Publish("channel", 6);
        CollectionAssert.AreEqual(new[] { 5, 6 }, second);
    }

    [TestMethod]
    public void Publish_SubscribingDuringPublish_DoesNotInvokeNewSubscriberUntilNextPublish()
    {
        Event<int> evt = new();
        List<string> calls = new();
        IUnsubscrible? lateHandle = null;
        using IUnsubscrible first = evt.Subscribe(value =>
        {
            calls.Add($"first:{value}");
            lateHandle ??= evt.Subscribe(lateValue => calls.Add($"late:{lateValue}"));
        });

        evt.Publish(1);
        CollectionAssert.AreEqual(new[] { "first:1" }, calls);

        evt.Publish(2);
        CollectionAssert.AreEqual(new[] { "first:1", "late:2", "first:2" }, calls);
        lateHandle?.Dispose();
    }

    [TestMethod]
    public void Publish_UnsubscribingDuringPublish_DoesNotCancelCurrentSnapshot()
    {
        Event<int> evt = new();
        List<string> calls = new();
        IUnsubscrible? firstHandle = null;
        firstHandle = evt.Subscribe(value => calls.Add($"first:{value}"));
        using IUnsubscrible second = evt.Subscribe(value =>
        {
            calls.Add($"second:{value}");
            firstHandle!.Unsubscribe();
        });

        evt.Publish(1);
        CollectionAssert.AreEqual(new[] { "second:1", "first:1" }, calls);

        evt.Publish(2);
        CollectionAssert.AreEqual(new[] { "second:1", "first:1", "second:2" }, calls);
    }

    [TestMethod]
    public void Publish_CallbackUnsubscribingItself_StopsFutureNotifications()
    {
        Event<int> evt = new();
        int count = 0;
        IUnsubscrible? handle = null;
        handle = evt.Subscribe(_ =>
        {
            count++;
            handle!.Unsubscribe();
        });

        evt.Publish(1);
        evt.Publish(2);

        Assert.AreEqual(1, count);
    }

    [TestMethod]
    public void Publish_InlineException_PropagatesAndStopsDispatch()
    {
        Event<int> evt = new();
        List<string> calls = new();
        using IUnsubscrible first = evt.Subscribe(_ => calls.Add("first"), EventThreadPolicy.PublishThread);
        IUnsubscrible second = evt.Subscribe(
            _ => throw new InvalidOperationException("boom"),
            EventThreadPolicy.PublishThread);
        using IUnsubscrible third = evt.Subscribe(_ => calls.Add("third"), EventThreadPolicy.PublishThread);

        InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(() => evt.Publish(1));
        Assert.AreEqual("boom", exception.Message);
        CollectionAssert.AreEqual(new[] { "third" }, calls);

        Assert.ThrowsExactly<InvalidOperationException>(() => evt.Publish(2));
        second.Unsubscribe();
        evt.Publish(3);
        CollectionAssert.AreEqual(new[] { "third", "third", "third", "first" }, calls);
    }

    [TestMethod]
    public void Publish_NullChannel_ThrowsArgumentNullException()
    {
        Event<int> evt = new();

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => evt.Publish(null!, 1));

        Assert.AreEqual("channel", exception.ParamName);
    }

    [TestMethod]
    public void Subscribe_NullChannel_ThrowsArgumentNullException()
    {
        Event<int> evt = new();
        Action<int> callback = _ => { };

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => evt.Subscribe(null!, callback));

        Assert.AreEqual("channel", exception.ParamName);
    }

    [TestMethod]
    public void Subscribe_NullCallback_ThrowsArgumentNullException()
    {
        Event<int> evt = new();

        ArgumentNullException common = Assert.ThrowsExactly<ArgumentNullException>(() => evt.Subscribe((Action<int>)null!));
        ArgumentNullException named = Assert.ThrowsExactly<ArgumentNullException>(() => evt.Subscribe("channel", null!));
        ArgumentNullException both = Assert.ThrowsExactly<ArgumentNullException>(() => evt.Subscribe((string)null!, (Action<int>)null!));

        Assert.AreEqual("subscribe", common.ParamName);
        Assert.AreEqual("subscribe", named.ParamName);
        Assert.AreEqual("channel", both.ParamName);
    }

    [TestMethod]
    public void Subscribe_InvalidThreadPolicy_ThrowsArgumentOutOfRangeException()
    {
        Event<int> evt = new();
        EventThreadPolicy[] invalidPolicies =
        [
            (EventThreadPolicy)(-1),
            (EventThreadPolicy)3,
            (EventThreadPolicy)int.MaxValue,
        ];

        foreach (EventThreadPolicy policy in invalidPolicies)
        {
            ArgumentOutOfRangeException common = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => evt.Subscribe(_ => { }, policy));
            ArgumentOutOfRangeException named = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => evt.Subscribe("channel", _ => { }, policy));

            Assert.AreEqual("policy", common.ParamName);
            Assert.AreEqual(policy, common.ActualValue);
            Assert.AreEqual("policy", named.ParamName);
            Assert.AreEqual(policy, named.ActualValue);
        }
    }

    [TestMethod]
    public void Subscribe_NullCallbackWithInvalidPolicy_ThrowsForCallbackFirst()
    {
        Event<int> evt = new();

        ArgumentNullException common = Assert.ThrowsExactly<ArgumentNullException>(
            () => evt.Subscribe((Action<int>)null!, (EventThreadPolicy)(-1)));
        ArgumentNullException channel = Assert.ThrowsExactly<ArgumentNullException>(
            () => evt.Subscribe((string)null!, _ => { }, (EventThreadPolicy)(-1)));

        Assert.AreEqual("subscribe", common.ParamName);
        Assert.AreEqual("channel", channel.ParamName);
    }
}
