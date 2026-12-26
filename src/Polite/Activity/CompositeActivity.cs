using System.Diagnostics;

namespace Polite;

/// <summary>
/// Defines an activity that contains child activities and runs them together as one workflow step.
/// </summary>
/// <remarks>
/// This class applies the composite pattern to <see cref="Activity"/> instances. Child steps are stored in
/// an internal collection and executed sequentially in enumeration order, making it possible to assemble
/// reusable workflows from smaller activities.
/// </remarks>
public class CompositeActivity : Activity
{
    /// <summary>
    /// Holds the set of child activities owned by this composite.
    /// </summary>
    /// <remarks>
    /// The field has internal visibility so other types in the assembly can inspect or augment the composite
    /// when needed. Debugger browsing is suppressed to keep instance inspection focused.
    /// </remarks>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    internal readonly HashSet<Activity> activities = [];

    /// <summary>
    /// Retrieves the label used to identify this composite in logs and diagnostics.
    /// </summary>
    /// <value>
    /// A non-null string that names the composite during execution and debugging.
    /// </value>
    public override string Name { get; }

    /// <summary>
    /// Creates a composite activity and assigns it the given display name.
    /// </summary>
    /// <param name="name">The label that identifies this composite in logs and execution flows.</param>
    public CompositeActivity(string name)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
    }

    /// <summary>
    /// Runs every child activity asynchronously, one after another, with the shared context.
    /// </summary>
    /// <param name="context">
    /// The context forwarded to each child activity during execution.
    /// </param>
    /// <returns>
    /// A task representing the complete execution of all child activities.
    /// </returns>
    /// <remarks>
    /// Child entries are awaited in sequence, and <see langword="null"/> entries are ignored. If a child
    /// raises an exception, later children are not run and the exception surfaces to the caller.
    /// </remarks>
    public override async TaskEx RunAsync(IContext context)
    {
        foreach (Activity? activity in activities)
        {
            if (activity is not null)
            {
                await activity.RunAsync(context).ConfigureAwait(false);
            }
        }
    }
}
