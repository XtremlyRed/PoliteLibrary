using System.Diagnostics;

namespace Polite;

/// <summary>
/// Provides factory and registry helpers for elapsed-time anchors and countdown anchors.
/// </summary>
/// <remarks>
/// <para>
/// A <see cref="TimeAnchor"/> captures the current position of a shared global stopwatch so elapsed time can be measured
/// relative to that point. A <see cref="CountdownTimeAnchor"/> additionally stores a countdown duration and exposes the
/// remaining time.
/// </para>
/// <para>
/// Anchors can also be registered under string tokens via <see cref="SetAnchor(string, TimeAnchor?)"/> and later consumed
/// once via <see cref="GetAnchor(string)"/>. Access to the token registry is synchronized with a lightweight spin lock so
/// concurrent registration and retrieval remain consistent.
/// </para>
/// </remarks>
public static class XTimer
{
    /// <summary>
    /// Stores the conversion factor used to translate elapsed stopwatch ticks into milliseconds.
    /// </summary>
    /// <remarks>
    /// The value is derived from the stopwatch frequency and the number of ticks per millisecond. The field name keeps
    /// the original spelling for compatibility.
    /// </remarks>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    internal static double FrequencyRato = (double)TimeSpan.TicksPerSecond / Stopwatch.Frequency / TimeSpan.TicksPerMillisecond;

    /// <summary>
    /// Stores the shared stopwatch that provides the monotonic time base for all anchors.
    /// </summary>
    /// <remarks>
    /// The stopwatch is started once when the type is initialized and is never reset, so every anchor measures elapsed time
    /// against the same origin.
    /// </remarks>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    internal static readonly Stopwatch GLOBAL_STOP_WATCH = Stopwatch.StartNew();

    /// <summary>
    /// Stores the token-to-anchor registry used by <see cref="SetAnchor(string, TimeAnchor?)"/> and
    /// <see cref="GetAnchor(string)"/>.
    /// </summary>
    /// <remarks>
    /// Access to the dictionary must be performed while holding the lock controlled by <see cref="lockFlag"/>.
    /// </remarks>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    internal static readonly Dictionary<string, TimeAnchor> timeAnchorMaps = [];

    /// <summary>
    /// Stores the spin-lock state guarding <see cref="timeAnchorMaps"/>.
    /// </summary>
    /// <remarks>
    /// <c>0</c> means the lock is free and <c>1</c> means it is held. The value is updated with atomic compare-exchange and
    /// exchange operations.
    /// </remarks>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private static int lockFlag = 0;

    /// <summary>
    /// Creates a new <see cref="TimeAnchor"/> positioned at the current stopwatch time.
    /// </summary>
    /// <returns>A new <see cref="TimeAnchor"/> that records the current time.</returns>
    public static TimeAnchor SetAnchor()
    {
        return new TimeAnchor();
    }

    /// <summary>
    /// Creates a new <see cref="CountdownTimeAnchor"/> with the specified countdown duration.
    /// </summary>
    /// <param name="countdownMilliseconds">
    /// The countdown duration in milliseconds. The value must be greater than zero.
    /// </param>
    /// <returns>
    /// A new <see cref="CountdownTimeAnchor"/> initialized with the specified countdown duration.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="countdownMilliseconds"/> is less than or equal to zero.
    /// </exception>
    public static CountdownTimeAnchor SetCountdownAnchor(long countdownMilliseconds)
    {
        return new CountdownTimeAnchor(countdownMilliseconds);
    }

    /// <summary>
    /// Registers a <see cref="TimeAnchor"/> under the specified token.
    /// </summary>
    /// <param name="timeAnchorToken">The unique token that identifies the anchor. Cannot be <see langword="null"/>.</param>
    /// <param name="timeAnchor">
    /// The anchor to register. When <see langword="null"/>, a new anchor is created at the current time.
    /// </param>
    /// <returns>The anchor that was registered under <paramref name="timeAnchorToken"/>.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="timeAnchorToken"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when an anchor is already registered under <paramref name="timeAnchorToken"/>.
    /// </exception>
    /// <remarks>
    /// Registration is thread-safe. The token remains registered until it is retrieved and removed by
    /// <see cref="GetAnchor(string)"/>.
    /// </remarks>
    public static TimeAnchor SetAnchor(string timeAnchorToken, TimeAnchor? timeAnchor = null)
    {
        _ = timeAnchorToken ?? throw new ArgumentNullException(nameof(timeAnchorToken));

        try
        {
            SpinWait spinWait = default!;

            while (Interlocked.CompareExchange(ref lockFlag, 1, 0) != 0)
            {
                spinWait.SpinOnce();
            }

            return timeAnchorMaps.ContainsKey(timeAnchorToken) ? throw new InvalidOperationException($"Time anchor with token '{timeAnchorToken}' already exists.") : (timeAnchorMaps[timeAnchorToken] = timeAnchor ?? new TimeAnchor());
        }
        finally
        {
            Interlocked.Exchange(ref lockFlag, 0);
        }
    }

    /// <summary>
    /// Retrieves and removes the <see cref="TimeAnchor"/> registered under the specified token.
    /// </summary>
    /// <param name="timeAnchorToken">The token identifying the anchor to retrieve. Cannot be <see langword="null"/>.</param>
    /// <returns>The anchor registered under <paramref name="timeAnchorToken"/>.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="timeAnchorToken"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when no anchor is registered under <paramref name="timeAnchorToken"/>.
    /// </exception>
    /// <remarks>
    /// Retrieval is thread-safe and consumes the token: the anchor is removed from the registry and cannot be retrieved
    /// again with the same token.
    /// </remarks>
    public static TimeAnchor GetAnchor(string timeAnchorToken)
    {
        _ = timeAnchorToken ?? throw new ArgumentNullException(nameof(timeAnchorToken));

        try
        {
            SpinWait spinWait = default!;

            while (Interlocked.CompareExchange(ref lockFlag, 1, 0) != 0)
            {
                spinWait.SpinOnce();
            }

            if (timeAnchorMaps.TryGetValue(timeAnchorToken, out TimeAnchor timeAnchor) == false)
            {
                // Fail predictably when the token was never registered or has already been consumed.
                throw new InvalidOperationException($"Time anchor with token '{timeAnchorToken}' does not exist.");
            }

            timeAnchorMaps.Remove(timeAnchorToken);

            return timeAnchor;
        }
        finally
        {
            Interlocked.Exchange(ref lockFlag, 0);
        }
    }
}

/// <summary>
/// Captures a point on the shared global stopwatch so elapsed time can be measured from that point.
/// </summary>
/// <remarks>
/// The anchor records the stopwatch tick count at the moment it is created. <see cref="Elapsed"/> and
/// <see cref="ElapsedMilliseconds"/> then report how much time has passed since that captured point. The value is immutable
/// and safe to read from multiple threads.
/// </remarks>
public readonly struct TimeAnchor
{
    /// <summary>
    /// Stores the global stopwatch tick count captured when this anchor was created.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly long anchorTicks = XTimer.GLOBAL_STOP_WATCH.ElapsedTicks;

    /// <summary>
    /// Creates a new <see cref="TimeAnchor"/> positioned at the current stopwatch time.
    /// </summary>
    /// <returns>A new <see cref="TimeAnchor"/> initialized to the current time.</returns>
    public static TimeAnchor StartNew()
    {
        return new TimeAnchor();
    }

    /// <summary>
    /// Initializes a new <see cref="TimeAnchor"/> that captures the current stopwatch time.
    /// </summary>
    public TimeAnchor() { }

    /// <summary>
    /// Gets the time elapsed since this anchor was created.
    /// </summary>
    /// <remarks>
    /// The value is computed from the difference between the current stopwatch tick count and the captured tick count.
    /// </remarks>
    public TimeSpan Elapsed => TimeSpan.FromTicks(XTimer.GLOBAL_STOP_WATCH.ElapsedTicks - anchorTicks);

    /// <summary>
    /// Gets the whole number of milliseconds elapsed since this anchor was created.
    /// </summary>
    /// <remarks>
    /// The value is derived from the stopwatch tick difference converted with <see cref="XTimer.FrequencyRato"/> and
    /// truncated to a 64-bit integer. Its precision depends on the resolution of the underlying stopwatch.
    /// </remarks>
    public long ElapsedMilliseconds => (long)((XTimer.GLOBAL_STOP_WATCH.ElapsedTicks - anchorTicks) * XTimer.FrequencyRato);
}

/// <summary>
/// Captures a point on the shared global stopwatch together with a countdown duration, exposing both elapsed and
/// remaining time.
/// </summary>
/// <remarks>
/// This anchor is useful for time-limited operations such as cache expiration or timeout tracking. It reports how much time
/// has passed since creation and how much of the configured countdown remains. The value is immutable and safe to read
/// from multiple threads.
/// </remarks>
public readonly struct CountdownTimeAnchor
{
    /// <summary>
    /// Stores the global stopwatch tick count captured when this anchor was created.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly long localTicks = XTimer.GLOBAL_STOP_WATCH.ElapsedTicks;

    /// <summary>
    /// Stores the total countdown duration, in milliseconds, supplied when this anchor was created.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly long countdownMilliseconds;

    /// <summary>
    /// Creates a new <see cref="CountdownTimeAnchor"/> with the specified countdown duration.
    /// </summary>
    /// <param name="decayMilliseconds">
    /// The countdown duration in milliseconds. The value must be greater than zero.
    /// </param>
    /// <returns>
    /// A new <see cref="CountdownTimeAnchor"/> initialized with the specified countdown duration.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="decayMilliseconds"/> is less than or equal to zero.
    /// </exception>
    public static CountdownTimeAnchor StartNew(long decayMilliseconds)
    {
        return new CountdownTimeAnchor(decayMilliseconds);
    }

    /// <summary>
    /// Initializes a new <see cref="CountdownTimeAnchor"/> that starts counting down from the specified duration.
    /// </summary>
    /// <param name="countdownMilliseconds">
    /// The countdown duration in milliseconds. The value must be greater than zero.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="countdownMilliseconds"/> is less than or equal to zero.
    /// </exception>
    public CountdownTimeAnchor(long countdownMilliseconds)
    {
        if (countdownMilliseconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(countdownMilliseconds), "Elapsed milliseconds must be greater than zero.");
        }

        this.countdownMilliseconds = countdownMilliseconds;
    }

    /// <summary>
    /// Gets the time remaining until the countdown duration has fully elapsed.
    /// </summary>
    /// <remarks>
    /// The result is clamped to zero once the countdown has expired, so it never becomes negative.
    /// </remarks>
    public TimeSpan Remaining => TimeSpan.FromMilliseconds(Math.Max(0, countdownMilliseconds - ElapsedMilliseconds));

    /// <summary>
    /// Gets the whole number of milliseconds remaining until the countdown duration has fully elapsed.
    /// </summary>
    /// <remarks>
    /// The result is clamped to zero once the countdown has expired.
    /// </remarks>
    public long RemainingMilliseconds => Math.Max(0, countdownMilliseconds - ElapsedMilliseconds);

    /// <summary>
    /// Gets the time elapsed since this anchor was created.
    /// </summary>
    /// <remarks>
    /// The value is computed from the difference between the current stopwatch tick count and the captured tick count.
    /// </remarks>
    public TimeSpan Elapsed => TimeSpan.FromTicks(XTimer.GLOBAL_STOP_WATCH.ElapsedTicks - localTicks);

    /// <summary>
    /// Gets the whole number of milliseconds elapsed since this anchor was created.
    /// </summary>
    /// <remarks>
    /// The value is derived from the stopwatch tick difference converted with <see cref="XTimer.FrequencyRato"/> and
    /// truncated to a 64-bit integer. Its precision depends on the resolution of the underlying stopwatch.
    /// </remarks>
    public long ElapsedMilliseconds => (long)((XTimer.GLOBAL_STOP_WATCH.ElapsedTicks - localTicks) * XTimer.FrequencyRato);
}
