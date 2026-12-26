using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Polite.Tests.Logger;

/// <summary>
/// Provides isolated log directories, deterministic logger configuration, and polling helpers for the logger tests.
/// </summary>
internal sealed class LoggerTestScope
{
    /// <summary>
    /// Gets the category name whose output directory is supplied through the logger configuration file.
    /// </summary>
    public const string ConfiguredCategory = "LoggerConfiguredCategory";

    /// <summary>
    /// Gets a dotted category name whose output directory is supplied through the logger configuration file.
    /// </summary>
    public const string ConfiguredDottedCategory = "Logger.Dotted.Category";

    private static readonly object Sync = new();

    private static bool initialized;

    private readonly List<string> directories = [];

    public LoggerTestScope()
    {
        EnsureInitialized();
    }

    /// <summary>
    /// Gets the absolute directory configured for <see cref="ConfiguredCategory"/>.
    /// </summary>
    public static string ConfiguredDirectory { get; private set; } = null!;

    /// <summary>
    /// Gets the absolute directory configured for <see cref="ConfiguredDottedCategory"/>.
    /// </summary>
    public static string ConfiguredDottedDirectory { get; private set; } = null!;

    /// <summary>
    /// Gets the configured minimum severity expected from the test configuration file.
    /// </summary>
    public static LoggerLevel ExpectedMinimumLevel => LoggerLevel.Info;

    /// <summary>
    /// Gets the configured maximum log-file size in bytes expected from the test configuration file.
    /// </summary>
    public static long ExpectedMaxFileSize => (long)(0.5d * 1024d * 1024d);

    /// <summary>
    /// Gets the configured retention period in days expected from the test configuration file.
    /// </summary>
    public static int ExpectedRecordDay => 2;

    /// <summary>
    /// Writes a deterministic <c>configs/logger.json</c> once per test process before the logger statics load.
    /// </summary>
    private static void EnsureInitialized()
    {
        lock (Sync)
        {
            if (initialized)
            {
                return;
            }

            string configuredDirectory = Path.Combine(Path.GetTempPath(), "Polite.Tests", "Logger", "Configured", Guid.NewGuid().ToString("N"));
            string configuredDottedDirectory = Path.Combine(Path.GetTempPath(), "Polite.Tests", "Logger", "ConfiguredDotted", Guid.NewGuid().ToString("N"));

            string configDirectory = Path.Combine(Environment.CurrentDirectory, "configs");
            Directory.CreateDirectory(configDirectory);

            JsonObject configuration = new()
            {
                ["max_file_size"] = 0.5d,
                ["min_logger_level"] = "Info",
                ["record_day"] = ExpectedRecordDay,
                ["paths"] = new JsonObject
                {
                    [ConfiguredCategory] = configuredDirectory,
                    [GetConfiguredPathCategory(ConfiguredDottedCategory)] = configuredDottedDirectory,
                },
            };

            File.WriteAllText(Path.Combine(configDirectory, "logger.json"), configuration.ToJsonString(new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            ConfiguredDirectory = configuredDirectory;
            ConfiguredDottedDirectory = configuredDottedDirectory;
            initialized = true;
        }
    }

    /// <summary>
    /// Creates a unique category name and tracks its fallback output directory for cleanup.
    /// </summary>
    /// <param name="testName">A short test-specific label embedded in the category name.</param>
    /// <returns>The unique category name.</returns>
    public string CreateCategory(string testName)
    {
        string category = $"LoggerTest_{testName}_{Guid.NewGuid():N}";

        TrackDirectory(GetFallbackDirectory(category));

        return category;
    }

    /// <summary>
    /// Converts a category name into the path segment used by the configuration key.
    /// </summary>
    /// <param name="category">The category name.</param>
    /// <returns>The category with dots replaced by underscores.</returns>
    public static string GetConfiguredPathCategory(string category)
    {
        return category.Replace(".", "_");
    }

    /// <summary>
    /// Builds the configuration key that stores a category's output directory.
    /// </summary>
    /// <param name="category">The category name.</param>
    /// <returns>The dot-separated configuration key.</returns>
    public static string GetConfiguredPathKey(string category)
    {
        return $"paths.{GetConfiguredPathCategory(category)}";
    }

    /// <summary>
    /// Resolves the fallback category log directory used when the category has no configured path and
    /// <see cref="LoggerFactory.LoggerDirectory"/> has its default value.
    /// </summary>
    /// <param name="category">The category name.</param>
    /// <returns>The absolute fallback directory.</returns>
    public static string GetFallbackDirectory(string category)
    {
        return Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "..", "logs", category));
    }

    /// <summary>
    /// Creates a unique temporary directory and tracks it for cleanup.
    /// </summary>
    /// <param name="name">A short label used in the directory path.</param>
    /// <returns>The absolute path of the created directory.</returns>
    public string CreateTempDirectory(string name)
    {
        string directory = Path.Combine(Path.GetTempPath(), "Polite.Tests", "Logger", name, Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(directory);

        TrackDirectory(directory);

        return directory;
    }

    /// <summary>
    /// Registers a directory so it is deleted during cleanup.
    /// </summary>
    /// <param name="directory">The directory to track.</param>
    public void TrackDirectory(string directory)
    {
        if (!directories.Contains(directory))
        {
            directories.Add(directory);
        }
    }

    /// <summary>
    /// Deletes every tracked directory, ignoring transient sharing violations.
    /// </summary>
    public void Cleanup()
    {
        foreach (string directory in directories)
        {
            TryDeleteDirectory(directory);
        }

        directories.Clear();
    }

    /// <summary>
    /// Waits until a condition becomes <see langword="true"/> or the timeout elapses.
    /// </summary>
    /// <param name="condition">The condition to poll.</param>
    /// <param name="timeoutMilliseconds">The maximum time to wait in milliseconds.</param>
    /// <returns><see langword="true"/> when the condition was met; otherwise, <see langword="false"/>.</returns>
    public static bool WaitUntil(Func<bool> condition, int timeoutMilliseconds = 10_000)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();

        while (stopwatch.ElapsedMilliseconds < timeoutMilliseconds)
        {
            try
            {
                if (condition())
                {
                    return true;
                }
            }
            catch (IOException)
            {
                // The writer may briefly hold the file; retry on the next poll.
            }

            Thread.Sleep(25);
        }

        try
        {
            return condition();
        }
        catch (IOException)
        {
            return false;
        }
    }

    /// <summary>
    /// Reads all lines from every log file in a directory, ordered by file name.
    /// </summary>
    /// <param name="directory">The directory that contains the log files.</param>
    /// <returns>The combined lines, or an empty array when the directory or files are unavailable.</returns>
    public static string[] ReadLogLines(string directory)
    {
        if (!Directory.Exists(directory))
        {
            return [];
        }

        List<string> lines = [];

        foreach (string file in Directory.EnumerateFiles(directory, "*.log").OrderBy(static path => path, StringComparer.OrdinalIgnoreCase))
        {
            lines.AddRange(ReadLines(file));
        }

        return [.. lines];
    }

    /// <summary>
    /// Reads all lines from a file while tolerating a concurrent writer.
    /// </summary>
    /// <param name="path">The file path to read.</param>
    /// <returns>The lines in the file, or an empty array when the file cannot be read.</returns>
    public static string[] ReadLines(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllLines(path, Encoding.UTF8) : [];
        }
        catch (IOException)
        {
            return [];
        }
    }

    /// <summary>
    /// Waits until the combined log lines in a directory satisfy a predicate.
    /// </summary>
    /// <param name="directory">The directory that contains the log files.</param>
    /// <param name="predicate">The condition applied to the combined lines.</param>
    /// <param name="timeoutMilliseconds">The maximum time to wait in milliseconds.</param>
    /// <returns><see langword="true"/> when the predicate was satisfied; otherwise, <see langword="false"/>.</returns>
    public static bool WaitForLines(string directory, Func<string[], bool> predicate, int timeoutMilliseconds = 10_000)
    {
        return WaitUntil(() => predicate(ReadLogLines(directory)), timeoutMilliseconds);
    }

    /// <summary>
    /// Waits until the file content satisfies a predicate.
    /// </summary>
    /// <param name="path">The file path to read.</param>
    /// <param name="predicate">The condition applied to the file text.</param>
    /// <param name="timeoutMilliseconds">The maximum time to wait in milliseconds.</param>
    /// <returns><see langword="true"/> when the predicate was satisfied; otherwise, <see langword="false"/>.</returns>
    public static bool WaitForFile(string path, Func<string, bool> predicate, int timeoutMilliseconds = 10_000)
    {
        return WaitUntil(
            () =>
            {
                if (!File.Exists(path))
                {
                    return false;
                }

                string text = File.ReadAllText(path, Encoding.UTF8);

                return predicate(text);
            },
            timeoutMilliseconds);
    }

    /// <summary>
    /// Splits a serialized log line into its comma-separated leading fields and message text.
    /// </summary>
    /// <param name="line">The serialized record line.</param>
    /// <returns>The timestamp, severity, thread, host, and message components.</returns>
    public static LogLine ParseLine(string line)
    {
        string[] parts = line.Split(',', 5);

        if (parts.Length != 5)
        {
            throw new FormatException($"Unexpected log line shape: '{line}'.");
        }

        return new LogLine(parts[0], parts[1], parts[2], parts[3], parts[4]);
    }

    /// <summary>
    /// Represents the parsed fields of a serialized log record.
    /// </summary>
    /// <param name="Timestamp">The formatted <c>HH:mm:ss.fff</c> timestamp.</param>
    /// <param name="Level">The five-character severity label.</param>
    /// <param name="Thread">The thread name or identifier column.</param>
    /// <param name="Host">The host label column.</param>
    /// <param name="Message">The formatted message text.</param>
    internal readonly record struct LogLine(string Timestamp, string Level, string Thread, string Host, string Message);

    private static void TryDeleteDirectory(string directory)
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, recursive: true);
                }

                return;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(50);
            }
        }
    }
}
