using System.Reflection;

namespace Polite.Tests.Logger;

/// <summary>
/// Verifies the serialization, reset, and validation behavior of the internal <c>LoggerItem</c> record.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class LoggerItemTests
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
    public void NewInstanceIsNotValidAndHasDefaultMetadata()
    {
        object item = LoggerReflection.CreateLoggerItem();

        Assert.IsFalse(GetIsValid(item));
        Assert.IsNull(LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "hostName"));
        Assert.IsNull(LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "format"));
        Assert.IsNull(LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "args"));

        object threadInfo = LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "threadInfo")!;
        Assert.AreEqual(0, (int)LoggerReflection.GetFieldValue(threadInfo, LoggerReflection.ThreadInfoType, "threadId")!);
        Assert.IsNull(LoggerReflection.GetFieldValue(threadInfo, LoggerReflection.ThreadInfoType, "threadName"));
    }

    [TestMethod]
    public void IsValidRequiresHostNameAndFormat()
    {
        object item = LoggerReflection.CreateLoggerItem();

        LoggerReflection.SetFieldValue(item, LoggerReflection.LoggerItemType, "hostName", "host");
        Assert.IsFalse(GetIsValid(item));

        LoggerReflection.SetFieldValue(item, LoggerReflection.LoggerItemType, "format", "message");
        Assert.IsTrue(GetIsValid(item));

        LoggerReflection.SetFieldValue(item, LoggerReflection.LoggerItemType, "hostName", null);
        Assert.IsFalse(GetIsValid(item));
    }

    [TestMethod]
    public void IsValidTreatsEmptyStringsAsPopulated()
    {
        object item = LoggerReflection.CreateLoggerItem();

        LoggerReflection.SetFieldValue(item, LoggerReflection.LoggerItemType, "hostName", string.Empty);
        LoggerReflection.SetFieldValue(item, LoggerReflection.LoggerItemType, "format", string.Empty);

        Assert.IsTrue(GetIsValid(item));
    }

    [TestMethod]
    public void ResetClearsRecordStateAndReusesThreadInfo()
    {
        object item = CreateItem("host", "format", [1], LoggerLevel.Error, new DateTime(2026, 12, 26, 12, 0, 0), 42, "worker");
        object threadInfo = LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "threadInfo")!;

        LoggerReflection.InvokeMethod(item, LoggerReflection.LoggerItemType, "Reset");

        Assert.IsNull(LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "hostName"));
        Assert.IsNull(LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "format"));
        Assert.IsNull(LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "args"));
        Assert.AreEqual(LoggerLevel.Info, LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "loggerLevel"));
        Assert.AreEqual(DateTime.MinValue, LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "currentDateTime"));
        Assert.AreSame(threadInfo, LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "threadInfo"));
        Assert.AreEqual(0, (int)LoggerReflection.GetFieldValue(threadInfo, LoggerReflection.ThreadInfoType, "threadId")!);
        Assert.IsNull(LoggerReflection.GetFieldValue(threadInfo, LoggerReflection.ThreadInfoType, "threadName"));
        Assert.IsFalse(GetIsValid(item));
    }

    [TestMethod]
    [DataRow(9, 5, 7, 8, "09:05:07.008")]
    [DataRow(0, 0, 0, 0, "00:00:00.000")]
    [DataRow(23, 59, 59, 999, "23:59:59.999")]
    [DataRow(1, 2, 3, 45, "01:02:03.045")]
    public void ToCharArrayFormatsTimestampWithMillisecondPrecision(int hour, int minute, int second, int millisecond, string expectedTimestamp)
    {
        object item = CreateItem("host", "message", null, LoggerLevel.Info, new DateTime(2026, 12, 26, hour, minute, second, millisecond), 5);

        string text = Serialize(item);

        Assert.AreEqual($"{expectedTimestamp}, Info,05,host,message", text);
    }

    [TestMethod]
    [DataRow(1, "Trace")]
    [DataRow(2, "Debug")]
    [DataRow(4, " Info")]
    [DataRow(8, " Warn")]
    [DataRow(16, "Error")]
    [DataRow(32, "Fatal")]
    [DataRow(99, "   99")]
    [DataRow(0, "    0")]
    [DataRow(-1, "   -1")]
    public void ToCharArrayFormatsSeverityLabels(int levelValue, string expectedLabel)
    {
        object item = CreateItem("host", "message", null, (LoggerLevel)levelValue, new DateTime(2026, 12, 26, 1, 2, 3, 4), 5);

        string text = Serialize(item);

        Assert.AreEqual($"01:02:03.004,{expectedLabel},05,host,message", text);
    }

    [TestMethod]
    [DataRow(7, null, "07")]
    [DataRow(0, null, "00")]
    [DataRow(99, null, "99")]
    [DataRow(100, null, "100")]
    [DataRow(1234, null, "1234")]
    [DataRow(-1, null, "-1")]
    [DataRow(7, "worker", "worker")]
    [DataRow(7, "", "07")]
    [DataRow(7, "   ", "07")]
    [DataRow(7, " named ", " named ")]
    public void ToCharArrayFormatsThreadNameOrIdentifier(int threadId, string? threadName, string expectedThread)
    {
        object item = CreateItem("host", "message", null, LoggerLevel.Info, new DateTime(2026, 12, 26, 1, 2, 3, 4), threadId, threadName);

        string text = Serialize(item);

        Assert.AreEqual($"01:02:03.004, Info,{expectedThread},host,message", text);
    }

    [TestMethod]
    public void ToCharArrayFormatsMessageWithArguments()
    {
        object item = CreateItem("host", "Value {0} at {1:D4}", [5, 7], LoggerLevel.Info, new DateTime(2026, 12, 26, 1, 2, 3, 4), 5);

        string text = Serialize(item);

        Assert.AreEqual("01:02:03.004, Info,05,host,Value 5 at 0007", text);
    }

    [TestMethod]
    public void ToCharArrayUsesFormatLiterallyWhenArgumentsAreEmpty()
    {
        object item = CreateItem("host", "plain {0} braces", [], LoggerLevel.Info, new DateTime(2026, 12, 26, 1, 2, 3, 4), 5);

        string text = Serialize(item);

        Assert.AreEqual("01:02:03.004, Info,05,host,plain {0} braces", text);
    }

    [TestMethod]
    public void ToCharArrayUsesFormatLiterallyWhenArgumentsAreNull()
    {
        object item = CreateItem("host", "plain {0} braces", null, LoggerLevel.Info, new DateTime(2026, 12, 26, 1, 2, 3, 4), 5);

        string text = Serialize(item);

        Assert.AreEqual("01:02:03.004, Info,05,host,plain {0} braces", text);
    }

    [TestMethod]
    [DataRow("{0} and {1}", 1, "only and [ FormatError ] {0} and {1} only")]
    [DataRow("{2}", 2, "[ FormatError ] {2} only value")]
    [DataRow("{", 1, "[ FormatError ] { only")]
    public void ToCharArrayFallsBackToRawContentWhenFormattingFails(string format, int argumentCount, string expectedMessage)
    {
        object[] pool = ["only", "value"];
        object[] arguments = pool[..argumentCount];
        object item = CreateItem("host", format, arguments, LoggerLevel.Error, new DateTime(2026, 12, 26, 1, 2, 3, 4), 5);

        string text = Serialize(item);

        Assert.AreEqual($"01:02:03.004,Error,05,host,{expectedMessage}", text);
    }

    [TestMethod]
    public void ToCharArrayResizesUndersizedBuffer()
    {
        object item = CreateItem("host", "message {0}", [new string('X', 128)], LoggerLevel.Info, new DateTime(2026, 12, 26, 1, 2, 3, 4), 5);
        char[] buffer = new char[4];

        (string text, char[] resultBuffer) = SerializeWithBuffer(item, buffer);

        Assert.IsTrue(resultBuffer.Length >= text.Length);
        Assert.AreEqual($"01:02:03.004, Info,05,host,message {new string('X', 128)}", text);
    }

    [TestMethod]
    public void ToCharArrayReusesLargeBufferAndOnlyWritesRecordLength()
    {
        object item = CreateItem("host", "short", null, LoggerLevel.Info, new DateTime(2026, 12, 26, 1, 2, 3, 4), 5);
        char[] buffer = new char[512];
        buffer[100] = 'Z';

        (string text, char[] resultBuffer) = SerializeWithBuffer(item, buffer);

        Assert.AreSame(buffer, resultBuffer);
        Assert.AreEqual("01:02:03.004, Info,05,host,short", text);
        Assert.AreEqual('Z', buffer[100]);
    }

    [TestMethod]
    public void ToCharArrayPreservesUnicodeContent()
    {
        object item = CreateItem("主机", "日志 {0} ✓ {1}", ["内容", 42], LoggerLevel.Warn, new DateTime(2026, 12, 26, 1, 2, 3, 4), 5, "工作线程");

        string text = Serialize(item);

        Assert.AreEqual("01:02:03.004, Warn,工作线程,主机,日志 内容 ✓ 42", text);
    }

    [TestMethod]
    public void ConsecutiveSerializationsDoNotLeakPreviousContent()
    {
        object first = CreateItem("firstHost", "first {0}", ["message"], LoggerLevel.Fatal, new DateTime(2026, 12, 26, 1, 2, 3, 4), 5);
        object second = CreateItem("secondHost", "second", null, LoggerLevel.Info, new DateTime(2026, 12, 26, 1, 2, 3, 4), 5);

        string firstText = Serialize(first);
        string secondText = Serialize(second);

        Assert.AreEqual("01:02:03.004,Fatal,05,firstHost,first message", firstText);
        Assert.AreEqual("01:02:03.004, Info,05,secondHost,second", secondText);
    }

    private static object CreateItem(string hostName, string format, object[]? args, LoggerLevel level, DateTime timestamp, int threadId, string? threadName = null)
    {
        object item = LoggerReflection.CreateLoggerItem();

        LoggerReflection.SetFieldValue(item, LoggerReflection.LoggerItemType, "hostName", hostName);
        LoggerReflection.SetFieldValue(item, LoggerReflection.LoggerItemType, "format", format);
        LoggerReflection.SetFieldValue(item, LoggerReflection.LoggerItemType, "args", args!);
        LoggerReflection.SetFieldValue(item, LoggerReflection.LoggerItemType, "loggerLevel", level);
        LoggerReflection.SetFieldValue(item, LoggerReflection.LoggerItemType, "currentDateTime", timestamp);

        object threadInfo = LoggerReflection.GetFieldValue(item, LoggerReflection.LoggerItemType, "threadInfo")!;
        LoggerReflection.SetFieldValue(threadInfo, LoggerReflection.ThreadInfoType, "threadId", threadId);
        LoggerReflection.SetFieldValue(threadInfo, LoggerReflection.ThreadInfoType, "threadName", threadName!);

        return item;
    }

    private static bool GetIsValid(object item)
    {
        return (bool)LoggerReflection.LoggerItemType.GetProperty("IsValid", BindingFlags.Instance | BindingFlags.Public)!.GetValue(item)!;
    }

    private static string Serialize(object item)
    {
        return SerializeWithBuffer(item, new char[256]).text;
    }

    private static (string text, char[] buffer) SerializeWithBuffer(object item, char[] buffer)
    {
        object?[] arguments = [buffer, 0];

        LoggerReflection.InvokeMethod(item, LoggerReflection.LoggerItemType, "ToCharArray", arguments);

        char[] resultBuffer = (char[])arguments[0]!;
        int length = (int)arguments[1]!;

        return (new string(resultBuffer, 0, length), resultBuffer);
    }
}
