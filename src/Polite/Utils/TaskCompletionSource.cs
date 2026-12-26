using System.Diagnostics;

namespace Polite;

#if NETSTANDARD2_0

/// <summary>
/// Provides a <see cref="System.Threading.Tasks.TaskCompletionSource{TResult}"/> for scenarios that only need to signal
/// completion without exposing a meaningful result value.
/// </summary>
/// <remarks>
/// This type is compiled only for .NET Standard 2.0, where the non-generic
/// <see cref="System.Threading.Tasks.TaskCompletionSource"/> is not available. It inherits from
/// <see cref="System.Threading.Tasks.TaskCompletionSource{TResult}"/> using <see cref="bool"/> as the result type.
/// </remarks>
public sealed class TaskCompletionSource : TaskCompletionSource<bool>
{
    /// <summary>
    /// Attempts to transition the underlying task to the completed state with a successful result.
    /// </summary>
    /// <remarks>
    /// The call has no effect when the task has already been completed, canceled, or faulted.
    /// </remarks>
    public void TrySetResult()
    {
        base.TrySetResult(true);
    }
}

#endif
