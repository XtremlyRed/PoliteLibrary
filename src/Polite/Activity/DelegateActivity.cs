using System.Diagnostics;

namespace Polite;

/// <summary>
/// Defines an <see cref="Activity"/> that executes an asynchronous callback.
/// </summary>
/// <remarks>
/// The class adapts a <see cref="Func{T, TResult}"/> taking an <see cref="IContext"/> to the
/// <see cref="Activity"/> abstraction. This lets inline asynchronous logic join a larger activity pipeline
/// without defining a separate derived type.
/// </remarks>
public class FuncTaskActivity : Activity
{
    /// <summary>
    /// Holds the asynchronous callback executed by this activity.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly Func<IContext, Task> funcTask;

    /// <summary>
    /// Creates a delegate-backed activity from a name and an asynchronous callback.
    /// </summary>
    /// <param name="name">The display name assigned to the new activity.</param>
    /// <param name="funcTask">The asynchronous callback invoked when the activity runs.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="funcTask"/> is <see langword="null"/>.</exception>
    public FuncTaskActivity(string name, Func<IContext, Task> funcTask)
    {
        Name = name;
        this.funcTask = funcTask ?? throw new ArgumentNullException(nameof(funcTask));
    }

    /// <summary>
    /// Retrieves the label that identifies this activity.
    /// </summary>
    /// <value>
    /// A non-null string used in workflow definitions, diagnostics, and log output.
    /// </value>
    public override string Name { get; }

    /// <summary>
    /// Invokes the stored asynchronous callback with the supplied context.
    /// </summary>
    /// <param name="context">The execution context forwarded to the callback.</param>
    /// <returns>A task that completes when the asynchronous callback finishes.</returns>
    /// <remarks>
    /// Exceptions raised by the callback are observed through the returned task.
    /// </remarks>
    public override async TaskEx RunAsync(IContext context)
    {
        await funcTask(context).ConfigureAwait(false);
    }
}

/// <summary>
/// Defines an <see cref="Activity"/> that executes a synchronous callback.
/// </summary>
/// <remarks>
/// The class adapts an <see cref="Action{T}"/> taking an <see cref="IContext"/> to the
/// <see cref="Activity"/> abstraction, simplifying the composition of lightweight synchronous steps inside
/// an activity workflow.
/// </remarks>
public class ActionActivity : Activity
{
    /// <summary>
    /// Holds the synchronous callback executed by this activity.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly Action<IContext> action;

    /// <summary>
    /// Creates a delegate-backed activity from a name and a synchronous callback.
    /// </summary>
    /// <param name="name">The display name assigned to the new activity.</param>
    /// <param name="action">The synchronous callback invoked when the activity runs.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is <see langword="null"/>.</exception>
    public ActionActivity(string name, Action<IContext> action)
    {
        Name = name;
        this.action = action ?? throw new ArgumentNullException(nameof(action));
    }

    /// <summary>
    /// Retrieves the label that identifies this activity.
    /// </summary>
    /// <value>
    /// A non-null string used in workflow definitions, diagnostics, and log output.
    /// </value>
    public override string Name { get; }

    /// <summary>
    /// Invokes the stored synchronous callback with the supplied context.
    /// </summary>
    /// <param name="context">The execution context forwarded to the callback.</param>
    /// <returns>A completed task once the synchronous callback returns.</returns>
    /// <remarks>
    /// Any exception thrown by the callback reaches the caller directly before the completed task is returned.
    /// </remarks>
    public override TaskEx RunAsync(IContext context)
    {
        action(context);

        return TaskEx.CompletedTask;
    }
}
