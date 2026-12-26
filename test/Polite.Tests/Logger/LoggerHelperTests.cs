using System.Collections.Concurrent;
using System.Reflection;
using System.Text;

namespace Polite.Tests.Logger;

/// <summary>
/// Verifies the process-wide configuration, shared state, and constants owned by <c>LoggerHelper</c>.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class LoggerHelperTests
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
    public void LoggerFileExtensionIsDotLog()
    {
        FieldInfo field = LoggerReflection.GetField(LoggerReflection.LoggerHelperType, "LoggerFileExtension", isStatic: true);

        Assert.IsTrue(field.IsLiteral);
        Assert.AreEqual(".log", field.GetRawConstantValue());
    }

    [TestMethod]
    public void NewLineBytesMatchUtf8EnvironmentNewLine()
    {
        byte[] newLineBytes = (byte[])LoggerReflection.GetFieldValue(null, LoggerReflection.LoggerHelperType, "NewLineBytes", isStatic: true)!;

        CollectionAssert.AreEqual(Encoding.UTF8.GetBytes(Environment.NewLine), newLineBytes);
    }

    [TestMethod]
    public void MaxFileSizeReflectsConfiguredMegabytes()
    {
        long maxFileSize = (long)LoggerReflection.GetFieldValue(null, LoggerReflection.LoggerHelperType, "MaxFileSize", isStatic: true)!;

        Assert.AreEqual(LoggerTestScope.ExpectedMaxFileSize, maxFileSize);
    }

    [TestMethod]
    public void MinLoggerLevelReflectsConfiguredThreshold()
    {
        LoggerLevel minLevel = (LoggerLevel)LoggerReflection.GetFieldValue(null, LoggerReflection.LoggerHelperType, "MinLoggerLevel", isStatic: true)!;

        Assert.AreEqual(LoggerTestScope.ExpectedMinimumLevel, minLevel);
    }

    [TestMethod]
    public void RecordDayReflectsConfiguredRetention()
    {
        int recordDay = (int)LoggerReflection.GetFieldValue(null, LoggerReflection.LoggerHelperType, "RecordDay", isStatic: true)!;

        Assert.AreEqual(LoggerTestScope.ExpectedRecordDay, recordDay);
    }

    [TestMethod]
    public void LoggerConfigurationReadsSeededSettings()
    {
        IConfiguration configuration = (IConfiguration)LoggerReflection.GetFieldValue(null, LoggerReflection.LoggerHelperType, "LoggerConfiguration", isStatic: true)!;

        Assert.AreEqual(0.5d, configuration.Read<double>("max_file_size"));
        Assert.AreEqual(LoggerLevel.Info, configuration.Read<LoggerLevel>("min_logger_level"));
        Assert.AreEqual(LoggerTestScope.ExpectedRecordDay, configuration.Read<int>("record_day"));
        Assert.AreEqual(LoggerTestScope.ConfiguredDirectory, configuration.Read<string>(LoggerTestScope.GetConfiguredPathKey(LoggerTestScope.ConfiguredCategory)));
        Assert.AreEqual(LoggerTestScope.ConfiguredDottedDirectory, configuration.Read<string>(LoggerTestScope.GetConfiguredPathKey(LoggerTestScope.ConfiguredDottedCategory)));
    }

    [TestMethod]
    public void SharedCachesAndWriterRegistryAreInitialized()
    {
        object loggerMaps = LoggerReflection.GetFieldValue(null, LoggerReflection.LoggerHelperType, "LoggerMaps", isStatic: true)!;
        object writers = LoggerReflection.GetFieldValue(null, LoggerReflection.LoggerHelperType, "LoggerWrites", isStatic: true)!;
        object itemPool = LoggerReflection.GetFieldValue(null, LoggerReflection.LoggerHelperType, "loggerItemPool", isStatic: true)!;

        Assert.AreEqual(typeof(Dictionary<,>), loggerMaps.GetType().GetGenericTypeDefinition());
        Assert.AreEqual(typeof(string), loggerMaps.GetType().GetGenericArguments()[0]);
        Assert.AreEqual(LoggerReflection.LoggerType, loggerMaps.GetType().GetGenericArguments()[1]);

        Assert.AreEqual(typeof(List<>), writers.GetType().GetGenericTypeDefinition());
        Assert.AreEqual(LoggerReflection.LoggerWriterType, writers.GetType().GetGenericArguments()[0]);

        Assert.AreEqual(typeof(ConcurrentQueue<>), itemPool.GetType().GetGenericTypeDefinition());
        Assert.AreEqual(LoggerReflection.LoggerItemType, itemPool.GetType().GetGenericArguments()[0]);
    }

    [TestMethod]
    public void CreatingWriterRegistersItWithSharedRegistry()
    {
        string directory = scope.CreateTempDirectory(nameof(CreatingWriterRegistersItWithSharedRegistry));
        object writer = LoggerReflection.CreateWriter(directory, null);

        IEnumerable<object> writers = ((System.Collections.IEnumerable)LoggerReflection.GetFieldValue(null, LoggerReflection.LoggerHelperType, "LoggerWrites", isStatic: true)!).Cast<object>();

        Assert.IsTrue(writers.Contains(writer));
    }
}
