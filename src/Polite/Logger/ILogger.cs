using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Polite;

/// <summary>
/// Defines the contract for writing composite-formatted log messages at predefined or caller-specified severity
/// levels.
/// </summary>
/// <remarks>
/// <para>
/// Each logging method accepts a .NET composite format string and an optional array of arguments that replace indexed
/// placeholders such as <c>{0}</c>. Implementations typically filter messages against a configured minimum
/// <see cref="LoggerLevel"/> and may queue accepted messages for asynchronous output, so a method returning does not
/// guarantee that the message has already been written to its destination.
/// </para>
/// <para>
/// Use the named methods (<see cref="Trace"/>, <see cref="Debug"/>, <see cref="Info"/>, <see cref="Warn"/>,
/// <see cref="Error"/>, and <see cref="Fatal"/>) for fixed severities, or <see cref="Log"/> when the severity is selected
/// dynamically at runtime.
/// </para>
/// </remarks>
public interface ILogger
{
    /// <summary>
    /// Writes a highly detailed diagnostic message at <see cref="LoggerLevel.Trace"/> severity.
    /// </summary>
    /// <remarks>
    /// Trace is the most verbose built-in level and is usually disabled unless the configured minimum level explicitly
    /// includes it. Implementations may defer both formatting and writing until the message is processed.
    /// </remarks>
    /// <param name="format">
    /// A composite format string describing the trace event, for example <c>"Processing item {0}"</c>.
    /// </param>
    /// <param name="parameters">
    /// The values that replace the indexed format items in <paramref name="format"/>; may be omitted when the format
    /// string contains no placeholders.
    /// </param>
    void Trace(string format, params object[] parameters);

    /// <summary>
    /// Writes a development-time diagnostic message at <see cref="LoggerLevel.Debug"/> severity.
    /// </summary>
    /// <remarks>
    /// Debug messages expose implementation details that are useful while developing or investigating behavior. They are
    /// still subject to filtering by the configured minimum severity.
    /// </remarks>
    /// <param name="format">A composite format string describing the diagnostic event.</param>
    /// <param name="parameters">
    /// The values that replace the indexed format items in <paramref name="format"/>; may be empty when no placeholders
    /// are present.
    /// </param>
    void Debug(string format, params object[] parameters);

    /// <summary>
    /// Writes a routine informational message at <see cref="LoggerLevel.Info"/> severity.
    /// </summary>
    /// <remarks>
    /// Use this level for normal operational events that are neither warnings nor failures. Arguments are interpreted
    /// using standard .NET composite formatting, including alignment and format specifiers such as <c>{0:N2}</c>.
    /// </remarks>
    /// <param name="format">
    /// A composite format string describing the informational event, for example <c>"Loaded {0} records"</c>.
    /// </param>
    /// <param name="parameters">
    /// The values that replace the indexed format items in <paramref name="format"/>; may be empty when no placeholders
    /// are present.
    /// </param>
    void Info(string format, params object[] parameters);

    /// <summary>
    /// Writes a message about an unexpected or potentially recoverable condition at <see cref="LoggerLevel.Warn"/>
    /// severity.
    /// </summary>
    /// <remarks>
    /// Warnings describe conditions that may deserve attention but do not necessarily indicate that the current
    /// operation failed. The message may be filtered out when the configured minimum severity is higher than
    /// <see cref="LoggerLevel.Warn"/>.
    /// </remarks>
    /// <param name="format">A composite format string describing the warning condition.</param>
    /// <param name="parameters">
    /// The values that replace the indexed format items in <paramref name="format"/>; may be empty when no placeholders
    /// are present.
    /// </param>
    void Warn(string format, params object[] parameters);

    /// <summary>
    /// Writes a message about a failed operation at <see cref="LoggerLevel.Error"/> severity.
    /// </summary>
    /// <remarks>
    /// Error messages are subject to minimum-level filtering. Implementations may fall back to preserving the raw
    /// format text and arguments when composite formatting fails instead of allowing the formatting exception to escape.
    /// </remarks>
    /// <param name="format">A composite format string describing the failed operation.</param>
    /// <param name="parameters">
    /// The values that replace the indexed format items in <paramref name="format"/>; may be empty when no placeholders
    /// are present.
    /// </param>
    void Error(string format, params object[] parameters);

    /// <summary>
    /// Writes a high-severity message at <see cref="LoggerLevel.Fatal"/> severity.
    /// </summary>
    /// <remarks>
    /// Fatal marks an event that may require immediate attention, but calling this method does not terminate the
    /// process, throw an exception, or force a synchronous flush to the underlying destination.
    /// </remarks>
    /// <param name="format">A composite format string describing the critical event.</param>
    /// <param name="parameters">
    /// The values that replace the indexed format items in <paramref name="format"/>; may be empty when no placeholders
    /// are present.
    /// </param>
    void Fatal(string format, params object[] parameters);

    /// <summary>
    /// Writes a composite-formatted message using a caller-supplied severity level.
    /// </summary>
    /// <remarks>
    /// This member is hidden from normal IntelliSense because the named severity methods are preferred when the level is
    /// known at compile time. It is useful when the severity is chosen dynamically, for example from configuration or
    /// routing logic. Implementations filter the message against their configured minimum level just like the named
    /// methods.
    /// </remarks>
    /// <param name="loggerLevel">
    /// The severity assigned to the message and compared with the logger's configured minimum level.
    /// </param>
    /// <param name="format">A composite format string used to build the message text.</param>
    /// <param name="parameters">
    /// The values that replace the indexed format items in <paramref name="format"/>; may be empty when no placeholders
    /// are present.
    /// </param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    void Log(LoggerLevel loggerLevel, string format, params object[] parameters);
}
