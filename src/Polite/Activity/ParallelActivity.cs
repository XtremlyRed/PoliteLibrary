namespace Polite;

/// <summary>
/// Defines a composite activity that runs all of its child activities at the same time.
/// </summary>
/// <remarks>
/// In contrast to <see cref="CompositeActivity"/>, which awaits children sequentially,
/// <see cref="ParallelActivity"/> queues each child on the thread pool and waits for every queued child to
/// finish. It is suited to independent steps that can safely share one execution context while running
/// concurrently.
/// </remarks>
public class ParallelActivity : CompositeActivity
{
    /// <summary>
    /// Creates a parallel activity and assigns it the specified display name.
    /// </summary>
    /// <param name="name">The label that identifies this parallel activity.</param>
    public ParallelActivity(string name)
        : base(name) { }

    /// <summary>
    /// Schedules every child activity to run concurrently with the shared execution context.
    /// </summary>
    /// <param name="context">The context forwarded to each child activity.</param>
    /// <returns>A task that completes after every scheduled child activity has finished.</returns>
    /// <remarks>
    /// Each child is paired with an internal completion source and dispatched to the thread pool. The returned
    /// task waits for all children, and failures are propagated only after every child has completed.
    /// </remarks>
    public override async TaskEx RunAsync(IContext context)
    {
        ActivityCompletionSource[] activityCompletions = new ActivityCompletionSource[activities.Count];

        int index = 0;

        foreach (Activity item in activities)
        {
            ActivityCompletionSource aMap = activityCompletions[index++] = new ActivityCompletionSource(item, context);

            ThreadPool.QueueUserWorkItem(static async c => await ((ActivityCompletionSource)c!).RunAsync().ConfigureAwait(false), aMap);
        }

        await activityCompletions;
    }

    /// <summary>
    /// Connects a thread-pool work item with a task completion source.
    /// </summary>
    /// <remarks>
    /// An instance keeps the activity to run and its shared execution context. Once the queued work ends,
    /// the inherited <see cref="TaskCompletionSource{TResult}"/> is completed with a result or an exception.
    /// </remarks>
    /// <param name="Activity">The child activity that is executed by this completion source.</param>
    /// <param name="Context">The execution context passed to <paramref name="Activity"/>.</param>
    private class ActivityCompletionSource(Activity Activity, IContext Context) : TaskCompletionSource<bool>
    {
        /// <summary>
        /// Runs the associated activity and settles the underlying task completion source.
        /// </summary>
        /// <returns>A task that represents the asynchronous execution of the associated activity.</returns>
        /// <remarks>
        /// When the activity succeeds, the completion source receives a <see langword="true"/> result. If the
        /// activity throws, the exception is captured and transferred to the completion source for the caller
        /// to observe.
        /// </remarks>
        public async TaskEx RunAsync()
        {
            try
            {
                await Activity.RunAsync(Context).ConfigureAwait(false);

                TrySetResult(true);
            }
            catch (Exception ex)
            {
                TrySetException(ex);
            }
        }
    }
}
