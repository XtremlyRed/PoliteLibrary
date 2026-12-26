using System.Windows.Input;

namespace Polite.Tests.Command;

/// <summary>
/// Verifies the parameterless asynchronous relay command, including constructor validation, predicate handling,
/// direct execution bypass behavior, binding execution state, notification ordering, concurrency prevention, and implicit conversion.
/// </summary>
[TestClass]
public sealed class RelayCommandAsyncTests
{
    [TestMethod]
    public void ConstructorThrowsWhenExecuteIsNull()
    {
        Func<ValueTask> execute = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => new RelayCommandAsync(execute));
        ArgumentNullException predicateException = Assert.ThrowsExactly<ArgumentNullException>(() => new RelayCommandAsync(execute, () => true));

        Assert.AreEqual("execute", exception.ParamName);
        Assert.AreEqual("execute", predicateException.ParamName);
    }

    [TestMethod]
    public async Task ConstructorAcceptsNullPredicateAndTreatsCommandAsExecutable()
    {
        int executions = 0;
        var command = new RelayCommandAsync(() =>
        {
            executions++;
            return ValueTask.CompletedTask;
        }, null);

        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute());

        await command.ExecuteAsync();

        Assert.AreEqual(1, executions);
    }

    [TestMethod]
    public void CanExecuteUsesPredicateAndReflectsStateChanges()
    {
        bool allowed = false;
        int predicateCalls = 0;
        var command = new RelayCommandAsync(() => ValueTask.CompletedTask, () =>
        {
            predicateCalls++;
            return allowed;
        });

        Assert.IsFalse(command.CanExecute());
        Assert.AreEqual(1, predicateCalls);

        allowed = true;

        Assert.IsTrue(command.CanExecute());
        Assert.IsTrue(command.CanExecute());
        Assert.AreEqual(3, predicateCalls);
    }

    [TestMethod]
    public async Task ExecuteAsyncInvokesDelegateAndReturnsTaskAsIsWithoutChangingState()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task sourceTask = completion.Task;
        int executions = 0;
        int notifications = 0;
        var command = new RelayCommandAsync(() =>
        {
            executions++;
            return new ValueTask(sourceTask);
        });
        command.CanExecuteChanged += (_, _) => notifications++;

        ValueTask result = command.ExecuteAsync();

        Assert.AreEqual(1, executions);
        Assert.AreSame(sourceTask, result.AsTask());
        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute());
        Assert.AreEqual(0, notifications);

        completion.SetResult();
        await result;

        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute());
        Assert.AreEqual(0, notifications);
    }

    [TestMethod]
    public void ExecuteAsyncPropagatesSynchronousExceptionWithoutChangingState()
    {
        var error = new InvalidOperationException("sync async failure");
        int notifications = 0;
        var command = new RelayCommandAsync(() => throw error);
        command.CanExecuteChanged += (_, _) => notifications++;

        InvalidOperationException thrown = Assert.ThrowsExactly<InvalidOperationException>(() =>
        {
            command.ExecuteAsync();
        });

        Assert.AreSame(error, thrown);
        Assert.IsFalse(command.IsExecuting);
        Assert.AreEqual(0, notifications);
        Assert.IsTrue(command.CanExecute());
    }

    [TestMethod]
    public async Task ExecuteAsyncPropagatesFaultedTaskWithoutChangingState()
    {
        var error = new InvalidOperationException("async task failure");
        int notifications = 0;
        var command = new RelayCommandAsync(() => new ValueTask(Task.FromException(error)));
        command.CanExecuteChanged += (_, _) => notifications++;

        ValueTask result = command.ExecuteAsync();

        Assert.IsTrue(result.IsFaulted);
        Assert.IsFalse(command.IsExecuting);
        Assert.AreEqual(0, notifications);

        InvalidOperationException thrown = await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () => await result);

        Assert.AreSame(error, thrown);
        Assert.IsFalse(command.IsExecuting);
        Assert.AreEqual(0, notifications);
        Assert.IsTrue(command.CanExecute());
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("text")]
    [DataRow(42)]
    public void BindingExecuteIgnoresBindingParameter(object? parameter)
    {
        int executions = 0;
        var command = new RelayCommandAsync(() =>
        {
            executions++;
            return ValueTask.CompletedTask;
        });

        ((ICommand)command).Execute(parameter);

        Assert.AreEqual(1, executions);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("text")]
    [DataRow(42)]
    public void BindingCanExecuteIgnoresBindingParameter(object? parameter)
    {
        int predicateCalls = 0;
        var command = new RelayCommandAsync(() => ValueTask.CompletedTask, () =>
        {
            predicateCalls++;
            return true;
        });

        Assert.IsTrue(((ICommand)command).CanExecute(parameter));
        Assert.AreEqual(1, predicateCalls);
    }

    [TestMethod]
    public async Task BindingExecuteTracksPendingExecutionAndBlocksConcurrentCalls()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int executions = 0;
        var notifications = new List<bool>();
        var command = new RelayCommandAsync(() =>
        {
            Interlocked.Increment(ref executions);
            return new ValueTask(completion.Task);
        });
        command.CanExecuteChanged += (_, _) =>
        {
            lock (notifications)
            {
                notifications.Add(command.IsExecuting);
            }

            if (!command.IsExecuting)
            {
                finished.TrySetResult();
            }
        };

        ((ICommand)command).Execute(null);

        Assert.IsTrue(command.IsExecuting);
        Assert.IsFalse(command.CanExecute());
        Assert.IsFalse(((ICommand)command).CanExecute("ignored"));
        Assert.AreEqual(1, Volatile.Read(ref executions));
        Assert.AreEqual(1, notifications.Count);
        Assert.IsTrue(notifications[0]);

        ((ICommand)command).Execute(null);

        Assert.AreEqual(1, Volatile.Read(ref executions));
        Assert.AreEqual(1, notifications.Count);

        completion.SetResult();
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute());
        Assert.AreEqual(1, Volatile.Read(ref executions));
        CollectionAssert.AreEqual(new[] { true, false }, notifications);
    }

    [TestMethod]
    public async Task BindingExecuteRaisesNotificationBeforeDelegateAndAfterCompletion()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var events = new List<string>();
        RelayCommandAsync? command = null;

        async ValueTask ExecuteCoreAsync()
        {
            events.Add($"start:{command!.IsExecuting}");
            await completion.Task;
            events.Add($"end:{command!.IsExecuting}");
        }

        command = new RelayCommandAsync(() => ExecuteCoreAsync());
        command.CanExecuteChanged += (_, _) =>
        {
            events.Add($"changed:{command!.IsExecuting}");

            if (!command.IsExecuting)
            {
                finished.TrySetResult();
            }
        };

        ((ICommand)command).Execute(null);

        CollectionAssert.AreEqual(new[] { "changed:True", "start:True" }, events);

        completion.SetResult();
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(5));

        CollectionAssert.AreEqual(new[] { "changed:True", "start:True", "end:True", "changed:False" }, events);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public void BindingExecuteIgnoresCanExecutePredicate()
    {
        int executions = 0;
        int notifications = 0;
        var command = new RelayCommandAsync(() =>
        {
            executions++;
            return ValueTask.CompletedTask;
        }, () => false);
        command.CanExecuteChanged += (_, _) => notifications++;

        ((ICommand)command).Execute(null);

        Assert.AreEqual(1, executions);
        Assert.AreEqual(2, notifications);
        Assert.IsFalse(command.IsExecuting);
        Assert.IsFalse(command.CanExecute());
    }

    [TestMethod]
    public void BindingExecuteIgnoresReentrantCallFromDelegate()
    {
        int executions = 0;
        RelayCommandAsync? command = null;
        command = new RelayCommandAsync(() =>
        {
            executions++;
            ((ICommand)command!).Execute(null);
            return ValueTask.CompletedTask;
        });

        ((ICommand)command).Execute(null);

        Assert.AreEqual(1, executions);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public void BindingExecuteCompletesSynchronouslyForCompletedDelegate()
    {
        int executions = 0;
        var notifications = new List<bool>();
        RelayCommandAsync? command = null;
        command = new RelayCommandAsync(() =>
        {
            executions++;
            return ValueTask.CompletedTask;
        });
        command.CanExecuteChanged += (_, _) => notifications.Add(command!.IsExecuting);

        ((ICommand)command).Execute("ignored");

        Assert.AreEqual(1, executions);
        Assert.IsFalse(command.IsExecuting);
        CollectionAssert.AreEqual(new[] { true, false }, notifications);
    }

    [TestMethod]
    public async Task ConcurrentBindingExecuteCallsOnlyInvokeDelegateOnce()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var gate = new ManualResetEventSlim(false);
        int executions = 0;
        var command = new RelayCommandAsync(() =>
        {
            Interlocked.Increment(ref executions);
            return new ValueTask(completion.Task);
        });
        command.CanExecuteChanged += (_, _) =>
        {
            if (!command.IsExecuting)
            {
                finished.TrySetResult();
            }
        };

        Task[] callers = Enumerable.Range(0, 16)
            .Select(_ => Task.Run(() =>
            {
                gate.Wait();
                ((ICommand)command).Execute(null);
            }))
            .ToArray();

        gate.Set();
        await Task.WhenAll(callers).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.AreEqual(1, Volatile.Read(ref executions));
        Assert.IsTrue(command.IsExecuting);

        completion.SetResult();
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.IsFalse(command.IsExecuting);
        Assert.AreEqual(1, Volatile.Read(ref executions));
    }

    [TestMethod]
    public void CanExecutePredicateExceptionPropagatesWithoutChangingState()
    {
        var error = new InvalidOperationException("async predicate failure");
        int predicateCalls = 0;
        int executions = 0;
        int notifications = 0;
        var command = new RelayCommandAsync(() =>
        {
            executions++;
            return ValueTask.CompletedTask;
        }, () =>
        {
            predicateCalls++;
            throw error;
        });
        command.CanExecuteChanged += (_, _) => notifications++;

        InvalidOperationException typedException = Assert.ThrowsExactly<InvalidOperationException>(() => command.CanExecute());
        InvalidOperationException bindingException = Assert.ThrowsExactly<InvalidOperationException>(() => ((ICommand)command).CanExecute(null));

        Assert.AreSame(error, typedException);
        Assert.AreSame(error, bindingException);
        Assert.AreEqual(2, predicateCalls);
        Assert.AreEqual(0, executions);
        Assert.AreEqual(0, notifications);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public async Task ImplicitConversionFromFuncCreatesExecutableCommand()
    {
        int executions = 0;
        Func<ValueTask> execute = () =>
        {
            executions++;
            return ValueTask.CompletedTask;
        };

        RelayCommandAsync command = execute;

        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute());

        await command.ExecuteAsync();

        Assert.AreEqual(1, executions);
    }

    [TestMethod]
    public void ImplicitConversionFromNullFuncThrowsArgumentNullException()
    {
        Func<ValueTask> execute = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() =>
        {
            RelayCommandAsync command = execute;
        });

        Assert.AreEqual("execute", exception.ParamName);
    }

    [TestMethod]
    public async Task InterfacesExposeParameterlessAndCommandMembers()
    {
        int executions = 0;
        var command = new RelayCommandAsync(() =>
        {
            executions++;
            return ValueTask.CompletedTask;
        });
        IRelayCommandAsync relayCommand = command;
        ICommand bindingCommand = relayCommand;
        RelayCommandBase<object> baseCommand = command;

        Assert.IsFalse(relayCommand.IsExecuting);
        Assert.IsFalse(baseCommand.IsExecuting);
        Assert.IsTrue(relayCommand.CanExecute());
        Assert.IsTrue(bindingCommand.CanExecute(null));

        await relayCommand.ExecuteAsync();
        bindingCommand.Execute(null);

        Assert.AreEqual(2, executions);
        Assert.IsFalse(relayCommand.IsExecuting);
    }
}
