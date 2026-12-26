using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Polite;

/// <summary>
/// Defines the generic relay-command contract that extends <see cref="ICommand"/> with strongly typed parameterized
/// execution members and an execution-state indicator.
/// </summary>
/// <typeparam name="TParameter">
/// The type of parameter accepted by the command's execution and eligibility checks.
/// </typeparam>
/// <remarks>
/// The type parameter is contravariant, so an interface for a more general parameter type can be used where an
/// interface for a more specific parameter type is expected. This interface exposes typed overloads in addition to the
/// object-based members inherited from <see cref="ICommand"/>.
/// </remarks>
public interface IRelayCommand<in TParameter> : ICommand
{
    /// <summary>
    /// Determines whether the command can execute with the supplied parameter.
    /// </summary>
    /// <param name="parameter">The parameter used to evaluate whether the command can execute.</param>
    /// <returns><see langword="true"/> if the command can execute; otherwise, <see langword="false"/>.</returns>
    bool CanExecute(TParameter parameter);

    /// <summary>
    /// Executes the command with the supplied parameter.
    /// </summary>
    /// <param name="parameter">The parameter passed to the command's execution logic.</param>
    void Execute(TParameter parameter);

    /// <summary>
    /// Gets a value indicating whether the command is currently executing.
    /// </summary>
    /// <value><see langword="true"/> while the command is executing; otherwise, <see langword="false"/>.</value>
    bool IsExecuting { get; }
}

/// <summary>
/// Implements a relay command that accepts a strongly typed parameter, an execution action, and an optional eligibility
/// predicate.
/// </summary>
/// <typeparam name="TParameter">The type of parameter accepted by the command.</typeparam>
/// <remarks>
/// The command coordinates the parameterized <see cref="ICommand"/> members through <see cref="RelayCommandBase{T}"/>,
/// while exposing typed <see cref="Execute(TParameter)"/> and <see cref="CanExecute(TParameter)"/> overloads. Execution
/// is blocked while the base class reports that the command is already running.
/// </remarks>
public class RelayCommand<TParameter> : RelayCommandBase<TParameter>, ICommand, IRelayCommand<TParameter>
{
    /// <summary>
    /// Stores the action invoked with the command parameter when the command executes.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly Action<TParameter> execute;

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
    /// Initializes a new instance of the <see cref="RelayCommand{TParameter}"/> class.
    /// </summary>
    /// <param name="execute">The action to invoke with the command parameter when the command executes.</param>
    /// <param name="canExecute">
    /// An optional predicate that determines whether the command can execute for a given parameter; when
    /// <see langword="null"/>, any parameter is accepted while the command is not executing.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="execute"/> is <see langword="null"/>.
    /// </exception>
    public RelayCommand(Action<TParameter> execute, Func<TParameter, bool>? canExecute = null)
    {
        this.execute = execute ?? throw new ArgumentNullException(nameof(execute));
        this.canExecute = canExecute;
    }

    /// <summary>
    /// Determines whether the command can execute with the supplied parameter.
    /// </summary>
    /// <param name="parameter">The parameter to evaluate.</param>
    /// <returns>
    /// <see langword="true"/> when the command is not executing and the optional predicate accepts the parameter;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool CanExecute(TParameter parameter)
    {
        return !IsExecuting && CanExecuteInternal(parameter);
    }

    /// <summary>
    /// Executes the command by invoking the configured action with the supplied parameter.
    /// </summary>
    /// <param name="parameter">The parameter passed to the execution action.</param>
    /// <remarks>
    /// This method invokes the action directly without checking <see cref="CanExecute(TParameter)"/>.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Execute(TParameter parameter)
    {
        execute(parameter);
    }

    /// <summary>
    /// Evaluates the optional eligibility predicate for the supplied parameter.
    /// </summary>
    /// <param name="target">The parameter passed to the optional execution predicate.</param>
    /// <returns>
    /// <see langword="true"/> when no predicate is configured or the predicate returns <see langword="true"/> for
    /// <paramref name="target"/>; otherwise, <see langword="false"/>.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal override bool CanExecuteInternal(TParameter target)
    {
        return canExecute?.Invoke(target) ?? true;
    }

    /// <summary>
    /// Implements the asynchronous binding execution hook by running the synchronous action immediately.
    /// </summary>
    /// <param name="target">The parameter forwarded to <see cref="Execute(TParameter)"/>.</param>
    /// <returns>A task that is already completed successfully after the action returns.</returns>
    /// <remarks>
    /// Exceptions thrown by the wrapped action propagate synchronously from this method rather than being captured in
    /// the returned task.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal override TaskEx ExecuteInternalAsync(TParameter target)
    {
        Execute(target);
        return TaskEx.CompletedTask;
    }

    /// <summary>
    /// Implicitly converts an <see cref="Action{T}"/> into a <see cref="RelayCommand{TParameter}"/> that invokes it.
    /// </summary>
    /// <param name="commandAction">The action to execute when the resulting command is invoked.</param>
    /// <returns>A new command wrapping <paramref name="commandAction"/>.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown indirectly when <paramref name="commandAction"/> is <see langword="null"/>.
    /// </exception>
    public static implicit operator RelayCommand<TParameter>(Action<TParameter> commandAction)
    {
        return new RelayCommand<TParameter>(commandAction);
    }
}
