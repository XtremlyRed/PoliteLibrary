using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Polite.Logger.Internals;

/// <summary>
/// Queues log records and appends them to daily, size-rotated log files inside a category-specific directory.
/// </summary>
/// <remarks>
/// <para>
/// The shared background pump in <see cref="LoggerHelper"/> periodically calls
/// <see cref="Write(ref byte[], ref char[], DateTime)"/> to drain this concurrent queue. During each drain the writer
/// selects an appropriate file, optionally asks the configured callback for a base file name, advances the numeric
/// rotation suffix when the size limit is reached, and retains a failed batch for a later retry.
/// </para>
/// <para>
/// Mutable file-selection and retry state is designed to be used by the single background writer loop rather than
/// modified concurrently by callers. Producers only enqueue records through <see cref="Notify"/>.
/// </para>
/// </remarks>
[DebuggerDisplay("{currentFileInfo?.FullName}")]
internal partial class LoggerWriter : ConcurrentQueue<LoggerItem>
{
    /// <summary>
    /// Stores the calendar date associated with the currently selected file; when the date changes, file selection runs
    /// again.
    /// </summary>
    private DateTime currentDataTimeDate = DateTime.Now.Date;

    /// <summary>
    /// Stores the most recent date on which expired category log files were scanned for retention cleanup.
    /// </summary>
    private DateTime lastRetentionCleanupDate = DateTime.MinValue;

    /// <summary>
    /// Stores the number of encoded bytes retained in <see cref="writeErrorContent"/> from a failed write that must be
    /// retried on the next drain.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private int hasWritenLength = 0;

    /// <summary>
    /// Stores the encoded bytes of the most recent failed batch until a later write attempt can persist them.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private byte[] writeErrorContent = [];

    /// <summary>
    /// Stores the optional callback that produces the base file name for each newly selected or rotated log file.
    /// </summary>
    /// <remarks>
    /// When the callback returns a name ending in <c>.log</c>, that extension is removed before the rotation index and
    /// <c>.log</c> are appended. When no callback is supplied, the current date formatted as <c>yyyy-MM-dd</c> is used as
    /// the base name.
    /// </remarks>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly Func<string> logFileNameGenerator = null!;

    /// <summary>
    /// Tracks the estimated size, in bytes, of the currently selected log file for size-based rotation.
    /// </summary>
    private long currentFileSize;

    /// <summary>
    /// Stores the directory in which the category's log files are written.
    /// </summary>
    private readonly string directoryName = default!;

    /// <summary>
    /// Stores the current numeric rotation suffix; a non-positive value triggers discovery from the directory contents.
    /// </summary>
    private int maxFileIndex = -1;

    /// <summary>
    /// Stores the file selected for the next append operation and is refreshed before reuse to detect external changes.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private FileInfo? currentFileInfo;

    /// <summary>
    /// Initializes a writer for the specified category directory and registers it with the shared writer pump.
    /// </summary>
    /// <remarks>
    /// Registration makes the background pump responsible for periodically draining this writer's queue. The category
    /// directory is not created here; it is created when a file is selected for the first time.
    /// </remarks>
    /// <param name="directoryName">The directory that contains this category's log files.</param>
    /// <param name="logFileNameGanerator">
    /// An optional callback that returns the base file name for a newly created log file; when
    /// <see langword="null"/>, the current date is used.
    /// </param>
    public LoggerWriter(string directoryName, Func<string>? logFileNameGanerator = null)
    {
        logFileNameGenerator = logFileNameGanerator!;

        this.directoryName = directoryName;

        lock (LoggerHelper.LoggerWrites)
        {
            LoggerHelper.LoggerWrites.Add(this);
        }
    }

    /// <summary>
    /// Captures a log record and enqueues it for processing by the background writer pump.
    /// </summary>
    /// <remarks>
    /// Records whose severity is lower than <see cref="LoggerHelper.MinLoggerLevel"/> are discarded before a pooled
    /// <see cref="LoggerItem"/> is acquired. Accepted records capture the current local time and managed-thread metadata;
    /// message formatting is deferred until the writer drains the queue. The host name, format string, and argument array
    /// are stored as supplied without validation.
    /// </remarks>
    /// <param name="hostName">The host label included in the serialized record.</param>
    /// <param name="format">The composite format string used when the record is serialized.</param>
    /// <param name="args">The arguments applied to the composite format string; may be empty.</param>
    /// <param name="loggerLevel">The severity compared with the configured minimum level.</param>
    internal void Notify(string hostName, string format, object[] args, LoggerLevel loggerLevel)
    {
        if (loggerLevel < LoggerHelper.MinLoggerLevel)
        {
            return;
        }

        LoggerItem loggerItem = LoggerHelper.loggerItemPool.TryDequeue(out LoggerItem? existItem) ? existItem : new LoggerItem();

        Thread currentThread = Thread.CurrentThread;

        loggerItem.hostName = hostName;
        loggerItem.format = format;
        loggerItem.args = args;
        loggerItem.loggerLevel = loggerLevel;
        loggerItem.currentDateTime = DateTime.Now;
        loggerItem.threadInfo.threadName = currentThread.Name!;
        loggerItem.threadInfo.threadId = currentThread.ManagedThreadId;

        Enqueue(loggerItem);
    }

    /// <summary>
    /// Selects or creates the category log file that should receive records for the supplied timestamp.
    /// </summary>
    /// <remarks>
    /// On first use, the directory is scanned to discover the highest rotation suffix already used for the current date.
    /// Later calls reuse the selected file until the date changes, the file disappears externally, or the tracked size
    /// reaches <see cref="LoggerHelper.MaxFileSize"/>. The directory is created if it does not yet exist.
    /// </remarks>
    /// <param name="fileInfo">Receives the file selected for the next append operation.</param>
    /// <param name="dateTime">The timestamp used to determine whether the current daily file remains eligible.</param>
    protected virtual void FileInitialize(out FileInfo fileInfo, DateTime dateTime)
    {
        while (true)
        {
            if (CanUseThisFile(dateTime))
            {
                fileInfo = currentFileInfo!;

                return;
            }

            currentFileSize = 0;

            CleanupExpiredFilesIfNeeded(dateTime);

            string fileName = FileNameGenerator();

            if (maxFileIndex <= 0)
            {
                DirectoryInfo directoryInfo = new(directoryName);

                if (directoryInfo.Exists == false)
                {
                    directoryInfo.Create();
                }

                FileBlock[] items = directoryInfo.EnumerateFiles().Select(i => new FileBlock(i)).ToArray();

                DateTime beginTime = new(dateTime.Year, dateTime.Month, dateTime.Day);

                maxFileIndex = items.Where(x => x.CreateTime == beginTime).OrderByDescending(x => x.Index).FirstOrDefault()?.Index ?? 1;

                maxFileIndex = maxFileIndex < 1 ? 1 : maxFileIndex;
            }

            currentFileInfo = fileInfo = new(Path.Combine(directoryName, $"{fileName}.{maxFileIndex}{LoggerHelper.LoggerFileExtension}"));

            if (currentFileInfo.Exists == false)
            {
                currentFileSize = 0;

                currentFileInfo.Directory?.Create();

                return;
            }

            if (currentFileInfo.Exists)
            {
                currentFileSize = currentFileInfo.Length;
            }

            if (currentFileSize >= LoggerHelper.MaxFileSize)
            {
                // Advance to the next rotation suffix because the existing file is already full.
                maxFileIndex++;
            }
        }
    }

    #region write

    /// <summary>
    /// Drains the queued records, serializes them as UTF-8 text lines, and appends the batch to the selected file.
    /// </summary>
    /// <param name="writeBuffer">
    /// The reusable byte buffer that receives the encoded batch; it is enlarged when the current capacity is
    /// insufficient.
    /// </param>
    /// <param name="charBuffer">
    /// The reusable character buffer passed to each queued item's formatter.
    /// </param>
    /// <param name="dateTime">The current pump time used to select a daily or rotated file.</param>
    /// <returns>
    /// <see langword="false"/> when both the queue and the pending retry buffer are empty; otherwise,
    /// <see langword="true"/> after a batch was processed.
    /// </returns>
    /// <remarks>
    /// Invalid records are skipped and recycled. If opening or writing the file fails, the encoded batch is copied into
    /// an internal retry buffer and retried by a later call instead of propagating the I/O exception. The return value
    /// therefore indicates that work was attempted, not that every byte was successfully persisted.
    /// </remarks>
    internal bool Write(ref byte[] writeBuffer, ref char[] charBuffer, DateTime dateTime)
    {
        if (IsEmpty && hasWritenLength == 0)
        {
            return false;
        }

        FileInitialize(out FileInfo? fileInfo, dateTime);

        int offset = 0;

        if (hasWritenLength > 0)
        {
            TryResizeArray(ref writeBuffer, hasWritenLength);

            Buffer.BlockCopy(writeErrorContent, 0, writeBuffer, 0, hasWritenLength);

            offset += hasWritenLength;

            hasWritenLength = 0;
        }

        while (TryDequeue(out LoggerItem? loggerItem))
        {
            if (loggerItem.IsValid == false)
            {
                continue;
            }

            loggerItem.ToCharArray(ref charBuffer, out int charLength);

            loggerItem.Reset();

            LoggerHelper.loggerItemPool.Enqueue(loggerItem);

            TryResizeArray(ref writeBuffer, offset + charLength * 8 + LoggerHelper.NewLineBytes.Length);

            int byteCount = Encoding.UTF8.GetBytes(charBuffer, 0, charLength, writeBuffer, offset);

            offset += byteCount;

            Buffer.BlockCopy(LoggerHelper.NewLineBytes, 0, writeBuffer, offset, LoggerHelper.NewLineBytes.Length);

            offset += LoggerHelper.NewLineBytes.Length;
        }

        try
        {
            int bufferSize = GetBufferSize(offset);

            using FileStream fileStream = new(fileInfo.FullName, FileMode.Append, FileAccess.Write, FileShare.Read | FileShare.Delete, bufferSize, FileOptions.SequentialScan);

            fileStream.Write(writeBuffer, 0, offset);

            currentFileSize += offset;
        }
        catch (DirectoryNotFoundException)
        {
            fileInfo.Directory?.Create();

            maxFileIndex = 1;

            currentFileSize = 0;

            TryResizeArray(ref writeErrorContent, offset);

            Buffer.BlockCopy(writeBuffer, 0, writeErrorContent, 0, hasWritenLength = offset);
        }
        catch (Exception)
        {
            TryResizeArray(ref writeErrorContent, offset);

            Buffer.BlockCopy(writeBuffer, 0, writeErrorContent, 0, hasWritenLength = offset);
        }

        return true;

        static void TryResizeArray(ref byte[] writeBuffer, int targetSize)
        {
            if (writeBuffer.Length > targetSize)
            {
                return;
            }

            int currentSize = writeBuffer.Length < 256 ? 256 : writeBuffer.Length;

            while (currentSize < targetSize)
            {
                currentSize *= 2;
            }

            Array.Resize(ref writeBuffer, currentSize);
        }

        static int GetBufferSize(int offset)
        {
            const int DEFAULT_SIZE = 4096;

            int size = DEFAULT_SIZE;

            while (size < offset)
            {
                size = size << 1;
            }

            return size;
        }
    }

    /// <summary>
    /// Determines whether the currently selected file can continue receiving records for the supplied timestamp.
    /// </summary>
    /// <param name="dateTime">The timestamp whose calendar date is compared with the selected file's date.</param>
    /// <returns>
    /// <see langword="true"/> when the current file can be reused; otherwise, <see langword="false"/> when a new file
    /// must be selected.
    /// </returns>
    /// <remarks>
    /// The current file becomes ineligible when no file has been selected yet, when the calendar date changes, or when
    /// the tracked size has reached <see cref="LoggerHelper.MaxFileSize"/>. If the file was deleted externally, the writer
    /// resets its size tracking and reuses the same path.
    /// </remarks>
    private bool CanUseThisFile(DateTime dateTime)
    {
        if (currentFileInfo is null)
        {
            return false;
        }

        if (currentDataTimeDate != dateTime.Date)
        {
            currentDataTimeDate = dateTime.Date;

            maxFileIndex = 1;

            return false;
        }

        currentFileInfo.Refresh();

        if (currentFileInfo.Exists == false)
        {
            currentFileSize = 0;

            return true;
        }

        if (currentFileSize >= LoggerHelper.MaxFileSize)
        {
            maxFileIndex++;
            // Rotate to the next file once the current file has reached its configured size limit.
            return false;
        }

        return true;
    }

    /// <summary>
    /// Produces the base file name used when composing a new daily or rotated log-file path.
    /// </summary>
    /// <returns>
    /// The callback result with a trailing <c>.log</c> extension removed, or the current date formatted as
    /// <c>yyyy-MM-dd</c> when no callback is configured.
    /// </returns>
    /// <remarks>
    /// Removing a trailing extension ensures the caller can supply either a bare base name or a complete file name
    /// without producing duplicated <c>.log</c> segments after the rotation index is appended.
    /// </remarks>
    private string FileNameGenerator()
    {
        if (logFileNameGenerator is not null)
        {
            string fileName = logFileNameGenerator();

            return fileName.EndsWith(LoggerHelper.LoggerFileExtension, StringComparison.OrdinalIgnoreCase) ? Path.GetFileNameWithoutExtension(fileName) : fileName;
        }

        return $"{DateTime.Now:yyyy-MM-dd}";
    }

    #endregion

    /// <summary>
    /// Runs retention cleanup for this category directory at most once per calendar date when retention is enabled.
    /// </summary>
    /// <param name="dateTime">The timestamp used to decide whether cleanup is due and to calculate the cutoff date.</param>
    /// <remarks>
    /// Retention is disabled when <see cref="LoggerHelper.RecordDay"/> is zero or negative. The last cleanup date is
    /// updated even when no files are removed.
    /// </remarks>
    private void CleanupExpiredFilesIfNeeded(DateTime dateTime)
    {
        int retentionDays = LoggerHelper.RecordDay;

        if (retentionDays <= 0 || lastRetentionCleanupDate == dateTime.Date)
        {
            return;
        }

        CleanupExpiredLogFiles(directoryName, dateTime, retentionDays);

        lastRetentionCleanupDate = dateTime.Date;
    }

    /// <summary>
    /// Deletes rotated log files in the specified directory whose last write time is older than the retention period.
    /// </summary>
    /// <param name="directoryPath">The directory that contains rotated log files.</param>
    /// <param name="dateTime">The reference date used to calculate the retention cutoff.</param>
    /// <param name="retentionDays">The number of days for which log files are retained; zero or negative disables cleanup.</param>
    /// <remarks>
    /// Only files whose names match the writer's rotation naming pattern are considered, so unrelated files in the same
    /// directory are left untouched. The cutoff is computed in UTC to compare directly with
    /// <see cref="FileSystemInfo.LastWriteTimeUtc"/>.
    /// </remarks>
    internal static void CleanupExpiredLogFiles(string directoryPath, DateTime dateTime, int retentionDays)
    {
        if (retentionDays <= 0)
        {
            return;
        }

        DirectoryInfo directoryInfo = new(directoryPath);
        if (!directoryInfo.Exists)
        {
            return;
        }

        long cutoffTicks = dateTime.Date.ToUniversalTime().Ticks - retentionDays * TimeSpan.TicksPerDay;
        DateTime cutoffUtc = new(Math.Max(0, cutoffTicks), DateTimeKind.Utc);

        foreach (FileInfo fileInfo in directoryInfo.EnumerateFiles("*", SearchOption.TopDirectoryOnly))
        {
            if (!HasLoggerRotationSuffix(fileInfo.Name))
            {
                continue;
            }

            if (fileInfo.LastWriteTimeUtc < cutoffUtc)
            {
                fileInfo.Delete();
            }
        }
    }

    /// <summary>
    /// Determines whether a file name ends with a positive numeric rotation suffix followed by the log extension.
    /// </summary>
    /// <param name="fileName">The file name to inspect.</param>
    /// <returns><see langword="true"/> when the name matches the rotated log pattern; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// The expected shape is <c>&lt;base&gt;.&lt;index&gt;.log</c>, where the index is a positive integer parsed using
    /// invariant culture digits only. The extension comparison is case-insensitive.
    /// </remarks>
    private static bool HasLoggerRotationSuffix(string fileName)
    {
        int extensionStart = fileName.Length - LoggerHelper.LoggerFileExtension.Length;
        if (extensionStart <= 1 || string.Compare(fileName, extensionStart, LoggerHelper.LoggerFileExtension, 0, LoggerHelper.LoggerFileExtension.Length, StringComparison.OrdinalIgnoreCase) != 0)
        {
            return false;
        }

        int indexSeparator = fileName.LastIndexOf('.', extensionStart - 1);
        return indexSeparator > 0 && int.TryParse(fileName.Substring(indexSeparator + 1, extensionStart - indexSeparator - 1), NumberStyles.None, CultureInfo.InvariantCulture, out int fileIndex) && fileIndex > 0;
    }

    /// <summary>
    /// Represents an existing file in a category directory together with the date and rotation index parsed from its
    /// name.
    /// </summary>
    private class FileBlock
    {
        /// <summary>
        /// Stores the inspected file.
        /// </summary>
        public readonly FileInfo FileInfo;

        /// <summary>
        /// Initializes a block by parsing the expected <c>date.index.extension</c> file naming pattern when present.
        /// </summary>
        /// <param name="fileInfo">The existing file metadata to inspect.</param>
        /// <remarks>
        /// Files whose names do not contain exactly three dot-separated segments keep the default values of
        /// <see cref="CreateTime"/> and <see cref="Index"/>, so they do not match the date-based lookup used to discover
        /// the next rotation suffix.
        /// </remarks>
        public FileBlock(FileInfo fileInfo)
        {
            FileInfo = fileInfo;
            string[] Splits = FileInfo.Name.Split('.');

            if (Splits.Length != 3)
            {
                return;
            }

            CreateTime = DateTime.TryParse(Splits[0], out DateTime dd) ? dd : DateTime.MaxValue;

            CreateTime = new DateTime(CreateTime.Year, CreateTime.Month, CreateTime.Day);

            Index = int.TryParse(Splits[1], out int index) ? index : -1;
        }

        /// <summary>
        /// Stores the calendar date encoded in the file name, or <see cref="DateTime.MaxValue"/> when the date segment
        /// could not be parsed.
        /// </summary>
        public DateTime CreateTime;

        /// <summary>
        /// Stores the parsed rotation index, or a negative value when the index segment is invalid.
        /// </summary>
        public int Index;
    }
}

/// <summary>
/// Specializes <see cref="LoggerWriter"/> to append every record to a single caller-specified file without daily or
/// size-based rotation.
/// </summary>
/// <remarks>
/// This writer is used when a logger targets an explicit file path. It still participates in the shared background
/// pump and queueing behavior inherited from <see cref="LoggerWriter"/>.
/// </remarks>
[DebuggerDisplay("{targetFileInfo?.FullName}")]
internal class TargetFileLoggerWriter : LoggerWriter
{
    /// <summary>
    /// Stores the fixed file that receives every record queued by this writer.
    /// </summary>
    private readonly FileInfo targetFileInfo;

    /// <summary>
    /// Initializes a writer bound to a specific file and ensures the target directory exists.
    /// </summary>
    /// <param name="fileInfo">The target file to which queued messages are appended.</param>
    public TargetFileLoggerWriter(FileInfo fileInfo)
        : base(null!, null)
    {
        (targetFileInfo = fileInfo).Directory?.Create();
    }

    /// <summary>
    /// Supplies the configured target file without applying daily naming or size-based rotation.
    /// </summary>
    /// <param name="fileInfo">Receives the fixed target file.</param>
    /// <param name="dateTime">Ignored because this writer always targets the same file.</param>
    protected override void FileInitialize(out FileInfo fileInfo, DateTime dateTime)
    {
        fileInfo = targetFileInfo!;
    }
}
