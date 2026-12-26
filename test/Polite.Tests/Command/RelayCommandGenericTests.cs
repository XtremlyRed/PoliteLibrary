using System.Windows.Input;

namespace Polite.Tests.Command;

/// <summary>
/// Verifies the generic synchronous relay command, including parameter validation, predicate handling,
/// binding parameter conversion, execution-state tracking, concurrency prevention, contravariance, and implicit conversion.
/// </summary>
[TestClass]
public sealed class RelayCommandGenericTests
{
    [TestMethod]
    public void ConstructorThrowsWhenExecuteIsNull()
    {
        Action<string> execute = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => new RelayCommand<string>(execute));
        ArgumentNullException predicateException = Assert.ThrowsExactly<ArgumentNullException>(() => new RelayCommand<string>(execute, _ => true));

        Assert.AreEqual("execute", exception.ParamName);
        Assert.AreEqual("execute", predicateException.ParamName);
    }

    [TestMethod]
    public void CanExecuteWithoutPredicateReturnsTrueForAnyParameter()
    {
        var stringCommand = new RelayCommand<string?>(_ => { });
        var valueCommand = new RelayCommand<int>(_ => { });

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
        var command = new RelayCommand<string?>(_ => { }, value =>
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
    public void ExecuteInvokesActionWithParameterWithoutCheckingPredicateOrChangingState()
    {
        string? received = "sentinel";
        bool isExecutingDuringAction = true;
        int notifications = 0;
        RelayCommand<string?>? command = null;
        command = new RelayCommand<string?>(value =>
        {
            received = value;
            isExecutingDuringAction = command!.IsExecuting;
        }, _ => false);
        command.CanExecuteChanged += (_, _) => notifications++;

        command.Execute(null);

        Assert.IsNull(received);
        Assert.IsFalse(isExecutingDuringAction);
        Assert.AreEqual(0, notifications);
        Assert.IsFalse(command.IsExecuting);
        Assert.IsFalse(command.CanExecute(null));
    }

    [TestMethod]
    public void ExecuteSupportsNullableValueTypeParameters()
    {
        var received = new List<int?>();
        var command = new RelayCommand<int?>(value => received.Add(value));

        command.Execute(null);
        command.Execute(7);

        CollectionAssert.AreEqual(new int?[] { null, 7 }, received);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public void ExecutePropagatesActionExceptionWithoutChangingState()
    {
        var error = new InvalidOperationException("generic failure");
        int notifications = 0;
        var command = new RelayCommand<string>(_ => throw error);
        command.CanExecuteChanged += (_, _) => notifications++;

        InvalidOperationException thrown = Assert.ThrowsExactly<InvalidOperationException>(() => command.Execute("value"));

        Assert.AreSame(error, thrown);
        Assert.IsFalse(command.IsExecuting);
        Assert.AreEqual(0, notifications);
        Assert.IsTrue(command.CanExecute("value"));
    }

    [TestMethod]
    public void BindingExecuteConvertsParameterAndTracksExecutionState()
    {
        int received = -1;
        bool isExecutingDuringAction = false;
        var notifications = new List<bool>();
        RelayCommand<int>? command = null;
        command = new RelayCommand<int>(value =>
        {
            received = value;
            isExecutingDuringAction = command!.IsExecuting;
        });
        command.CanExecuteChanged += (_, _) => notifications.Add(command!.IsExecuting);

        ((ICommand)command).Execute("not an int");

        Assert.AreEqual(0, received);
        Assert.IsTrue(isExecutingDuringAction);
        CollectionAssert.AreEqual(new[] { true, false }, notifications);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public void BindingExecuteConvertsIncompatibleAndNullValuesToDefaultForValueTypes()
    {
        var received = new List<int>();
        var command = new RelayCommand<int>(value => received.Add(value));

        ((ICommand)command).Execute("not an int");
        ((ICommand)command).Execute(null);
        ((ICommand)command).Execute(42);

        CollectionAssert.AreEqual(new[] { 0, 0, 42 }, received);
    }

    [TestMethod]
    public void BindingExecuteConvertsIncompatibleAndNullValuesToDefaultForReferenceTypes()
    {
        var received = new List<string?>();
        var command = new RelayCommand<string?>(value => received.Add(value));

        ((ICommand)command).Execute(123);
        ((ICommand)command).Execute(null);
        ((ICommand)command).Execute("ok");

        CollectionAssert.AreEqual(new string?[] { null, null, "ok" }, received);
    }

    [TestMethod]
    public void BindingExecuteConvertsIncompatibleAndNullValuesToDefaultForNullableValueTypes()
    {
        var received = new List<int?>();
        var command = new RelayCommand<int?>(value => received.Add(value));

        ((ICommand)command).Execute("bad");
        ((ICommand)command).Execute(null);
        ((ICommand)command).Execute(7);

        CollectionAssert.AreEqual(new int?[] { null, null, 7 }, received);
    }

    [TestMethod]
    public void BindingCanExecuteConvertsParameterBeforeEvaluatingPredicate()
    {
        var received = new List<int>();
        var command = new RelayCommand<int>(_ => { }, value =>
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
        var command = new RelayCommand<string?>(_ => { }, value => value is null);

        Assert.IsTrue(((ICommand)command).CanExecute(123));
        Assert.IsTrue(((ICommand)command).CanExecute(null));
        Assert.IsFalse(((ICommand)command).CanExecute("text"));
    }

    [TestMethod]
    public void CanExecuteReturnsFalseWhileExecutingWithoutInvokingPredicate()
    {
        int predicateCalls = 0;
        bool typedCanExecuteDuringAction = true;
        bool bindingCanExecuteDuringAction = true;
        RelayCommand<int>? command = null;
        command = new RelayCommand<int>(_ =>
        {
            typedCanExecuteDuringAction = command!.CanExecute(5);
            bindingCanExecuteDuringAction = ((ICommand)command).CanExecute("bad");
        }, _ =>
        {
            predicateCalls++;
            return true;
        });

        ((ICommand)command).Execute(5);

        Assert.IsFalse(typedCanExecuteDuringAction);
        Assert.IsFalse(bindingCanExecuteDuringAction);
        Assert.AreEqual(0, predicateCalls);
        Assert.IsTrue(command.CanExecute(5));
        Assert.AreEqual(1, predicateCalls);
    }

    [TestMethod]
    public void BindingExecuteIgnoresCanExecutePredicate()
    {
        int executions = 0;
        int received = 0;
        int notifications = 0;
        var command = new RelayCommand<int>(value =>
        {
            executions++;
            received = value;
        }, _ => false);
        command.CanExecuteChanged += (_, _) => notifications++;

        ((ICommand)command).Execute(12);

        Assert.AreEqual(1, executions);
        Assert.AreEqual(12, received);
        Assert.AreEqual(2, notifications);
        Assert.IsFalse(command.IsExecuting);
        Assert.IsFalse(command.CanExecute(12));
    }

    [TestMethod]
    public void BindingExecuteIgnoresReentrantCallFromAction()
    {
        int executions = 0;
        var received = new List<string>();
        RelayCommand<string>? command = null;
        command = new RelayCommand<string>(value =>
        {
            executions++;
            received.Add(value);
            ((ICommand)command!).Execute("nested");
        });

        ((ICommand)command).Execute("outer");

        Assert.AreEqual(1, executions);
        CollectionAssert.AreEqual(new[] { "outer" }, received);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public async Task BindingExecutePreventsConcurrentExecutionForSynchronousAction()
    {
        using var started = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        int executions = 0;
        int notifications = 0;
        int received = -1;
        var command = new RelayCommand<int>(value =>
        {
            Interlocked.Exchange(ref received, value);
            Interlocked.Increment(ref executions);
            started.Set();
            release.Wait(TimeSpan.FromSeconds(10));
        });
        command.CanExecuteChanged += (_, _) => Interlocked.Increment(ref notifications);

        Task firstExecution = Task.Run(() => ((ICommand)command).Execute(17));

        try
        {
            Assert.IsTrue(started.Wait(TimeSpan.FromSeconds(5)));
            Assert.IsTrue(command.IsExecuting);
            Assert.IsFalse(command.CanExecute(17));

            ((ICommand)command).Execute(99);

            Assert.AreEqual(1, Volatile.Read(ref executions));
            Assert.AreEqual(17, Volatile.Read(ref received));
            Assert.AreEqual(1, Volatile.Read(ref notifications));
        }
        finally
        {
            release.Set();
        }

        await firstExecution.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.AreEqual(1, Volatile.Read(ref executions));
        Assert.AreEqual(17, Volatile.Read(ref received));
        Assert.AreEqual(2, Volatile.Read(ref notifications));
        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute(17));
    }

    [TestMethod]
    public void CanExecutePredicateExceptionPropagatesWithoutChangingState()
    {
        var error = new InvalidOperationException("generic predicate failure");
        int predicateCalls = 0;
        int executions = 0;
        int notifications = 0;
        var command = new RelayCommand<int>(_ => executions++, _ =>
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
    public void ImplicitConversionFromActionCreatesExecutableCommand()
    {
        int received = 0;
        Action<string> action = value => received = value.Length;

        RelayCommand<string> command = action;

        Assert.IsTrue(command.CanExecute("abc"));
        command.Execute("abc");
        Assert.AreEqual(3, received);
    }

    [TestMethod]
    public void ImplicitConversionFromNullActionThrowsArgumentNullException()
    {
        Action<string> action = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() =>
        {
            RelayCommand<string> command = action;
        });

        Assert.AreEqual("execute", exception.ParamName);
    }

    [TestMethod]
    public void ContravariantInterfaceAllowsGeneralHandlerToBeUsedAsSpecificCommand()
    {
        object? received = null;
        IRelayCommand<string> command = new RelayCommand<object>(value => received = value);

        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute("text"));

        command.Execute("text");

        Assert.AreEqual("text", received);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public void InterfacesExposeTypedAndBindingMembers()
    {
        int received = 0;
        var command = new RelayCommand<int>(value => received = value);
        IRelayCommand<int> typedCommand = command;
        ICommand bindingCommand = typedCommand;
        RelayCommandBase<int> baseCommand = command;

        Assert.IsFalse(typedCommand.IsExecuting);
        Assert.IsFalse(baseCommand.IsExecuting);
        Assert.IsTrue(typedCommand.CanExecute(7));
        Assert.IsTrue(bindingCommand.CanExecute(7));

        typedCommand.Execute(7);
        bindingCommand.Execute(8);

        Assert.AreEqual(8, received);
        Assert.IsFalse(typedCommand.IsExecuting);
    }
}
