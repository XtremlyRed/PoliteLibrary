using System.Diagnostics;
using System.Windows.Input;

namespace Polite;

/// <summary>
/// Defines the generic asynchronous relay-command contract that extends <see cref="ICommand"/> with strongly typed
/// eligibility checks, asynchronous execution, and an execution-state indicator.
/// </summary>
/// <typeparam name="TParameter">
/// The type of parameter used for eligibility checks and asynchronous execution.
/// </typeparam>
/// <remarks>
/// The type parameter is contravariant, allowing a command that accepts a more general parameter type to be used where
/// a command for a more specific parameter type is expected. The asynchronous operation returns <see cref="TaskEx"/>.
/// </remarks>
public interface IRelayCommandAsync<in TParameter> : ICommand
{
    /// <summary>
    /// Determines whether the command can execute with the supplied parameter.
    /// </summary>
    /// <param name="parameter">The parameter used to evaluate whether the command can execute.</param>
    /// <returns><see langword="true"/> if the command can execute; otherwise, <see langword="false"/>.</returns>
    bool CanExecute(TParameter parameter);

    /// <summary>
    /// Executes the command's asynchronous operation with the supplied parameter.
    /// </summary>
    /// <param name="parameter">The parameter passed to the asynchronous operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    TaskEx ExecuteAsync(TParameter parameter);

    /// <summary>
    /// Gets a value indicating whether the command is currently executing.
    /// </summary>
    /// <value><see langword="true"/> while the command is executing; otherwise, <see langword="false"/>.</value>
    bool IsExecuting { get; }
}

/// <summary>
/// Implements an asynchronous relay command that accepts a strongly typed parameter, an asynchronous execution delegate,
/// and an optional eligibility predicate.
/// </summary>
/// <typeparam name="TParameter">The type of parameter accepted by the asynchronous command.</typeparam>
/// <remarks>
/// Binding execution is coordinated by <see cref="RelayCommandBase{T}"/>, which prevents concurrent execution, updates
/// <see cref="RelayCommandBase{T}.IsExecuting"/>, raises <see cref="RelayCommandBase{T}.CanExecuteChanged"/>, and routes
/// unhandled exceptions through the global command exception callback. Direct calls to <see cref="ExecuteAsync"/> bypass
/// that binding wrapper and return the delegate's task as-is.
/// </remarks>
public class RelayCommandAsync<TParameter> : RelayCommandBase<TParameter>, IRelayCommandAsync<TParameter>
{
    /// <summary>
    /// Stores the asynchronous delegate invoked with the command parameter when the command executes.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly Func<TParameter, TaskEx> execute;

    /// <summary>
    /// Stores the optional predicate evaluated against the command parameter to determine eligibility.
    /// </summary>
    /// <remarks>
    /// When this field is <see langword="null"/>, the command is considered executable for every parameter whenever it is
    /// not already executing.
    /// </remarks>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly Func<TParameter, bool>? canExecute;

    /// <summary>
    /// Initializes a new instance of the <see cref="RelayCommandAsync{TParameter}"/> class.
    /// </summary>
    /// <param name="execute">The asynchronous delegate to invoke with the command parameter.</param>
    /// <param name="canExecute">
    /// An optional predicate that determines whether the command can execute for a given parameter; when
    /// <see langword="null"/>, any parameter is accepted while the command is not executing.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="execute"/> is <see langword="null"/>.
    /// </exception>
    public RelayCommandAsync(Func<TParameter, TaskEx> execute, Func<TParameter, bool>? canExecute = null)
    {
        this.execute = execute ?? throw new ArgumentNullException(nameof(execute));
        this.canExecute = canExecute;
    }

    /// <summary>
    /// Evaluates the optional eligibility predicate for the supplied parameter.
    /// </summary>
    /// <param name="target">The parameter passed to the optional execution predicate.</param>
    /// <returns>
    /// <see langword="true"/> when no predicate is configured or the predicate returns <see langword="true"/> for
    /// <paramref name="target"/>; otherwise, <see langword="false"/>.
    /// </returns>
    internal override bool CanExecuteInternal(TParameter target)
    {
        return canExecute?.Invoke(target) ?? true;
    }

    /// <summary>
    /// Starts the configured asynchronous operation for the supplied parameter.
    /// </summary>
    /// <param name="target">The parameter passed to the execution delegate.</param>
    /// <returns>The task returned directly by the execution delegate.</returns>
    /// <remarks>
    /// This override does not change the execution state itself; the binding execution wrapper in the base class handles
    /// state transitions and exception routing.
    /// </remarks>
    internal override TaskEx ExecuteInternalAsync(TParameter target)
    {
        return execute(target);
    }

    /// <summary>
    /// Determines whether the command can execute with the supplied parameter.
    /// </summary>
    /// <param name="parameter">The parameter to evaluate.</param>
    /// <returns>
    /// <see langword="true"/> when the command is not executing and the optional predicate accepts the parameter;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public bool CanExecute(TParameter parameter)
    {
        return !IsExecuting && CanExecuteInternal(parameter);
    }

    /// <summary>
    /// Executes the asynchronous command operation with the supplied parameter.
    /// </summary>
    /// <param name="parameter">The parameter passed to the execution delegate.</param>
    /// <returns>The task returned by the execution delegate.</returns>
    /// <remarks>
    /// This method does not set <see cref="RelayCommandBase{T}.IsExecuting"/>, raise
    /// <see cref="RelayCommandBase{T}.CanExecuteChanged"/>, or apply the global exception callback; those behaviors are
    /// applied when the command is executed through the <see cref="ICommand"/> binding path.
    /// </remarks>
    public TaskEx ExecuteAsync(TParameter parameter)
    {
        return ExecuteInternalAsync(parameter);
    }

    /// <summary>
    /// Implicitly converts a <see cref="Func{T, TResult}"/> returning a task into a
    /// <see cref="RelayCommandAsync{TParameter}"/>.
    /// </summary>
    /// <param name="commandAction">The asynchronous function executed when the resulting command is invoked.</param>
    /// <returns>A new asynchronous command wrapping <paramref name="commandAction"/>.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown indirectly when <paramref name="commandAction"/> is <see langword="null"/>.
    /// </exception>
    public static implicit operator RelayCommandAsync<TParameter>(Func<TParameter, TaskEx> commandAction)
    {
        return new RelayCommandAsync<TParameter>(commandAction);
    }
}
