using System.Text;

namespace Polite.Logger.Internals;

/// <summary>
/// Represents a single queued log record and serializes its metadata, severity, host, and formatted message into the
/// text line written to a log file.
/// </summary>
/// <remarks>
/// Instances are recycled through <see cref="LoggerHelper.loggerItemPool"/>. A record must be reset with
/// <see cref="Reset"/> after its text has been produced and before it is returned to the pool, ensuring that values from
/// one message are not observed by the next message that reuses the instance.
/// </remarks>
internal class LoggerItem
{
    /// <summary>
    /// Stores the shared builder used to assemble one record before its characters are copied into the caller's buffer.
    /// </summary>
    /// <remarks>
    /// The builder is reused for every record to reduce allocations and is only intended to be used by the single writer
    /// pump that serializes records.
    /// </remarks>
    private static readonly StringBuilder stringBuilder = new StringBuilder();

    /// <summary>
    /// Stores precomputed two-digit strings for values from <c>00</c> through <c>99</c>, used for hours, minutes,
    /// seconds, and small thread identifiers.
    /// </summary>
    private static readonly string[] Strings2 = new string[100];

    /// <summary>
    /// Stores precomputed three-digit strings for values from <c>000</c> through <c>999</c>, used for millisecond
    /// components.
    /// </summary>
    private static readonly string[] Strings3 = new string[1000];

    /// <summary>
    /// Initializes the cached two-digit and three-digit string tables used during record formatting.
    /// </summary>
    static LoggerItem()
    {
        for (int i = 0; i < 100; i++)
        {
            Strings2[i] = $"{i:D2}";
        }

        for (int i = 0; i < 1000; i++)
        {
            Strings3[i] = $"{i:D3}";
        }
    }

    /// <summary>
    /// Stores the host label included in the serialized record between the thread metadata and the message text.
    /// </summary>
    internal string hostName = default!;

    /// <summary>
    /// Stores the composite format string used to produce the record's message text.
    /// </summary>
    internal string format = default!;

    /// <summary>
    /// Stores the arguments that replace indexed placeholders in <see cref="format"/>.
    /// </summary>
    internal object[] args = default!;

    /// <summary>
    /// Stores the severity written into the record and evaluated against the writer's minimum level.
    /// </summary>
    internal LoggerLevel loggerLevel = default!;

    /// <summary>
    /// Stores the local date and time captured when the message was submitted to the writer.
    /// </summary>
    internal DateTime currentDateTime = default!;

    /// <summary>
    /// Stores the reusable thread metadata container captured when the message was submitted.
    /// </summary>
    internal readonly ThreadInfo threadInfo = new ThreadInfo();

    /// <summary>
    /// Clears record-specific values so the instance can be safely reused from the shared pool.
    /// </summary>
    /// <remarks>
    /// The existing <see cref="ThreadInfo"/> instance is retained to avoid allocation, but its thread name and identifier
    /// are reset. The severity is restored to <see cref="LoggerLevel.Info"/> and the timestamp to
    /// <see cref="DateTime.MinValue"/>.
    /// </remarks>
    internal void Reset()
    {
        hostName = null!;
        format = null!;
        args = null!;
        loggerLevel = LoggerLevel.Info;
        currentDateTime = DateTime.MinValue;
        threadInfo.threadId = 0;
        threadInfo.threadName = null!;
    }

    /// <summary>
    /// Gets a value indicating whether the mandatory record fields have been populated.
    /// </summary>
    /// <remarks>
    /// Only <see cref="hostName"/> and <see cref="format"/> are checked for <see langword="null"/>; empty strings are
    /// considered valid values.
    /// </remarks>
    public bool IsValid => hostName is not null && format is not null;

    /// <summary>
    /// Stores the originating thread metadata captured for a log record.
    /// </summary>
    public class ThreadInfo
    {
        /// <summary>
        /// Stores the originating thread's name, or <see langword="null"/> or empty when the thread has no assigned name.
        /// </summary>
        internal string threadName = default!;

        /// <summary>
        /// Stores the managed identifier of the originating thread captured when the record was created.
        /// </summary>
        internal int threadId = default!;
    }

    /// <summary>
    /// Serializes this record into a comma-separated line containing the timestamp, severity, thread, host, and message.
    /// </summary>
    /// <param name="charArray">
    /// The reusable destination buffer. It is resized automatically when it is too small to hold the complete record.
    /// </param>
    /// <param name="charLength">
    /// Receives the number of characters written to <paramref name="charArray"/>.
    /// </param>
    /// <remarks>
    /// The timestamp is emitted as <c>HH:mm:ss.fff</c>. When the originating thread has no name, its managed identifier is
    /// written instead, padded to two digits for identifiers below <c>100</c>. If composite formatting throws, the
    /// message portion is replaced by a visible <c>[ FormatError ]</c> entry containing the original format string and
    /// argument values. The supplied buffer is reused to avoid allocating a character array for every record.
    /// </remarks>
    public void ToCharArray(ref char[] charArray, out int charLength)
    {
        stringBuilder.Clear();

        stringBuilder.Append(Strings2[currentDateTime.Hour]).Append(':');

        stringBuilder.Append(Strings2[currentDateTime.Minute]).Append(':');

        stringBuilder.Append(Strings2[currentDateTime.Second]).Append('.');

        stringBuilder.Append(Strings3[currentDateTime.Millisecond]).Append(',');

        AppendLoggerLevel(loggerLevel);
        stringBuilder.Append(',');

        if (string.IsNullOrWhiteSpace(threadInfo.threadName))
        {
            if (threadInfo.threadId is >= 0 and < 100)
            {
                stringBuilder.Append(Strings2[threadInfo.threadId]);
            }
            else
            {
                stringBuilder.Append(threadInfo.threadId);
            }

            stringBuilder.Append(',');
        }
        else
        {
            stringBuilder.Append(threadInfo.threadName).Append(',');
        }

        stringBuilder.Append(hostName).Append(',');

        if (args != null && args.Length > 0)
        {
            try
            {
                stringBuilder.AppendFormat(format, args);
            }
            catch
            {
                stringBuilder.Append("[ FormatError ] ").Append(format);

                for (int i = 0, length = args?.Length ?? 0; i < length; i++)
                {
                    stringBuilder.Append(' ').Append(args![i]);
                }
            }
        }
        else
        {
            stringBuilder.Append(format);
        }

        if (stringBuilder.Length > charArray.Length)
        {
            Array.Resize(ref charArray, stringBuilder.Length);
        }

        stringBuilder.CopyTo(0, charArray, 0, charLength = stringBuilder.Length);
    }

    /// <summary>
    /// Appends the fixed-width text label for the specified severity to the shared record builder.
    /// </summary>
    /// <param name="level">The severity whose label is appended.</param>
    /// <remarks>
    /// Known severities use fixed labels aligned to five characters, such as <c>" Info"</c> and <c>" Warn"</c>.
    /// Unknown values fall back to the enum name padded on the left to five characters.
    /// </remarks>
    private static void AppendLoggerLevel(LoggerLevel level)
    {
        switch (level)
        {
            case LoggerLevel.Trace:
                stringBuilder.Append("Trace");
                break;
            case LoggerLevel.Debug:
                stringBuilder.Append("Debug");
                break;
            case LoggerLevel.Info:
                stringBuilder.Append(" Info");
                break;
            case LoggerLevel.Warn:
                stringBuilder.Append(" Warn");
                break;
            case LoggerLevel.Error:
                stringBuilder.Append("Error");
                break;
            case LoggerLevel.Fatal:
                stringBuilder.Append("Fatal");
                break;
            default:
                stringBuilder.Append(level.ToString().PadLeft(5, ' '));
                break;
        }
    }
}
