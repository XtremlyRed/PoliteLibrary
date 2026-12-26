using System.ComponentModel;
using System.Diagnostics;

namespace Polite.Logger.Internals;

/// <summary>
/// Implements <see cref="ILogger"/> for a single host and forwards every log request to a shared
/// <see cref="LoggerWriter"/>.
/// </summary>
/// <remarks>
/// The logger itself performs no formatting or I/O. Each interface method supplies this logger's host label, the composite
/// format string, the formatting arguments, and the requested <see cref="LoggerLevel"/> to the writer. The writer's
/// background pipeline later filters, formats, and writes accepted records, so logging calls return before any file
/// output is guaranteed to have occurred.
/// </remarks>
/// <param name="hostName">The host label attached to records produced by this logger instance.</param>
/// <param name="loggerWriter">The shared writer that queues and persists records.</param>
[DebuggerDisplay("[ Source : {hostName} ]  [ Path : {loggerWriter} ]")]
[EditorBrowsable(EditorBrowsableState.Never)]
internal partial class Logger(string hostName, LoggerWriter loggerWriter) : ILogger
{
    /// <summary>
    /// Stores the host label included in every record emitted by this logger.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly string hostName = hostName;

    /// <summary>
    /// Stores the shared writer that queues records for asynchronous file output.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly LoggerWriter loggerWriter = loggerWriter;

    /// <summary>
    /// Queues a diagnostic record at <see cref="LoggerLevel.Debug"/> severity.
    /// </summary>
    /// <remarks>
    /// Debug records are intended for development and troubleshooting details. Whether the record is ultimately written
    /// depends on the writer's configured minimum severity and on the background output pipeline.
    /// </remarks>
    /// <param name="format">A composite format string describing the diagnostic event.</param>
    /// <param name="parameters">
    /// The values that replace the indexed format items in <paramref name="format"/>; may be empty when no placeholders
    /// are present.
    /// </param>
    public void Debug(string format, params object[] parameters)
    {
        loggerWriter.Notify(this.hostName, format, parameters, LoggerLevel.Debug);
    }

    /// <summary>
    /// Queues a record describing a failed operation at <see cref="LoggerLevel.Error"/> severity.
    /// </summary>
    /// <remarks>
    /// Formatting is deferred to the writer pipeline, which also applies the configured minimum severity before the
    /// record is persisted.
    /// </remarks>
    /// <param name="format">A composite format string describing the failed operation.</param>
    /// <param name="parameters">
    /// The values that replace the indexed format items in <paramref name="format"/>; may be empty when no placeholders
    /// are present.
    /// </param>
    public void Error(string format, params object[] parameters)
    {
        loggerWriter.Notify(this.hostName, format, parameters, LoggerLevel.Error);
    }

    /// <summary>
    /// Queues a high-severity record at <see cref="LoggerLevel.Fatal"/> severity.
    /// </summary>
    /// <remarks>
    /// The method only enqueues the record: it does not terminate the process, throw, or force an immediate flush. The
    /// configured minimum severity still determines whether the record is accepted by the writer.
    /// </remarks>
    /// <param name="format">A composite format string describing the critical event.</param>
    /// <param name="parameters">
    /// The values that replace the indexed format items in <paramref name="format"/>; may be empty when no placeholders
    /// are present.
    /// </param>
    public void Fatal(string format, params object[] parameters)
    {
        loggerWriter.Notify(this.hostName, format, parameters, LoggerLevel.Fatal);
    }

    /// <summary>
    /// Queues a routine operational record at <see cref="LoggerLevel.Info"/> severity.
    /// </summary>
    /// <remarks>
    /// Informational records are accepted according to the writer's minimum severity and are formatted and persisted by
    /// the asynchronous output pipeline.
    /// </remarks>
    /// <param name="format">A composite format string describing the informational event.</param>
    /// <param name="parameters">
    /// The values that replace the indexed format items in <paramref name="format"/>; may be empty when no placeholders
    /// are present.
    /// </param>
    public void Info(string format, params object[] parameters)
    {
        loggerWriter.Notify(this.hostName, format, parameters, LoggerLevel.Info);
    }

    /// <summary>
    /// Queues a detailed diagnostic record at <see cref="LoggerLevel.Trace"/> severity.
    /// </summary>
    /// <remarks>
    /// Trace is the most verbose built-in severity and is commonly excluded by the configured minimum level. Accepted
    /// records are formatted later by the writer pipeline.
    /// </remarks>
    /// <param name="format">A composite format string describing the detailed diagnostic event.</param>
    /// <param name="parameters">
    /// The values that replace the indexed format items in <paramref name="format"/>; may be empty when no placeholders
    /// are present.
    /// </param>
    public void Trace(string format, params object[] parameters)
    {
        loggerWriter.Notify(this.hostName, format, parameters, LoggerLevel.Trace);
    }

    /// <summary>
    /// Queues a record about an unexpected or potentially recoverable condition at <see cref="LoggerLevel.Warn"/>
    /// severity.
    /// </summary>
    /// <remarks>
    /// Warning records are processed asynchronously and remain subject to the configured minimum severity.
    /// </remarks>
    /// <param name="format">A composite format string describing the warning condition.</param>
    /// <param name="parameters">
    /// The values that replace the indexed format items in <paramref name="format"/>; may be empty when no placeholders
    /// are present.
    /// </param>
    public void Warn(string format, params object[] parameters)
    {
        loggerWriter.Notify(this.hostName, format, parameters, LoggerLevel.Warn);
    }

    /// <summary>
    /// Queues a formatted record using an explicitly supplied severity level.
    /// </summary>
    /// <remarks>
    /// This method supports the complete <see cref="LoggerLevel"/> range when the severity is selected dynamically.
    /// Formatting is deferred to the writer, which can emit a fallback representation when composite formatting fails.
    /// </remarks>
    /// <param name="loggerLevel">
    /// The severity assigned to the record and compared with the writer's configured minimum level.
    /// </param>
    /// <param name="format">A composite format string used to construct the message text.</param>
    /// <param name="parameters">
    /// The values that replace the indexed format items in <paramref name="format"/>; may be empty when no placeholders
    /// are present.
    /// </param>
    public void Log(LoggerLevel loggerLevel, string format, params object[] parameters)
    {
        loggerWriter.Notify(this.hostName, format, parameters, loggerLevel);
    }
}
