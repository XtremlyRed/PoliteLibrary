using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Polite;

/// <summary>
/// Defines the non-generic relay-command contract that extends <see cref="ICommand"/> with parameterless execution
/// members and an execution-state indicator.
/// </summary>
/// <remarks>
/// This interface mirrors the parameterless overloads exposed by relay command implementations. It is useful when a
/// caller needs to invoke <see cref="Execute()"/> or <see cref="CanExecute()"/> directly without supplying a command
/// parameter, while <see cref="ICommand"/> supplies the standard binding members.
/// </remarks>
public interface IRelayCommand : ICommand
{
    /// <summary>
    /// Determines whether the command can execute in its current state.
    /// </summary>
    /// <returns><see langword="true"/> if the command can execute; otherwise, <see langword="false"/>.</returns>
    bool CanExecute();

    /// <summary>
    /// Executes the command's operation.
    /// </summary>
    void Execute();

    /// <summary>
    /// Gets a value indicating whether the command is currently executing.
    /// </summary>
    /// <value><see langword="true"/> while the command is executing; otherwise, <see langword="false"/>.</value>
    bool IsExecuting { get; }
}

/// <summary>
/// Implements a parameterless relay command that wraps an <see cref="Action"/> and an optional execution predicate.
/// </summary>
/// <remarks>
/// The command is intended for operations that do not require a command parameter. <see cref="ICommand"/> binding
/// members are supplied by <see cref="RelayCommandBase{T}"/>, while this type exposes strongly typed parameterless
/// <see cref="Execute()"/> and <see cref="CanExecute()"/> methods. Execution is blocked while the base class reports
/// that the command is already running.
/// </remarks>
public class RelayCommand : RelayCommandBase<object>, IRelayCommand, ICommand
{
    /// <summary>
    /// Stores the action invoked when the command executes.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly Action execute;

    /// <summary>
    /// Stores the optional predicate that determines whether the command may execute.
    /// </summary>
    /// <remarks>
    /// When this field is <see langword="null"/>, the command is considered executable whenever it is not already
    /// executing.
    /// </remarks>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly Func<bool>? canExecute;

    /// <summary>
    /// Initializes a new instance of the <see cref="RelayCommand"/> class.
    /// </summary>
    /// <param name="execute">The action to invoke when the command executes.</param>
    /// <param name="canExecute">
    /// An optional predicate that determines whether the command can execute; when <see langword="null"/>, the command
    /// can execute whenever it is not already executing.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="execute"/> is <see langword="null"/>.
    /// </exception>
    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        this.execute = execute ?? throw new ArgumentNullException(nameof(execute));
        this.canExecute = canExecute;
    }

    /// <summary>
    /// Executes the command by invoking the wrapped action.
    /// </summary>
    /// <remarks>
    /// This method invokes the action directly and does not perform an <see cref="CanExecute()"/> check. Callers that
    /// require command-state validation should check <see cref="CanExecute()"/> before calling this method.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Execute()
    {
        execute.Invoke();
    }

    /// <summary>
    /// Determines whether the command can execute based on its execution state and optional predicate.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> when the command is not executing and the optional predicate is absent or returns
    /// <see langword="true"/>; otherwise, <see langword="false"/>.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool CanExecute()
    {
        return !IsExecuting && (canExecute?.Invoke() ?? true);
    }

    /// <summary>
    /// Implements the parameterized <see cref="ICommand"/> check by delegating to the parameterless
    /// <see cref="CanExecute()"/> method.
    /// </summary>
    /// <param name="target">
    /// The target value supplied by the command binding; it is ignored because this command takes no parameter.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the command can execute; otherwise, <see langword="false"/>.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal override bool CanExecuteInternal(object target)
    {
        return CanExecute();
    }

    /// <summary>
    /// Implements the asynchronous binding execution hook by running the synchronous action immediately.
    /// </summary>
    /// <param name="target">
    /// The target value supplied by the command binding; it is ignored because this command takes no parameter.
    /// </param>
    /// <returns>
    /// A task that is already completed successfully after <see cref="Execute()"/> returns.
    /// </returns>
    /// <remarks>
    /// Exceptions thrown by the wrapped action propagate synchronously from this method rather than being captured in
    /// the returned task.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal override TaskEx ExecuteInternalAsync(object target)
    {
        Execute();

        return TaskEx.CompletedTask;
    }

    /// <summary>
    /// Registers the global callback used by relay commands to handle exceptions raised during execution.
    /// </summary>
    /// <param name="globalCommandExceptionCallback">
    /// The callback that receives the resolved command owner as the sender and the exception thrown by command
    /// execution; it replaces any previously registered callback.
    /// </param>
    /// <remarks>
    /// The callback is stored in shared command infrastructure and therefore affects all relay commands that route
    /// execution exceptions through the global handler.
    /// </remarks>
    public static void SetGlobalCommandExceptionCallback(EventHandler<Exception> globalCommandExceptionCallback)
    {
        RelayCommandHelper.globalCommandExceptionCallback = globalCommandExceptionCallback;
    }

    /// <summary>
    /// Implicitly converts an <see cref="Action"/> into a <see cref="RelayCommand"/> that invokes it.
    /// </summary>
    /// <param name="commandAction">The action to execute when the resulting command is invoked.</param>
    /// <returns>A new command wrapping <paramref name="commandAction"/>.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown indirectly when <paramref name="commandAction"/> is <see langword="null"/>.
    /// </exception>
    public static implicit operator RelayCommand(Action commandAction)
    {
        return new RelayCommand(commandAction);
    }
}
