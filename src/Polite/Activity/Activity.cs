namespace Polite;

/// <summary>
/// Serves as the abstract base for named work items that run inside a Polite execution context.
/// </summary>
/// <remarks>
/// Subclasses describe reusable steps in a larger workflow. Each derived activity exposes a stable label
/// from <see cref="Name"/> and implements its asynchronous logic in <see cref="RunAsync(IContext)"/>. The
/// supplied <see cref="IContext"/> lets activities share data, resolve services, and coordinate state with
/// other composed steps.
/// </remarks>
public abstract class Activity
{
    /// <summary>
    /// Retrieves the human-readable identifier for this activity.
    /// </summary>
    /// <value>
    /// A non-null label used for logging, diagnostics, and execution tracking within composite flows.
    /// </value>
    public abstract string Name { get; }

    /// <summary>
    /// Runs the activity asynchronously with the given execution context.
    /// </summary>
    /// <param name="context">
    /// The context supplying shared data and services for the duration of the activity.
    /// </param>
    /// <returns>
    /// A task that completes when the activity has finished running.
    /// </returns>
    /// <remarks>
    /// Implementations should complete the returned task only after all work is done. Exceptions raised by the
    /// activity propagate to the caller through that task.
    /// </remarks>
    public abstract TaskEx RunAsync(IContext context);
}

/// <summary>
/// Offers extension helpers that register delegate-backed activities on a <see cref="CompositeActivity"/>.
/// </summary>
/// <remarks>
/// Each helper wraps a callback in a concrete <see cref="Activity"/> implementation, allowing lightweight
/// inline behavior to be appended to a composite workflow without manually constructing activity types.
/// </remarks>
public static class ActivityExtensions
{
    /// <summary>
    /// Wraps an asynchronous delegate in an activity and appends it to the target composite.
    /// </summary>
    /// <param name="compositeActivity">
    /// The composite workflow that will own the newly created child activity.
    /// </param>
    /// <param name="name">
    /// The display name to assign to the wrapped activity.
    /// </param>
    /// <param name="funcTask">
    /// The asynchronous callback invoked when the generated activity executes.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="compositeActivity"/>, <paramref name="name"/>, or
    /// <paramref name="funcTask"/> is <see langword="null"/>.
    /// </exception>
    /// <remarks>
    /// The callback is placed inside a <see cref="FuncTaskActivity"/> before it is added to the composite.
    /// </remarks>
    public static void Add(this CompositeActivity compositeActivity, string name, Func<IContext, Task> funcTask)
    {
        _ = compositeActivity ?? throw new ArgumentNullException(nameof(compositeActivity));
        _ = name ?? throw new ArgumentNullException(nameof(name));
        _ = funcTask ?? throw new ArgumentNullException(nameof(funcTask));

        compositeActivity.Add(new FuncTaskActivity(name, funcTask));
    }

    /// <summary>
    /// Wraps a synchronous delegate in an activity and appends it to the target composite.
    /// </summary>
    /// <param name="compositeActivity">
    /// The composite workflow that will own the newly created child activity.
    /// </param>
    /// <param name="name">
    /// The display name to assign to the wrapped activity.
    /// </param>
    /// <param name="action">
    /// The synchronous callback invoked with the execution context when the activity runs.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="compositeActivity"/>, <paramref name="name"/>, or
    /// <paramref name="action"/> is <see langword="null"/>.
    /// </exception>
    /// <remarks>
    /// The callback is placed inside an <see cref="ActionActivity"/> before it is added to the composite.
    /// </remarks>
    public static void Add(this CompositeActivity compositeActivity, string name, Action<IContext> action)
    {
        _ = compositeActivity ?? throw new ArgumentNullException(nameof(compositeActivity));
        _ = name ?? throw new ArgumentNullException(nameof(name));
        _ = action ?? throw new ArgumentNullException(nameof(action));

        compositeActivity.Add(new ActionActivity(name, action));
    }

    /// <summary>
    /// Appends multiple child activities to the composite workflow.
    /// </summary>
    /// <param name="compositeActivity">The composite workflow that receives the child activities.</param>
    /// <param name="activities">
    /// The collection of activities to append to the composite's internal storage.
    /// </param>
    /// <remarks>
    /// Null elements are skipped. The internal storage is a <see cref="HashSet{T}"/>, so the same activity
    /// reference is never stored twice.
    /// </remarks>
    public static void Add(this CompositeActivity compositeActivity, params IEnumerable<Activity> activities)
    {
        _ = compositeActivity ?? throw new ArgumentNullException(nameof(compositeActivity));
        _ = activities ?? throw new ArgumentNullException(nameof(activities));

        foreach (Activity? item in activities)
        {
            if (item is not null)
            {
                compositeActivity.activities.Add(item);
            }
        }
    }
}
