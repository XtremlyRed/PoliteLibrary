namespace Polite.Tests.Logger;

/// <summary>
/// End-to-end tests that exercise the public logging API through the background writer pump and verify the persisted
/// log files.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class LoggerIntegrationTests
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
    public void NamedLevelsArePersistedWithLevelLabelHostThreadAndTimestamp()
    {
        string category = scope.CreateCategory(nameof(NamedLevelsArePersistedWithLevelLabelHostThreadAndTimestamp));
        string directory = LoggerTestScope.GetFallbackDirectory(category);
        ILogger logger = "IntegrationHost".GetLogger(category);

        logger.Info("info {0} {1}", "value", 42);
        logger.Warn("warn {0}", "payload");
        logger.Error("error");
        logger.Fatal("fatal {0}", "now");

        Assert.IsTrue(
            LoggerTestScope.WaitForLines(
                directory,
                static lines =>
                    lines.Any(static line => line.EndsWith(",IntegrationHost,info value 42", StringComparison.Ordinal))
                    && lines.Any(static line => line.EndsWith(",IntegrationHost,warn payload", StringComparison.Ordinal))
                    && lines.Any(static line => line.EndsWith(",IntegrationHost,error", StringComparison.Ordinal))
                    && lines.Any(static line => line.EndsWith(",IntegrationHost,fatal now", StringComparison.Ordinal))
            ),
            "Timed out waiting for all four named-level records."
        );

        string[] lines = LoggerTestScope.ReadLogLines(directory);

        Assert.AreEqual(4, lines.Length);

        LoggerTestScope.LogLine info = LoggerTestScope.ParseLine(lines[0]);
        LoggerTestScope.LogLine warn = LoggerTestScope.ParseLine(lines[1]);
        LoggerTestScope.LogLine error = LoggerTestScope.ParseLine(lines[2]);
        LoggerTestScope.LogLine fatal = LoggerTestScope.ParseLine(lines[3]);

        Assert.AreEqual(" Info", info.Level);
        Assert.AreEqual("info value 42", info.Message);
        Assert.AreEqual(" Warn", warn.Level);
        Assert.AreEqual("warn payload", warn.Message);
        Assert.AreEqual("Error", error.Level);
        Assert.AreEqual("error", error.Message);
        Assert.AreEqual("Fatal", fatal.Level);
        Assert.AreEqual("fatal now", fatal.Message);

        string expectedThread = LoggerWriterTests.ExpectedThreadColumn();

        foreach (LoggerTestScope.LogLine line in new[] { info, warn, error, fatal })
        {
            Assert.AreEqual("IntegrationHost", line.Host);
            Assert.AreEqual(expectedThread, line.Thread);
            LoggerWriterTests.AssertTimestampIsNearNow(line.Timestamp);
        }
    }

    [TestMethod]
    public void TraceAndDebugAreFilteredByConfiguredMinimumLevel()
    {
        string category = scope.CreateCategory(nameof(TraceAndDebugAreFilteredByConfiguredMinimumLevel));
        string directory = LoggerTestScope.GetFallbackDirectory(category);
        ILogger logger = "FilterHost".GetLogger(category);

        logger.Trace("trace-marker");
        logger.Debug("debug-marker");
        logger.Info("info-marker");

        Assert.IsTrue(LoggerTestScope.WaitForLines(directory, static lines => lines.Any(static line => line.EndsWith(",FilterHost,info-marker", StringComparison.Ordinal))), "Timed out waiting for the info record.");

        Thread.Sleep(300);

        string[] lines = LoggerTestScope.ReadLogLines(directory);

        Assert.AreEqual(1, lines.Length);
        Assert.AreEqual("info-marker", LoggerTestScope.ParseLine(lines[0]).Message);
        Assert.IsFalse(lines.Any(static line => line.Contains("trace-marker", StringComparison.Ordinal) || line.Contains("debug-marker", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void LogWithExplicitLevelWritesAcceptedLevelsAndFiltersLowerLevels()
    {
        string category = scope.CreateCategory(nameof(LogWithExplicitLevelWritesAcceptedLevelsAndFiltersLowerLevels));
        string directory = LoggerTestScope.GetFallbackDirectory(category);
        ILogger logger = "ExplicitHost".GetLogger(category);

        logger.Log(LoggerLevel.Warn, "explicit {0}", "warn");
        logger.Log(LoggerLevel.Trace, "explicit trace");
        logger.Log(LoggerLevel.Debug, "explicit debug");
        logger.Log((LoggerLevel)64, "custom level");

        Assert.IsTrue(
            LoggerTestScope.WaitForLines(
                directory,
                static lines =>
                    lines.Any(static line => line.EndsWith(",ExplicitHost,explicit warn", StringComparison.Ordinal))
                    && lines.Any(static line => line.EndsWith(",ExplicitHost,custom level", StringComparison.Ordinal))
            ),
            "Timed out waiting for the accepted explicit-level records."
        );

        Thread.Sleep(200);

        string[] lines = LoggerTestScope.ReadLogLines(directory);

        Assert.AreEqual(2, lines.Length);
        Assert.AreEqual(" Warn", LoggerTestScope.ParseLine(lines[0]).Level);
        Assert.AreEqual("explicit warn", LoggerTestScope.ParseLine(lines[0]).Message);
        Assert.AreEqual("   64", LoggerTestScope.ParseLine(lines[1]).Level);
        Assert.AreEqual("custom level", LoggerTestScope.ParseLine(lines[1]).Message);
        Assert.IsFalse(lines.Any(static line => line.Contains("explicit trace", StringComparison.Ordinal) || line.Contains("explicit debug", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void FormatErrorsArePersistedUsingFallbackText()
    {
        string category = scope.CreateCategory(nameof(FormatErrorsArePersistedUsingFallbackText));
        string directory = LoggerTestScope.GetFallbackDirectory(category);
        ILogger logger = "FormatHost".GetLogger(category);

        logger.Error("{1} broken", "only");
        logger.Info("{", "ignored");

        Assert.IsTrue(
            LoggerTestScope.WaitForLines(
                directory,
                static lines =>
                    lines.Any(static line => line.EndsWith(",FormatHost,[ FormatError ] {1} broken only", StringComparison.Ordinal))
                    && lines.Any(static line => line.EndsWith(",FormatHost,[ FormatError ] { ignored", StringComparison.Ordinal))
            ),
            "Timed out waiting for the format-error fallback records."
        );

        string[] lines = LoggerTestScope.ReadLogLines(directory);

        Assert.AreEqual(2, lines.Length);
        Assert.AreEqual("[ FormatError ] {1} broken only", LoggerTestScope.ParseLine(lines[0]).Message);
        Assert.AreEqual("[ FormatError ] { ignored", LoggerTestScope.ParseLine(lines[1]).Message);
    }

    [TestMethod]
    public void MultipleLoggersInOneCategoryWriteIntoSharedDirectory()
    {
        string category = scope.CreateCategory(nameof(MultipleLoggersInOneCategoryWriteIntoSharedDirectory));
        string directory = LoggerTestScope.GetFallbackDirectory(category);
        ILogger first = "FirstHost".GetLogger(category);
        ILogger second = "SecondHost".GetLogger(category);

        first.Info("from first");
        second.Info("from second");

        Assert.IsTrue(
            LoggerTestScope.WaitForLines(
                directory,
                static lines =>
                    lines.Any(static line => line.EndsWith(",FirstHost,from first", StringComparison.Ordinal))
                    && lines.Any(static line => line.EndsWith(",SecondHost,from second", StringComparison.Ordinal))
            ),
            "Timed out waiting for records from both hosts."
        );

        string[] lines = LoggerTestScope.ReadLogLines(directory);
        string[] hosts = lines.Select(static line => LoggerTestScope.ParseLine(line).Host).OrderBy(static host => host, StringComparer.Ordinal).ToArray();

        Assert.AreEqual(2, lines.Length);
        Assert.AreEqual(1, Directory.GetFiles(directory, "*.log").Length);
        CollectionAssert.AreEqual(new[] { "FirstHost", "SecondHost" }, hosts);
    }

    [TestMethod]
    public void CustomFileNameGeneratorDeterminesCategoryFileBaseName()
    {
        string category = scope.CreateCategory(nameof(CustomFileNameGeneratorDeterminesCategoryFileBaseName));
        string directory = LoggerTestScope.GetFallbackDirectory(category);
        ILogger logger = "NamedHost".GetLogger(category, () => "custom-report.log");

        logger.Info("named record");

        string expectedFile = Path.Combine(directory, "custom-report.1.log");

        Assert.IsTrue(LoggerTestScope.WaitForFile(expectedFile, static text => text.EndsWith("NamedHost,named record" + Environment.NewLine, StringComparison.Ordinal)), "Timed out waiting for the custom-named log file.");

        string[] lines = LoggerTestScope.ReadLines(expectedFile);

        Assert.AreEqual(1, lines.Length);
        Assert.AreEqual("named record", LoggerTestScope.ParseLine(lines[0]).Message);
        Assert.AreEqual(1, Directory.GetFiles(directory).Length);
    }

    [TestMethod]
    public void ConfiguredCategoryWritesIntoConfiguredDirectory()
    {
        scope.TrackDirectory(LoggerTestScope.ConfiguredDirectory);
        string marker = $"configured-{Guid.NewGuid():N}";
        ILogger logger = "ConfiguredHost".GetLogger(LoggerTestScope.ConfiguredCategory);

        logger.Info("{0}", marker);

        Assert.IsTrue(LoggerTestScope.WaitForLines(LoggerTestScope.ConfiguredDirectory, lines => lines.Any(line => line.EndsWith($",ConfiguredHost,{marker}", StringComparison.Ordinal))), "Timed out waiting for the configured-category record.");

        string line = LoggerTestScope.ReadLogLines(LoggerTestScope.ConfiguredDirectory).Single(candidate => candidate.EndsWith($",ConfiguredHost,{marker}", StringComparison.Ordinal));

        Assert.AreEqual(marker, LoggerTestScope.ParseLine(line).Message);
    }

    [TestMethod]
    public void ConfiguredDottedCategoryWritesIntoConfiguredDirectory()
    {
        scope.TrackDirectory(LoggerTestScope.ConfiguredDottedDirectory);
        string marker = $"configured-dotted-{Guid.NewGuid():N}";
        ILogger logger = "DottedConfiguredHost".GetLogger(LoggerTestScope.ConfiguredDottedCategory);

        logger.Info("{0}", marker);

        Assert.IsTrue(
            LoggerTestScope.WaitForLines(LoggerTestScope.ConfiguredDottedDirectory, lines => lines.Any(line => line.EndsWith($",DottedConfiguredHost,{marker}", StringComparison.Ordinal))),
            "Timed out waiting for the dotted configured-category record."
        );

        string line = LoggerTestScope.ReadLogLines(LoggerTestScope.ConfiguredDottedDirectory).Single(candidate => candidate.EndsWith($",DottedConfiguredHost,{marker}", StringComparison.Ordinal));

        Assert.AreEqual(marker, LoggerTestScope.ParseLine(line).Message);
    }

    [TestMethod]
    public void LoggerDirectoryRedirectsUnconfiguredCategoryOutput()
    {
        string originalDirectory = LoggerFactory.LoggerDirectory;
        string baseDirectory = scope.CreateTempDirectory(nameof(LoggerDirectoryRedirectsUnconfiguredCategoryOutput));
        string category = $"LoggerTest_LoggerDirectory_{Guid.NewGuid():N}";
        string expectedDirectory = Path.Combine(baseDirectory, "logs", category);
        scope.TrackDirectory(expectedDirectory);

        try
        {
            LoggerFactory.LoggerDirectory = baseDirectory;

            ILogger logger = "DirectoryHost".GetLogger(category);
            logger.Info("directory record");

            Assert.IsTrue(
                LoggerTestScope.WaitForLines(expectedDirectory, static lines => lines.Any(static line => line.EndsWith(",DirectoryHost,directory record", StringComparison.Ordinal))),
                "Timed out waiting for the record in the redirected logger directory."
            );

            string[] lines = LoggerTestScope.ReadLogLines(expectedDirectory);

            Assert.AreEqual(1, lines.Length);
            Assert.AreEqual("directory record", LoggerTestScope.ParseLine(lines[0]).Message);
        }
        finally
        {
            LoggerFactory.LoggerDirectory = originalDirectory;
        }
    }

    [TestMethod]
    public void FileTargetLoggerWritesToExactFileAsynchronously()
    {
        string root = scope.CreateTempDirectory(nameof(FileTargetLoggerWritesToExactFileAsynchronously));
        string targetDirectory = Path.Combine(root, "nested");
        string targetPath = Path.Combine(targetDirectory, "direct.log");
        ILogger logger = "FileHost".GetLogger(new FileInfo(targetPath));

        logger.Info("to file {0}", 1);
        logger.Warn("second");

        Assert.IsTrue(
            LoggerTestScope.WaitForLines(
                targetDirectory,
                static lines =>
                    lines.Any(static line => line.EndsWith(",FileHost,to file 1", StringComparison.Ordinal))
                    && lines.Any(static line => line.EndsWith(",FileHost,second", StringComparison.Ordinal))
            ),
            "Timed out waiting for records in the target file."
        );

        string[] lines = LoggerTestScope.ReadLines(targetPath);

        Assert.AreEqual(2, lines.Length);
        Assert.AreEqual(" Info", LoggerTestScope.ParseLine(lines[0]).Level);
        Assert.AreEqual("to file 1", LoggerTestScope.ParseLine(lines[0]).Message);
        Assert.AreEqual(" Warn", LoggerTestScope.ParseLine(lines[1]).Level);
        Assert.AreEqual("second", LoggerTestScope.ParseLine(lines[1]).Message);
        Assert.AreEqual(1, Directory.GetFiles(targetDirectory).Length);
    }

    [TestMethod]
    public void ConcurrentLoggingFromMultipleThreadsPersistsEveryRecord()
    {
        string category = scope.CreateCategory(nameof(ConcurrentLoggingFromMultipleThreadsPersistsEveryRecord));
        string directory = LoggerTestScope.GetFallbackDirectory(category);
        ILogger logger = "ParallelHost".GetLogger(category);
        const int workers = 4;
        const int perWorker = 10;
        const int total = workers * perWorker;

        Parallel.For(0, workers, worker =>
        {
            for (int index = 0; index < perWorker; index++)
            {
                logger.Info("worker {0}-{1}", worker, index);
            }
        });

        Assert.IsTrue(LoggerTestScope.WaitForLines(directory, lines => lines.Length >= total), "Timed out waiting for all concurrent records.");
        Thread.Sleep(200);

        string[] messages = LoggerTestScope.ReadLogLines(directory).Select(static line => LoggerTestScope.ParseLine(line).Message).ToArray();

        Assert.AreEqual(total, messages.Length);
        Assert.AreEqual(total, messages.Distinct(StringComparer.Ordinal).Count());

        for (int worker = 0; worker < workers; worker++)
        {
            for (int index = 0; index < perWorker; index++)
            {
                Assert.IsTrue(messages.Contains($"worker {worker}-{index}"), $"Missing record for worker {worker}-{index}.");
            }
        }
    }

    [TestMethod]
    public void InternalLoggerForwardsEveryNamedLevelToWriter()
    {
        string directory = scope.CreateTempDirectory(nameof(InternalLoggerForwardsEveryNamedLevelToWriter));
        object writer = LoggerWriterTests.CreateDetachedWriter(directory, () => "forward");
        ILogger logger = LoggerReflection.CreateLogger("ForwardHost", writer);

        logger.Trace("trace");
        logger.Debug("debug");
        logger.Info("info");
        logger.Warn("warn");
        logger.Error("error");
        logger.Fatal("fatal");
        logger.Log(LoggerLevel.Debug, "dynamic debug");
        logger.Log(LoggerLevel.Error, "dynamic error");

        Assert.AreEqual(5, LoggerWriterTests.GetQueueCount(writer));

        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];

        Assert.IsTrue(LoggerWriterTests.Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));
        Assert.IsFalse(LoggerWriterTests.Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));

        string[] lines = LoggerTestScope.ReadLines(Path.Combine(directory, "forward.1.log"));

        Assert.AreEqual(5, lines.Length);
        Assert.AreEqual(" Info", LoggerTestScope.ParseLine(lines[0]).Level);
        Assert.AreEqual("info", LoggerTestScope.ParseLine(lines[0]).Message);
        Assert.AreEqual(" Warn", LoggerTestScope.ParseLine(lines[1]).Level);
        Assert.AreEqual("warn", LoggerTestScope.ParseLine(lines[1]).Message);
        Assert.AreEqual("Error", LoggerTestScope.ParseLine(lines[2]).Level);
        Assert.AreEqual("error", LoggerTestScope.ParseLine(lines[2]).Message);
        Assert.AreEqual("Fatal", LoggerTestScope.ParseLine(lines[3]).Level);
        Assert.AreEqual("fatal", LoggerTestScope.ParseLine(lines[3]).Message);
        Assert.AreEqual("Error", LoggerTestScope.ParseLine(lines[4]).Level);
        Assert.AreEqual("dynamic error", LoggerTestScope.ParseLine(lines[4]).Message);

        foreach (string line in lines)
        {
            Assert.AreEqual("ForwardHost", LoggerTestScope.ParseLine(line).Host);
        }
    }
}
