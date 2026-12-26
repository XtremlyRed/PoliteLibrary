using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Polite;

/// <summary>
/// Defines the non-generic asynchronous relay-command contract that extends <see cref="ICommand"/> with parameterless
/// eligibility checks, asynchronous execution, and an execution-state indicator.
/// </summary>
/// <remarks>
/// This interface exposes the parameterless asynchronous members used by command implementations that do not require a
/// command parameter, while the inherited <see cref="ICommand"/> members support standard command binding.
/// </remarks>
public interface IRelayCommandAsync : ICommand
{
    /// <summary>
    /// Determines whether the command can execute in its current state.
    /// </summary>
    /// <returns><see langword="true"/> if the command can execute; otherwise, <see langword="false"/>.</returns>
    bool CanExecute();

    /// <summary>
    /// Executes the command's asynchronous operation.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    TaskEx ExecuteAsync();

    /// <summary>
    /// Gets a value indicating whether the command is currently executing.
    /// </summary>
    /// <value><see langword="true"/> while the command is executing; otherwise, <see langword="false"/>.</value>
    bool IsExecuting { get; }
}

/// <summary>
/// Implements a parameterless asynchronous relay command that wraps an asynchronous delegate and an optional eligibility
/// predicate.
/// </summary>
/// <remarks>
/// Binding execution is coordinated by <see cref="RelayCommandBase{T}"/>, which prevents concurrent execution, updates
/// <see cref="RelayCommandBase{T}.IsExecuting"/>, raises <see cref="RelayCommandBase{T}.CanExecuteChanged"/>, and routes
/// unhandled exceptions through the global command exception callback. Direct calls to <see cref="ExecuteAsync"/> bypass
/// that binding wrapper and return the delegate's task as-is.
/// </remarks>
public class RelayCommandAsync : RelayCommandBase<object>, IRelayCommandAsync
{
    /// <summary>
    /// Stores the asynchronous delegate invoked when the command executes.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly Func<TaskEx> execute;

    /// <summary>
    /// Stores the optional predicate that determines whether the asynchronous command may execute.
    /// </summary>
    /// <remarks>
    /// When this field is <see langword="null"/>, the command is considered executable whenever it is not already
    /// executing.
    /// </remarks>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly Func<bool>? canExecute;

    /// <summary>
    /// Initializes a new instance of the <see cref="RelayCommandAsync"/> class.
    /// </summary>
    /// <param name="execute">The asynchronous delegate to invoke when the command executes.</param>
    /// <param name="canExecute">
    /// An optional predicate that determines whether the command can execute; when <see langword="null"/>, the command
    /// can execute whenever it is not already executing.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="execute"/> is <see langword="null"/>.
    /// </exception>
    public RelayCommandAsync(Func<TaskEx> execute, Func<bool>? canExecute = null)
    {
        this.execute = execute ?? throw new ArgumentNullException(nameof(execute));
        this.canExecute = canExecute;
    }

    /// <summary>
    /// Determines whether the asynchronous command can execute based on its execution state and optional predicate.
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
    /// Invokes the configured asynchronous delegate.
    /// </summary>
    /// <returns>The task returned by the execution delegate.</returns>
    /// <remarks>
    /// This method does not set <see cref="RelayCommandBase{T}.IsExecuting"/>, raise
    /// <see cref="RelayCommandBase{T}.CanExecuteChanged"/>, or apply the global exception callback; those behaviors are
    /// applied when the command is executed through the <see cref="ICommand"/> binding path.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TaskEx ExecuteAsync()
    {
        return execute();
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
    /// Implements the asynchronous binding execution hook by delegating to the parameterless
    /// <see cref="ExecuteAsync()"/> method.
    /// </summary>
    /// <param name="target">
    /// The target value supplied by the command binding; it is ignored because this command takes no parameter.
    /// </param>
    /// <returns>The task returned by <see cref="ExecuteAsync()"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal override TaskEx ExecuteInternalAsync(object target)
    {
        return ExecuteAsync();
    }

    /// <summary>
    /// Implicitly converts a <see cref="Func{TResult}"/> returning a task into a <see cref="RelayCommandAsync"/>.
    /// </summary>
    /// <param name="commandAction">The asynchronous delegate executed when the resulting command is invoked.</param>
    /// <returns>A new asynchronous command wrapping <paramref name="commandAction"/>.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown indirectly when <paramref name="commandAction"/> is <see langword="null"/>.
    /// </exception>
    public static implicit operator RelayCommandAsync(Func<TaskEx> commandAction)
    {
        return new RelayCommandAsync(commandAction);
    }
}
