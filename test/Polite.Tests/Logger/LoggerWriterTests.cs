using System.Collections;
using System.Globalization;
using System.Text;

namespace Polite.Tests.Logger;

/// <summary>
/// Verifies queueing, serialization, buffering, retry, and rotation behavior of the internal <c>LoggerWriter</c>.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class LoggerWriterTests
{
    private LoggerTestScope scope = null!;

    [TestInitialize]
    public void Initialize()
    {
        scope = new LoggerTestScope();
    }

    [TestCleanup]
    public void Cleanup()
    {
        scope.Cleanup();
    }

    [TestMethod]
    public void ConstructorInitializesFieldsWithoutCreatingDirectory()
    {
        string directory = Path.Combine(scope.CreateTempDirectory(nameof(ConstructorInitializesFieldsWithoutCreatingDirectory)), "not-created");

        object writer = CreateDetachedWriter(directory, null);

        Assert.IsFalse(Directory.Exists(directory));
        Assert.AreEqual(directory, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "directoryName"));
        Assert.IsNull(LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileInfo"));
        Assert.AreEqual(-1, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex"));
        Assert.AreEqual(0L, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));
        Assert.AreEqual(0, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "hasWritenLength"));
        Assert.AreEqual(DateTime.MinValue, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "lastRetentionCleanupDate"));
        Assert.AreEqual(DateTime.Now.Date, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentDataTimeDate"));
        Assert.AreEqual(0, ((byte[])LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "writeErrorContent")!).Length);
        Assert.AreEqual(0, GetQueueCount(writer));
    }

    [TestMethod]
    public void NotifySkipsLevelsBelowConfiguredMinimum()
    {
        object writer = CreateDetachedWriter(scope.CreateTempDirectory(nameof(NotifySkipsLevelsBelowConfiguredMinimum)), null);

        Notify(writer, "host", "trace", [], LoggerLevel.Trace);
        Notify(writer, "host", "debug", [], LoggerLevel.Debug);

        Assert.AreEqual(0, GetQueueCount(writer));

        Notify(writer, "host", "info", [], LoggerLevel.Info);
        Notify(writer, "host", "warn", [], LoggerLevel.Warn);
        Notify(writer, "host", "error", [], LoggerLevel.Error);
        Notify(writer, "host", "fatal", [], LoggerLevel.Fatal);

        Assert.AreEqual(4, GetQueueCount(writer));
    }

    [TestMethod]
    public void NotifyCapturesRecordMetadataAndCallingThread()
    {
        object writer = CreateDetachedWriter(scope.CreateTempDirectory(nameof(NotifyCapturesRecordMetadataAndCallingThread)), null);
        DateTime before = DateTime.Now;

        Notify(writer, "MyHost", "Value {0}", [42], LoggerLevel.Warn);

        DateTime after = DateTime.Now;
        object item = ((IEnumerable)writer).Cast<object>().Single();

        Assert.AreEqual("MyHost", LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "hostName"));
        Assert.AreEqual("Value {0}", LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "format"));
        Assert.AreEqual(1, ((object[])LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "args")!).Length);
        Assert.AreEqual(LoggerLevel.Warn, LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "loggerLevel"));

        DateTime timestamp = (DateTime)LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "currentDateTime")!;
        Assert.IsTrue(timestamp >= before && timestamp <= after, $"Timestamp {timestamp:O} should be captured between {before:O} and {after:O}.");

        object threadInfo = LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "threadInfo")!;
        Assert.AreEqual(Environment.CurrentManagedThreadId, LoggerReflection.GetFieldValue(threadInfo, LoggerReflection.ThreadInfoType, "threadId"));
        Assert.AreEqual(Thread.CurrentThread.Name, LoggerReflection.GetFieldValue(threadInfo, LoggerReflection.ThreadInfoType, "threadName"));
    }

    [TestMethod]
    public void WriteReturnsFalseWhenNothingIsPending()
    {
        string directory = scope.CreateTempDirectory(nameof(WriteReturnsFalseWhenNothingIsPending));
        object writer = CreateDetachedWriter(directory, () => "empty");
        byte[] writeBuffer = new byte[256];
        char[] charBuffer = new char[256];

        bool result = Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now);

        Assert.IsFalse(result);
        Assert.IsFalse(File.Exists(Path.Combine(directory, "empty.1.log")));
        Assert.IsNull(LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileInfo"));
    }

    [TestMethod]
    public void WritePersistsQueuedItemsAsUtf8LinesWithNewLineAndCreatesDirectory()
    {
        string directory = Path.Combine(scope.CreateTempDirectory(nameof(WritePersistsQueuedItemsAsUtf8LinesWithNewLineAndCreatesDirectory)), "nested", "logs");
        object writer = CreateDetachedWriter(directory, () => "custom");
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];

        Notify(writer, "Host", "Hello {0}", ["World"], LoggerLevel.Info);

        bool result = Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now);

        Assert.IsTrue(result);
        Assert.IsTrue(Directory.Exists(directory));
        Assert.AreEqual(0, GetQueueCount(writer));

        string path = Path.Combine(directory, "custom.1.log");
        Assert.IsTrue(File.Exists(path));

        string text = File.ReadAllText(path, Encoding.UTF8);
        Assert.IsTrue(text.EndsWith(Environment.NewLine, StringComparison.Ordinal));

        string[] lines = LoggerTestScope.ReadLines(path);
        Assert.AreEqual(1, lines.Length);

        LoggerTestScope.LogLine line = LoggerTestScope.ParseLine(lines[0]);
        AssertTimestampIsNearNow(line.Timestamp);
        Assert.AreEqual(" Info", line.Level);
        Assert.AreEqual(ExpectedThreadColumn(), line.Thread);
        Assert.AreEqual("Host", line.Host);
        Assert.AreEqual("Hello World", line.Message);

        Assert.AreEqual(1, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex"));
        Assert.AreEqual(new FileInfo(path).Length, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));
        Assert.AreEqual(path, ((FileInfo)LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileInfo")!).FullName);
    }

    [TestMethod]
    public void WritePersistsMultipleItemsInSubmissionOrderAndThenReturnsFalse()
    {
        string directory = scope.CreateTempDirectory(nameof(WritePersistsMultipleItemsInSubmissionOrderAndThenReturnsFalse));
        object writer = CreateDetachedWriter(directory, () => "ordered");
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];

        Notify(writer, "Host", "first {0}", [1], LoggerLevel.Info);
        Notify(writer, "Host", "second {0}", [2], LoggerLevel.Warn);
        Notify(writer, "Host", "third {0}", [3], LoggerLevel.Error);

        Assert.IsTrue(Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));

        string path = Path.Combine(directory, "ordered.1.log");
        string[] lines = LoggerTestScope.ReadLines(path);
        Assert.AreEqual(3, lines.Length);
        Assert.AreEqual("first 1", LoggerTestScope.ParseLine(lines[0]).Message);
        Assert.AreEqual("second 2", LoggerTestScope.ParseLine(lines[1]).Message);
        Assert.AreEqual("third 3", LoggerTestScope.ParseLine(lines[2]).Message);
        Assert.AreEqual(" Info", LoggerTestScope.ParseLine(lines[0]).Level);
        Assert.AreEqual(" Warn", LoggerTestScope.ParseLine(lines[1]).Level);
        Assert.AreEqual("Error", LoggerTestScope.ParseLine(lines[2]).Level);
        Assert.AreEqual(new FileInfo(path).Length, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));

        long lengthBefore = new FileInfo(path).Length;

        Assert.IsFalse(Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));
        Assert.AreEqual(lengthBefore, new FileInfo(path).Length);
    }

    [TestMethod]
    public void WriteResetsAndRecyclesProcessedItemsIntoSharedPool()
    {
        string directory = scope.CreateTempDirectory(nameof(WriteResetsAndRecyclesProcessedItemsIntoSharedPool));
        object writer = CreateDetachedWriter(directory, () => "recycle");
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];

        Notify(writer, "Host", "payload {0}", [7], LoggerLevel.Error);
        object item = ((IEnumerable)writer).Cast<object>().Single();

        Assert.IsTrue(Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));

        Assert.IsNull(LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "hostName"));
        Assert.IsNull(LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "format"));
        Assert.IsNull(LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "args"));
        Assert.AreEqual(LoggerLevel.Info, LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "loggerLevel"));
        Assert.AreEqual(DateTime.MinValue, LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "currentDateTime"));

        object threadInfo = LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "threadInfo")!;
        Assert.AreEqual(0, LoggerReflection.GetFieldValue(threadInfo, LoggerReflection.ThreadInfoType, "threadId"));
        Assert.IsNull(LoggerReflection.GetFieldValue(threadInfo, LoggerReflection.ThreadInfoType, "threadName"));

        IEnumerable<object> pool = ((IEnumerable)LoggerReflection.GetFieldValue(null, LoggerReflection.LoggerHelperType, "loggerItemPool", isStatic: true)!).Cast<object>();
        Assert.IsTrue(pool.Contains(item));
    }

    [TestMethod]
    public void WriteSkipsInvalidQueuedItems()
    {
        string directory = scope.CreateTempDirectory(nameof(WriteSkipsInvalidQueuedItems));
        object writer = CreateDetachedWriter(directory, () => "invalid");
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];

        Notify(writer, "host", null!, [], LoggerLevel.Info);
        Notify(writer, "host", "valid", [], LoggerLevel.Info);

        Assert.AreEqual(2, GetQueueCount(writer));
        Assert.IsTrue(Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));
        Assert.AreEqual(0, GetQueueCount(writer));

        string[] lines = LoggerTestScope.ReadLines(Path.Combine(directory, "invalid.1.log"));
        Assert.AreEqual(1, lines.Length);
        Assert.AreEqual("valid", LoggerTestScope.ParseLine(lines[0]).Message);
    }

    [TestMethod]
    public void WriteWithOnlyInvalidItemsCreatesEmptyFileAndReturnsTrue()
    {
        string directory = scope.CreateTempDirectory(nameof(WriteWithOnlyInvalidItemsCreatesEmptyFileAndReturnsTrue));
        object writer = CreateDetachedWriter(directory, () => "onlyinvalid");
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];

        Notify(writer, "host", null!, [], LoggerLevel.Info);

        Assert.IsTrue(Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));

        string path = Path.Combine(directory, "onlyinvalid.1.log");
        Assert.IsTrue(File.Exists(path));
        Assert.AreEqual(0L, new FileInfo(path).Length);
        Assert.AreEqual(0L, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));
    }

    [TestMethod]
    public void WriteResizesUndersizedBuffersAndReusesGrownBuffers()
    {
        string directory = scope.CreateTempDirectory(nameof(WriteResizesUndersizedBuffersAndReusesGrownBuffers));
        object writer = CreateDetachedWriter(directory, () => "buffers");
        byte[] writeBuffer = new byte[1];
        char[] charBuffer = new char[1];

        Notify(writer, "Host", new string('A', 300), [], LoggerLevel.Info);

        Assert.IsTrue(Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));

        string path = Path.Combine(directory, "buffers.1.log");
        string[] lines = LoggerTestScope.ReadLines(path);
        Assert.AreEqual(1, lines.Length);
        Assert.AreEqual(ExpectedThreadColumn(), LoggerTestScope.ParseLine(lines[0]).Thread);
        Assert.AreEqual(300, LoggerTestScope.ParseLine(lines[0]).Message.Length);
        Assert.IsTrue(charBuffer.Length >= lines[0].Length);
        Assert.IsTrue(writeBuffer.Length >= new FileInfo(path).Length);

        byte[] grownWriteBuffer = writeBuffer;
        char[] grownCharBuffer = charBuffer;

        Notify(writer, "Host", "short", [], LoggerLevel.Info);

        Assert.IsTrue(Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));
        Assert.AreSame(grownWriteBuffer, writeBuffer);
        Assert.AreSame(grownCharBuffer, charBuffer);
    }

    [TestMethod]
    public void WriteCountsUtf8BytesRatherThanCharactersForTrackedSize()
    {
        string directory = scope.CreateTempDirectory(nameof(WriteCountsUtf8BytesRatherThanCharactersForTrackedSize));
        object writer = CreateDetachedWriter(directory, () => "unicode");
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];
        string message = "日志✓内容";

        Notify(writer, "主机", "{0}", [message], LoggerLevel.Warn);

        Assert.IsTrue(Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));

        string path = Path.Combine(directory, "unicode.1.log");
        string[] lines = LoggerTestScope.ReadLines(path);
        Assert.AreEqual(1, lines.Length);

        LoggerTestScope.LogLine line = LoggerTestScope.ParseLine(lines[0]);
        Assert.AreEqual("主机", line.Host);
        Assert.AreEqual(message, line.Message);
        Assert.AreEqual(new FileInfo(path).Length, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));
        Assert.IsTrue(new FileInfo(path).Length > Encoding.UTF8.GetByteCount(lines[0]));
    }

    [TestMethod]
    public void WriteRotatesToNextIndexWhenTrackedSizeReachesLimit()
    {
        string directory = scope.CreateTempDirectory(nameof(WriteRotatesToNextIndexWhenTrackedSizeReachesLimit));
        object writer = CreateDetachedWriter(directory, () => "rot");
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];

        Notify(writer, "Host", "{0}", [new string('a', 600_000)], LoggerLevel.Info);

        Assert.IsTrue(Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));

        string firstPath = Path.Combine(directory, "rot.1.log");
        Assert.IsTrue(File.Exists(firstPath));
        Assert.IsTrue(new FileInfo(firstPath).Length > LoggerTestScope.ExpectedMaxFileSize);
        Assert.AreEqual(1, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex"));
        Assert.IsTrue((long)LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize")! >= LoggerTestScope.ExpectedMaxFileSize);

        Notify(writer, "Host", "rotated", [], LoggerLevel.Info);

        Assert.IsTrue(Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));

        string secondPath = Path.Combine(directory, "rot.2.log");
        Assert.IsTrue(File.Exists(secondPath));
        Assert.AreEqual(2, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex"));
        Assert.AreEqual(secondPath, ((FileInfo)LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileInfo")!).FullName);

        string[] secondLines = LoggerTestScope.ReadLines(secondPath);
        Assert.AreEqual(1, secondLines.Length);
        Assert.AreEqual("rotated", LoggerTestScope.ParseLine(secondLines[0]).Message);
        Assert.AreEqual(1, LoggerTestScope.ReadLines(firstPath).Length);
        Assert.AreEqual(new FileInfo(secondPath).Length, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));
    }

    [TestMethod]
    public void WriteUsesDefaultDateBasedFileNameWhenNoGeneratorIsProvided()
    {
        string directory = scope.CreateTempDirectory(nameof(WriteUsesDefaultDateBasedFileNameWhenNoGeneratorIsProvided));
        object writer = CreateDetachedWriter(directory, null);
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];
        string earliestDate = DateTime.Now.AddSeconds(-1).ToString("yyyy-MM-dd");
        string latestDate = DateTime.Now.AddSeconds(1).ToString("yyyy-MM-dd");

        Notify(writer, "Host", "dated", [], LoggerLevel.Info);

        Assert.IsTrue(Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));

        string[] files = Directory.GetFiles(directory, "*.log");
        Assert.AreEqual(1, files.Length);

        string fileName = Path.GetFileName(files[0]);
        Assert.IsTrue(fileName == $"{earliestDate}.1.log" || fileName == $"{latestDate}.1.log", $"Unexpected default file name '{fileName}'.");
        Assert.AreEqual("dated", LoggerTestScope.ParseLine(LoggerTestScope.ReadLines(files[0])[0]).Message);
    }

    [TestMethod]
    public void WriteStoresFailedBatchAndPersistsItOnNextAttempt()
    {
        string root = scope.CreateTempDirectory(nameof(WriteStoresFailedBatchAndPersistsItOnNextAttempt));
        string blockedPath = Path.Combine(root, "blocked.log");
        Directory.CreateDirectory(blockedPath);
        object writer = CreateDetachedTargetWriter(new FileInfo(blockedPath));
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];

        Notify(writer, "Host", "retry me", [], LoggerLevel.Info);

        Assert.IsTrue(Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));
        Assert.IsFalse(File.Exists(blockedPath));
        Assert.AreEqual(0, GetQueueCount(writer));
        Assert.IsTrue((int)LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "hasWritenLength")! > 0);
        Assert.AreEqual(0L, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));

        Directory.Delete(blockedPath);

        Assert.IsTrue(Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));
        Assert.IsTrue(File.Exists(blockedPath));
        Assert.AreEqual(0, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "hasWritenLength"));
        Assert.AreEqual(new FileInfo(blockedPath).Length, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));

        string[] lines = LoggerTestScope.ReadLines(blockedPath);
        Assert.AreEqual(1, lines.Length);
        Assert.AreEqual("retry me", LoggerTestScope.ParseLine(lines[0]).Message);
    }

    [TestMethod]
    public void WriteRecoversFromDirectoryNotFoundAndRetriesBufferedBatch()
    {
        string root = scope.CreateTempDirectory(nameof(WriteRecoversFromDirectoryNotFoundAndRetriesBufferedBatch));
        string targetDirectory = Path.Combine(root, "vanishing");
        string targetPath = Path.Combine(targetDirectory, "target.log");
        object writer = CreateDetachedTargetWriter(new FileInfo(targetPath));
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];

        Assert.IsTrue(Directory.Exists(targetDirectory));
        Directory.Delete(targetDirectory);

        Notify(writer, "Host", "recovered", [], LoggerLevel.Info);

        Assert.IsTrue(Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));
        Assert.IsTrue(Directory.Exists(targetDirectory));
        Assert.IsFalse(File.Exists(targetPath));
        Assert.AreEqual(1, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex"));
        Assert.AreEqual(0L, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));
        Assert.IsTrue((int)LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "hasWritenLength")! > 0);

        Assert.IsTrue(Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));
        Assert.IsTrue(File.Exists(targetPath));
        Assert.AreEqual(0, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "hasWritenLength"));
        Assert.AreEqual(new FileInfo(targetPath).Length, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));

        string[] lines = LoggerTestScope.ReadLines(targetPath);
        Assert.AreEqual(1, lines.Length);
        Assert.AreEqual("recovered", LoggerTestScope.ParseLine(lines[0]).Message);
    }

    internal static object CreateDetachedWriter(string directory, Func<string>? fileNameGenerator)
    {
        object writer = LoggerReflection.CreateWriter(directory, fileNameGenerator);

        Unregister(writer);

        return writer;
    }

    internal static object CreateDetachedTargetWriter(FileInfo fileInfo)
    {
        object writer = Activator.CreateInstance(LoggerReflection.TargetFileLoggerWriterType, [fileInfo])!;

        Unregister(writer);

        return writer;
    }

    internal static void Unregister(object writer)
    {
        object writes = LoggerReflection.GetFieldValue(null, LoggerReflection.LoggerHelperType, "LoggerWrites", isStatic: true)!;

        lock (writes)
        {
            ((IList)writes).Remove(writer);
        }
    }

    internal static int GetQueueCount(object writer)
    {
        return ((ICollection)writer).Count;
    }

    internal static void Notify(object writer, string hostName, string format, object[] args, LoggerLevel level)
    {
        LoggerReflection.InvokeMethod(writer, LoggerReflection.LoggerWriterType, "Notify", [hostName, format, args, level]);
    }

    internal static bool Write(object writer, ref byte[] writeBuffer, ref char[] charBuffer, DateTime dateTime)
    {
        object?[] arguments = [writeBuffer, charBuffer, dateTime];

        bool result = (bool)LoggerReflection.InvokeMethod(writer, LoggerReflection.LoggerWriterType, "Write", arguments)!;

        writeBuffer = (byte[])arguments[0]!;
        charBuffer = (char[])arguments[1]!;

        return result;
    }

    internal static FileInfo FileInitialize(object writer, DateTime dateTime)
    {
        object?[] arguments = [null, dateTime];

        LoggerReflection.InvokeMethod(writer, LoggerReflection.LoggerWriterType, "FileInitialize", arguments);

        return (FileInfo)arguments[0]!;
    }

    internal static bool CanUseThisFile(object writer, DateTime dateTime)
    {
        return (bool)LoggerReflection.InvokeMethod(writer, LoggerReflection.LoggerWriterType, "CanUseThisFile", [dateTime])!;
    }

    internal static string ExpectedThreadColumn()
    {
        Thread thread = Thread.CurrentThread;

        if (!string.IsNullOrWhiteSpace(thread.Name))
        {
            return thread.Name;
        }

        return thread.ManagedThreadId is >= 0 and < 100 ? thread.ManagedThreadId.ToString("D2") : thread.ManagedThreadId.ToString(CultureInfo.InvariantCulture);
    }

    internal static void AssertTimestampIsNearNow(string timestamp)
    {
        Assert.IsTrue(DateTime.TryParseExact(timestamp, "HH:mm:ss.fff", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed), $"Timestamp '{timestamp}' is not formatted as HH:mm:ss.fff.");

        double difference = Math.Abs((parsed.TimeOfDay - DateTime.Now.TimeOfDay).TotalSeconds);

        if (difference > 43_200)
        {
            difference = 86_400 - difference;
        }

        Assert.IsTrue(difference <= 30, $"Timestamp '{timestamp}' should be within 30 seconds of now.");
    }
}
