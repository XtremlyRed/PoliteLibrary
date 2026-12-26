namespace Polite.Tests.Activities;

/// <summary>
/// Verifies <see cref="CompositeActivity"/>, including constructor validation, sequential child execution,
/// context forwarding, exception propagation, null-child handling, nesting, and repeated execution.
/// </summary>
[TestClass]
public sealed class CompositeActivityTests
{
    [TestMethod]
    public void ConstructorThrowsWhenNameIsNull()
    {
        string name = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => new CompositeActivity(name));

        Assert.AreEqual("name", exception.ParamName);
    }

    [TestMethod]
    public void ConstructorStoresName()
    {
        var composite = new CompositeActivity("root");

        Assert.AreEqual("root", composite.Name);
        Assert.IsInstanceOfType<Activity>(composite);
    }

    [TestMethod]
    public async Task RunAsyncWithNoChildrenCompletesSuccessfully()
    {
        var composite = new CompositeActivity("root");

        ValueTask runTask = composite.RunAsync(new Context());

        Assert.IsTrue(runTask.IsCompletedSuccessfully);
        await runTask;
    }

    [TestMethod]
    public async Task RunAsyncExecutesChildrenSequentiallyInInsertionOrderAndForwardsContext()
    {
        var context = new Context();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var events = new List<string>();
        var receivedContexts = new List<IContext>();
        Func<IContext, Task> first = async currentContext =>
        {
            events.Add("first:start");
            receivedContexts.Add(currentContext);
            await gate.Task.ConfigureAwait(false);
            events.Add("first:end");
        };
        Action<IContext> second = currentContext =>
        {
            events.Add("second");
            receivedContexts.Add(currentContext);
        };
        var composite = new CompositeActivity("root");
        composite.Add("first", first);
        composite.Add("second", second);

        Task runTask = composite.RunAsync(context).AsTask();

        CollectionAssert.AreEqual(new[] { "first:start" }, events);
        Assert.IsFalse(runTask.IsCompleted);

        gate.SetResult();
        await runTask;

        CollectionAssert.AreEqual(new[] { "first:start", "first:end", "second" }, events);
        Assert.AreEqual(2, receivedContexts.Count);
        Assert.AreSame(context, receivedContexts[0]);
        Assert.AreSame(context, receivedContexts[1]);
    }

    [TestMethod]
    public async Task RunAsyncStopsAndPropagatesWhenActionActivityThrows()
    {
        var error = new InvalidOperationException("child failed");
        int firstInvocations = 0;
        int thirdInvocations = 0;
        var first = new ActionActivity("first", _ => firstInvocations++);
        var failing = new ActionActivity("failing", _ => throw error);
        var third = new ActionActivity("third", _ => thirdInvocations++);
        var composite = new CompositeActivity("root");
        composite.Add(first, failing, third);

        ValueTask runTask = composite.RunAsync(new Context());

        Assert.IsTrue(runTask.IsFaulted);
        InvalidOperationException thrown = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            async () => await runTask);
        Assert.AreSame(error, thrown);
        Assert.AreEqual(1, firstInvocations);
        Assert.AreEqual(0, thirdInvocations);
    }

    [TestMethod]
    public async Task RunAsyncStopsAndPropagatesWhenAsyncChildFaults()
    {
        var error = new InvalidOperationException("async child failed");
        var events = new List<string>();
        Func<IContext, Task> first = _ =>
        {
            events.Add("first");
            return Task.CompletedTask;
        };
        Func<IContext, Task> failing = async _ =>
        {
            events.Add("failing");
            await Task.Yield();
            throw error;
        };
        Func<IContext, Task> third = _ =>
        {
            events.Add("third");
            return Task.CompletedTask;
        };
        var composite = new CompositeActivity("root");
        composite.Add("first", first);
        composite.Add("failing", failing);
        composite.Add("third", third);

        ValueTask runTask = composite.RunAsync(new Context());

        InvalidOperationException thrown = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            async () => await runTask);
        Assert.AreSame(error, thrown);
        CollectionAssert.AreEqual(new[] { "first", "failing" }, events);
    }

    [TestMethod]
    public async Task RunAsyncPropagatesCanceledAsyncChildAndSkipsLaterChildren()
    {
        int laterInvocations = 0;
        var canceled = new FuncTaskActivity("canceled", _ => Task.FromCanceled(new CancellationToken(true)));
        var later = new ActionActivity("later", _ => laterInvocations++);
        var composite = new CompositeActivity("root");
        composite.Add(canceled, later);

        ValueTask runTask = composite.RunAsync(new Context());

        Assert.IsTrue(runTask.IsCanceled);
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await runTask);
        Assert.AreEqual(0, laterInvocations);
    }

    [TestMethod]
    public async Task RunAsyncSupportsNestedCompositeActivities()
    {
        var events = new List<string>();
        var context = new Context();
        var receivedContexts = new List<IContext>();
        var outerFirst = new ActionActivity("outer-first", currentContext =>
        {
            events.Add("outer-first");
            receivedContexts.Add(currentContext);
        });
        var innerFirst = new ActionActivity("inner-first", currentContext =>
        {
            events.Add("inner-first");
            receivedContexts.Add(currentContext);
        });
        var innerSecond = new ActionActivity("inner-second", currentContext =>
        {
            events.Add("inner-second");
            receivedContexts.Add(currentContext);
        });
        var outerLast = new ActionActivity("outer-last", currentContext =>
        {
            events.Add("outer-last");
            receivedContexts.Add(currentContext);
        });
        var inner = new CompositeActivity("inner");
        inner.Add(innerFirst, innerSecond);
        var outer = new CompositeActivity("outer");
        outer.Add(outerFirst, inner, outerLast);

        await outer.RunAsync(context);

        CollectionAssert.AreEqual(
            new[] { "outer-first", "inner-first", "inner-second", "outer-last" },
            events);
        Assert.AreEqual(4, receivedContexts.Count);
        foreach (IContext receivedContext in receivedContexts)
        {
            Assert.AreSame(context, receivedContext);
        }
    }

    [TestMethod]
    public async Task RunAsyncIgnoresNullChildrenStoredInCollection()
    {
        int invocations = 0;
        var child = new ActionActivity("child", _ => invocations++);
        var composite = new CompositeActivity("root");
        composite.Add(child);
        ActivityTestReflection.GetActivities(composite).Add(null!);

        ValueTask runTask = composite.RunAsync(new Context());

        Assert.IsTrue(runTask.IsCompletedSuccessfully);
        await runTask;
        Assert.AreEqual(1, invocations);
    }

    [TestMethod]
    public async Task RunAsyncCanBeInvokedMultipleTimesWithDifferentContexts()
    {
        int invocations = 0;
        var receivedContexts = new List<IContext>();
        var child = new ActionActivity("child", context =>
        {
            invocations++;
            receivedContexts.Add(context);
        });
        var composite = new CompositeActivity("root");
        composite.Add(child);
        var firstContext = new Context();
        var secondContext = new Context();

        await composite.RunAsync(firstContext);
        await composite.RunAsync(secondContext);

        Assert.AreEqual(2, invocations);
        Assert.AreSame(firstContext, receivedContexts[0]);
        Assert.AreSame(secondContext, receivedContexts[1]);
    }

    [TestMethod]
    public async Task RunAsyncSharesContextDataAcrossChildren()
    {
        string? observedValue = null;
        var writer = new ActionActivity("writer", context => context.SetValue("shared", "value"));
        var reader = new ActionActivity("reader", context => observedValue = context.GetValue<string>("shared"));
        var composite = new CompositeActivity("root");
        composite.Add(writer, reader);
        var context = new Context();

        await composite.RunAsync(context);

        Assert.AreEqual("value", observedValue);
        Assert.AreEqual("value", context.GetValue<string>("shared"));
    }

    [TestMethod]
    public async Task RunAsyncSupportsCustomActivityImplementation()
    {
        var context = new Context();
        IContext? receivedContext = null;
        int invocations = 0;
        var custom = new TestActivity("custom", currentContext =>
        {
            invocations++;
            receivedContext = currentContext;
            return ValueTask.CompletedTask;
        });
        var composite = new CompositeActivity("root");
        composite.Add(custom);

        await composite.RunAsync(context);

        Assert.AreEqual(1, invocations);
        Assert.AreSame(context, receivedContext);
    }
}
