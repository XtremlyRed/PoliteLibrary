namespace Polite.Tests.Activities;

/// <summary>
/// Verifies <see cref="FuncTaskActivity"/> and <see cref="ActionActivity"/>, including constructor validation,
/// context forwarding, synchronous and asynchronous completion, and exception propagation behavior.
/// </summary>
[TestClass]
public sealed class DelegateActivityTests
{
    [TestMethod]
    public void FuncTaskActivityConstructorThrowsWhenFuncTaskIsNull()
    {
        Func<IContext, Task> funcTask = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => new FuncTaskActivity("async", funcTask));

        Assert.AreEqual("funcTask", exception.ParamName);
    }

    [TestMethod]
    public void FuncTaskActivityConstructorStoresName()
    {
        var activity = new FuncTaskActivity("async activity", _ => Task.CompletedTask);

        Assert.AreEqual("async activity", activity.Name);
    }

    [TestMethod]
    public async Task FuncTaskActivityRunAsyncInvokesCallbackWithContextAndCompletes()
    {
        var context = new Context();
        IContext? receivedContext = null;
        int invocations = 0;
        var activity = new FuncTaskActivity("async", currentContext =>
        {
            invocations++;
            receivedContext = currentContext;
            return Task.CompletedTask;
        });

        ValueTask runTask = activity.RunAsync(context);

        Assert.IsTrue(runTask.IsCompletedSuccessfully);
        Assert.AreEqual(1, invocations);
        Assert.AreSame(context, receivedContext);

        await runTask;
        Assert.AreEqual(1, invocations);
    }

    [TestMethod]
    public async Task FuncTaskActivityRunAsyncWaitsForAsynchronousCallbackToFinish()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        bool started = false;
        bool finished = false;
        var activity = new FuncTaskActivity("async", async context =>
        {
            started = true;
            await gate.Task.ConfigureAwait(false);
            finished = true;
        });

        ValueTask runTask = activity.RunAsync(new Context());

        Assert.IsTrue(started);
        Assert.IsFalse(finished);
        Assert.IsFalse(runTask.IsCompleted);

        gate.SetResult();
        await runTask;

        Assert.IsTrue(finished);
        Assert.IsTrue(runTask.IsCompletedSuccessfully);
    }

    [TestMethod]
    public async Task FuncTaskActivityRunAsyncCapturesSynchronousCallbackExceptionInReturnedTask()
    {
        var error = new InvalidOperationException("callback failed");
        var activity = new FuncTaskActivity("async", _ => throw error);

        ValueTask runTask = activity.RunAsync(new Context());

        Assert.IsTrue(runTask.IsFaulted);
        InvalidOperationException thrown = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            async () => await runTask);
        Assert.AreSame(error, thrown);
    }

    [TestMethod]
    public async Task FuncTaskActivityRunAsyncPropagatesFaultedCallbackTask()
    {
        var error = new InvalidOperationException("faulted task");
        var activity = new FuncTaskActivity("async", _ => Task.FromException(error));

        ValueTask runTask = activity.RunAsync(new Context());

        Assert.IsTrue(runTask.IsFaulted);
        InvalidOperationException thrown = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            async () => await runTask);
        Assert.AreSame(error, thrown);
    }

    [TestMethod]
    public async Task FuncTaskActivityRunAsyncPropagatesCanceledCallbackTask()
    {
        var activity = new FuncTaskActivity("async", _ => Task.FromCanceled(new CancellationToken(true)));

        ValueTask runTask = activity.RunAsync(new Context());

        Assert.IsTrue(runTask.IsCanceled);
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await runTask);
    }

    [TestMethod]
    public async Task FuncTaskActivityRunAsyncInvokesCallbackOnceForEveryInvocation()
    {
        var firstContext = new Context();
        var secondContext = new Context();
        var receivedContexts = new List<IContext>();
        var activity = new FuncTaskActivity("async", context =>
        {
            receivedContexts.Add(context);
            return Task.CompletedTask;
        });

        await activity.RunAsync(firstContext);
        await activity.RunAsync(secondContext);

        Assert.AreEqual(2, receivedContexts.Count);
        Assert.AreSame(firstContext, receivedContexts[0]);
        Assert.AreSame(secondContext, receivedContexts[1]);
    }

    [TestMethod]
    public void ActionActivityConstructorThrowsWhenActionIsNull()
    {
        Action<IContext> action = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => new ActionActivity("sync", action));

        Assert.AreEqual("action", exception.ParamName);
    }

    [TestMethod]
    public void ActionActivityConstructorStoresName()
    {
        var activity = new ActionActivity("sync activity", _ => { });

        Assert.AreEqual("sync activity", activity.Name);
    }

    [TestMethod]
    public async Task ActionActivityRunAsyncInvokesActionWithContextAndReturnsCompletedTask()
    {
        var context = new Context();
        IContext? receivedContext = null;
        int invocations = 0;
        var activity = new ActionActivity("sync", currentContext =>
        {
            invocations++;
            receivedContext = currentContext;
        });

        ValueTask runTask = activity.RunAsync(context);

        Assert.IsTrue(runTask.IsCompletedSuccessfully);
        Assert.AreEqual(1, invocations);
        Assert.AreSame(context, receivedContext);

        await runTask;
        Assert.AreEqual(1, invocations);
    }

    [TestMethod]
    public void ActionActivityRunAsyncThrowsSynchronouslyWhenActionThrows()
    {
        var error = new InvalidOperationException("action failed");
        var activity = new ActionActivity("sync", _ => throw error);

        InvalidOperationException thrown = Assert.ThrowsExactly<InvalidOperationException>(
            () => activity.RunAsync(new Context()));

        Assert.AreSame(error, thrown);
    }

    [TestMethod]
    public async Task ActionActivityRunAsyncInvokesActionOnceForEveryInvocation()
    {
        var firstContext = new Context();
        var secondContext = new Context();
        var receivedContexts = new List<IContext>();
        var activity = new ActionActivity("sync", context => receivedContexts.Add(context));

        await activity.RunAsync(firstContext);
        await activity.RunAsync(secondContext);

        Assert.AreEqual(2, receivedContexts.Count);
        Assert.AreSame(firstContext, receivedContexts[0]);
        Assert.AreSame(secondContext, receivedContexts[1]);
    }
}
