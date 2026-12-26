using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Polite;

/// <summary>
/// Creates deferred behavior objects that schedule actions or asynchronous functions after a delay.
/// </summary>
/// <remarks>
/// Durations can be supplied either as a <see cref="TimeSpan"/> or as a number of milliseconds. The returned
/// <see cref="IDeferredBehavior"/> can schedule work on the current synchronization context or on the thread pool,
/// depending on the <c>invokeInCurrentThread</c> argument passed to its <c>Invoke</c> methods.
/// </remarks>
public static class Defer
{
    /// <summary>
    /// Creates a deferred behavior with the specified delay.
    /// </summary>
    /// <param name="timeSpan">The positive delay applied before deferred work is executed.</param>
    /// <returns>A new <see cref="IDeferredBehavior"/> configured with <paramref name="timeSpan"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="timeSpan"/> is less than or equal to <see cref="TimeSpan.Zero"/>.
    /// </exception>
    public static IDeferredBehavior Deferred(TimeSpan timeSpan)
    {
        _ = (timeSpan <= TimeSpan.Zero) ? throw new ArgumentOutOfRangeException(nameof(timeSpan)) : 0;

        return new DeferredBehavior(timeSpan);
    }

    /// <summary>
    /// Creates a deferred behavior with the specified delay in milliseconds.
    /// </summary>
    /// <param name="milliseconds">The positive delay, in milliseconds, applied before deferred work is executed.</param>
    /// <returns>A new <see cref="IDeferredBehavior"/> configured with the converted delay.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="milliseconds"/> is less than or equal to zero.
    /// </exception>
    public static IDeferredBehavior Deferred(double milliseconds)
    {
        _ = (milliseconds <= 0) ? throw new ArgumentOutOfRangeException(nameof(milliseconds)) : 0;

        return new DeferredBehavior(TimeSpan.FromMilliseconds(milliseconds));
    }

    /// <summary>
    /// Default <see cref="IDeferredBehavior"/> implementation that captures the configured delay and creates deferred
    /// tokens for actions and asynchronous functions.
    /// </summary>
    [DebuggerDisplay("deferred {timeSpan}")]
    private class DeferredBehavior : IDeferredBehavior
    {
        /// <summary>
        /// Stores the delay applied to every token created by this behavior.
        /// </summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private readonly TimeSpan timeSpan;

        /// <summary>
        /// Initializes a new behavior with the specified delay.
        /// </summary>
        /// <param name="timeSpan">The positive delay applied to scheduled work.</param>
        internal DeferredBehavior(TimeSpan timeSpan)
        {
            this.timeSpan = timeSpan;
        }

        /// <summary>
        /// Creates a deferred token that invokes an action after the configured delay.
        /// </summary>
        /// <param name="action">The action to invoke when the delay elapses.</param>
        /// <param name="invokeInCurrentThread">
        /// <see langword="true"/> to post the invocation back to the current <see cref="SynchronizationContext"/> when
        /// one exists; <see langword="false"/> to run it on the thread pool.
        /// </param>
        /// <param name="deferName">An optional name used for diagnostics and debugger display.</param>
        /// <returns>A token that controls and can await the deferred action.</returns>
        public IDeferredToken Invoke(Action action, bool invokeInCurrentThread = false, string? deferName = null)
        {
            InvokeActionDeferredBehavior behavior = new(action, timeSpan, invokeInCurrentThread, deferName);

            return new DeferredToken(behavior);
        }

        /// <summary>
        /// Creates a deferred token that invokes an asynchronous function after the configured delay.
        /// </summary>
        /// <param name="taskfunc">The asynchronous function to invoke when the delay elapses.</param>
        /// <param name="invokeInCurrentThread">
        /// <see langword="true"/> to post the invocation back to the current <see cref="SynchronizationContext"/> when
        /// one exists; <see langword="false"/> to run it on the thread pool.
        /// </param>
        /// <param name="deferName">An optional name used for diagnostics and debugger display.</param>
        /// <returns>A token that controls and can await the deferred asynchronous function.</returns>
        public IDeferredToken Invoke(Func<TaskEx> taskfunc, bool invokeInCurrentThread = false, string? deferName = null)
        {
            InvokeFuncTaskDeferredBehavior behavior = new(taskfunc, timeSpan, invokeInCurrentThread, deferName);

            return new DeferredToken(behavior);
        }

        /// <summary>
        /// Creates a deferred token that invokes an action with a captured parameter after the configured delay.
        /// </summary>
        /// <typeparam name="T">The type of the parameter passed to the action.</typeparam>
        /// <param name="parameter">The value passed to the action when it is invoked.</param>
        /// <param name="action">The action to invoke with <paramref name="parameter"/>.</param>
        /// <param name="invokeInCurrentThread">
        /// <see langword="true"/> to post the invocation back to the current <see cref="SynchronizationContext"/> when
        /// one exists; <see langword="false"/> to run it on the thread pool.
        /// </param>
        /// <param name="deferName">An optional name used for diagnostics and debugger display.</param>
        /// <returns>A token that controls and can await the deferred action.</returns>
        public IDeferredToken Invoke<T>(T parameter, Action<T> action, bool invokeInCurrentThread = false, string? deferName = null)
        {
            InvokeActionWithParameterDeferredBehavior<T> behavior = new(action, parameter, timeSpan, invokeInCurrentThread, deferName);

            return new DeferredToken(behavior);
        }

        /// <summary>
        /// Creates a deferred token that invokes an asynchronous function with a captured parameter after the configured
        /// delay.
        /// </summary>
        /// <typeparam name="T">The type of the parameter passed to the asynchronous function.</typeparam>
        /// <param name="parameter">The value passed to the asynchronous function when it is invoked.</param>
        /// <param name="taskfunc">The asynchronous function to invoke with <paramref name="parameter"/>.</param>
        /// <param name="invokeInCurrentThread">
        /// <see langword="true"/> to post the invocation back to the current <see cref="SynchronizationContext"/> when
        /// one exists; <see langword="false"/> to run it on the thread pool.
        /// </param>
        /// <param name="deferName">An optional name used for diagnostics and debugger display.</param>
        /// <returns>A token that controls and can await the deferred asynchronous function.</returns>
        public IDeferredToken Invoke<T>(T parameter, Func<T, TaskEx> taskfunc, bool invokeInCurrentThread = false, string? deferName = null)
        {
            InvokeFuncTaskWithParameterDeferredBehavior<T> behavior = new(taskfunc, parameter, timeSpan, invokeInCurrentThread, deferName);

            return new DeferredToken(behavior);
        }
    }

    /// <summary>
    /// Deferred behavior that invokes a parameterless action after the configured delay.
    /// </summary>
    private class InvokeActionDeferredBehavior : DeferredBehaviorBase
    {
        /// <summary>
        /// Stores the action to invoke; set to <see langword="null"/> when the behavior is disposed.
        /// </summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private Action action;

        /// <summary>
        /// Initializes a behavior that defers a parameterless action.
        /// </summary>
        /// <param name="action">The action to invoke after the delay.</param>
        /// <param name="timeSpan">The delay applied before invocation.</param>
        /// <param name="invokeInCurrentThread">
        /// <see langword="true"/> to capture the current synchronization context for invocation.
        /// </param>
        /// <param name="deferName">An optional name used for diagnostics and debugger display.</param>
        public InvokeActionDeferredBehavior(Action action, TimeSpan timeSpan, bool invokeInCurrentThread, string? deferName)
            : base(timeSpan, invokeInCurrentThread, deferName)
        {
            this.action = action;
        }

        /// <summary>
        /// Invokes the captured action when one is still available.
        /// </summary>
        /// <returns>A completed task once the action has returned.</returns>
        protected override TaskEx InvokeAsync()
        {
            action?.Invoke();

            return TaskEx.CompletedTask;
        }

        /// <summary>
        /// Clears the captured action and releases the underlying deferred resources.
        /// </summary>
        public override void Dispose()
        {
            action = null!;
            base.Dispose();
        }
    }

    /// <summary>
    /// Deferred behavior that invokes a parameterless asynchronous function after the configured delay.
    /// </summary>
    private class InvokeFuncTaskDeferredBehavior : DeferredBehaviorBase
    {
        /// <summary>
        /// Stores the asynchronous function to invoke; set to <see langword="null"/> when the behavior is disposed.
        /// </summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private Func<TaskEx> taskfunc;

        /// <summary>
        /// Initializes a behavior that defers a parameterless asynchronous function.
        /// </summary>
        /// <param name="taskfunc">The asynchronous function to invoke after the delay.</param>
        /// <param name="timeSpan">The delay applied before invocation.</param>
        /// <param name="invokeInCurrentThread">
        /// <see langword="true"/> to capture the current synchronization context for invocation.
        /// </param>
        /// <param name="deferName">An optional name used for diagnostics and debugger display.</param>
        public InvokeFuncTaskDeferredBehavior(Func<TaskEx> taskfunc, TimeSpan timeSpan, bool invokeInCurrentThread, string? deferName)
            : base(timeSpan, invokeInCurrentThread, deferName)
        {
            this.taskfunc = taskfunc;
        }

        /// <summary>
        /// Awaits the captured asynchronous function when one is still available.
        /// </summary>
        /// <returns>A task that completes when the asynchronous function finishes.</returns>
        protected override async TaskEx InvokeAsync()
        {
            if (taskfunc is not null)
            {
                await taskfunc().ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Clears the captured asynchronous function and releases the underlying deferred resources.
        /// </summary>
        public override void Dispose()
        {
            taskfunc = null!;
            base.Dispose();
        }
    }

    /// <summary>
    /// Deferred behavior that invokes an action with a captured parameter after the configured delay.
    /// </summary>
    /// <typeparam name="T">The type of the parameter passed to the action.</typeparam>
    private class InvokeActionWithParameterDeferredBehavior<T> : DeferredBehaviorBase
    {
        /// <summary>
        /// Stores the action to invoke; set to <see langword="null"/> when the behavior is disposed.
        /// </summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private Action<T> action;

        /// <summary>
        /// Stores the value passed to the action; cleared when the behavior is disposed.
        /// </summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private T parameter;

        /// <summary>
        /// Initializes a behavior that defers an action with a captured parameter.
        /// </summary>
        /// <param name="action">The action to invoke after the delay.</param>
        /// <param name="parameter">The value passed to the action when it is invoked.</param>
        /// <param name="timeSpan">The delay applied before invocation.</param>
        /// <param name="invokeInCurrentThread">
        /// <see langword="true"/> to capture the current synchronization context for invocation.
        /// </param>
        /// <param name="deferName">An optional name used for diagnostics and debugger display.</param>
        public InvokeActionWithParameterDeferredBehavior(Action<T> action, T parameter, TimeSpan timeSpan, bool invokeInCurrentThread, string? deferName)
            : base(timeSpan, invokeInCurrentThread, deferName)
        {
            this.action = action;
            this.parameter = parameter;
        }

        /// <summary>
        /// Invokes the captured action with the captured parameter when the action is still available.
        /// </summary>
        /// <returns>A completed task once the action has returned.</returns>
        protected override TaskEx InvokeAsync()
        {
            if (action is not null)
            {
                action(parameter);
            }

            return TaskEx.CompletedTask;
        }

        /// <summary>
        /// Clears the captured action and parameter and releases the underlying deferred resources.
        /// </summary>
        public override void Dispose()
        {
            action = null!;
            parameter = default!;
            base.Dispose();
        }
    }

    /// <summary>
    /// Deferred behavior that invokes an asynchronous function with a captured parameter after the configured delay.
    /// </summary>
    /// <typeparam name="T">The type of the parameter passed to the asynchronous function.</typeparam>
    private class InvokeFuncTaskWithParameterDeferredBehavior<T> : DeferredBehaviorBase
    {
        /// <summary>
        /// Stores the asynchronous function to invoke; set to <see langword="null"/> when the behavior is disposed.
        /// </summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private Func<T, TaskEx> taskfunc;

        /// <summary>
        /// Stores the value passed to the asynchronous function; cleared when the behavior is disposed.
        /// </summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private T parameter;

        /// <summary>
        /// Initializes a behavior that defers an asynchronous function with a captured parameter.
        /// </summary>
        /// <param name="taskfunc">The asynchronous function to invoke after the delay.</param>
        /// <param name="parameter">The value passed to the asynchronous function when it is invoked.</param>
        /// <param name="timeSpan">The delay applied before invocation.</param>
        /// <param name="invokeInCurrentThread">
        /// <see langword="true"/> to capture the current synchronization context for invocation.
        /// </param>
        /// <param name="deferName">An optional name used for diagnostics and debugger display.</param>
        public InvokeFuncTaskWithParameterDeferredBehavior(Func<T, TaskEx> taskfunc, T parameter, TimeSpan timeSpan, bool invokeInCurrentThread, string? deferName)
            : base(timeSpan, invokeInCurrentThread, deferName)
        {
            this.taskfunc = taskfunc;
            this.parameter = parameter;
        }

        /// <summary>
        /// Awaits the captured asynchronous function with the captured parameter when the function is still available.
        /// </summary>
        /// <returns>A task that completes when the asynchronous function finishes.</returns>
        protected override async TaskEx InvokeAsync()
        {
            if (taskfunc is not null)
            {
                await taskfunc(parameter).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Clears the captured asynchronous function and parameter and releases the underlying deferred resources.
        /// </summary>
        public override void Dispose()
        {
            taskfunc = null!;
            parameter = default!;
            base.Dispose();
        }
    }

    /// <summary>
    /// Provides the shared scheduling, versioning, and cancellation infrastructure for deferred behaviors.
    /// </summary>
    /// <remarks>
    /// Each call to <see cref="Restart(TimeSpan?, SynchronizationContext?)"/> increments a version number and schedules
    /// a new <see cref="InvokeProxy"/>. Superseded invocations detect that their version is stale and exit without
    /// invoking the derived behavior. Disposal marks the behavior as disposed and cancels the active proxy.
    /// </remarks>
    [DebuggerDisplay("{DeferName,nq} deferred:{TimeSpan}")]
    private abstract class DeferredBehaviorBase
    {
        /// <summary>
        /// Stores the monotonically increasing version used to invalidate previously scheduled invocations.
        /// </summary>
        /// <remarks>
        /// Bit 31 is reserved as the disposed flag; when it is set, new restarts are rejected.
        /// </remarks>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private long behaviorVersion = 0;

        /// <summary>
        /// Stores the currently active scheduled invocation, if any.
        /// </summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private InvokeProxy? invokeProxy;

        /// <summary>Indicates whether this deferred behavior has been disposed.</summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private bool disposed;

        /// <summary>
        /// Initializes the behavior and schedules its first invocation.
        /// </summary>
        /// <param name="timeSpan">The delay applied before the first invocation.</param>
        /// <param name="invokeInCurrentThread">
        /// <see langword="true"/> to capture <see cref="SynchronizationContext.Current"/> for the invocation;
        /// <see langword="false"/> to use the thread pool.
        /// </param>
        /// <param name="deferName">An optional name used for diagnostics and debugger display.</param>
        protected DeferredBehaviorBase(TimeSpan timeSpan, bool invokeInCurrentThread, string? deferName = null)
        {
            Restart(timeSpan, invokeInCurrentThread ? SynchronizationContext.Current : null);
        }

        /// <summary>
        /// Marks the behavior as disposed and cancels the active scheduled invocation.
        /// </summary>
        /// <remarks>
        /// Calling this method more than once has no additional effect.
        /// </remarks>
        public virtual void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            behaviorVersion |= 1 << 31;

            (invokeProxy as IDisposable)?.Dispose();
            invokeProxy = null!;
        }

        /// <summary>
        /// Cancels the current scheduled invocation and schedules a new one.
        /// </summary>
        /// <param name="timeSpan">
        /// The new delay, or <see langword="null"/> to reuse the previous delay.
        /// </param>
        /// <param name="synchronizationContext">
        /// The execution context, or <see langword="null"/> to reuse the previous context when available.
        /// </param>
        /// <returns>A task that completes when the newly scheduled invocation finishes.</returns>
        /// <exception cref="ObjectDisposedException">Thrown when the behavior has already been disposed.</exception>
        public Task Restart(TimeSpan? timeSpan = null, SynchronizationContext? synchronizationContext = null)
        {
            if (disposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            if ((behaviorVersion & (1 << 31)) > 0)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            invokeProxy = new InvokeProxy(Interlocked.Increment(ref behaviorVersion))
            {
                Behavior = this,
                timeSpan = timeSpan ?? invokeProxy?.timeSpan ?? TimeSpan.Zero,
                SynchronizationContext = synchronizationContext ?? invokeProxy?.SynchronizationContext ?? null,
            };

            ThreadPool.QueueUserWorkItem(static async o => await ((InvokeProxy)o!).InnerInvokeAsync().ConfigureAwait(false), invokeProxy);

            return invokeProxy.taskCompletionSource.Task;
        }

        /// <summary>
        /// Runs the derived behavior's work when the scheduled delay elapses.
        /// </summary>
        /// <returns>A task that completes when the derived work finishes.</returns>
        protected abstract TaskEx InvokeAsync();

        /// <summary>
        /// Represents one scheduled invocation, including its delay, execution context, and completion source.
        /// </summary>
        /// <param name="Version">The behavior version associated with this scheduled invocation.</param>
        private sealed class InvokeProxy(long Version) : CancellationTokenSource
        {
            /// <summary>
            /// Stores the delay applied to this invocation.
            /// </summary>
            internal TimeSpan timeSpan;

            /// <summary>
            /// Stores the behavior that owns this invocation.
            /// </summary>
            internal DeferredBehaviorBase Behavior = default!;

            /// <summary>
            /// Stores the synchronization context used to post the invocation, or <see langword="null"/> to run on the
            /// thread pool.
            /// </summary>
            internal SynchronizationContext? SynchronizationContext;

            /// <summary>
            /// Stores the completion source that reports the outcome of the invocation to the awaiting caller.
            /// </summary>
            internal TaskCompletionSource<bool> taskCompletionSource = new();

            /// <summary>
            /// Cancels the invocation when the underlying cancellation token source is disposed.
            /// </summary>
            /// <param name="disposing"><see langword="true"/> when disposing managed resources.</param>
            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    Cancel();
                }

                base.Dispose(disposing);
            }

            /// <summary>
            /// Waits for the delay, verifies that the invocation is still current, and then runs the owning behavior.
            /// </summary>
            /// <returns>A task that completes after the invocation finishes or is skipped.</returns>
            /// <remarks>
            /// When the delay is cancelled or the version is superseded, the method returns without completing
            /// <see cref="taskCompletionSource"/>. When a synchronization context is present, the behavior is posted
            /// to that context; otherwise it runs on the current thread pool thread.
            /// </remarks>
            public async TaskEx InnerInvokeAsync()
            {
                bool delayCompleted;

                try
                {
                    delayCompleted = await System.Threading.TaskExtensions.SafeDelayAsync(timeSpan, Token).ConfigureAwait(false);
                }
                catch (ObjectDisposedException)
                {
                    delayCompleted = false;
                }

                if (!delayCompleted)
                {
                    return;
                }

                if (Version != Behavior.behaviorVersion)
                {
                    return;
                }

                if (SynchronizationContext is null)
                {
                    await this!.InvokeAsync().ConfigureAwait(false);
                }
                else
                {
                    SynchronizationContext.Post(async o => await ((InvokeProxy)o!).InvokeAsync().ConfigureAwait(false), this);
                }

                await taskCompletionSource;
            }

            /// <summary>
            /// Runs the owning behavior and propagates its outcome to the completion source.
            /// </summary>
            /// <returns>A task that completes after the behavior's work has finished.</returns>
            /// <remarks>
            /// Successful completion sets the result to <see langword="true"/>; any exception is captured and stored on
            /// the completion source instead of escaping the scheduled callback.
            /// </remarks>
            private async TaskEx InvokeAsync()
            {
                try
                {
                    await Behavior.InvokeAsync().ConfigureAwait(false);

                    taskCompletionSource.TrySetResult(true);
                }
                catch (Exception ex)
                {
                    taskCompletionSource.TrySetException(ex);
                }
            }
        }
    }

    /// <summary>
    /// Default <see cref="IDeferredToken"/> implementation that wraps a deferred behavior and exposes its restart and
    /// await capabilities.
    /// </summary>
    private class DeferredToken : IDeferredToken
    {
        /// <summary>
        /// Stores the task for the most recent scheduled invocation, if the token has been restarted.
        /// </summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private Task? runTask;

        /// <summary>
        /// Stores the wrapped deferred behavior; set to <see langword="null"/> after disposal.
        /// </summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private DeferredBehaviorBase deferredBehavior;

        /// <summary>
        /// Initializes a token that controls the specified deferred behavior.
        /// </summary>
        /// <param name="deferredBehavior">The behavior whose lifetime is managed by this token.</param>
        internal DeferredToken(DeferredBehaviorBase deferredBehavior)
        {
            this.deferredBehavior = deferredBehavior;
        }

        /// <summary>
        /// Returns an awaiter for the most recently restarted invocation.
        /// </summary>
        /// <returns>
        /// An awaiter for the current scheduled task, or an already completed awaiter when the token has not been
        /// restarted.
        /// </returns>
        public TaskAwaiter GetAwaiter()
        {
            return runTask?.GetAwaiter() ?? Task.CompletedTask.GetAwaiter();
        }

        /// <summary>
        /// Cancels the current invocation and schedules the wrapped behavior again.
        /// </summary>
        /// <exception cref="ObjectDisposedException">
        /// Thrown when the token has already been disposed and no behavior remains available.
        /// </exception>
        public void Restart()
        {
            if (deferredBehavior is null)
            {
                throw new ObjectDisposedException(nameof(DeferredToken));
            }

            runTask = deferredBehavior.Restart();
        }

        /// <summary>
        /// Disposes the wrapped behavior when disposing managed resources.
        /// </summary>
        /// <param name="disposing"><see langword="true"/> to release managed resources.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                deferredBehavior?.Dispose();
                deferredBehavior = null!;
            }
        }

        /// <summary>
        /// Disposes the token, releases the wrapped behavior, and suppresses finalization.
        /// </summary>
        void IDisposable.Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }
    }
}

/// <summary>
/// Defines a factory for deferred tokens that execute actions or asynchronous functions after a configured delay.
/// </summary>
/// <remarks>
/// A behavior owns the delay and optional synchronization context captured when a token is created. Each
/// <c>Invoke</c> call returns an independent <see cref="IDeferredToken"/> that can be restarted or disposed.
/// </remarks>
public interface IDeferredBehavior
{
    /// <summary>
    /// Creates a deferred token that invokes a parameterless action after the configured delay.
    /// </summary>
    /// <param name="action">The action to invoke when the delay elapses.</param>
    /// <param name="invokeInCurrentThread">
    /// <see langword="true"/> to post the invocation back to the current <see cref="SynchronizationContext"/> when
    /// one exists; <see langword="false"/> to run it on the thread pool.
    /// </param>
    /// <param name="deferName">An optional name used for diagnostics and debugger display.</param>
    /// <returns>A token that controls and can await the deferred action.</returns>
    IDeferredToken Invoke(Action action, bool invokeInCurrentThread = false, string? deferName = null);

    /// <summary>
    /// Creates a deferred token that invokes a parameterless asynchronous function after the configured delay.
    /// </summary>
    /// <param name="taskfunc">The asynchronous function to invoke when the delay elapses.</param>
    /// <param name="invokeInCurrentThread">
    /// <see langword="true"/> to post the invocation back to the current <see cref="SynchronizationContext"/> when
    /// one exists; <see langword="false"/> to run it on the thread pool.
    /// </param>
    /// <param name="deferName">An optional name used for diagnostics and debugger display.</param>
    /// <returns>A token that controls and can await the deferred asynchronous function.</returns>
    IDeferredToken Invoke(Func<TaskEx> taskfunc, bool invokeInCurrentThread = false, string? deferName = null);

    /// <summary>
    /// Creates a deferred token that invokes an action with a captured parameter after the configured delay.
    /// </summary>
    /// <typeparam name="T">The type of the parameter passed to the action.</typeparam>
    /// <param name="parameter">The value passed to the action when it is invoked.</param>
    /// <param name="action">The action to invoke with <paramref name="parameter"/>.</param>
    /// <param name="invokeInCurrentThread">
    /// <see langword="true"/> to post the invocation back to the current <see cref="SynchronizationContext"/> when
    /// one exists; <see langword="false"/> to run it on the thread pool.
    /// </param>
    /// <param name="deferName">An optional name used for diagnostics and debugger display.</param>
    /// <returns>A token that controls and can await the deferred action.</returns>
    IDeferredToken Invoke<T>(T parameter, Action<T> action, bool invokeInCurrentThread = false, string? deferName = null);

    /// <summary>
    /// Creates a deferred token that invokes an asynchronous function with a captured parameter after the configured
    /// delay.
    /// </summary>
    /// <typeparam name="T">The type of the parameter passed to the asynchronous function.</typeparam>
    /// <param name="parameter">The value passed to the asynchronous function when it is invoked.</param>
    /// <param name="taskfunc">The asynchronous function to invoke with <paramref name="parameter"/>.</param>
    /// <param name="invokeInCurrentThread">
    /// <see langword="true"/> to post the invocation back to the current <see cref="SynchronizationContext"/> when
    /// one exists; <see langword="false"/> to run it on the thread pool.
    /// </param>
    /// <param name="deferName">An optional name used for diagnostics and debugger display.</param>
    /// <returns>A token that controls and can await the deferred asynchronous function.</returns>
    IDeferredToken Invoke<T>(T parameter, Func<T, TaskEx> taskfunc, bool invokeInCurrentThread = false, string? deferName = null);
}

/// <summary>
/// Represents the lifetime and completion of a scheduled deferred operation.
/// </summary>
/// <remarks>
/// Disposing a token cancels the pending invocation and releases the underlying behavior. A token can be awaited after
/// <see cref="Restart"/> to observe the completion of the most recent invocation.
/// </remarks>
public interface IDeferredToken : IDisposable
{
    /// <summary>
    /// Cancels the current invocation and schedules the operation again using the same behavior configuration.
    /// </summary>
    void Restart();

    /// <summary>
    /// Gets an awaiter for the most recently scheduled invocation.
    /// </summary>
    /// <remarks>
    /// This member enables <see langword="await"/> support for tokens. It is intended for compiler use and typically
    /// should not be called directly by application code.
    /// </remarks>
    /// <returns>An awaiter that completes when the current invocation finishes.</returns>
    TaskAwaiter GetAwaiter();
}
