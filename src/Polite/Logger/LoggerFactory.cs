using System.ComponentModel;
using System.Runtime.CompilerServices;
using Polite.Logger.Internals;

namespace Polite;

/// <summary>
/// Creates and caches loggers keyed by a host identity together with a category or an explicit target file.
/// </summary>
/// <remarks>
/// <para>
/// Category loggers share one <see cref="LoggerWriter"/> per category, while each host/category pair has its own cached
/// logger instance. File-targeted loggers are keyed by the host label and the target file's full path and write directly
/// to that file through a <see cref="TargetFileLoggerWriter"/>.
/// </para>
/// <para>
/// Log records produced by either logger kind are queued and persisted asynchronously by the background logger pump.
/// All cache mutations are synchronized through the shared maps maintained by <see cref="LoggerHelper"/>.
/// </para>
/// </remarks>
public static class LoggerFactory
{
    /// <summary>
    /// Gets the cached logger for the specified host identity and category.
    /// </summary>
    /// <remarks>
    /// This overload uses the default file naming behavior of the category writer because no file-name callback is
    /// supplied. Repeated calls with the same host label and category return the same logger instance.
    /// </remarks>
    /// <typeparam name="T">The type of the host value used to derive the host label stored in log records.</typeparam>
    /// <param name="host">The non-null host object, type, or scalar value identifying the log source.</param>
    /// <param name="category">
    /// The non-whitespace category used to select the shared category writer and its configured output directory.
    /// </param>
    /// <returns>The cached <see cref="ILogger"/> associated with the host identity and category.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="host"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="category"/> is <see langword="null"/>, empty, or consists only of whitespace.
    /// </exception>
    public static ILogger GetLogger<T>(this T host, string category)
        where T : notnull
    {
        _ = host ?? throw new ArgumentNullException(nameof(host));

        _ = string.IsNullOrWhiteSpace(category) ? throw new ArgumentException("invalid category") : 0;

        return GetLogger(host, category, null);
    }

    /// <summary>
    /// Gets or creates a category logger and optionally supplies a callback that names newly created log files.
    /// </summary>
    /// <remarks>
    /// The cache key combines the derived host label and the category. The first logger created for a category also
    /// creates that category's shared writer, so the first supplied file-name callback determines the naming behavior for
    /// all loggers in that category. The callback is invoked only when the writer selects a new or rotated file, not for
    /// every record.
    /// </remarks>
    /// <typeparam name="T">The type of the host value used to derive the host label stored in log records.</typeparam>
    /// <param name="host">The non-null host object, type, or scalar value identifying the log source.</param>
    /// <param name="category">
    /// The non-whitespace category used to select the shared writer and its configured output directory.
    /// </param>
    /// <param name="logFileNameGanerator">
    /// An optional callback that returns a file base name. If the result ends with <c>.log</c>, that extension is removed
    /// before the writer appends the rotation index and final <c>.log</c> extension.
    /// </param>
    /// <returns>The cached or newly created logger for the host/category pair.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="host"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="category"/> is <see langword="null"/>, empty, or consists only of whitespace.
    /// </exception>
    public static ILogger GetLogger<T>(this T host, string category, Func<string>? logFileNameGanerator)
        where T : notnull
    {
        _ = host ?? throw new ArgumentNullException(nameof(host));

        _ = string.IsNullOrWhiteSpace(category) ? throw new ArgumentException("invalid category") : 0;

        GetHostName(host, out string? hostName);

        string identity = $"category:{hostName.Length}:{hostName}{category}";
        lock (LoggerHelper.LoggerMaps)
        {
            if (!LoggerHelper.LoggerMaps.TryGetValue(identity, out Logger.Internals.Logger? logger))
            {
                LoggerWriter loggerWriter = GetWriter(category, logFileNameGanerator);
                LoggerHelper.LoggerMaps[identity] = logger = new Polite.Logger.Internals.Logger(hostName, loggerWriter);
            }

            return logger;
        }
    }

    /// <summary>
    /// Gets a logger that appends records directly to the specified file instead of a rotating category directory.
    /// </summary>
    /// <remarks>
    /// The logger is cached using the derived host label together with the target file's full path. The first request
    /// creates a <see cref="TargetFileLoggerWriter"/> that also ensures the target directory exists. This overload is not
    /// intended for general discovery through IntelliSense.
    /// </remarks>
    /// <typeparam name="T">The type of the host value used to derive the host label stored in log records.</typeparam>
    /// <param name="host">The non-null host object, type, or scalar value identifying the log source.</param>
    /// <param name="fileInfo">The target log file whose full path participates in the cache identity.</param>
    /// <returns>The cached or newly created logger for this host and target file.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="host"/> or <paramref name="fileInfo"/> is <see langword="null"/>.
    /// </exception>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static ILogger GetLogger<T>(this T host, FileInfo fileInfo)
        where T : notnull
    {
        _ = host ?? throw new ArgumentNullException(nameof(host));

        _ = fileInfo ?? throw new ArgumentNullException(nameof(fileInfo));

        GetHostName(host, out string? hostName);

        string identity = $"file:{hostName.Length}:{hostName}{fileInfo.FullName}";
        lock (LoggerHelper.LoggerMaps)
        {
            if (!LoggerHelper.LoggerMaps.TryGetValue(identity, out Logger.Internals.Logger? logger))
            {
                TargetFileLoggerWriter loggerWriter = new(fileInfo);
                LoggerHelper.LoggerMaps[identity] = logger = new Polite.Logger.Internals.Logger(hostName, loggerWriter);
            }

            return logger;
        }
    }

    /// <summary>
    /// Gets the shared writer for a category, creating and registering it when the category has not been used yet.
    /// </summary>
    /// <param name="category">The category used as both the writer cache key and the configuration lookup key.</param>
    /// <param name="logFileNameGanerator">
    /// The optional file-name callback applied only when a new writer is created.
    /// </param>
    /// <returns>The cached or newly created category writer.</returns>
    /// <remarks>
    /// When no configured output directory exists for the category, the fallback directory is
    /// <c>..\logs\&lt;category&gt;</c> relative to the current working directory. Access to the shared writer map is
    /// serialized with a lock to ensure only one writer is created per category.
    /// </remarks>
    private static LoggerWriter GetWriter(string category, Func<string>? logFileNameGanerator)
    {
        lock (LoggerHelper.LoggerWriterMaps)
        {
            if (!LoggerHelper.LoggerWriterMaps.TryGetValue(category, out LoggerWriter? loggerWriter))
            {
                string directoryName = LoggerHelper.LoggerConfiguration.Read(category, Path.Combine("..", "logs", category));
                LoggerHelper.LoggerWriterMaps[category] = loggerWriter = new LoggerWriter(directoryName, logFileNameGanerator);
            }

            return loggerWriter;
        }
    }

    /// <summary>
    /// Converts the supplied host value into the label stored in each log record.
    /// </summary>
    /// <typeparam name="T">The type of the host value.</typeparam>
    /// <param name="host">The non-null host value to identify.</param>
    /// <param name="hostName">
    /// Receives the host value itself when it is a string, its string representation for primitive numeric types, the
    /// simple name for a <see cref="Type"/>, or the runtime type name for any other object.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="host"/> is <see langword="null"/>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void GetHostName<T>(T host, out string hostName)
        where T : notnull
    {
        _ = host ?? throw new ArgumentNullException(nameof(host));

        hostName = host switch
        {
            string hostString => hostString!,
            sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal => host.ToString()!,
            Type type => type.Name!,
            _ => host?.GetType()?.Name! ?? "unknown",
        };
    }
}
