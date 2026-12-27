using System.Reflection;

namespace Polite.Tests.Command;

/// <summary>
/// Provides reflection access to the shared relay-command exception callback so tests can isolate and restore global state.
/// </summary>
internal static class CommandTestReflection
{
    private static readonly FieldInfo GlobalCallbackField =
        typeof(RelayCommand).Assembly
            .GetType("Polite.RelayCommandHelper", throwOnError: true)!
            .GetField("globalCommandExceptionCallback", BindingFlags.Static | BindingFlags.NonPublic)!;

    public static EventHandler<Exception>? GetGlobalExceptionCallback()
    {
        return (EventHandler<Exception>?)GlobalCallbackField.GetValue(null);
    }

    public static void SetGlobalExceptionCallback(EventHandler<Exception>? callback)
    {
        GlobalCallbackField.SetValue(null, callback);
    }
}

/// <summary>
/// Captures callbacks posted by an <see langword="async void"/> command execution so exceptions can be asserted safely.
/// </summary>
internal sealed class CapturingSynchronizationContext : SynchronizationContext
{
    private readonly Queue<(SendOrPostCallback Callback, object? State)> posted = new();

    public int PostedCount
    {
        get
        {
            lock (posted)
            {
                return posted.Count;
            }
        }
    }

    public override void Post(SendOrPostCallback d, object? state)
    {
        lock (posted)
        {
            posted.Enqueue((d, state));
        }
    }

    public override void Send(SendOrPostCallback d, object? state)
    {
        d(state);
    }

    public Exception? RunNextPostedCallback()
    {
        (SendOrPostCallback Callback, object? State) item;

        lock (posted)
        {
            if (posted.Count == 0)
            {
                return null;
            }

            item = posted.Dequeue();
        }

        try
        {
            item.Callback(item.State);
            return null;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }
}

internal static class CommandTestHelpers
{
    public static async Task WaitUntilAsync(Func<bool> condition, TimeSpan? timeout = null)
    {
        DateTime deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(5));

        while (!condition())
        {
            if (DateTime.UtcNow >= deadline)
            {
                throw new TimeoutException("The expected command state was not reached before the timeout.");
            }

            await Task.Delay(10).ConfigureAwait(false);
        }
    }
}
