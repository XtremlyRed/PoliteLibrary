namespace Polite;

/// <summary>
/// Defines the severity level assigned to a log message and used to filter messages by a minimum threshold.
/// </summary>
/// <remarks>
/// <para>
/// The members are declared as increasing single-bit values (1, 2, 4, 8, 16, and 32). Although the values look like
/// flags, the logging subsystem compares them numerically with a configured minimum level rather than combining them as
/// flags; they therefore represent an ordered severity scale from least to most severe.
/// </para>
/// <para>
/// A record is accepted only when its level is greater than or equal to the configured minimum level. The default
/// minimum level is <see cref="Info"/>.
/// </para>
/// </remarks>
public enum LoggerLevel
{
    /// <summary>
    /// The most verbose level, used for fine-grained execution-flow and diagnostic tracing.
    /// </summary>
    Trace = 1 << 0,

    /// <summary>
    /// Development and troubleshooting details that are less verbose than <see cref="Trace"/>.
    /// </summary>
    Debug = 1 << 1,

    /// <summary>
    /// Routine operational events that describe normal application activity.
    /// </summary>
    Info = 1 << 2,

    /// <summary>
    /// An unexpected or recoverable condition that may require attention but does not stop the operation.
    /// </summary>
    Warn = 1 << 3,

    /// <summary>
    /// A failed operation or error condition that prevented an intended action from completing.
    /// </summary>
    Error = 1 << 4,

    /// <summary>
    /// A critical failure with the highest supported severity; logging at this level does not terminate the application.
    /// </summary>
    Fatal = 1 << 5,
}
