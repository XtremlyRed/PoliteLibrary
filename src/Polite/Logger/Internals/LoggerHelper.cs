using System.Collections.Concurrent;
using System.Text;

namespace Polite.Logger.Internals;

/// <summary>
/// Owns process-wide logging configuration, shared caches, reusable conversion buffers, and the background writer
/// pump used by the logger implementation.
/// </summary>
/// <remarks>
/// <para>
/// Static initialization loads thresholds and rotation settings from the logger configuration file and queues the
/// long-running writer loop on the thread pool. All <see cref="Logger"/> instances share this state, allowing their
/// records to flow through one centralized output pipeline.
/// </para>
/// <para>
/// The reusable <see cref="writeBuffer"/> and <see cref="charBuffer"/> arrays are owned by the single writer pump and are
/// passed by reference to each writer so large batches can be serialized without allocating new buffers per call.
/// </para>
/// </remarks>
internal static class LoggerHelper
{
    /// <summary>
    /// Stores the reusable byte buffer that receives UTF-8 encoded record data before it is written to disk.
    /// </summary>
    private static byte[] writeBuffer = new byte[2 * 1024];

    /// <summary>
    /// Stores the reusable character buffer used to build the textual representation of queued records.
    /// </summary>
    private static char[] charBuffer = new char[2 * 1024];

    /// <summary>
    /// Defines the file extension used for every generated log file.
    /// </summary>
    internal const string LoggerFileExtension = ".log";

    /// <summary>
    /// Stores the configuration loaded from <c>configs/logger.json</c>, including thresholds, rotation size, and category
    /// output paths.
    /// </summary>
    internal static readonly IConfiguration LoggerConfiguration = ConfigurationFactory.GetConfiguration(Path.Combine("configs", "logger.json"));

    /// <summary>
    /// Stores the pool of reset <see cref="LoggerItem"/> instances that writers can reuse instead of allocating new
    /// records.
    /// </summary>
    internal static readonly ConcurrentQueue<LoggerItem> loggerItemPool = new();

    /// <summary>
    /// Maps category names to their shared <see cref="LoggerWriter"/> instances so each category reuses the same output
    /// directory and file-naming policy.
    /// </summary>
    internal static readonly Dictionary<string, LoggerWriter> LoggerWriterMaps = [];

    /// <summary>
    /// Maps the logger identities created by <see cref="LoggerFactory"/> to their cached <see cref="Logger"/> instances.
    /// </summary>
    internal static readonly Dictionary<string, Logger> LoggerMaps = [];

    /// <summary>
    /// Stores the UTF-8 encoded platform newline that separates serialized log records in output files.
    /// </summary>
    internal static readonly byte[] NewLineBytes = Encoding.UTF8.GetBytes(Environment.NewLine);

    /// <summary>
    /// Stores the registered writers that the background pump polls to flush queued records to disk.
    /// </summary>
    internal static readonly List<LoggerWriter> LoggerWrites = [];

    /// <summary>
    /// Stores the maximum log-file size in bytes before a writer rotates to a new file index.
    /// </summary>
    internal static readonly long MaxFileSize;

    /// <summary>
    /// Stores the number of days for which category log files are retained; non-positive values disable retention
    /// cleanup.
    /// </summary>
    internal static readonly int RecordDay;

    /// <summary>
    /// Stores the lowest severity accepted by writers; records with a lower severity are filtered out.
    /// </summary>
    internal static readonly LoggerLevel MinLoggerLevel;

    /// <summary>
    /// Loads the process-wide logging settings and starts the background writer pump.
    /// </summary>
    /// <remarks>
    /// The configured <c>max_file_size</c> value is expressed in megabytes, coerced to at least 0.5 MB, and converted to
    /// bytes. Missing settings fall back to a 2 MB file limit, <see cref="LoggerLevel.Info"/> as the minimum level, and
    /// disabled retention cleanup.
    /// </remarks>
    static LoggerHelper()
    {
        MaxFileSize = (long)(LoggerConfiguration.Read("max_file_size", 2d).CoerceAtLeast(0.5) * 1024d * 1024d);
        MinLoggerLevel = LoggerConfiguration.Read("min_logger_level", LoggerLevel.Info);
        RecordDay = LoggerConfiguration.Read("record_day", -1);

        ThreadPool.QueueUserWorkItem(static async (u) => await LoopWriteAsync());
    }

    /// <summary>
    /// Runs the continuous background loop that polls every registered writer and flushes its queued records to disk.
    /// </summary>
    /// <remarks>
    /// The loop starts with a short delay while records are actively being written and backs off to a longer interval
    /// after a sustained idle period. Each writer is invoked inside an exception boundary so a failure in one writer
    /// does not prevent the remaining writers from being serviced.
    /// </remarks>
    /// <returns>A task that represents the lifetime of the writer polling loop; the task never completes normally.</returns>
    private static async Task LoopWriteAsync()
    {
        int counter = 0;

        const int record_Delay = 100;

        int waitInterval = record_Delay;

        for (; ; )
        {
            await Task.Delay(waitInterval).ConfigureAwait(false);

            DateTime dateTime = DateTime.Now;

            bool hasWriten = false;

            List<LoggerWriter> writers = LoggerWrites;

            for (int i = writers.Count - 1; i >= 0; i--)
            {
                try
                {
                    hasWriten |= writers[i].Write(ref writeBuffer, ref charBuffer, dateTime);
                }
                catch
                {
                    // Isolate writer-specific failures so one broken writer cannot stop the shared pump.
                }
            }

            if (hasWriten)
            {
                waitInterval = record_Delay;
                counter = 0;
                continue;
            }

            counter += record_Delay;

            if (counter > 10_000)
            {
                waitInterval = 3_000;
                counter = 0;
            }
        }
    }
}
