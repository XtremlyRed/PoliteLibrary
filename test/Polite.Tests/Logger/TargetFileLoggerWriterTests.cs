using System.Collections;
using System.Text;

namespace Polite.Tests.Logger;

/// <summary>
/// Verifies the fixed-target behavior of the internal <c>TargetFileLoggerWriter</c>.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class TargetFileLoggerWriterTests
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
    public void ConstructorCreatesTargetDirectoryAndRegistersWriter()
    {
        string root = scope.CreateTempDirectory(nameof(ConstructorCreatesTargetDirectoryAndRegistersWriter));
        string targetDirectory = Path.Combine(root, "nested", "target");
        FileInfo target = new(Path.Combine(targetDirectory, "output.log"));

        object writer = (object)Activator.CreateInstance(LoggerReflection.TargetFileLoggerWriterType, [target])!;

        try
        {
            Assert.IsTrue(Directory.Exists(targetDirectory));
            Assert.IsFalse(File.Exists(target.FullName));
            Assert.AreEqual(target.FullName, ((FileInfo)LoggerReflection.GetFieldValue(writer, LoggerReflection.TargetFileLoggerWriterType, "targetFileInfo")!).FullName);
            Assert.IsNull(LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "directoryName"));
            Assert.IsNull(LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "logFileNameGenerator"));

            IEnumerable<object> writers = ((IEnumerable)LoggerReflection.GetFieldValue(null, LoggerReflection.LoggerHelperType, "LoggerWrites", isStatic: true)!).Cast<object>();
            Assert.IsTrue(writers.Contains(writer));
        }
        finally
        {
            LoggerWriterTests.Unregister(writer);
        }
    }

    [TestMethod]
    public void FileInitializeAlwaysReturnsFixedTargetWithoutCreatingFile()
    {
        string root = scope.CreateTempDirectory(nameof(FileInitializeAlwaysReturnsFixedTargetWithoutCreatingFile));
        FileInfo target = new(Path.Combine(root, "fixed.log"));
        object writer = LoggerWriterTests.CreateDetachedTargetWriter(target);

        FileInfo first = LoggerWriterTests.FileInitialize(writer, new DateTime(2026, 12, 26));
        FileInfo second = LoggerWriterTests.FileInitialize(writer, new DateTime(2027, 1, 1));

        Assert.AreEqual(target.FullName, first.FullName);
        Assert.AreEqual(target.FullName, second.FullName);
        Assert.IsFalse(File.Exists(target.FullName));
        Assert.AreEqual(0, Directory.GetFiles(root).Length);
    }

    [TestMethod]
    public void WriteCreatesTargetFileAndAppendsAcrossCalls()
    {
        string root = scope.CreateTempDirectory(nameof(WriteCreatesTargetFileAndAppendsAcrossCalls));
        FileInfo target = new(Path.Combine(root, "output.log"));
        object writer = LoggerWriterTests.CreateDetachedTargetWriter(target);
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];

        LoggerWriterTests.Notify(writer, "Host", "first", [], LoggerLevel.Info);
        Assert.IsTrue(LoggerWriterTests.Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));
        Assert.IsTrue(File.Exists(target.FullName));

        LoggerWriterTests.Notify(writer, "Host", "second", [], LoggerLevel.Warn);
        Assert.IsTrue(LoggerWriterTests.Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));

        string[] lines = LoggerTestScope.ReadLines(target.FullName);
        Assert.AreEqual(2, lines.Length);
        Assert.AreEqual("first", LoggerTestScope.ParseLine(lines[0]).Message);
        Assert.AreEqual(" Info", LoggerTestScope.ParseLine(lines[0]).Level);
        Assert.AreEqual("second", LoggerTestScope.ParseLine(lines[1]).Message);
        Assert.AreEqual(" Warn", LoggerTestScope.ParseLine(lines[1]).Level);
        Assert.AreEqual(new FileInfo(target.FullName).Length, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));
    }

    [TestMethod]
    public void WriteAppendsToOversizedTargetFileWithoutRotating()
    {
        string root = scope.CreateTempDirectory(nameof(WriteAppendsToOversizedTargetFileWithoutRotating));
        string targetPath = Path.Combine(root, "single.log");
        File.WriteAllBytes(targetPath, Enumerable.Repeat((byte)'x', (int)LoggerTestScope.ExpectedMaxFileSize + 1024).ToArray());
        object writer = LoggerWriterTests.CreateDetachedTargetWriter(new FileInfo(targetPath));
        byte[] writeBuffer = new byte[2048];
        char[] charBuffer = new char[2048];
        long lengthBefore = new FileInfo(targetPath).Length;

        LoggerWriterTests.Notify(writer, "Host", "appended after limit", [], LoggerLevel.Info);
        Assert.IsTrue(LoggerWriterTests.Write(writer, ref writeBuffer, ref charBuffer, DateTime.Now));

        string[] files = Directory.GetFiles(root);
        Assert.AreEqual(1, files.Length);
        Assert.AreEqual(targetPath, files[0]);

        string text = File.ReadAllText(targetPath, Encoding.UTF8);
        Assert.IsTrue(text.EndsWith($"appended after limit{Environment.NewLine}", StringComparison.Ordinal));
        Assert.IsTrue(new FileInfo(targetPath).Length > lengthBefore);
        Assert.AreEqual(-1, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "maxFileIndex"));
        Assert.AreEqual(new FileInfo(targetPath).Length - lengthBefore, LoggerReflection.GetFieldValue(writer, LoggerReflection.LoggerWriterType, "currentFileSize"));
    }

    [TestMethod]
    public void NotifyFiltersBelowConfiguredMinimumLevel()
    {
        string root = scope.CreateTempDirectory(nameof(NotifyFiltersBelowConfiguredMinimumLevel));
        object writer = LoggerWriterTests.CreateDetachedTargetWriter(new FileInfo(Path.Combine(root, "filtered.log")));

        LoggerWriterTests.Notify(writer, "Host", "trace", [], LoggerLevel.Trace);
        LoggerWriterTests.Notify(writer, "Host", "debug", [], LoggerLevel.Debug);
        Assert.AreEqual(0, LoggerWriterTests.GetQueueCount(writer));

        LoggerWriterTests.Notify(writer, "Host", "info", [], LoggerLevel.Info);
        Assert.AreEqual(1, LoggerWriterTests.GetQueueCount(writer));
    }
}
