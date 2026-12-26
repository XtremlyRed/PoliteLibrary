using System.ComponentModel;
using System.Runtime.CompilerServices;
using Polite.Logger.Internals;

namespace Polite;

/// <summary>
/// Creates and caches loggers keyed by a host identity together with a category or an explicit target file.
/// </summary>
/// <remarks>
/// <para>
/// Category loggers are cached by the derived host label and the requested category. Each cached logger owns its own
/// <see cref="LoggerWriter"/> instance that writes to the directory resolved for that category, so two hosts using the
/// same category write to the same directory through independent writers and keep independent file-name callbacks.
/// </para>
/// <para>
/// The output directory of a category logger is resolved when the logger is first created. The factory first reads the
/// dot-separated configuration key <c>paths.&lt;category&gt;</c> from <c>configs/logger.json</c>, where dots in the
/// category name are replaced with underscores. When the key is not present, the fallback directory
/// <c>Path.Combine(LoggerDirectory, "logs", category)</c> is used with the original category name; the configuration
/// store persists that fallback value under the same key.
/// </para>
/// <para>
/// File-targeted loggers are keyed by the derived host label and the target file's full path and write directly to that
/// file through a <see cref="TargetFileLoggerWriter"/> without rotation or category-directory lookup.
/// </para>
/// <para>
/// Log records produced by either logger kind are queued and persisted asynchronously by the background logger pump.
/// All cache mutations are synchronized through the shared maps maintained by <see cref="LoggerHelper"/>.
/// </para>
/// </remarks>
public static class LoggerFactory
{
    /// <summary>
    /// Gets or sets the base directory used to build fallback log directories for category loggers that have no
    /// configured output path.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The default value is <c>".."</c>, so an unconfigured category writes to <c>..\logs\&lt;category&gt;</c> relative
    /// to the current working directory. This field is public and can be changed from outside the library, for example
    /// to an absolute directory such as <c>@"C:\Logs"</c> or to a different relative directory, before the first logger
    /// for a category is created.
    /// </para>
    /// <para>
    /// The fallback directory is computed as <c>Path.Combine(LoggerDirectory, "logs", category)</c>. A category-specific
    /// <c>paths.&lt;category&gt;</c> entry in <c>configs/logger.json</c> takes precedence over this value. Because the
    /// directory is captured when a category logger is created, changing this field later affects only categories whose
    /// loggers have not been created or cached yet; existing cached loggers keep their original writer and directory.
    /// </para>
    /// <para>
    /// This field is not synchronized; set it during application startup, before loggers are requested from multiple
    /// threads. A <see langword="null"/> value causes <c>Path.Combine</c> to throw
    /// <see cref="ArgumentNullException"/> when a fallback path is resolved, while an empty value is treated as the
    /// current working directory.
    /// </para>
    /// </remarks>
    public static string LoggerDirectory = "..";

    /// <summary>
    /// Gets the cached logger for the specified host identity and category.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This overload performs the same validation and caching as the three-argument overload but supplies no file-name
    /// callback, so newly created category writers use the default date-based file name. Repeated calls with the same
    /// derived host label and category return the same cached <see cref="ILogger"/> instance.
    /// </para>
    /// </remarks>
    /// <typeparam name="T">The type of the host value used to derive the host label stored in log records.</typeparam>
    /// <param name="host">The non-null host object, type, or scalar value identifying the log source.</param>
    /// <param name="category">
    /// The non-whitespace category used to resolve the output directory and to build the logger cache key. Dots in the
    /// category are replaced with underscores only when the <c>paths.&lt;category&gt;</c> configuration key is read.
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
    /// <para>
    /// The logger cache key has the form <c>category:{hostName.Length}:{hostName}{category}</c>, where the length
    /// prefix prevents collisions between different host/category boundary splits. The first call for a given key
    /// creates a dedicated <see cref="LoggerWriter"/> and <see cref="Logger"/>, and later calls with the same key return
    /// the cached logger without invoking <paramref name="logFileNameGanerator"/> or creating another writer.
    /// </para>
    /// <para>
    /// The writer directory is resolved once, when the writer is created. The factory first reads the configuration
    /// key <c>paths.&lt;category&gt;</c>, where dots in <paramref name="category"/> are replaced with underscores, and
    /// uses its value when present. Otherwise it uses <c>Path.Combine(LoggerDirectory, "logs", category)</c> with the
    /// original category name; the configuration store persists this fallback value under the same key. Change
    /// <see cref="LoggerDirectory"/> before creating loggers when a different fallback root is required.
    /// </para>
    /// <para>
    /// Each host/category pair owns its writer and callback, so different hosts using the same category write to the
    /// same directory through independent writers and keep their own file-naming behavior. The callback is invoked only
    /// when the writer selects a new or rotated file, not for every record; when it is <see langword="null"/> the
    /// writer uses the current date (<c>yyyy-MM-dd</c>) as the file base name.
    /// </para>
    /// </remarks>
    /// <typeparam name="T">The type of the host value used to derive the host label stored in log records.</typeparam>
    /// <param name="host">The non-null host object, type, or scalar value identifying the log source.</param>
    /// <param name="category">
    /// The non-whitespace category used to resolve the output directory and to build the logger cache key. Dots in the
    /// category are replaced with underscores only when the <c>paths.&lt;category&gt;</c> configuration key is read.
    /// </param>
    /// <param name="logFileNameGanerator">
    /// An optional callback that returns a file base name. If the result ends with <c>.log</c> (case-insensitive), that
    /// extension is removed before the writer appends the rotation index and final <c>.log</c> extension. The parameter
    /// name is retained for compatibility.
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

        if (LoggerHelper.LoggerMaps.TryGetValue(identity, out Logger.Internals.Logger? logger) == false)
        {
            lock (LoggerHelper.LoggerMaps)
            {
                if (LoggerHelper.LoggerMaps.TryGetValue(identity, out logger) == false)
                {
                    string path = $"paths.{category.Replace(".", "_")}";

                    string directoryName = LoggerHelper.LoggerConfiguration.Read(path, Path.Combine(LoggerFactory.LoggerDirectory, "logs", category));

                    LoggerWriter loggerWriter = new(directoryName, logFileNameGanerator);

                    LoggerHelper.LoggerMaps[identity] = logger = new Polite.Logger.Internals.Logger(hostName, loggerWriter);
                }
            }
        }

        return logger;
    }

    /// <summary>
    /// Gets a logger that appends records directly to the specified file instead of a rotating category directory.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The logger is cached using the key <c>file:{hostName.Length}:{hostName}{fileInfo.FullName}</c>, so repeated calls
    /// for the same derived host label and normalized full file path return the same logger. A different host label or
    /// file path creates a separate logger and writer.
    /// </para>
    /// <para>
    /// The first request creates a <see cref="TargetFileLoggerWriter"/> that ensures the target file's parent directory
    /// exists. Records are appended directly to <paramref name="fileInfo"/> asynchronously and are not rotated by size
    /// or date, and category configuration (<c>paths.*</c>) and <see cref="LoggerDirectory"/> are not used.
    /// </para>
    /// <para>
    /// This overload is not intended for general discovery through IntelliSense.
    /// </para>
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
    /// Converts the supplied host value into the label stored in each log record.
    /// </summary>
    /// <remarks>
    /// The label participates in the logger cache key, so two hosts with the same derived label share a cached logger
    /// for the same category or target file. Strings are used verbatim (including empty strings); the primitive numeric
    /// types are formatted through their <see cref="object.ToString"/> representation; a <see cref="Type"/> contributes
    /// its simple <see cref="Type.Name"/>; and every other object contributes its runtime type name, which means
    /// different instances of the same runtime type resolve to the same label.
    /// </remarks>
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
