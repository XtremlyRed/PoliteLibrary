using System.Windows.Input;

namespace Polite.Tests.Command;

/// <summary>
/// Verifies the parameterless synchronous relay command, including constructor validation, predicate handling,
/// binding execution state, notification ordering, concurrency prevention, and implicit conversion.
/// </summary>
[TestClass]
public sealed class RelayCommandTests
{
    [TestMethod]
    public void ConstructorThrowsWhenExecuteIsNull()
    {
        Action execute = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => new RelayCommand(execute));
        ArgumentNullException predicateException = Assert.ThrowsExactly<ArgumentNullException>(() => new RelayCommand(execute, () => true));

        Assert.AreEqual("execute", exception.ParamName);
        Assert.AreEqual("execute", predicateException.ParamName);
    }

    [TestMethod]
    public void ConstructorAcceptsNullPredicateAndTreatsCommandAsExecutable()
    {
        int executions = 0;
        var command = new RelayCommand(() => executions++, null);

        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute());

        command.Execute();

        Assert.AreEqual(1, executions);
    }

    [TestMethod]
    public void CanExecuteUsesPredicateAndReflectsStateChanges()
    {
        bool allowed = false;
        int predicateCalls = 0;
        var command = new RelayCommand(() => { }, () =>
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
    public void ExecuteInvokesActionWithoutCheckingPredicateOrChangingExecutionState()
    {
        int executions = 0;
        int notifications = 0;
        bool isExecutingDuringAction = true;
        RelayCommand? command = null;
        command = new RelayCommand(() =>
        {
            executions++;
            isExecutingDuringAction = command!.IsExecuting;
        }, () => false);
        command.CanExecuteChanged += (_, _) => notifications++;

        command.Execute();

        Assert.AreEqual(1, executions);
        Assert.IsFalse(isExecutingDuringAction);
        Assert.AreEqual(0, notifications);
        Assert.IsFalse(command.IsExecuting);
        Assert.IsFalse(command.CanExecute());
    }

    [TestMethod]
    public void ExecutePropagatesActionExceptionWithoutChangingState()
    {
        var error = new InvalidOperationException("sync failure");
        int notifications = 0;
        var command = new RelayCommand(() => throw error);
        command.CanExecuteChanged += (_, _) => notifications++;

        InvalidOperationException thrown = Assert.ThrowsExactly<InvalidOperationException>(() => command.Execute());

        Assert.AreSame(error, thrown);
        Assert.IsFalse(command.IsExecuting);
        Assert.AreEqual(0, notifications);
        Assert.IsTrue(command.CanExecute());
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("text")]
    [DataRow(42)]
    public void BindingCanExecuteIgnoresBindingParameter(object? parameter)
    {
        int predicateCalls = 0;
        var command = new RelayCommand(() => { }, () =>
        {
            predicateCalls++;
            return true;
        });

        Assert.IsTrue(((ICommand)command).CanExecute(parameter));
        Assert.AreEqual(1, predicateCalls);
    }

    [TestMethod]
    public void BindingCanExecuteReturnsFalseWhileCommandIsExecuting()
    {
        bool isExecutingDuringAction = false;
        bool bindingCanExecuteDuringAction = true;
        bool typedCanExecuteDuringAction = true;
        RelayCommand? command = null;
        command = new RelayCommand(() =>
        {
            isExecutingDuringAction = command!.IsExecuting;
            bindingCanExecuteDuringAction = ((ICommand)command).CanExecute(null);
            typedCanExecuteDuringAction = command.CanExecute();
        });

        ((ICommand)command).Execute("ignored");

        Assert.IsTrue(isExecutingDuringAction);
        Assert.IsFalse(bindingCanExecuteDuringAction);
        Assert.IsFalse(typedCanExecuteDuringAction);
        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute());
    }

    [TestMethod]
    public void BindingExecuteRaisesCanExecuteChangedBeforeAndAfterAction()
    {
        var notifications = new List<bool>();
        int notificationsSeenByAction = -1;
        RelayCommand? command = null;
        command = new RelayCommand(() => notificationsSeenByAction = notifications.Count);
        command.CanExecuteChanged += (_, _) => notifications.Add(command!.IsExecuting);

        ((ICommand)command).Execute("ignored");

        Assert.AreEqual(1, notificationsSeenByAction);
        CollectionAssert.AreEqual(new[] { true, false }, notifications);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public void BindingExecuteIgnoresCanExecutePredicate()
    {
        int executions = 0;
        int notifications = 0;
        var command = new RelayCommand(() => executions++, () => false);
        command.CanExecuteChanged += (_, _) => notifications++;

        ((ICommand)command).Execute(null);

        Assert.AreEqual(1, executions);
        Assert.AreEqual(2, notifications);
        Assert.IsFalse(command.IsExecuting);
        Assert.IsFalse(command.CanExecute());
    }

    [TestMethod]
    public void BindingExecuteIgnoresReentrantCallFromAction()
    {
        int executions = 0;
        RelayCommand? command = null;
        command = new RelayCommand(() =>
        {
            executions++;
            ((ICommand)command!).Execute(null);
        });

        ((ICommand)command).Execute(null);

        Assert.AreEqual(1, executions);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public async Task BindingExecutePreventsConcurrentExecutionForSynchronousAction()
    {
        using var started = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        int executions = 0;
        int notifications = 0;
        var command = new RelayCommand(() =>
        {
            Interlocked.Increment(ref executions);
            started.Set();
            release.Wait(TimeSpan.FromSeconds(10));
        });
        command.CanExecuteChanged += (_, _) => Interlocked.Increment(ref notifications);

        Task firstExecution = Task.Run(() => ((ICommand)command).Execute(null));

        try
        {
            Assert.IsTrue(started.Wait(TimeSpan.FromSeconds(5)));
            Assert.IsTrue(command.IsExecuting);

            ((ICommand)command).Execute(null);

            Assert.AreEqual(1, Volatile.Read(ref executions));
            Assert.AreEqual(1, Volatile.Read(ref notifications));
        }
        finally
        {
            release.Set();
        }

        await firstExecution.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.AreEqual(1, Volatile.Read(ref executions));
        Assert.AreEqual(2, Volatile.Read(ref notifications));
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public void CanExecutePredicateExceptionPropagatesWithoutChangingState()
    {
        var error = new InvalidOperationException("predicate failure");
        int executions = 0;
        int notifications = 0;
        var command = new RelayCommand(() => executions++, () => throw error);
        command.CanExecuteChanged += (_, _) => notifications++;

        InvalidOperationException typedException = Assert.ThrowsExactly<InvalidOperationException>(() => command.CanExecute());
        InvalidOperationException bindingException = Assert.ThrowsExactly<InvalidOperationException>(() => ((ICommand)command).CanExecute(null));

        Assert.AreSame(error, typedException);
        Assert.AreSame(error, bindingException);
        Assert.IsFalse(command.IsExecuting);
        Assert.AreEqual(0, executions);
        Assert.AreEqual(0, notifications);
    }

    [TestMethod]
    public void CanExecuteChangedSubscribersAreInvokedAndCanUnsubscribe()
    {
        int notifications = 0;
        EventHandler handler = (_, _) => notifications++;
        var command = new RelayCommand(() => { });
        command.CanExecuteChanged += handler;

        ((ICommand)command).Execute(null);
        Assert.AreEqual(2, notifications);

        command.CanExecuteChanged -= handler;

        ((ICommand)command).Execute(null);
        Assert.AreEqual(2, notifications);
    }

    [TestMethod]
    public void ImplicitConversionFromActionCreatesExecutableCommand()
    {
        int executions = 0;
        Action action = () => executions++;

        RelayCommand command = action;

        Assert.IsNotNull(command);
        Assert.IsTrue(command.CanExecute());
        command.Execute();
        Assert.AreEqual(1, executions);
    }

    [TestMethod]
    public void ImplicitConversionFromNullActionThrowsArgumentNullException()
    {
        Action action = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() =>
        {
            RelayCommand command = action;
        });

        Assert.AreEqual("execute", exception.ParamName);
    }

    [TestMethod]
    public void InterfacesExposeParameterlessAndCommandMembers()
    {
        int executions = 0;
        var command = new RelayCommand(() => executions++);
        IRelayCommand relayCommand = command;
        ICommand bindingCommand = relayCommand;
        RelayCommandBase<object> baseCommand = command;

        Assert.IsFalse(relayCommand.IsExecuting);
        Assert.IsFalse(baseCommand.IsExecuting);
        Assert.IsTrue(relayCommand.CanExecute());
        Assert.IsTrue(bindingCommand.CanExecute("ignored"));

        relayCommand.Execute();
        bindingCommand.Execute("ignored");

        Assert.AreEqual(2, executions);
        Assert.IsFalse(relayCommand.IsExecuting);
    }
}
