using System.Globalization;
using System.Text;

namespace Polite.Tests.Logger;

/// <summary>
/// Verifies file selection, naming, rotation-index discovery, retention cleanup, and date rollover rules of the
/// internal <c>LoggerWriter</c>.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class LoggerWriterFileTests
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
    public void FileInitializeCreatesMissingDirectoryAndSelectsFirstIndex()
    {
        string directory = Path.Combine(scope.CreateTempDirectory(nameof(FileInitializeCreatesMissingDirectoryAndSelectsFirstIndex)), "a", "b");
        object writer = LoggerWriterTests.CreateDetachedWriter(directory, () => "entry");

        FileInfo selected = LoggerWriterTests.FileInitialize(writer, DateTime.Today);

        Assert.IsTrue(Directory.Exists(directory));
        Assert.AreEqual(Path.Combine(directory, "entry.1.log"), selected.FullName);
        Assert.IsFalse(selected.Exists);
        Assert.AreEqual(1, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex"));
        Assert.AreEqual(0L, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));
        Assert.AreEqual(selected.FullName, ((FileInfo)LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileInfo")!).FullName);
    }

    [TestMethod]
    public void FileInitializeReusesExistingFileAndSeedsSizeFromDisk()
    {
        string directory = scope.CreateTempDirectory(nameof(FileInitializeReusesExistingFileAndSeedsSizeFromDisk));
        string existingPath = Path.Combine(directory, "entry.1.log");
        File.WriteAllText(existingPath, "abc" + Environment.NewLine);
        long existingLength = new FileInfo(existingPath).Length;
        object writer = LoggerWriterTests.CreateDetachedWriter(directory, () => "entry");
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];

        FileInfo selected = LoggerWriterTests.FileInitialize(writer, DateTime.Today);

        Assert.AreEqual(existingPath, selected.FullName);
        Assert.AreEqual(existingLength, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));

        LoggerWriterTests.Notify(writer, "Host", "appended", [], LoggerLevel.Info);

        Assert.IsTrue(LoggerWriterTests.Write(writer, ref writeBuffer, ref charBuffer, DateTime.Today));

        string text = File.ReadAllText(existingPath, Encoding.UTF8);
        Assert.IsTrue(text.StartsWith("abc", StringComparison.Ordinal));
        string[] lines = LoggerTestScope.ReadLines(existingPath);
        Assert.AreEqual(2, lines.Length);
        Assert.AreEqual("abc", lines[0]);
        Assert.AreEqual("appended", LoggerTestScope.ParseLine(lines[1]).Message);
        Assert.AreEqual(new FileInfo(existingPath).Length, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));
    }

    [TestMethod]
    public void FileInitializeDiscoversHighestRotationIndexForMatchingDate()
    {
        string directory = scope.CreateTempDirectory(nameof(FileInitializeDiscoversHighestRotationIndexForMatchingDate));
        DateTime today = DateTime.Today;
        string date = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        File.WriteAllText(Path.Combine(directory, $"{date}.1.log"), "one");
        File.WriteAllText(Path.Combine(directory, $"{date}.4.log"), "four");
        File.WriteAllText(Path.Combine(directory, $"{today.AddDays(-1):yyyy-MM-dd}.9.log"), "other");
        File.WriteAllText(Path.Combine(directory, $"{date}.x.log"), "malformed");
        File.WriteAllText(Path.Combine(directory, "readme"), "ignored");
        object writer = LoggerWriterTests.CreateDetachedWriter(directory, () => date);

        FileInfo selected = LoggerWriterTests.FileInitialize(writer, today);

        Assert.AreEqual(Path.Combine(directory, $"{date}.4.log"), selected.FullName);
        Assert.AreEqual(4, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex"));
        Assert.AreEqual(4L, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));
    }

    [TestMethod]
    [DataRow("0", 1)]
    [DataRow("x", 1)]
    [DataRow("-3", 1)]
    public void FileInitializeCoercesInvalidDiscoveredIndexToOne(string existingIndex, int expectedIndex)
    {
        string directory = scope.CreateTempDirectory(nameof(FileInitializeCoercesInvalidDiscoveredIndexToOne));
        DateTime today = DateTime.Today;
        string date = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        File.WriteAllText(Path.Combine(directory, $"{date}.{existingIndex}.log"), "data");
        object writer = LoggerWriterTests.CreateDetachedWriter(directory, () => date);

        FileInfo selected = LoggerWriterTests.FileInitialize(writer, today);

        Assert.AreEqual(Path.Combine(directory, $"{date}.{expectedIndex}.log"), selected.FullName);
        Assert.AreEqual(expectedIndex, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex"));
    }

    [TestMethod]
    public void FileInitializeStartsAtOneWhenDirectoryHasOnlyOtherDates()
    {
        string directory = scope.CreateTempDirectory(nameof(FileInitializeStartsAtOneWhenDirectoryHasOnlyOtherDates));
        DateTime today = DateTime.Today;
        string date = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        File.WriteAllText(Path.Combine(directory, $"{today.AddDays(-1):yyyy-MM-dd}.7.log"), "other");
        object writer = LoggerWriterTests.CreateDetachedWriter(directory, () => date);

        FileInfo selected = LoggerWriterTests.FileInitialize(writer, today);

        Assert.AreEqual(Path.Combine(directory, $"{date}.1.log"), selected.FullName);
        Assert.AreEqual(1, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex"));
    }

    [TestMethod]
    public void FileInitializeIgnoresFilesWithUnexpectedSegmentCounts()
    {
        string directory = scope.CreateTempDirectory(nameof(FileInitializeIgnoresFilesWithUnexpectedSegmentCounts));
        DateTime today = DateTime.Today;
        string date = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        File.WriteAllText(Path.Combine(directory, $"{date}.8.log.bak"), "four-segments");
        File.WriteAllText(Path.Combine(directory, $"{date}.9"), "two-segments");
        object writer = LoggerWriterTests.CreateDetachedWriter(directory, () => date);

        FileInfo selected = LoggerWriterTests.FileInitialize(writer, today);

        Assert.AreEqual(Path.Combine(directory, $"{date}.1.log"), selected.FullName);
        Assert.AreEqual(1, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex"));
    }

    [TestMethod]
    public void CanUseThisFileReturnsFalseBeforeAnyFileIsSelected()
    {
        object writer = LoggerWriterTests.CreateDetachedWriter(scope.CreateTempDirectory(nameof(CanUseThisFileReturnsFalseBeforeAnyFileIsSelected)), () => "x");

        Assert.IsFalse(LoggerWriterTests.CanUseThisFile(writer, DateTime.Today));
    }

    [TestMethod]
    public void CanUseThisFileReturnsTrueForSelectedFileBelowLimit()
    {
        string directory = scope.CreateTempDirectory(nameof(CanUseThisFileReturnsTrueForSelectedFileBelowLimit));
        File.WriteAllText(Path.Combine(directory, "x.1.log"), "existing");
        object writer = LoggerWriterTests.CreateDetachedWriter(directory, () => "x");
        DateTime today = DateTime.Today;
        LoggerWriterTests.FileInitialize(writer, today);
        LoggerReflection.SetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize", LoggerTestScope.ExpectedMaxFileSize - 1);

        Assert.IsTrue(LoggerWriterTests.CanUseThisFile(writer, today));
        Assert.AreEqual(1, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex"));
        Assert.AreEqual(LoggerTestScope.ExpectedMaxFileSize - 1, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));
    }

    [TestMethod]
    public void CanUseThisFileResetsIndexAndReturnsFalseWhenDateChanges()
    {
        string directory = scope.CreateTempDirectory(nameof(CanUseThisFileResetsIndexAndReturnsFalseWhenDateChanges));
        object writer = LoggerWriterTests.CreateDetachedWriter(directory, () => "x");
        DateTime today = DateTime.Today;
        LoggerWriterTests.FileInitialize(writer, today);
        LoggerReflection.SetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex", 7);

        Assert.IsFalse(LoggerWriterTests.CanUseThisFile(writer, today.AddDays(1)));
        Assert.AreEqual(1, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex"));
        Assert.AreEqual(today.AddDays(1), LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentDataTimeDate"));
    }

    [TestMethod]
    public void CanUseThisFileResetsSizeAndReusesPathWhenFileWasDeletedExternally()
    {
        string directory = scope.CreateTempDirectory(nameof(CanUseThisFileResetsSizeAndReusesPathWhenFileWasDeletedExternally));
        object writer = LoggerWriterTests.CreateDetachedWriter(directory, () => "x");
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];
        DateTime today = DateTime.Today;
        LoggerWriterTests.FileInitialize(writer, today);
        LoggerWriterTests.Notify(writer, "Host", "line", [], LoggerLevel.Info);
        Assert.IsTrue(LoggerWriterTests.Write(writer, ref writeBuffer, ref charBuffer, today));

        string path = Path.Combine(directory, "x.1.log");
        Assert.IsTrue((long)LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize")! > 0);

        File.Delete(path);

        Assert.IsTrue(LoggerWriterTests.CanUseThisFile(writer, today));
        Assert.AreEqual(0L, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));
        Assert.AreEqual(path, ((FileInfo)LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileInfo")!).FullName);
    }

    [TestMethod]
    public void CanUseThisFileIncrementsIndexAndReturnsFalseAtSizeLimit()
    {
        string directory = scope.CreateTempDirectory(nameof(CanUseThisFileIncrementsIndexAndReturnsFalseAtSizeLimit));
        File.WriteAllText(Path.Combine(directory, "x.1.log"), "existing");
        object writer = LoggerWriterTests.CreateDetachedWriter(directory, () => "x");
        DateTime today = DateTime.Today;
        LoggerWriterTests.FileInitialize(writer, today);
        LoggerReflection.SetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex", 3);
        LoggerReflection.SetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize", LoggerTestScope.ExpectedMaxFileSize);

        Assert.IsFalse(LoggerWriterTests.CanUseThisFile(writer, today));
        Assert.AreEqual(4, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex"));
    }

    [TestMethod]
    public void WriteRecreatesDeletedFileOnSamePath()
    {
        string directory = scope.CreateTempDirectory(nameof(WriteRecreatesDeletedFileOnSamePath));
        object writer = LoggerWriterTests.CreateDetachedWriter(directory, () => "deleted");
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];
        DateTime today = DateTime.Today;
        string path = Path.Combine(directory, "deleted.1.log");

        LoggerWriterTests.Notify(writer, "Host", "first", [], LoggerLevel.Info);
        Assert.IsTrue(LoggerWriterTests.Write(writer, ref writeBuffer, ref charBuffer, today));
        File.Delete(path);

        LoggerWriterTests.Notify(writer, "Host", "second", [], LoggerLevel.Info);
        Assert.IsTrue(LoggerWriterTests.Write(writer, ref writeBuffer, ref charBuffer, today));

        Assert.IsTrue(File.Exists(path));
        string[] lines = LoggerTestScope.ReadLines(path);
        Assert.AreEqual(1, lines.Length);
        Assert.AreEqual("second", LoggerTestScope.ParseLine(lines[0]).Message);
        Assert.AreEqual(new FileInfo(path).Length, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));
        Assert.AreEqual(1, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex"));
    }

    [TestMethod]
    public void WriteStartsNewFileWhenCalendarDateChanges()
    {
        string directory = scope.CreateTempDirectory(nameof(WriteStartsNewFileWhenCalendarDateChanges));
        int generatorCalls = 0;
        object writer = LoggerWriterTests.CreateDetachedWriter(directory, () => $"run{++generatorCalls}");
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];
        DateTime today = DateTime.Today;

        LoggerWriterTests.Notify(writer, "Host", "day one", [], LoggerLevel.Info);
        Assert.IsTrue(LoggerWriterTests.Write(writer, ref writeBuffer, ref charBuffer, today));

        LoggerWriterTests.Notify(writer, "Host", "day two", [], LoggerLevel.Info);
        Assert.IsTrue(LoggerWriterTests.Write(writer, ref writeBuffer, ref charBuffer, today.AddDays(1)));

        Assert.AreEqual(2, generatorCalls);
        Assert.AreEqual(1, LoggerTestScope.ReadLines(Path.Combine(directory, "run1.1.log")).Length);
        string[] secondLines = LoggerTestScope.ReadLines(Path.Combine(directory, "run2.1.log"));
        Assert.AreEqual(1, secondLines.Length);
        Assert.AreEqual("day two", LoggerTestScope.ParseLine(secondLines[0]).Message);
        Assert.AreEqual(1, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex"));
        Assert.AreEqual(DateTime.Today.AddDays(1), LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentDataTimeDate"));
    }

    [TestMethod]
    public void WriteReusesSameFileWithinSameDateWithoutCallingGeneratorAgain()
    {
        string directory = scope.CreateTempDirectory(nameof(WriteReusesSameFileWithinSameDateWithoutCallingGeneratorAgain));
        int generatorCalls = 0;
        object writer = LoggerWriterTests.CreateDetachedWriter(directory, () => $"run{++generatorCalls}");
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];
        DateTime today = DateTime.Today;

        LoggerWriterTests.Notify(writer, "Host", "first", [], LoggerLevel.Info);
        Assert.IsTrue(LoggerWriterTests.Write(writer, ref writeBuffer, ref charBuffer, today));

        LoggerWriterTests.Notify(writer, "Host", "second", [], LoggerLevel.Info);
        Assert.IsTrue(LoggerWriterTests.Write(writer, ref writeBuffer, ref charBuffer, today));

        Assert.AreEqual(1, generatorCalls);
        string[] lines = LoggerTestScope.ReadLines(Path.Combine(directory, "run1.1.log"));
        Assert.AreEqual(2, lines.Length);
        Assert.AreEqual("first", LoggerTestScope.ParseLine(lines[0]).Message);
        Assert.AreEqual("second", LoggerTestScope.ParseLine(lines[1]).Message);
    }

    [TestMethod]
    [DataRow("report", "report")]
    [DataRow("report.log", "report")]
    [DataRow("report.LOG", "report")]
    [DataRow("report.txt", "report.txt")]
    [DataRow("archive.tar.log", "archive.tar")]
    [DataRow("folder/report.log", "report")]
    public void FileNameGeneratorNormalizesConfiguredName(string configured, string expected)
    {
        object writer = LoggerWriterTests.CreateDetachedWriter(scope.CreateTempDirectory(nameof(FileNameGeneratorNormalizesConfiguredName)), () => configured);

        string generated = (string)LoggerReflection.InvokeMethod(writer, LoggerReflection.LoggerWriterType, "FileNameGenerator")!;

        Assert.AreEqual(expected, generated);
    }

    [TestMethod]
    public void FileNameGeneratorFallsBackToCurrentDate()
    {
        object writer = LoggerWriterTests.CreateDetachedWriter(scope.CreateTempDirectory(nameof(FileNameGeneratorFallsBackToCurrentDate)), null);
        string before = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        string generated = (string)LoggerReflection.InvokeMethod(writer, LoggerReflection.LoggerWriterType, "FileNameGenerator")!;

        string after = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Assert.IsTrue(generated == before || generated == after, $"Expected '{before}' or '{after}', got '{generated}'.");
    }

    [TestMethod]
    [DataRow("app.1.log", true)]
    [DataRow("app.12.log", true)]
    [DataRow("2026-12-26.3.log", true)]
    [DataRow("app.1.LOG", true)]
    [DataRow("a.b.1.log", true)]
    [DataRow("app.01.log", true)]
    [DataRow("app.2147483647.log", true)]
    [DataRow("app.log", false)]
    [DataRow("app.0.log", false)]
    [DataRow("app.-1.log", false)]
    [DataRow("app.+1.log", false)]
    [DataRow("app.abc.log", false)]
    [DataRow("app.1.txt", false)]
    [DataRow(".1.log", false)]
    [DataRow("1.log", false)]
    [DataRow("app..log", false)]
    [DataRow("app. 1.log", false)]
    [DataRow("app.1e2.log", false)]
    [DataRow("app.2147483648.log", false)]
    [DataRow("app.1log", false)]
    [DataRow("app", false)]
    [DataRow("", false)]
    public void HasLoggerRotationSuffixMatchesOnlyPositiveNumericRotationSuffixes(string fileName, bool expected)
    {
        bool actual = (bool)LoggerReflection.InvokeStaticMethod(LoggerReflection.LoggerWriterType, "HasLoggerRotationSuffix", [fileName])!;

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void CleanupExpiredLogFilesDoesNothingWhenRetentionIsDisabled()
    {
        string directory = scope.CreateTempDirectory(nameof(CleanupExpiredLogFilesDoesNothingWhenRetentionIsDisabled));
        string oldFile = CreateFile(directory, "app.1.log", new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        InvokeCleanupExpiredLogFiles(directory, new DateTime(2026, 12, 26), 0);
        InvokeCleanupExpiredLogFiles(directory, new DateTime(2026, 12, 26), -1);

        Assert.IsTrue(File.Exists(oldFile));
    }

    [TestMethod]
    public void CleanupExpiredLogFilesIgnoresMissingDirectory()
    {
        string missing = Path.Combine(scope.CreateTempDirectory(nameof(CleanupExpiredLogFilesIgnoresMissingDirectory)), "missing");

        InvokeCleanupExpiredLogFiles(missing, new DateTime(2026, 12, 26), 2);

        Assert.IsFalse(Directory.Exists(missing));
    }

    [TestMethod]
    public void CleanupExpiredLogFilesDeletesOnlyExpiredRotatedLogFiles()
    {
        string directory = scope.CreateTempDirectory(nameof(CleanupExpiredLogFilesDeletesOnlyExpiredRotatedLogFiles));
        DateTime reference = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Local);
        int retentionDays = 2;
        DateTime cutoffUtc = new DateTime(reference.Year, reference.Month, reference.Day).ToUniversalTime().AddDays(-retentionDays);
        DateTime oldUtc = cutoffUtc.AddDays(-1);
        DateTime recentUtc = cutoffUtc.AddDays(1);

        string oldRotated = CreateFile(directory, "app.1.log", oldUtc);
        string oldRotatedUpper = CreateFile(directory, "app.2.LOG", oldUtc);
        string oldLeadingZero = CreateFile(directory, "app.01.log", oldUtc);
        string recentRotated = CreateFile(directory, "app.3.log", recentUtc);
        string freshRotated = CreateFile(directory, "app.4.log", DateTime.UtcNow);
        string oldUnrotated = CreateFile(directory, "app.log", oldUtc);
        string oldZeroIndex = CreateFile(directory, "app.0.log", oldUtc);
        string oldNegativeIndex = CreateFile(directory, "app.-1.log", oldUtc);
        string oldAlphaIndex = CreateFile(directory, "app.abc.log", oldUtc);
        string oldOtherExtension = CreateFile(directory, "app.1.txt", oldUtc);
        string oldUnrelated = CreateFile(directory, "notes.txt", oldUtc);

        string nestedDirectory = Path.Combine(directory, "nested");
        Directory.CreateDirectory(nestedDirectory);
        string nestedOldRotated = CreateFile(nestedDirectory, "app.1.log", oldUtc);

        InvokeCleanupExpiredLogFiles(directory, reference, retentionDays);

        Assert.IsFalse(File.Exists(oldRotated));
        Assert.IsFalse(File.Exists(oldRotatedUpper));
        Assert.IsFalse(File.Exists(oldLeadingZero));

        Assert.IsTrue(File.Exists(recentRotated));
        Assert.IsTrue(File.Exists(freshRotated));
        Assert.IsTrue(File.Exists(oldUnrotated));
        Assert.IsTrue(File.Exists(oldZeroIndex));
        Assert.IsTrue(File.Exists(oldNegativeIndex));
        Assert.IsTrue(File.Exists(oldAlphaIndex));
        Assert.IsTrue(File.Exists(oldOtherExtension));
        Assert.IsTrue(File.Exists(oldUnrelated));
        Assert.IsTrue(File.Exists(nestedOldRotated));
    }

    [TestMethod]
    public void CleanupExpiredLogFilesAppliesCutoffWithStrictComparison()
    {
        string directory = scope.CreateTempDirectory(nameof(CleanupExpiredLogFilesAppliesCutoffWithStrictComparison));
        DateTime reference = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Local);
        DateTime cutoffUtc = new DateTime(reference.Year, reference.Month, reference.Day).ToUniversalTime().AddDays(-2);
        string justExpired = CreateFile(directory, "edge.1.log", cutoffUtc.AddMinutes(-1));
        string justRetained = CreateFile(directory, "edge.2.log", cutoffUtc.AddMinutes(1));

        InvokeCleanupExpiredLogFiles(directory, reference, 2);

        Assert.IsFalse(File.Exists(justExpired));
        Assert.IsTrue(File.Exists(justRetained));
    }

    [TestMethod]
    public void CleanupExpiredLogFilesClampsCutoffToMinimumDateForLongRetention()
    {
        string directory = scope.CreateTempDirectory(nameof(CleanupExpiredLogFilesClampsCutoffToMinimumDateForLongRetention));
        string oldFile = CreateFile(directory, "app.1.log", new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        InvokeCleanupExpiredLogFiles(directory, new DateTime(2026, 12, 26), 1_000_000);

        Assert.IsTrue(File.Exists(oldFile));
    }

    [TestMethod]
    public void CleanupExpiredFilesIfNeededRunsAtMostOncePerCalendarDate()
    {
        string directory = scope.CreateTempDirectory(nameof(CleanupExpiredFilesIfNeededRunsAtMostOncePerCalendarDate));
        object writer = LoggerWriterTests.CreateDetachedWriter(directory, null);
        DateTime reference = new(2026, 12, 26, 10, 0, 0, DateTimeKind.Local);
        string first = CreateFile(directory, "app.1.log", new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        InvokeCleanupExpiredFilesIfNeeded(writer, reference);

        Assert.IsFalse(File.Exists(first));
        Assert.AreEqual(reference.Date, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "lastRetentionCleanupDate"));

        string second = CreateFile(directory, "app.2.log", new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        InvokeCleanupExpiredFilesIfNeeded(writer, reference.AddHours(5));

        Assert.IsTrue(File.Exists(second));
        Assert.AreEqual(reference.Date, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "lastRetentionCleanupDate"));

        InvokeCleanupExpiredFilesIfNeeded(writer, reference.AddDays(1));

        Assert.IsFalse(File.Exists(second));
        Assert.AreEqual(reference.AddDays(1).Date, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "lastRetentionCleanupDate"));
    }

    [TestMethod]
    public void CleanupExpiredFilesIfNeededUpdatesDateEvenWhenDirectoryIsMissing()
    {
        string directory = Path.Combine(scope.CreateTempDirectory(nameof(CleanupExpiredFilesIfNeededUpdatesDateEvenWhenDirectoryIsMissing)), "missing");
        object writer = LoggerWriterTests.CreateDetachedWriter(directory, null);
        DateTime reference = new(2026, 12, 26, 10, 0, 0, DateTimeKind.Local);

        InvokeCleanupExpiredFilesIfNeeded(writer, reference);

        Assert.IsFalse(Directory.Exists(directory));
        Assert.AreEqual(reference.Date, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "lastRetentionCleanupDate"));
    }

    private static string CreateFile(string directory, string fileName, DateTime lastWriteTimeUtc)
    {
        string path = Path.Combine(directory, fileName);

        File.WriteAllText(path, "content", Encoding.UTF8);
        File.SetLastWriteTimeUtc(path, lastWriteTimeUtc);

        return path;
    }

    private static void InvokeCleanupExpiredLogFiles(string directory, DateTime dateTime, int retentionDays)
    {
        LoggerReflection.InvokeStaticMethod(LoggerReflection.LoggerWriterType, "CleanupExpiredLogFiles", [directory, dateTime, retentionDays]);
    }

    private static void InvokeCleanupExpiredFilesIfNeeded(object writer, DateTime dateTime)
    {
        LoggerReflection.InvokeMethod(writer, LoggerReflection.LoggerWriterType, "CleanupExpiredFilesIfNeeded", [dateTime]);
    }
}
