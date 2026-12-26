using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Polite;

/// <summary>
/// Provides the shared <see cref="ICommand"/> implementation for relay commands, including parameter conversion,
/// execution-state tracking, concurrency prevention, change notification, and exception routing.
/// </summary>
/// <typeparam name="T">
/// The type of parameter used to evaluate whether the command can execute and to perform its execution.
/// </typeparam>
/// <remarks>
/// Derived commands implement <see cref="CanExecuteInternal"/> and <see cref="ExecuteInternalAsync"/> using the strongly
/// typed parameter. This base class supplies the object-based binding members and ensures that binding-initiated
/// execution cannot overlap, raises <see cref="CanExecuteChanged"/> around execution, and reports exceptions to the
/// global command exception callback when one is registered.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public abstract class RelayCommandBase<T> : ICommand
{
    /// <summary>
    /// Stores the atomic execution flag: zero when the command is idle and one while an execution is active.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private int executionState;

    /// <summary>
    /// Gets a value indicating whether the command is currently executing.
    /// </summary>
    /// <value><see langword="true"/> while an execution is active; otherwise, <see langword="false"/>.</value>
    public bool IsExecuting => Volatile.Read(ref executionState) != 0;

    /// <summary>
    /// Atomically marks the command as executing if it is currently idle.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> when the command transitioned from idle to executing; <see langword="false"/> when another
    /// execution is already active.
    /// </returns>
    private bool TryBeginExecution()
    {
        return Interlocked.CompareExchange(ref executionState, 1, 0) == 0;
    }

    /// <summary>
    /// Atomically clears the execution flag so the command can be executed again.
    /// </summary>
    private void EndExecution()
    {
        Interlocked.Exchange(ref executionState, 0);
    }

    /// <summary>
    /// Raises the <see cref="CanExecuteChanged"/> event to notify bound controls that the command's eligibility may have
    /// changed.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    private void RaiseCanExecuteChanged()
    {
        EventHandler? handler = CanExecuteChanged;
        handler?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Occurs when the command's ability to execute may have changed, allowing bound controls to refresh their enabled
    /// state.
    /// </summary>
    public event EventHandler? CanExecuteChanged;

    /// <summary>
    /// Implements the binding eligibility check by rejecting execution while the command is busy and delegating the
    /// converted parameter to <see cref="CanExecuteInternal"/>.
    /// </summary>
    /// <param name="parameter">
    /// The binding value supplied by the command source; it is converted to <typeparamref name="T"/> or its default value
    /// when incompatible.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the command is idle and <see cref="CanExecuteInternal"/> accepts the converted
    /// parameter; otherwise, <see langword="false"/>.
    /// </returns>
    bool ICommand.CanExecute(object? parameter)
    {
        if (IsExecuting)
        {
            return false;
        }

        T param = ParameterParser(ref parameter!);

        return CanExecuteInternal(param);
    }

    /// <summary>
    /// Implements binding-initiated execution, preventing concurrent executions, notifying bound controls, and routing
    /// unhandled exceptions to the global command exception callback.
    /// </summary>
    /// <param name="parameter">
    /// The binding value supplied by the command source; it is converted to <typeparamref name="T"/> or its default value
    /// when incompatible.
    /// </param>
    /// <remarks>
    /// This explicit interface implementation is <see langword="async void"/> as required by <see cref="ICommand"/>. It
    /// sets <see cref="IsExecuting"/> before invoking <see cref="ExecuteInternalAsync"/> and always clears the flag and
    /// raises <see cref="CanExecuteChanged"/> afterward. If the execution throws and no global handler accepts the
    /// exception, the exception is rethrown.
    /// </remarks>
    async void ICommand.Execute(object? parameter)
    {
        T param = ParameterParser(ref parameter!);

        await InnerExecuteAsync(this, param);

        static async TaskEx InnerExecuteAsync(RelayCommandBase<T> binding, T param)
        {
            if (!binding.TryBeginExecution())
            {
                return;
            }

            try
            {
                binding.RaiseCanExecuteChanged();
                await binding.ExecuteInternalAsync(param);
            }
            catch (Exception ex)
            {
                if (RelayCommandHelper.TryCommandExceptionHandler(ex) == false)
                {
                    throw;
                }
            }
            finally
            {
                binding.EndExecution();
                binding.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>
    /// Converts an object supplied by the command binding to the command parameter type.
    /// </summary>
    /// <param name="parameter">The binding parameter to convert; the method does not modify its value.</param>
    /// <returns>
    /// The parameter value when it is compatible with <typeparamref name="T"/>; otherwise, the default value of
    /// <typeparamref name="T"/>.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal T ParameterParser(ref object parameter)
    {
        T param = parameter is T target ? target : default!;
        return param;
    }

    /// <summary>
    /// Determines whether the command can execute for the specified strongly typed parameter.
    /// </summary>
    /// <param name="target">The typed parameter to evaluate.</param>
    /// <returns><see langword="true"/> when the command can execute; otherwise, <see langword="false"/>.</returns>
    internal abstract bool CanExecuteInternal(T target);

    /// <summary>
    /// Executes the command asynchronously for the specified strongly typed parameter.
    /// </summary>
    /// <param name="target">The typed parameter used for execution.</param>
    /// <returns>A task that represents the command execution.</returns>
    internal abstract TaskEx ExecuteInternalAsync(T target);
}

/// <summary>
/// Provides shared storage and dispatch logic for the global callback that handles exceptions thrown during relay
/// command execution.
/// </summary>
internal static class RelayCommandHelper
{
    /// <summary>
    /// Stores the globally registered callback that receives exceptions thrown by command execution.
    /// </summary>
    /// <remarks>
    /// When this field is <see langword="null"/>, execution exceptions are not handled globally and are rethrown by the
    /// command binding path.
    /// </remarks>
    internal static Action<Exception>? globalCommandExceptionCallback;

    /// <summary>
    /// Passes an exception to the globally registered command exception callback when one exists.
    /// </summary>
    /// <param name="ex">The exception raised while executing a command.</param>
    /// <returns>
    /// <see langword="true"/> when a global callback was registered and handled the exception; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// The callback is invoked synchronously. Any exception thrown by the callback itself is not caught by this method.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool TryCommandExceptionHandler(Exception ex)
    {
        if (globalCommandExceptionCallback is not null)
        {
            globalCommandExceptionCallback.Invoke(ex);

            return true;
        }

        return false;
    }
}
