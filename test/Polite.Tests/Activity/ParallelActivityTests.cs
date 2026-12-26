namespace Polite.Tests.Activities;

/// <summary>
/// Verifies <see cref="ParallelActivity"/>, including constructor validation, concurrent thread-pool execution,
/// shared context forwarding, completion waiting, exception propagation, nesting, and repeated execution.
/// </summary>
[TestClass]
public sealed class ParallelActivityTests
{
    [TestMethod]
    public void ConstructorThrowsWhenNameIsNull()
    {
        string name = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => new ParallelActivity(name));

        Assert.AreEqual("name", exception.ParamName);
    }

    [TestMethod]
    public void ConstructorStoresNameAndInheritsCompositeActivity()
    {
        var parallel = new ParallelActivity("parallel");

        Assert.AreEqual("parallel", parallel.Name);
        Assert.IsInstanceOfType<CompositeActivity>(parallel);
        Assert.IsInstanceOfType<Activity>(parallel);
    }

    [TestMethod]
    public async Task RunAsyncWithNoChildrenCompletesSuccessfully()
    {
        var parallel = new ParallelActivity("parallel");

        ValueTask runTask = parallel.RunAsync(new Context());

        Assert.IsTrue(runTask.IsCompletedSuccessfully);
        await runTask;
    }

    [TestMethod]
    public async Task RunAsyncExecutesAllChildrenConcurrentlyWithSharedContext()
    {
        var context = new Context();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        IContext?[] receivedContexts = new IContext?[2];
        int startedCount = 0;
        int completedCount = 0;
        Func<IContext, Task> first = async currentContext =>
        {
            receivedContexts[0] = currentContext;
            if (Interlocked.Increment(ref startedCount) == 2)
            {
                allStarted.TrySetResult();
            }

            await gate.Task.ConfigureAwait(false);
            Interlocked.Increment(ref completedCount);
        };
        Func<IContext, Task> second = async currentContext =>
        {
            receivedContexts[1] = currentContext;
            if (Interlocked.Increment(ref startedCount) == 2)
            {
                allStarted.TrySetResult();
            }

            await gate.Task.ConfigureAwait(false);
            Interlocked.Increment(ref completedCount);
        };
        var parallel = new ParallelActivity("parallel");
        parallel.Add("first", first);
        parallel.Add("second", second);

        Task runTask = parallel.RunAsync(context).AsTask();

        try
        {
            await allStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.AreEqual(2, Volatile.Read(ref startedCount));
            Assert.AreEqual(0, Volatile.Read(ref completedCount));
            Assert.IsFalse(runTask.IsCompleted);
        }
        finally
        {
            gate.TrySetResult();
        }

        await runTask;

        Assert.AreEqual(2, Volatile.Read(ref completedCount));
        Assert.AreSame(context, receivedContexts[0]);
        Assert.AreSame(context, receivedContexts[1]);
    }

    [TestMethod]
    public async Task RunAsyncPassesSameContextToEveryChild()
    {
        const int childCount = 4;
        var context = new Context();
        IContext?[] receivedContexts = new IContext?[childCount];
        var parallel = new ParallelActivity("parallel");
        for (int i = 0; i < childCount; i++)
        {
            int index = i;
            var child = new ActionActivity($"child-{i}", currentContext => receivedContexts[index] = currentContext);
            parallel.Add(child);
        }

        await parallel.RunAsync(context);

        for (int i = 0; i < childCount; i++)
        {
            Assert.AreSame(context, receivedContexts[i]);
        }
    }

    [TestMethod]
    public async Task RunAsyncExecutesManyChildrenConcurrently()
    {
        const int childCount = 32;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int startedCount = 0;
        int activeCount = 0;
        int maxActiveCount = 0;
        int completedCount = 0;
        var parallel = new ParallelActivity("parallel");
        for (int i = 0; i < childCount; i++)
        {
            Func<IContext, Task> child = async _ =>
            {
                int active = Interlocked.Increment(ref activeCount);
                int observedMax;
                do
                {
                    observedMax = Volatile.Read(ref maxActiveCount);
                    if (active <= observedMax)
                    {
                        break;
                    }
                }
                while (Interlocked.CompareExchange(ref maxActiveCount, active, observedMax) != observedMax);

                if (Interlocked.Increment(ref startedCount) == childCount)
                {
                    allStarted.TrySetResult();
                }

                await gate.Task.ConfigureAwait(false);
                Interlocked.Decrement(ref activeCount);
                Interlocked.Increment(ref completedCount);
            };
            parallel.Add($"child-{i}", child);
        }

        Task runTask = parallel.RunAsync(new Context()).AsTask();

        try
        {
            await allStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.AreEqual(childCount, Volatile.Read(ref startedCount));
            Assert.AreEqual(childCount, Volatile.Read(ref activeCount));
            Assert.AreEqual(childCount, Volatile.Read(ref maxActiveCount));
            Assert.IsFalse(runTask.IsCompleted);
        }
        finally
        {
            gate.TrySetResult();
        }

        await runTask;

        Assert.AreEqual(0, Volatile.Read(ref activeCount));
        Assert.AreEqual(childCount, Volatile.Read(ref completedCount));
    }

    [TestMethod]
    public async Task RunAsyncWaitsForAllChildrenBeforePropagatingFailure()
    {
        var error = new InvalidOperationException("child failed");
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var blockingStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int blockingCompleted = 0;
        Func<IContext, Task> failing = _ => Task.FromException(error);
        Func<IContext, Task> blocking = async _ =>
        {
            blockingStarted.TrySetResult();
            await gate.Task.ConfigureAwait(false);
            Interlocked.Increment(ref blockingCompleted);
        };
        var parallel = new ParallelActivity("parallel");
        parallel.Add("failing", failing);
        parallel.Add("blocking", blocking);

        Task runTask = parallel.RunAsync(new Context()).AsTask();

        try
        {
            await blockingStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.IsFalse(runTask.IsCompleted);
        }
        finally
        {
            gate.TrySetResult();
        }

        InvalidOperationException thrown = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            async () => await runTask);
        Assert.AreSame(error, thrown);
        Assert.AreEqual(1, Volatile.Read(ref blockingCompleted));
    }

    [TestMethod]
    public async Task RunAsyncPropagatesSynchronousExceptionFromActionActivity()
    {
        var error = new InvalidOperationException("action failed");
        int failingInvocations = 0;
        int succeedingInvocations = 0;
        var failing = new ActionActivity("failing", _ =>
        {
            Interlocked.Increment(ref failingInvocations);
            throw error;
        });
        var succeeding = new ActionActivity("succeeding", _ => Interlocked.Increment(ref succeedingInvocations));
        var parallel = new ParallelActivity("parallel");
        parallel.Add(failing, succeeding);

        InvalidOperationException thrown = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            async () => await parallel.RunAsync(new Context()));

        Assert.AreSame(error, thrown);
        Assert.AreEqual(1, Volatile.Read(ref failingInvocations));
        Assert.AreEqual(1, Volatile.Read(ref succeedingInvocations));
    }

    [TestMethod]
    public void RunAsyncQueuesChildrenOnThreadPool()
    {
        int callerThreadId = 0;
        int childThreadId = 0;
        bool childWasThreadPoolThread = false;
        Exception? threadFailure = null;
        using var completed = new ManualResetEventSlim(false);
        var child = new ActionActivity("child", _ =>
        {
            childThreadId = Environment.CurrentManagedThreadId;
            childWasThreadPoolThread = Thread.CurrentThread.IsThreadPoolThread;
        });
        var parallel = new ParallelActivity("parallel");
        parallel.Add(child);
        var thread = new Thread(() =>
        {
            try
            {
                callerThreadId = Environment.CurrentManagedThreadId;
                parallel.RunAsync(new Context()).AsTask().GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                threadFailure = exception;
            }
            finally
            {
                completed.Set();
            }
        })
        {
            IsBackground = true,
        };
        thread.Start();

        Assert.IsTrue(completed.Wait(TimeSpan.FromSeconds(5)));
        Assert.IsTrue(thread.Join(TimeSpan.FromSeconds(5)));
        Assert.IsNull(threadFailure);
        Assert.IsTrue(childWasThreadPoolThread);
        Assert.AreNotEqual(callerThreadId, childThreadId);
    }

    [TestMethod]
    public async Task RunAsyncSupportsNestedCompositeActivities()
    {
        var events = new List<string>();
        var syncRoot = new object();
        var innerContexts = new List<IContext>();
        IContext? siblingContext = null;
        var innerFirst = new ActionActivity("inner-first", context =>
        {
            lock (syncRoot)
            {
                events.Add("inner-first");
                innerContexts.Add(context);
            }
        });
        var innerSecond = new ActionActivity("inner-second", context =>
        {
            lock (syncRoot)
            {
                events.Add("inner-second");
                innerContexts.Add(context);
            }
        });
        var inner = new CompositeActivity("inner");
        inner.Add(innerFirst, innerSecond);
        var sibling = new ActionActivity("sibling", context =>
        {
            lock (syncRoot)
            {
                events.Add("sibling");
            }

            siblingContext = context;
        });
        var parallel = new ParallelActivity("parallel");
        parallel.Add(inner, sibling);
        var context = new Context();

        await parallel.RunAsync(context);

        Assert.AreEqual(3, events.Count);
        Assert.IsTrue(events.IndexOf("inner-first") < events.IndexOf("inner-second"));
        Assert.IsTrue(events.Contains("sibling"));
        Assert.AreEqual(2, innerContexts.Count);
        foreach (IContext innerContext in innerContexts)
        {
            Assert.AreSame(context, innerContext);
        }

        Assert.AreSame(context, siblingContext);
    }

    [TestMethod]
    public async Task RunAsyncCanBeInvokedMultipleTimesWithDifferentContexts()
    {
        int invocations = 0;
        var syncRoot = new object();
        var receivedContexts = new List<IContext>();
        var child = new ActionActivity("child", context =>
        {
            Interlocked.Increment(ref invocations);
            lock (syncRoot)
            {
                receivedContexts.Add(context);
            }
        });
        var parallel = new ParallelActivity("parallel");
        parallel.Add(child);
        var firstContext = new Context();
        var secondContext = new Context();

        await parallel.RunAsync(firstContext);
        await parallel.RunAsync(secondContext);

        Assert.AreEqual(2, Volatile.Read(ref invocations));
        Assert.AreEqual(2, receivedContexts.Count);
        Assert.AreSame(firstContext, receivedContexts[0]);
        Assert.AreSame(secondContext, receivedContexts[1]);
    }
}
