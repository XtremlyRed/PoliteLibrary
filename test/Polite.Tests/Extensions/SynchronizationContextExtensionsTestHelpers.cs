using System.Threading;

namespace Polite.Tests.Extensions;

internal sealed class RecordingSynchronizationContext : SynchronizationContext
{
    private readonly Queue<(SendOrPostCallback Callback, object? State)> queue = new();

    public int PostCount { get; private set; }

    public override void Post(SendOrPostCallback d, object? state)
    {
        queue.Enqueue((d, state));
        PostCount++;
    }

    public void RunNext()
    {
        (SendOrPostCallback callback, object? state) = queue.Dequeue();
        callback(state);
    }

    public void RunAll()
    {
        while (queue.Count > 0)
        {
            RunNext();
        }
    }
}

internal sealed class InlineSynchronizationContext : SynchronizationContext
{
    public override void Post(SendOrPostCallback d, object? state) => d(state);
}

internal sealed class DiscardingSynchronizationContext : SynchronizationContext
{
    public override void Post(SendOrPostCallback d, object? state)
    {
    }
}

internal sealed class ThrowingSynchronizationContext : SynchronizationContext
{
    public override void Post(SendOrPostCallback d, object? state) => throw new InvalidOperationException("post failed");
}
