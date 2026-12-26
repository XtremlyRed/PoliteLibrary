using System.Windows.Input;

namespace Polite.Tests.Command;

/// <summary>
/// Verifies the generic asynchronous relay command, including constructor validation, predicate handling,
/// binding parameter conversion, direct execution bypass behavior, execution-state tracking, notification ordering,
/// concurrency prevention, contravariance, and implicit conversion.
/// </summary>
[TestClass]
public sealed class RelayCommandAsyncGenericTests
{
    [TestMethod]
    public void ConstructorThrowsWhenExecuteIsNull()
    {
        Func<string, ValueTask> execute = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => new RelayCommandAsync<string>(execute));
        ArgumentNullException predicateException = Assert.ThrowsExactly<ArgumentNullException>(() => new RelayCommandAsync<string>(execute, _ => true));

        Assert.AreEqual("execute", exception.ParamName);
        Assert.AreEqual("execute", predicateException.ParamName);
    }

    [TestMethod]
    public async Task ConstructorAcceptsNullPredicateAndTreatsCommandAsExecutable()
    {
        int received = 0;
        var command = new RelayCommandAsync<int>(value =>
        {
            received = value;
            return ValueTask.CompletedTask;
        }, null);

        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute(7));

        await command.ExecuteAsync(7);

        Assert.AreEqual(7, received);
    }

    [TestMethod]
    public void CanExecuteWithoutPredicateReturnsTrueForAnyParameter()
    {
        var stringCommand = new RelayCommandAsync<string?>(_ => ValueTask.CompletedTask);
        var valueCommand = new RelayCommandAsync<int>(_ => ValueTask.CompletedTask);

        Assert.IsTrue(stringCommand.CanExecute(null));
        Assert.IsTrue(stringCommand.CanExecute("text"));
        Assert.IsTrue(valueCommand.CanExecute(0));
        Assert.IsTrue(valueCommand.CanExecute(-1));
        Assert.IsFalse(stringCommand.IsExecuting);
        Assert.IsFalse(valueCommand.IsExecuting);
    }

    [TestMethod]
    public void CanExecutePassesParameterToPredicateAndReflectsResult()
    {
        var received = new List<string?>();
        var command = new RelayCommandAsync<string?>(_ => ValueTask.CompletedTask, value =>
        {
            received.Add(value);
            return value?.Length > 2;
        });

        Assert.IsFalse(command.CanExecute(null));
        Assert.IsFalse(command.CanExecute("ab"));
        Assert.IsTrue(command.CanExecute("abc"));

        CollectionAssert.AreEqual(new string?[] { null, "ab", "abc" }, received);
    }

    [TestMethod]
    public async Task ExecuteAsyncInvokesDelegateWithParameterAndReturnsTaskAsIsWithoutChangingState()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task sourceTask = completion.Task;
        string? received = null;
        int notifications = 0;
        var command = new RelayCommandAsync<string>(value =>
        {
            received = value;
            return new ValueTask(sourceTask);
        });
        command.CanExecuteChanged += (_, _) => notifications++;

        ValueTask result = command.ExecuteAsync("input");

        Assert.AreEqual("input", received);
        Assert.AreSame(sourceTask, result.AsTask());
        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute("other"));
        Assert.AreEqual(0, notifications);

        completion.SetResult();
        await result;

        Assert.IsFalse(command.IsExecuting);
        Assert.AreEqual(0, notifications);
    }

    [TestMethod]
    public async Task ExecuteAsyncPassesReferenceNullAndValueTypeParameters()
    {
        var strings = new List<string?>();
        var stringCommand = new RelayCommandAsync<string?>(value =>
        {
            strings.Add(value);
            return ValueTask.CompletedTask;
        });
        var ints = new List<int>();
        var intCommand = new RelayCommandAsync<int>(value =>
        {
            ints.Add(value);
            return ValueTask.CompletedTask;
        });

        await stringCommand.ExecuteAsync(null);
        await stringCommand.ExecuteAsync("text");
        await intCommand.ExecuteAsync(42);

        CollectionAssert.AreEqual(new string?[] { null, "text" }, strings);
        CollectionAssert.AreEqual(new[] { 42 }, ints);
    }

    [TestMethod]
    public void ExecuteAsyncPropagatesSynchronousExceptionWithoutChangingState()
    {
        var error = new InvalidOperationException("generic async sync failure");
        int notifications = 0;
        var command = new RelayCommandAsync<string>(_ => throw error);
        command.CanExecuteChanged += (_, _) => notifications++;

        InvalidOperationException thrown = Assert.ThrowsExactly<InvalidOperationException>(() =>
        {
            command.ExecuteAsync("value");
        });

        Assert.AreSame(error, thrown);
        Assert.IsFalse(command.IsExecuting);
        Assert.AreEqual(0, notifications);
        Assert.IsTrue(command.CanExecute("value"));
    }

    [TestMethod]
    public async Task ExecuteAsyncPropagatesFaultedTaskWithoutChangingState()
    {
        var error = new InvalidOperationException("generic async task failure");
        int notifications = 0;
        var command = new RelayCommandAsync<int>(_ => new ValueTask(Task.FromException(error)));
        command.CanExecuteChanged += (_, _) => notifications++;

        ValueTask result = command.ExecuteAsync(5);

        Assert.IsTrue(result.IsFaulted);
        Assert.IsFalse(command.IsExecuting);
        Assert.AreEqual(0, notifications);

        InvalidOperationException thrown = await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () => await result);

        Assert.AreSame(error, thrown);
        Assert.IsFalse(command.IsExecuting);
        Assert.AreEqual(0, notifications);
        Assert.IsTrue(command.CanExecute(5));
    }

    [TestMethod]
    public void BindingExecuteConvertsParameterAndTracksExecutionState()
    {
        int received = -1;
        bool isExecutingDuringDelegate = false;
        var notifications = new List<bool>();
        RelayCommandAsync<int>? command = null;
        command = new RelayCommandAsync<int>(value =>
        {
            received = value;
            isExecutingDuringDelegate = command!.IsExecuting;
            return ValueTask.CompletedTask;
        });
        command.CanExecuteChanged += (_, _) => notifications.Add(command!.IsExecuting);

        ((ICommand)command).Execute("not an int");

        Assert.AreEqual(0, received);
        Assert.IsTrue(isExecutingDuringDelegate);
        CollectionAssert.AreEqual(new[] { true, false }, notifications);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public void BindingExecuteConvertsIncompatibleAndNullValuesToDefaultForValueTypes()
    {
        var received = new List<int>();
        var command = new RelayCommandAsync<int>(value =>
        {
            received.Add(value);
            return ValueTask.CompletedTask;
        });

        ((ICommand)command).Execute("not an int");
        ((ICommand)command).Execute(null);
        ((ICommand)command).Execute(42);

        CollectionAssert.AreEqual(new[] { 0, 0, 42 }, received);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public void BindingExecuteConvertsIncompatibleAndNullValuesToDefaultForReferenceTypes()
    {
        var received = new List<string?>();
        var command = new RelayCommandAsync<string?>(value =>
        {
            received.Add(value);
            return ValueTask.CompletedTask;
        });

        ((ICommand)command).Execute(123);
        ((ICommand)command).Execute(null);
        ((ICommand)command).Execute("ok");

        CollectionAssert.AreEqual(new string?[] { null, null, "ok" }, received);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public void BindingExecuteConvertsIncompatibleAndNullValuesToDefaultForNullableValueTypes()
    {
        var received = new List<int?>();
        var command = new RelayCommandAsync<int?>(value =>
        {
            received.Add(value);
            return ValueTask.CompletedTask;
        });

        ((ICommand)command).Execute("bad");
        ((ICommand)command).Execute(null);
        ((ICommand)command).Execute(7);

        CollectionAssert.AreEqual(new int?[] { null, null, 7 }, received);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public void BindingCanExecuteConvertsParameterBeforeEvaluatingPredicate()
    {
        var received = new List<int>();
        var command = new RelayCommandAsync<int>(_ => ValueTask.CompletedTask, value =>
        {
            received.Add(value);
            return value == 0;
        });

        Assert.IsTrue(((ICommand)command).CanExecute(null));
        Assert.IsTrue(((ICommand)command).CanExecute("bad"));
        Assert.IsFalse(((ICommand)command).CanExecute(5));

        CollectionAssert.AreEqual(new[] { 0, 0, 5 }, received);
    }

    [TestMethod]
    public void BindingCanExecuteConvertsParameterForReferenceTypePredicate()
    {
        var command = new RelayCommandAsync<string?>(_ => ValueTask.CompletedTask, value => value is null);

        Assert.IsTrue(((ICommand)command).CanExecute(123));
        Assert.IsTrue(((ICommand)command).CanExecute(null));
        Assert.IsFalse(((ICommand)command).CanExecute("text"));
    }

    [TestMethod]
    public async Task BindingExecuteTracksPendingExecutionAndBlocksConcurrentCalls()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int executions = 0;
        string? received = null;
        var notifications = new List<bool>();
        RelayCommandAsync<string>? command = null;
        command = new RelayCommandAsync<string>(value =>
        {
            Interlocked.Increment(ref executions);
            received = value;
            return new ValueTask(completion.Task);
        });
        command.CanExecuteChanged += (_, _) =>
        {
            lock (notifications)
            {
                notifications.Add(command!.IsExecuting);
            }

            if (!command.IsExecuting)
            {
                finished.TrySetResult();
            }
        };

        ((ICommand)command).Execute("first");

        Assert.IsTrue(command.IsExecuting);
        Assert.IsFalse(command.CanExecute("other"));
        Assert.IsFalse(((ICommand)command).CanExecute("other"));
        Assert.AreEqual(1, Volatile.Read(ref executions));
        Assert.AreEqual("first", received);
        Assert.AreEqual(1, notifications.Count);
        Assert.IsTrue(notifications[0]);

        ((ICommand)command).Execute("second");

        Assert.AreEqual(1, Volatile.Read(ref executions));
        Assert.AreEqual("first", received);
        Assert.AreEqual(1, notifications.Count);

        completion.SetResult();
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute("other"));
        Assert.AreEqual(1, Volatile.Read(ref executions));
        CollectionAssert.AreEqual(new[] { true, false }, notifications);
    }

    [TestMethod]
    public async Task BindingExecuteRaisesNotificationBeforeDelegateAndAfterCompletion()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var events = new List<string>();
        RelayCommandAsync<string>? command = null;

        async ValueTask ExecuteCoreAsync(string value)
        {
            events.Add($"start:{command!.IsExecuting}:{value}");
            await completion.Task;
            events.Add($"end:{command!.IsExecuting}:{value}");
        }

        command = new RelayCommandAsync<string>(value => ExecuteCoreAsync(value));
        command.CanExecuteChanged += (_, _) =>
        {
            events.Add($"changed:{command!.IsExecuting}");

            if (!command.IsExecuting)
            {
                finished.TrySetResult();
            }
        };

        ((ICommand)command).Execute("payload");

        CollectionAssert.AreEqual(new[] { "changed:True", "start:True:payload" }, events);

        completion.SetResult();
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(5));

        CollectionAssert.AreEqual(new[] { "changed:True", "start:True:payload", "end:True:payload", "changed:False" }, events);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public async Task CanExecuteReturnsFalseWhileExecutingWithoutInvokingPredicate()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int predicateCalls = 0;
        bool typedCanExecuteDuringDelegate = true;
        bool bindingCanExecuteDuringDelegate = true;
        RelayCommandAsync<int>? command = null;
        command = new RelayCommandAsync<int>(_ =>
        {
            typedCanExecuteDuringDelegate = command!.CanExecute(5);
            bindingCanExecuteDuringDelegate = ((ICommand)command).CanExecute("bad");
            return new ValueTask(completion.Task);
        }, _ =>
        {
            predicateCalls++;
            return true;
        });
        command.CanExecuteChanged += (_, _) =>
        {
            if (!command!.IsExecuting)
            {
                finished.TrySetResult();
            }
        };

        ((ICommand)command).Execute(5);

        Assert.IsFalse(typedCanExecuteDuringDelegate);
        Assert.IsFalse(bindingCanExecuteDuringDelegate);
        Assert.AreEqual(0, predicateCalls);
        Assert.IsTrue(command.IsExecuting);
        Assert.IsFalse(command.CanExecute(5));

        completion.SetResult();
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.IsTrue(command.CanExecute(5));
        Assert.AreEqual(1, predicateCalls);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public void BindingExecuteIgnoresCanExecutePredicate()
    {
        int executions = 0;
        string? received = null;
        int notifications = 0;
        var command = new RelayCommandAsync<string>(value =>
        {
            executions++;
            received = value;
            return ValueTask.CompletedTask;
        }, _ => false);
        command.CanExecuteChanged += (_, _) => notifications++;

        ((ICommand)command).Execute("value");

        Assert.AreEqual(1, executions);
        Assert.AreEqual("value", received);
        Assert.AreEqual(2, notifications);
        Assert.IsFalse(command.IsExecuting);
        Assert.IsFalse(command.CanExecute("value"));
    }

    [TestMethod]
    public void BindingExecuteIgnoresReentrantCallFromDelegate()
    {
        int executions = 0;
        var received = new List<string>();
        RelayCommandAsync<string>? command = null;
        command = new RelayCommandAsync<string>(value =>
        {
            executions++;
            received.Add(value);
            ((ICommand)command!).Execute("nested");
            return ValueTask.CompletedTask;
        });

        ((ICommand)command).Execute("outer");

        Assert.AreEqual(1, executions);
        CollectionAssert.AreEqual(new[] { "outer" }, received);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public async Task ConcurrentBindingExecuteCallsOnlyInvokeDelegateOnce()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var gate = new ManualResetEventSlim(false);
        int executions = 0;
        int received = -1;
        var command = new RelayCommandAsync<int>(value =>
        {
            Interlocked.Increment(ref executions);
            Interlocked.Exchange(ref received, value);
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
            .Select(index => Task.Run(() =>
            {
                gate.Wait();
                ((ICommand)command).Execute(index);
            }))
            .ToArray();

        gate.Set();
        await Task.WhenAll(callers).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.AreEqual(1, Volatile.Read(ref executions));
        Assert.IsTrue(command.IsExecuting);
        Assert.IsTrue(Volatile.Read(ref received) >= 0 && Volatile.Read(ref received) < 16);

        completion.SetResult();
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.IsFalse(command.IsExecuting);
        Assert.AreEqual(1, Volatile.Read(ref executions));
    }

    [TestMethod]
    public void CanExecutePredicateExceptionPropagatesWithoutChangingState()
    {
        var error = new InvalidOperationException("generic async predicate failure");
        int predicateCalls = 0;
        int executions = 0;
        int notifications = 0;
        var command = new RelayCommandAsync<int>(_ =>
        {
            executions++;
            return ValueTask.CompletedTask;
        }, _ =>
        {
            predicateCalls++;
            throw error;
        });
        command.CanExecuteChanged += (_, _) => notifications++;

        InvalidOperationException typedException = Assert.ThrowsExactly<InvalidOperationException>(() => command.CanExecute(1));
        InvalidOperationException bindingException = Assert.ThrowsExactly<InvalidOperationException>(() => ((ICommand)command).CanExecute(1));

        Assert.AreSame(error, typedException);
        Assert.AreSame(error, bindingException);
        Assert.AreEqual(2, predicateCalls);
        Assert.AreEqual(0, executions);
        Assert.AreEqual(0, notifications);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public async Task ContravariantInterfaceAllowsGeneralHandlerToBeUsedAsSpecificCommand()
    {
        object? received = null;
        IRelayCommandAsync<string> command = new RelayCommandAsync<object>(value =>
        {
            received = value;
            return ValueTask.CompletedTask;
        });

        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute("text"));

        await command.ExecuteAsync("text");

        Assert.AreEqual("text", received);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public async Task ImplicitConversionFromFuncCreatesExecutableCommand()
    {
        int received = 0;
        Func<int, ValueTask> execute = value =>
        {
            received = value;
            return ValueTask.CompletedTask;
        };

        RelayCommandAsync<int> command = execute;

        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute(5));

        await command.ExecuteAsync(5);

        Assert.AreEqual(5, received);
    }

    [TestMethod]
    public void ImplicitConversionFromNullFuncThrowsArgumentNullException()
    {
        Func<int, ValueTask> execute = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() =>
        {
            RelayCommandAsync<int> command = execute;
        });

        Assert.AreEqual("execute", exception.ParamName);
    }

    [TestMethod]
    public async Task InterfacesExposeTypedAndBindingMembers()
    {
        int received = 0;
        var command = new RelayCommandAsync<int>(value =>
        {
            received = value;
            return ValueTask.CompletedTask;
        });
        IRelayCommandAsync<int> typedCommand = command;
        ICommand bindingCommand = typedCommand;
        RelayCommandBase<int> baseCommand = command;

        Assert.IsFalse(typedCommand.IsExecuting);
        Assert.IsFalse(baseCommand.IsExecuting);
        Assert.IsTrue(typedCommand.CanExecute(7));
        Assert.IsTrue(bindingCommand.CanExecute(7));

        await typedCommand.ExecuteAsync(7);
        bindingCommand.Execute(8);

        Assert.AreEqual(8, received);
        Assert.IsFalse(typedCommand.IsExecuting);
    }
}
