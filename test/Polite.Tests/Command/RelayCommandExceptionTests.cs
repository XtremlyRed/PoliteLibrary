using System.Windows.Input;

namespace Polite.Tests.Command;

/// <summary>
/// Verifies global command exception handling, including callback registration, replacement, clearing,
/// exception routing for every relay command type, execution-state cleanup, and unhandled exception propagation.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class RelayCommandExceptionTests
{
    private EventHandler<Exception>? savedCallback;
    private SynchronizationContext? savedSynchronizationContext;

    [TestInitialize]
    public void Initialize()
    {
        savedCallback = CommandTestReflection.GetGlobalExceptionCallback();
        savedSynchronizationContext = SynchronizationContext.Current;
        CommandTestReflection.SetGlobalExceptionCallback(null);
        SynchronizationContext.SetSynchronizationContext(null);
    }

    [TestCleanup]
    public void Cleanup()
    {
        CommandTestReflection.SetGlobalExceptionCallback(savedCallback);
        SynchronizationContext.SetSynchronizationContext(savedSynchronizationContext);
    }

    [TestMethod]
    public void SetGlobalCommandExceptionCallbackStoresCallbackInSharedHelper()
    {
        EventHandler<Exception> callback = (_, _) => { };

        RelayCommand.SetGlobalCommandExceptionCallback(callback);

        Assert.AreSame(callback, CommandTestReflection.GetGlobalExceptionCallback());

        RelayCommand.SetGlobalCommandExceptionCallback(null!);

        Assert.IsNull(CommandTestReflection.GetGlobalExceptionCallback());
    }

    [TestMethod]
    public void GlobalCallbackHandlesSyncCommandExceptionAndClearsExecutionState()
    {
        var error = new InvalidOperationException("sync command failure");
        var captured = new List<Exception>();
        var notifications = new List<bool>();
        var context = new CapturingSynchronizationContext();
        var command = new RelayCommand(() => throw error);
        bool isExecutingInCallback = false;
        int notificationsInCallback = -1;
        RelayCommand.SetGlobalCommandExceptionCallback((_, ex) =>
        {
            captured.Add(ex);
            isExecutingInCallback = command.IsExecuting;
            notificationsInCallback = notifications.Count;
        });
        command.CanExecuteChanged += (_, _) => notifications.Add(command.IsExecuting);

        ExecuteBinding(command, null, context);

        CollectionAssert.AreEqual(new[] { error }, captured);
        Assert.IsTrue(isExecutingInCallback);
        Assert.AreEqual(1, notificationsInCallback);
        CollectionAssert.AreEqual(new[] { true, false }, notifications);
        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute());
        Assert.AreEqual(0, context.PostedCount);
    }

    [TestMethod]
    public void GlobalCallbackHandlesGenericSyncCommandExceptionAndClearsExecutionState()
    {
        var error = new InvalidOperationException("generic sync command failure");
        var captured = new List<Exception>();
        var notifications = new List<bool>();
        var context = new CapturingSynchronizationContext();
        var command = new RelayCommand<int>(_ => throw error);
        bool isExecutingInCallback = false;
        RelayCommand.SetGlobalCommandExceptionCallback((_, ex) =>
        {
            captured.Add(ex);
            isExecutingInCallback = command.IsExecuting;
        });
        command.CanExecuteChanged += (_, _) => notifications.Add(command.IsExecuting);

        ExecuteBinding(command, 42, context);

        CollectionAssert.AreEqual(new[] { error }, captured);
        Assert.IsTrue(isExecutingInCallback);
        CollectionAssert.AreEqual(new[] { true, false }, notifications);
        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute(42));
        Assert.AreEqual(0, context.PostedCount);
    }

    [TestMethod]
    public void GlobalCallbackHandlesAsyncCommandSynchronousExceptionAndClearsExecutionState()
    {
        var error = new InvalidOperationException("async command synchronous failure");
        var captured = new List<Exception>();
        var notifications = new List<bool>();
        var context = new CapturingSynchronizationContext();
        var command = new RelayCommandAsync(() => { throw error; });
        bool isExecutingInCallback = false;
        RelayCommand.SetGlobalCommandExceptionCallback((_, ex) =>
        {
            captured.Add(ex);
            isExecutingInCallback = command.IsExecuting;
        });
        command.CanExecuteChanged += (_, _) => notifications.Add(command.IsExecuting);

        ExecuteBinding(command, null, context);

        CollectionAssert.AreEqual(new[] { error }, captured);
        Assert.IsTrue(isExecutingInCallback);
        CollectionAssert.AreEqual(new[] { true, false }, notifications);
        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute());
        Assert.AreEqual(0, context.PostedCount);
    }

    [TestMethod]
    public void GlobalCallbackHandlesGenericAsyncCommandFaultedTaskExceptionAndClearsExecutionState()
    {
        var error = new InvalidOperationException("generic async task failure");
        var captured = new List<Exception>();
        var notifications = new List<bool>();
        var context = new CapturingSynchronizationContext();
        var command = new RelayCommandAsync<int>(_ => new ValueTask(Task.FromException(error)));
        bool isExecutingInCallback = false;
        RelayCommand.SetGlobalCommandExceptionCallback((_, ex) =>
        {
            captured.Add(ex);
            isExecutingInCallback = command.IsExecuting;
        });
        command.CanExecuteChanged += (_, _) => notifications.Add(command.IsExecuting);

        ExecuteBinding(command, 42, context);

        CollectionAssert.AreEqual(new[] { error }, captured);
        Assert.IsTrue(isExecutingInCallback);
        CollectionAssert.AreEqual(new[] { true, false }, notifications);
        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute(42));
        Assert.AreEqual(0, context.PostedCount);
    }

    [TestMethod]
    public async Task GlobalCallbackHandlesAsyncCommandExceptionAfterAwaitingTask()
    {
        var error = new InvalidOperationException("delayed failure");
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var captured = new List<Exception>();
        var notifications = new List<bool>();
        var context = new CapturingSynchronizationContext();
        bool isExecutingInCallback = false;
        var command = new RelayCommandAsync(() => new ValueTask(completion.Task));
        RelayCommand.SetGlobalCommandExceptionCallback((_, ex) =>
        {
            captured.Add(ex);
            isExecutingInCallback = command.IsExecuting;
        });
        command.CanExecuteChanged += (_, _) => notifications.Add(command.IsExecuting);

        ExecuteBinding(command, null, context);

        Assert.IsTrue(command.IsExecuting);
        Assert.AreEqual(0, captured.Count);
        CollectionAssert.AreEqual(new[] { true }, notifications);

        completion.SetException(error);
        await CommandTestHelpers.WaitUntilAsync(() => context.PostedCount == 1);

        Exception? posted = context.RunNextPostedCallback();

        Assert.IsNull(posted);
        Assert.AreEqual(1, context.PostedCount);
        Assert.IsNull(context.RunNextPostedCallback());
        CollectionAssert.AreEqual(new[] { error }, captured);
        Assert.IsTrue(isExecutingInCallback);
        CollectionAssert.AreEqual(new[] { true, false }, notifications);
        Assert.IsFalse(command.IsExecuting);
        Assert.IsTrue(command.CanExecute());
        Assert.AreEqual(0, context.PostedCount);
    }

    [TestMethod]
    public void GlobalCallbackExceptionPropagatesThroughAsyncVoidBindingPathAfterStateCleanup()
    {
        var error = new InvalidOperationException("command failure");
        var callbackError = new InvalidOperationException("callback failure");
        var notifications = new List<bool>();
        var context = new CapturingSynchronizationContext();
        var command = new RelayCommand(() => throw error);
        RelayCommand.SetGlobalCommandExceptionCallback((_, _) => throw callbackError);
        command.CanExecuteChanged += (_, _) => notifications.Add(command.IsExecuting);

        ExecuteBinding(command, null, context);

        Assert.IsFalse(command.IsExecuting);
        CollectionAssert.AreEqual(new[] { true, false }, notifications);
        Assert.AreEqual(1, context.PostedCount);
        Exception? posted = context.RunNextPostedCallback();
        Assert.AreSame(callbackError, posted);
        Assert.IsFalse(command.IsExecuting);
        Assert.AreEqual(0, context.PostedCount);
    }

    [TestMethod]
    public void GlobalCallbackHandledExceptionAllowsSubsequentExecution()
    {
        var error = new InvalidOperationException("transient failure");
        int attempts = 0;
        var captured = new List<Exception>();
        var notifications = new List<bool>();
        var context = new CapturingSynchronizationContext();
        var command = new RelayCommand(() =>
        {
            attempts++;
            if (attempts == 1)
            {
                throw error;
            }
        });
        RelayCommand.SetGlobalCommandExceptionCallback((_, ex) => captured.Add(ex));
        command.CanExecuteChanged += (_, _) => notifications.Add(command.IsExecuting);

        ExecuteBinding(command, null, context);
        ExecuteBinding(command, null, context);

        Assert.AreEqual(2, attempts);
        CollectionAssert.AreEqual(new[] { error }, captured);
        CollectionAssert.AreEqual(new[] { true, false, true, false }, notifications);
        Assert.IsFalse(command.IsExecuting);
        Assert.AreEqual(0, context.PostedCount);
    }

    [TestMethod]
    public void SetGlobalCommandExceptionCallbackReplacesPreviousCallback()
    {
        var firstErrors = new List<Exception>();
        var secondErrors = new List<Exception>();
        var firstError = new InvalidOperationException("first");
        var secondError = new InvalidOperationException("second");
        var context = new CapturingSynchronizationContext();
        RelayCommand.SetGlobalCommandExceptionCallback((_, ex) => firstErrors.Add(ex));

        ExecuteBinding(new RelayCommand(() => throw firstError), null, context);

        RelayCommand.SetGlobalCommandExceptionCallback((_, ex) => secondErrors.Add(ex));

        ExecuteBinding(new RelayCommand(() => throw secondError), null, context);

        CollectionAssert.AreEqual(new[] { firstError }, firstErrors);
        CollectionAssert.AreEqual(new[] { secondError }, secondErrors);
        Assert.AreEqual(0, context.PostedCount);
    }

    [TestMethod]
    public void SetGlobalCommandExceptionCallbackNullClearsRegisteredCallback()
    {
        var error = new InvalidOperationException("cleared failure");
        int callbackCalls = 0;
        var context = new CapturingSynchronizationContext();
        RelayCommand.SetGlobalCommandExceptionCallback((_, _) => callbackCalls++);
        Assert.IsNotNull(CommandTestReflection.GetGlobalExceptionCallback());

        RelayCommand.SetGlobalCommandExceptionCallback(null!);

        Assert.IsNull(CommandTestReflection.GetGlobalExceptionCallback());
        ExecuteBinding(new RelayCommand(() => throw error), null, context);
        Assert.AreEqual(0, callbackCalls);
        Assert.AreEqual(1, context.PostedCount);
        Assert.AreSame(error, context.RunNextPostedCallback());
    }

    [TestMethod]
    public void NoGlobalCallbackRethrowsSyncCommandExceptionOnSynchronizationContext()
    {
        var error = new InvalidOperationException("unhandled sync failure");
        var notifications = new List<bool>();
        var context = new CapturingSynchronizationContext();
        var command = new RelayCommand(() => throw error);
        command.CanExecuteChanged += (_, _) => notifications.Add(command.IsExecuting);

        ExecuteBinding(command, null, context);

        Assert.IsFalse(command.IsExecuting);
        CollectionAssert.AreEqual(new[] { true, false }, notifications);
        Assert.AreEqual(1, context.PostedCount);
        Assert.AreSame(error, context.RunNextPostedCallback());
    }

    [TestMethod]
    public void NoGlobalCallbackRethrowsGenericSyncCommandExceptionOnSynchronizationContext()
    {
        var error = new InvalidOperationException("unhandled generic sync failure");
        var notifications = new List<bool>();
        var context = new CapturingSynchronizationContext();
        var command = new RelayCommand<int>(_ => throw error);
        command.CanExecuteChanged += (_, _) => notifications.Add(command.IsExecuting);

        ExecuteBinding(command, 42, context);

        Assert.IsFalse(command.IsExecuting);
        CollectionAssert.AreEqual(new[] { true, false }, notifications);
        Assert.AreEqual(1, context.PostedCount);
        Assert.AreSame(error, context.RunNextPostedCallback());
    }

    [TestMethod]
    public void NoGlobalCallbackRethrowsAsyncCommandSynchronousExceptionOnSynchronizationContext()
    {
        var error = new InvalidOperationException("unhandled async synchronous failure");
        var notifications = new List<bool>();
        var context = new CapturingSynchronizationContext();
        var command = new RelayCommandAsync(() => { throw error; });
        command.CanExecuteChanged += (_, _) => notifications.Add(command.IsExecuting);

        ExecuteBinding(command, null, context);

        Assert.IsFalse(command.IsExecuting);
        CollectionAssert.AreEqual(new[] { true, false }, notifications);
        Assert.AreEqual(1, context.PostedCount);
        Assert.AreSame(error, context.RunNextPostedCallback());
    }

    [TestMethod]
    public void NoGlobalCallbackRethrowsGenericAsyncCommandFaultedTaskOnSynchronizationContext()
    {
        var error = new InvalidOperationException("unhandled generic async task failure");
        var notifications = new List<bool>();
        var context = new CapturingSynchronizationContext();
        var command = new RelayCommandAsync<int>(_ => new ValueTask(Task.FromException(error)));
        command.CanExecuteChanged += (_, _) => notifications.Add(command.IsExecuting);

        ExecuteBinding(command, 42, context);

        Assert.IsFalse(command.IsExecuting);
        CollectionAssert.AreEqual(new[] { true, false }, notifications);
        Assert.AreEqual(1, context.PostedCount);
        Assert.AreSame(error, context.RunNextPostedCallback());
    }

    [TestMethod]
    public async Task TypedExecuteMethodsDoNotRouteExceptionsToGlobalCallback()
    {
        var error = new InvalidOperationException("typed failure");
        var callbackErrors = new List<Exception>();
        RelayCommand.SetGlobalCommandExceptionCallback((_, ex) => callbackErrors.Add(ex));
        var syncCommand = new RelayCommand(() => throw error);
        var genericSyncCommand = new RelayCommand<int>(_ => throw error);
        var asyncCommand = new RelayCommandAsync(() => { throw error; });
        var genericAsyncCommand = new RelayCommandAsync<int>(_ => new ValueTask(Task.FromException(error)));

        Assert.ThrowsExactly<InvalidOperationException>(() => syncCommand.Execute());
        Assert.ThrowsExactly<InvalidOperationException>(() => genericSyncCommand.Execute(5));
        InvalidOperationException asyncThrown = Assert.ThrowsExactly<InvalidOperationException>(() => asyncCommand.ExecuteAsync());
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () => await genericAsyncCommand.ExecuteAsync(5));

        Assert.AreSame(error, asyncThrown);
        Assert.AreEqual(0, callbackErrors.Count);
        Assert.IsFalse(syncCommand.IsExecuting);
        Assert.IsFalse(genericSyncCommand.IsExecuting);
        Assert.IsFalse(asyncCommand.IsExecuting);
        Assert.IsFalse(genericAsyncCommand.IsExecuting);
    }

    [TestMethod]
    public void GlobalCallbackIsNotInvokedForCanExecutePredicateExceptions()
    {
        var error = new InvalidOperationException("predicate failure");
        var callbackErrors = new List<Exception>();
        RelayCommand.SetGlobalCommandExceptionCallback((_, ex) => callbackErrors.Add(ex));
        var command = new RelayCommand(() => { }, () => throw error);

        InvalidOperationException thrown = Assert.ThrowsExactly<InvalidOperationException>(() => ((ICommand)command).CanExecute(null));

        Assert.AreSame(error, thrown);
        Assert.AreEqual(0, callbackErrors.Count);
        Assert.IsFalse(command.IsExecuting);
    }

    [TestMethod]
    public void GlobalCallbackReceivesOwnerAsSender()
    {
        var owner = new object();
        var error = new InvalidOperationException("owned failure");
        object? capturedSender = null;
        var context = new CapturingSynchronizationContext();
        var command = new RelayCommand(() => throw error)
        {
            Owner = owner,
        };
        RelayCommand.SetGlobalCommandExceptionCallback((sender, _) => capturedSender = sender);

        ExecuteBinding(command, null, context);

        Assert.AreSame(owner, capturedSender);
    }

    [TestMethod]
    public void GlobalCallbackReceivesNullSenderWhenOwnerIsNotAssigned()
    {
        var error = new InvalidOperationException("unowned failure");
        var context = new CapturingSynchronizationContext();
        bool invoked = false;
        object? capturedSender = new object();
        RelayCommand.SetGlobalCommandExceptionCallback((sender, _) =>
        {
            invoked = true;
            capturedSender = sender;
        });

        ExecuteBinding(new RelayCommand(() => throw error), null, context);

        Assert.IsTrue(invoked);
        Assert.IsNull(capturedSender);
    }

    private static void ExecuteBinding(ICommand command, object? parameter, SynchronizationContext? context)
    {
        SynchronizationContext? previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);
        try
        {
            command.Execute(parameter);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }
}
