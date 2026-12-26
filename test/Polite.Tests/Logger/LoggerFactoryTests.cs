using System.Collections;

namespace Polite.Tests.Logger;

/// <summary>
/// Verifies argument validation, host-label derivation, cache identity, and writer selection of the public
/// <see cref="LoggerFactory"/> entry points.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class LoggerFactoryTests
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
    public void GetLoggerWithCategoryThrowsWhenHostIsNull()
    {
        string host = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => host.GetLogger("any-category"));

        Assert.AreEqual("host", exception.ParamName);
    }

    [TestMethod]
    public void GetLoggerWithGeneratorThrowsWhenHostIsNull()
    {
        string host = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => host.GetLogger("any-category", () => "file"));

        Assert.AreEqual("host", exception.ParamName);
    }

    [TestMethod]
    public void GetLoggerWithFileInfoThrowsWhenHostIsNull()
    {
        string host = null!;
        FileInfo target = new(Path.Combine(scope.CreateTempDirectory(nameof(GetLoggerWithFileInfoThrowsWhenHostIsNull)), "target.log"));

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => host.GetLogger(target));

        Assert.AreEqual("host", exception.ParamName);
    }

    [TestMethod]
    public void GetLoggerWithFileInfoThrowsWhenFileInfoIsNull()
    {
        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => "host".GetLogger((FileInfo)null!));

        Assert.AreEqual("fileInfo", exception.ParamName);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("\t\r\n")]
    public void GetLoggerWithCategoryThrowsWhenCategoryIsInvalid(string? category)
    {
        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(() => "host".GetLogger(category!));

        Assert.AreEqual("invalid category", exception.Message);
        Assert.IsNull(exception.ParamName);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("\t\r\n")]
    public void GetLoggerWithGeneratorThrowsWhenCategoryIsInvalid(string? category)
    {
        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(() => "host".GetLogger(category!, () => "file"));

        Assert.AreEqual("invalid category", exception.Message);
        Assert.IsNull(exception.ParamName);
    }

    [TestMethod]
    public void GetLoggerReturnsSameInstanceForSameHostAndCategory()
    {
        string category = scope.CreateCategory(nameof(GetLoggerReturnsSameInstanceForSameHostAndCategory));

        ILogger first = "host".GetLogger(category);
        ILogger second = "host".GetLogger(category);
        ILogger third = "host".GetLogger(category, () => "ignored-generator");

        Assert.AreSame(first, second);
        Assert.AreSame(first, third);
    }

    [TestMethod]
    public void GetLoggerCachesLoggerUnderHostLengthPrefixedKey()
    {
        string category = scope.CreateCategory(nameof(GetLoggerCachesLoggerUnderHostLengthPrefixedKey));
        const string host = "HostA";

        ILogger logger = host.GetLogger(category);

        IDictionary loggerMaps = GetLoggerMaps();
        string expectedKey = $"category:{host.Length}:{host}{category}";

        Assert.IsTrue(loggerMaps.Contains(expectedKey), $"Expected cache key '{expectedKey}'.");
        Assert.AreSame(logger, loggerMaps[expectedKey]);
        Assert.AreEqual(LoggerReflection.LoggerWriterType, GetField(logger, "loggerWriter")!.GetType());
    }

    [TestMethod]
    public void GetLoggerUsesLengthPrefixSoHostAndCategoryBoundariesDoNotCollide()
    {
        string categoryA = scope.CreateCategory(nameof(GetLoggerUsesLengthPrefixSoHostAndCategoryBoundariesDoNotCollide));
        string categoryB = scope.CreateCategory(nameof(GetLoggerUsesLengthPrefixSoHostAndCategoryBoundariesDoNotCollide));

        ILogger first = "ab".GetLogger(categoryA);
        ILogger second = "a".GetLogger(categoryB);

        Assert.AreNotSame(first, second);
        Assert.AreNotEqual(GetField(first, "hostName"), GetField(second, "hostName"));
        Assert.AreNotSame(GetField(first, "loggerWriter"), GetField(second, "loggerWriter"));
    }

    [TestMethod]
    public void DifferentHostsWithSameCategoryCreateIndependentLoggersAndWriters()
    {
        string category = scope.CreateCategory(nameof(DifferentHostsWithSameCategoryCreateIndependentLoggersAndWriters));

        ILogger first = "HostA".GetLogger(category);
        ILogger second = "HostB".GetLogger(category);

        Assert.AreNotSame(first, second);
        Assert.AreEqual("HostA", GetField(first, "hostName"));
        Assert.AreEqual("HostB", GetField(second, "hostName"));

        object firstWriter = GetField(first, "loggerWriter")!;
        object secondWriter = GetField(second, "loggerWriter")!;
        string expectedDirectory = Path.Combine("..", "logs", category);

        Assert.AreNotSame(firstWriter, secondWriter);
        Assert.AreEqual(expectedDirectory, LoggerReflection.GetFieldValue(firstWriter, LoggerReflection.LoggerWriterType, "directoryName"));
        Assert.AreEqual(expectedDirectory, LoggerReflection.GetFieldValue(secondWriter, LoggerReflection.LoggerWriterType, "directoryName"));
    }

    [TestMethod]
    public void DifferentHostsWithSameCategoryKeepTheirOwnFileNameGenerators()
    {
        string category = scope.CreateCategory(nameof(DifferentHostsWithSameCategoryKeepTheirOwnFileNameGenerators));
        ILogger first = "HostA".GetLogger(category, () => "first-name");
        ILogger second = "HostB".GetLogger(category, () => "second-name");

        object firstWriter = GetField(first, "loggerWriter")!;
        object secondWriter = GetField(second, "loggerWriter")!;

        Assert.AreNotSame(firstWriter, secondWriter);

        Func<string> firstGenerator = (Func<string>)LoggerReflection.GetFieldValue(firstWriter, LoggerReflection.LoggerWriterType, "logFileNameGenerator")!;
        Func<string> secondGenerator = (Func<string>)LoggerReflection.GetFieldValue(secondWriter, LoggerReflection.LoggerWriterType, "logFileNameGenerator")!;

        Assert.AreEqual("first-name", firstGenerator());
        Assert.AreEqual("second-name", secondGenerator());
    }

    [TestMethod]
    public void ConfiguredCategoryUsesConfiguredOutputDirectory()
    {
        ILogger logger = "host".GetLogger(LoggerTestScope.ConfiguredCategory);
        object writer = GetField(logger, "loggerWriter")!;

        Assert.AreEqual(LoggerTestScope.ConfiguredDirectory, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "directoryName"));
    }

    [TestMethod]
    public void ConfiguredDottedCategoryUsesUnderscorePathKeyForConfiguredOutputDirectory()
    {
        const string host = "host";
        ILogger logger = host.GetLogger(LoggerTestScope.ConfiguredDottedCategory);
        object writer = GetField(logger, "loggerWriter")!;

        Assert.AreEqual(LoggerTestScope.ConfiguredDottedDirectory, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "directoryName"));

        IDictionary loggerMaps = GetLoggerMaps();
        string expectedKey = $"category:{host.Length}:{host}{LoggerTestScope.ConfiguredDottedCategory}";

        Assert.IsTrue(loggerMaps.Contains(expectedKey), $"Expected cache key '{expectedKey}'.");
        Assert.AreSame(logger, loggerMaps[expectedKey]);
    }

    [TestMethod]
    public void UnconfiguredCategoryFallsBackToLogsDirectoryUnderParentFolder()
    {
        string category = scope.CreateCategory(nameof(UnconfiguredCategoryFallsBackToLogsDirectoryUnderParentFolder));

        ILogger logger = "host".GetLogger(category);
        object writer = GetField(logger, "loggerWriter")!;

        Assert.AreEqual(Path.Combine("..", "logs", category), LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "directoryName"));
    }

    [TestMethod]
    public void DottedCategoryFallsBackToDottedLogsDirectoryWhileKeepingDottedCacheKey()
    {
        const string host = "host";
        string category = $"LoggerTest.Dotted_{Guid.NewGuid():N}";
        scope.TrackDirectory(LoggerTestScope.GetFallbackDirectory(category));

        ILogger logger = host.GetLogger(category);
        object writer = GetField(logger, "loggerWriter")!;

        Assert.AreEqual(Path.Combine("..", "logs", category), LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "directoryName"));

        IDictionary loggerMaps = GetLoggerMaps();
        string expectedKey = $"category:{host.Length}:{host}{category}";

        Assert.IsTrue(loggerMaps.Contains(expectedKey), $"Expected cache key '{expectedKey}'.");
        Assert.AreSame(logger, loggerMaps[expectedKey]);
    }

    [TestMethod]
    public void LoggerDirectoryDefaultsToParentDirectory()
    {
        Assert.AreEqual("..", LoggerFactory.LoggerDirectory);
    }

    [TestMethod]
    public void ChangingLoggerDirectoryRedirectsUnconfiguredCategoryFallbackDirectory()
    {
        string originalDirectory = LoggerFactory.LoggerDirectory;
        string baseDirectory = scope.CreateTempDirectory(nameof(ChangingLoggerDirectoryRedirectsUnconfiguredCategoryFallbackDirectory));
        string category = $"LoggerTest_LoggerDirectory_{Guid.NewGuid():N}";
        string expectedDirectory = Path.Combine(baseDirectory, "logs", category);
        scope.TrackDirectory(expectedDirectory);

        try
        {
            LoggerFactory.LoggerDirectory = baseDirectory;

            ILogger logger = "DirectoryHost".GetLogger(category);
            object writer = GetField(logger, "loggerWriter")!;

            Assert.AreEqual(expectedDirectory, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "directoryName"));
        }
        finally
        {
            LoggerFactory.LoggerDirectory = originalDirectory;
        }
    }

    [TestMethod]
    public void ChangingLoggerDirectoryDoesNotAffectAlreadyCachedLoggers()
    {
        string originalDirectory = LoggerFactory.LoggerDirectory;
        string category = scope.CreateCategory(nameof(ChangingLoggerDirectoryDoesNotAffectAlreadyCachedLoggers));
        string baseDirectory = scope.CreateTempDirectory(nameof(ChangingLoggerDirectoryDoesNotAffectAlreadyCachedLoggers));

        try
        {
            ILogger first = "CachedHost".GetLogger(category);
            object firstWriter = GetField(first, "loggerWriter")!;

            LoggerFactory.LoggerDirectory = baseDirectory;

            ILogger second = "CachedHost".GetLogger(category);

            Assert.AreSame(first, second);
            Assert.AreSame(firstWriter, GetField(second, "loggerWriter")!);
            Assert.AreEqual(Path.Combine("..", "logs", category), LoggerReflection.GetFieldValue(firstWriter, LoggerReflection.LoggerWriterType, "directoryName"));
        }
        finally
        {
            LoggerFactory.LoggerDirectory = originalDirectory;
        }
    }

    [TestMethod]
    public void CategoryLoggerUsesRotatingLoggerWriter()
    {
        string category = scope.CreateCategory(nameof(CategoryLoggerUsesRotatingLoggerWriter));

        ILogger logger = "host".GetLogger(category);

        Assert.AreEqual(LoggerReflection.LoggerWriterType, GetField(logger, "loggerWriter")!.GetType());
    }

    [TestMethod]
    public void StringHostIsUsedVerbatimAsHostName()
    {
        string category = scope.CreateCategory(nameof(StringHostIsUsedVerbatimAsHostName));

        Assert.AreEqual("Mixed Case Host", GetField("Mixed Case Host".GetLogger(category), "hostName"));
        Assert.AreEqual(string.Empty, GetField(string.Empty.GetLogger(category), "hostName"));
    }

    [TestMethod]
    public void NumericHostsUseStringRepresentationAsHostName()
    {
        string category = scope.CreateCategory(nameof(NumericHostsUseStringRepresentationAsHostName));

        AssertNumericHostName((sbyte)-5, category);
        AssertNumericHostName((byte)5, category);
        AssertNumericHostName((short)-1234, category);
        AssertNumericHostName((ushort)1234, category);
        AssertNumericHostName(-123456, category);
        AssertNumericHostName(123456u, category);
        AssertNumericHostName(-1234567890123L, category);
        AssertNumericHostName(1234567890123UL, category);
        AssertNumericHostName(2f, category);
        AssertNumericHostName(3d, category);
        AssertNumericHostName(4m, category);
    }

    [TestMethod]
    public void TypeHostUsesSimpleTypeNameAsHostName()
    {
        string category = scope.CreateCategory(nameof(TypeHostUsesSimpleTypeNameAsHostName));

        Assert.AreEqual("String", GetField(typeof(string).GetLogger(category), "hostName"));
        Assert.AreEqual("Int32", GetField(typeof(int).GetLogger(category), "hostName"));
        Assert.AreEqual("List`1", GetField(typeof(List<>).GetLogger(category), "hostName"));
    }

    [TestMethod]
    public void OtherHostsUseRuntimeTypeNameAsHostName()
    {
        string category = scope.CreateCategory(nameof(OtherHostsUseRuntimeTypeNameAsHostName));

        Assert.AreEqual(nameof(SampleHost), GetField(new SampleHost().GetLogger(category), "hostName"));
        Assert.AreEqual(nameof(DerivedHost), GetField(new DerivedHost().GetLogger(category), "hostName"));
        Assert.AreEqual("Boolean", GetField(true.GetLogger(category), "hostName"));
        Assert.AreEqual("Char", GetField('x'.GetLogger(category), "hostName"));
        Assert.AreEqual(nameof(LoggerLevel), GetField(LoggerLevel.Info.GetLogger(category), "hostName"));
        Assert.AreEqual("DateTime", GetField(new DateTime(2026, 12, 26).GetLogger(category), "hostName"));
    }

    [TestMethod]
    public void ObjectHostsWithSameRuntimeTypeResolveToSameCachedLogger()
    {
        string category = scope.CreateCategory(nameof(ObjectHostsWithSameRuntimeTypeResolveToSameCachedLogger));
        SampleHost firstHost = new();
        SampleHost secondHost = new();

        ILogger first = firstHost.GetLogger(category);
        ILogger second = secondHost.GetLogger(category);

        Assert.AreEqual(GetField(first, "hostName"), GetField(second, "hostName"));
        Assert.AreSame(first, second);
    }

    [TestMethod]
    public void GetLoggerWithFileInfoReturnsSameInstanceForSameHostAndFullPath()
    {
        string root = scope.CreateTempDirectory(nameof(GetLoggerWithFileInfoReturnsSameInstanceForSameHostAndFullPath));
        FileInfo target = new(Path.Combine(root, "target.log"));

        ILogger first = "host".GetLogger(target);
        ILogger second = "host".GetLogger(new FileInfo(target.FullName));
        ILogger relative = "host".GetLogger(new FileInfo(Path.Combine(root, ".", "sub", "..", "target.log")));

        Assert.AreSame(first, second);
        Assert.AreSame(first, relative);
    }

    [TestMethod]
    public void GetLoggerWithFileInfoCachesUnderHostLengthPrefixedKey()
    {
        string root = scope.CreateTempDirectory(nameof(GetLoggerWithFileInfoCachesUnderHostLengthPrefixedKey));
        FileInfo target = new(Path.Combine(root, "cached.log"));
        const string host = "FileHost";

        ILogger logger = host.GetLogger(target);

        IDictionary loggerMaps = GetLoggerMaps();
        string expectedKey = $"file:{host.Length}:{host}{target.FullName}";

        Assert.IsTrue(loggerMaps.Contains(expectedKey), $"Expected cache key '{expectedKey}'.");
        Assert.AreSame(logger, loggerMaps[expectedKey]);
    }

    [TestMethod]
    public void GetLoggerWithFileInfoDistinguishesHostsAndPaths()
    {
        string root = scope.CreateTempDirectory(nameof(GetLoggerWithFileInfoDistinguishesHostsAndPaths));
        FileInfo firstTarget = new(Path.Combine(root, "first.log"));
        FileInfo secondTarget = new(Path.Combine(root, "second.log"));

        ILogger first = "HostA".GetLogger(firstTarget);
        ILogger otherHost = "HostB".GetLogger(firstTarget);
        ILogger otherTarget = "HostA".GetLogger(secondTarget);

        Assert.AreNotSame(first, otherHost);
        Assert.AreNotSame(first, otherTarget);
        Assert.AreNotSame(otherHost, otherTarget);
        Assert.AreNotSame(GetField(first, "loggerWriter"), GetField(otherTarget, "loggerWriter"));
        Assert.AreNotSame(GetField(first, "loggerWriter"), GetField(otherHost, "loggerWriter"));
    }

    [TestMethod]
    public void GetLoggerWithFileInfoUsesTargetWriterAndCreatesDirectory()
    {
        string root = scope.CreateTempDirectory(nameof(GetLoggerWithFileInfoUsesTargetWriterAndCreatesDirectory));
        string nestedDirectory = Path.Combine(root, "nested", "target");
        FileInfo target = new(Path.Combine(nestedDirectory, "target.log"));

        ILogger logger = "host".GetLogger(target);
        object writer = GetField(logger, "loggerWriter")!;

        Assert.IsTrue(Directory.Exists(nestedDirectory));
        Assert.AreEqual(LoggerReflection.TargetFileLoggerWriterType, writer.GetType());
        Assert.AreEqual(target.FullName, ((FileInfo)LoggerReflection.GetFieldValue(writer, LoggerReflection.TargetFileLoggerWriterType, "targetFileInfo")!).FullName);
    }

    [TestMethod]
    public void FileInfoAndCategoryLoggersForSameCategoryNameAreIndependent()
    {
        string category = scope.CreateCategory(nameof(FileInfoAndCategoryLoggersForSameCategoryNameAreIndependent));
        string root = scope.CreateTempDirectory(nameof(FileInfoAndCategoryLoggersForSameCategoryNameAreIndependent));
        FileInfo target = new(Path.Combine(root, "independent.log"));

        ILogger categoryLogger = "host".GetLogger(category);
        ILogger fileLogger = "host".GetLogger(target);

        Assert.AreNotSame(categoryLogger, fileLogger);
        Assert.AreNotSame(GetField(categoryLogger, "loggerWriter"), GetField(fileLogger, "loggerWriter"));
        Assert.AreEqual(LoggerReflection.LoggerWriterType, GetField(categoryLogger, "loggerWriter")!.GetType());
        Assert.AreEqual(LoggerReflection.TargetFileLoggerWriterType, GetField(fileLogger, "loggerWriter")!.GetType());
    }

    private static void AssertNumericHostName<T>(T host, string category)
        where T : notnull
    {
        ILogger logger = host.GetLogger(category);
        string expected = host.ToString() ?? string.Empty;

        Assert.AreEqual(expected, GetField(logger, "hostName"), $"Unexpected host name for {typeof(T).Name} value {expected}.");
    }

    private static IDictionary GetLoggerMaps()
    {
        return (IDictionary)LoggerReflection.GetFieldValue(null, LoggerReflection.LoggerHelperType, "LoggerMaps", isStatic: true)!;
    }

    private static object? GetField(object logger, string fieldName)
    {
        return LoggerReflection.GetFieldValue(logger, LoggerReflection.LoggerType, fieldName);
    }

    private class SampleHost;

    private sealed class DerivedHost : SampleHost;
}
