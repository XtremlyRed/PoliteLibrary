using System.Collections.Concurrent;
using System.Threading;

namespace Polite.Tests.EventManagers;

internal sealed record EventPayload(string Name);

internal sealed record OtherEventPayload(int Value);

internal sealed class SynchronizationContextScope : IDisposable
{
    private readonly SynchronizationContext? previous;

    public SynchronizationContextScope(SynchronizationContext? context)
    {
        previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);
    }

    public void Dispose() => SynchronizationContext.SetSynchronizationContext(previous);
}

internal sealed class RecordingEventSynchronizationContext : SynchronizationContext
{
    private readonly ConcurrentQueue<(SendOrPostCallback Callback, object? State)> queue = new();
    private int postCount;

    public int PostCount => Volatile.Read(ref postCount);

    public int PendingCount => queue.Count;

    public override void Post(SendOrPostCallback d, object? state)
    {
        queue.Enqueue((d, state));
        Interlocked.Increment(ref postCount);
    }

    public bool TryRunNext(out object? state)
    {
        if (queue.TryDequeue(out (SendOrPostCallback Callback, object? State) item))
        {
            state = item.State;
            item.Callback(item.State);
            return true;
        }

        state = null;
        return false;
    }

    public void RunNext()
    {
        if (!TryRunNext(out _))
        {
            throw new InvalidOperationException("No posted callback is pending.");
        }
    }

    public void RunAll()
    {
        while (TryRunNext(out _))
        {
        }
    }
}

internal sealed class InlineEventSynchronizationContext : SynchronizationContext
{
    public override void Post(SendOrPostCallback d, object? state) => d(state);
}

internal sealed class DiscardingEventSynchronizationContext : SynchronizationContext
{
    public override void Post(SendOrPostCallback d, object? state)
    {
    }
}

internal sealed class ThrowingEventSynchronizationContext : SynchronizationContext
{
    public override void Post(SendOrPostCallback d, object? state) => throw new InvalidOperationException("post failed");
}
