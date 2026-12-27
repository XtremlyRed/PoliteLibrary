using System.Windows.Input;

namespace Polite.Tests;

[TestClass]
public sealed partial class RelayCommandGeneratorRuntimeTests
{
    [TestMethod]
    public void GeneratedSynchronousCommandsExecuteAndEvaluatePredicates()
    {
        var target = new CommandTarget();
        var firstCommand = target.IncrementCommand;

        Assert.AreSame(firstCommand, target.IncrementCommand);
        Assert.IsTrue(target.IncrementCommand.CanExecute());
        target.IncrementCommand.Execute();
        Assert.AreEqual(1, target.Count);
        Assert.IsFalse(target.IncrementCommand.CanExecute());

        Assert.IsTrue(target.SetValueCommand.CanExecute("allowed"));
        Assert.IsFalse(target.SetValueCommand.CanExecute(null));
        target.SetValueCommand.Execute("value");
        Assert.AreEqual("value", target.Value);
        ((ICommand)target.SetValueCommand).Execute("binding");
        Assert.AreEqual("binding", target.Value);
        Assert.IsFalse(((ICommand)target.SetValueCommand).CanExecute(42));
    }

    [TestMethod]
    public async Task GeneratedAsyncCommandsAwaitAllSupportedReturnTypes()
    {
        var target = new CommandTarget();

        await target.TaskCommand.ExecuteAsync();
        await target.ValueTaskCommand.ExecuteAsync();
        await target.TaskResultCommand.ExecuteAsync("task");
        await target.ValueTaskResultCommand.ExecuteAsync("value task");

        Assert.AreEqual(2, target.Count);
        Assert.AreEqual("value task", target.Value);
        Assert.IsTrue(target.TaskResultCommand.CanExecute("ok"));
        Assert.IsFalse(target.TaskResultCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task GeneratedAsyncCommandPropagatesExceptions()
    {
        var target = new CommandTarget();
        var error = await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () => await target.FailingCommand.ExecuteAsync());
        Assert.AreEqual("failure", error.Message);
    }

    [TestMethod]
    public async Task BindingExecutionTracksPendingAsyncCommand()
    {
        var target = new CommandTarget();
        var command = target.PendingCommand;
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var notifications = 0;
        command.CanExecuteChanged += (_, _) =>
        {
            notifications++;
            if (!command.IsExecuting)
            {
                finished.TrySetResult();
            }
        };

        ((ICommand)command).Execute(null);
        Assert.IsTrue(command.IsExecuting);
        Assert.IsFalse(command.CanExecute());
        ((ICommand)command).Execute(null);
        Assert.AreEqual(1, target.PendingCalls);
        target.PendingCompletion.SetResult();
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute());
        Assert.AreEqual(2, notifications);
    }

    [TestMethod]
    public void GeneratedCommandsAssignOwnerToContainingInstance()
    {
        var target = new CommandTarget();

        AssertSyncOwner(target, target.IncrementCommand);
        AssertGenericSyncOwner(target, target.SetValueCommand);
        AssertAsyncOwner(target, target.TaskCommand);
        AssertGenericAsyncOwner(target, target.TaskResultCommand);

        static void AssertSyncOwner(CommandTarget expected, IRelayCommand command) => AssertOwner(expected, (RelayCommandBase<object>)command);

        static void AssertGenericSyncOwner(CommandTarget expected, IRelayCommand<string?> command) => AssertOwner(expected, (RelayCommandBase<string?>)command);

        static void AssertAsyncOwner(CommandTarget expected, IRelayCommandAsync command) => AssertOwner(expected, (RelayCommandBase<object>)command);

        static void AssertGenericAsyncOwner(CommandTarget expected, IRelayCommandAsync<string?> command) => AssertOwner(expected, (RelayCommandBase<string?>)command);

        static void AssertOwner<TParameter>(CommandTarget expected, RelayCommandBase<TParameter> command)
        {
            Assert.IsTrue(command.Owner.TryGetTarget(out object? owner));
            Assert.AreSame(expected, owner);
        }
    }

    private sealed partial class CommandTarget
    {
        public int Count { get; private set; }
        public string? Value { get; private set; }
        public int PendingCalls { get; private set; }
        public TaskCompletionSource PendingCompletion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        [RelayCommand("IncrementCommand", nameof(CanIncrement))]
        private void Increment() => Count++;

        private bool CanIncrement() => Count == 0;

        [RelayCommand("SetValueCommand", nameof(CanSetValue))]
        private void SetValue(string? value) => Value = value;

        private bool CanSetValue(string? value) => value is not null;

        [RelayCommand]
        private Task TaskAsync()
        {
            Count++;
            return Task.CompletedTask;
        }

        [RelayCommand]
        private ValueTask ValueTaskAsync()
        {
            Count++;
            return ValueTask.CompletedTask;
        }

        [RelayCommand("TaskResultCommand", nameof(CanSetValue))]
        private Task<int> TaskResultAsync(string? value)
        {
            Value = value;
            return Task.FromResult(1);
        }

        [RelayCommand]
        private ValueTask<int> ValueTaskResultAsync(string? value)
        {
            Value = value;
            return ValueTask.FromResult(1);
        }

        [RelayCommand]
        private Task<int> FailingAsync() => Task.FromException<int>(new InvalidOperationException("failure"));

        [RelayCommand]
        private async Task PendingAsync()
        {
            PendingCalls++;
            await PendingCompletion.Task;
        }
    }
}
