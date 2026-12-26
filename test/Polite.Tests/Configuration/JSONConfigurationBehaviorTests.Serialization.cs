using System.Globalization;
using System.Text.Json;

namespace Polite.Tests.Configuration;

public abstract partial class JSONConfigurationBehaviorTests
{
    [TestMethod]
    public void StringLikeValuesAreStoredAsJsonStrings()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();
        Guid guid = Guid.Parse("8f14e45f-ceea-467a-9b3c-1a2b3c4d5e6f");
        DateTime dateTime = new(2026, 12, 26, 21, 43, 9, DateTimeKind.Unspecified);
        DateTimeOffset dateTimeOffset = new(2026, 12, 26, 21, 43, 9, TimeSpan.FromHours(8));
        TimeSpan timeSpan = new(1, 30, 0);

        configuration.Write("text", "hello");
        configuration.Write("letter", 'Z');
        configuration.Write("dateTime", dateTime);
        configuration.Write("dateTimeOffset", dateTimeOffset);
        configuration.Write("timeSpan", timeSpan);
        configuration.Write("guid", guid);
        configuration.Write("enum", DayOfWeek.Friday);
        configuration.Write("nullableEnum", (DayOfWeek?)DayOfWeek.Monday);
        configuration.Write("nullableGuid", (Guid?)guid);

        using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(path)))
        {
            JsonElement root = document.RootElement;
            string[] stringKeys = ["text", "letter", "dateTime", "dateTimeOffset", "timeSpan", "guid", "enum", "nullableEnum", "nullableGuid"];
            foreach (string key in stringKeys)
            {
                Assert.AreEqual(JsonValueKind.String, root.GetProperty(key).ValueKind, key);
            }

            Assert.AreEqual("hello", root.GetProperty("text").GetString());
            Assert.AreEqual("Z", root.GetProperty("letter").GetString());
            Assert.AreEqual("12/26/2026 21:43:09", root.GetProperty("dateTime").GetString());
            Assert.AreEqual("12/26/2026 21:43:09 +08:00", root.GetProperty("dateTimeOffset").GetString());
            Assert.AreEqual("01:30:00", root.GetProperty("timeSpan").GetString());
            Assert.AreEqual(guid.ToString(), root.GetProperty("guid").GetString());
            Assert.AreEqual("Friday", root.GetProperty("enum").GetString());
            Assert.AreEqual("Monday", root.GetProperty("nullableEnum").GetString());
            Assert.AreEqual(guid.ToString(), root.GetProperty("nullableGuid").GetString());
        }

        Assert.AreEqual("hello", configuration.Read<string>("text"));
        Assert.AreEqual('Z', configuration.Read<char>("letter"));
        Assert.AreEqual(dateTime, configuration.Read<DateTime>("dateTime"));
        Assert.AreEqual(dateTimeOffset, configuration.Read<DateTimeOffset>("dateTimeOffset"));
        Assert.AreEqual(timeSpan, configuration.Read<TimeSpan>("timeSpan"));
        Assert.AreEqual(guid, configuration.Read<Guid>("guid"));
        Assert.AreEqual(DayOfWeek.Friday, configuration.Read<DayOfWeek>("enum"));
        Assert.AreEqual(DayOfWeek.Monday, configuration.Read<DayOfWeek?>("nullableEnum"));
        Assert.AreEqual(guid, configuration.Read<Guid?>("nullableGuid"));
    }

    [TestMethod]
    public void PrimitiveValuesAreStoredAsJsonPrimitives()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();

        configuration.Write("boolTrue", true);
        configuration.Write("boolFalse", false);
        configuration.Write("byte", byte.MaxValue);
        configuration.Write("sbyte", sbyte.MinValue);
        configuration.Write("short", short.MinValue);
        configuration.Write("ushort", ushort.MaxValue);
        configuration.Write("int", int.MinValue);
        configuration.Write("uint", uint.MaxValue);
        configuration.Write("long", long.MinValue);
        configuration.Write("ulong", ulong.MaxValue);
        configuration.Write("decimal", 1234567890.123456789m);
        configuration.Write("double", 0.1d + 0.2d);
        configuration.Write("float", 0.1f);
        configuration.Write("nullableInt", (int?)42);

        using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(path)))
        {
            JsonElement root = document.RootElement;
            Assert.AreEqual(JsonValueKind.True, root.GetProperty("boolTrue").ValueKind);
            Assert.AreEqual(JsonValueKind.False, root.GetProperty("boolFalse").ValueKind);

            string[] numberKeys = ["byte", "sbyte", "short", "ushort", "int", "uint", "long", "ulong", "decimal", "double", "float", "nullableInt"];
            foreach (string key in numberKeys)
            {
                Assert.AreEqual(JsonValueKind.Number, root.GetProperty(key).ValueKind, key);
            }

            Assert.AreEqual(long.MinValue, root.GetProperty("long").GetInt64());
            Assert.AreEqual(ulong.MaxValue, root.GetProperty("ulong").GetUInt64());
            Assert.AreEqual(0.1d + 0.2d, root.GetProperty("double").GetDouble());
        }

        Assert.IsTrue(configuration.Read<bool>("boolTrue"));
        Assert.IsFalse(configuration.Read<bool>("boolFalse"));
        Assert.AreEqual(byte.MaxValue, configuration.Read<byte>("byte"));
        Assert.AreEqual(sbyte.MinValue, configuration.Read<sbyte>("sbyte"));
        Assert.AreEqual(short.MinValue, configuration.Read<short>("short"));
        Assert.AreEqual(ushort.MaxValue, configuration.Read<ushort>("ushort"));
        Assert.AreEqual(int.MinValue, configuration.Read<int>("int"));
        Assert.AreEqual(uint.MaxValue, configuration.Read<uint>("uint"));
        Assert.AreEqual(long.MinValue, configuration.Read<long>("long"));
        Assert.AreEqual(ulong.MaxValue, configuration.Read<ulong>("ulong"));
        Assert.AreEqual(1234567890.123456789m, configuration.Read<decimal>("decimal"));
        Assert.AreEqual(0.1d + 0.2d, configuration.Read<double>("double"));
        Assert.AreEqual(0.1f, configuration.Read<float>("float"));
        Assert.AreEqual(42, configuration.Read<int?>("nullableInt"));
    }

    [TestMethod]
    public void FloatingPointBoundariesRoundTrip()
    {
        IConfiguration configuration = CreateInTemp();

        configuration.Write("doubleMax", double.MaxValue);
        configuration.Write("doubleMin", double.MinValue);
        configuration.Write("doubleEpsilon", double.Epsilon);
        configuration.Write("floatMax", float.MaxValue);
        configuration.Write("floatMin", float.MinValue);
        configuration.Write("floatEpsilon", float.Epsilon);

        Assert.AreEqual(double.MaxValue, configuration.Read<double>("doubleMax"));
        Assert.AreEqual(double.MinValue, configuration.Read<double>("doubleMin"));
        Assert.AreEqual(double.Epsilon, configuration.Read<double>("doubleEpsilon"));
        Assert.AreEqual(float.MaxValue, configuration.Read<float>("floatMax"));
        Assert.AreEqual(float.MinValue, configuration.Read<float>("floatMin"));
        Assert.AreEqual(float.Epsilon, configuration.Read<float>("floatEpsilon"));
    }

    [TestMethod]
    public void NonFiniteFloatingPointValuesThrowFormatException()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();

        Assert.ThrowsExactly<FormatException>(() => configuration.Write("double", double.NaN));
        Assert.ThrowsExactly<FormatException>(() => configuration.Write("double", double.PositiveInfinity));
        Assert.ThrowsExactly<FormatException>(() => configuration.Write("double", double.NegativeInfinity));
        Assert.ThrowsExactly<FormatException>(() => configuration.Write("float", float.NaN));
        Assert.ThrowsExactly<FormatException>(() => configuration.Write("float", float.PositiveInfinity));
        Assert.ThrowsExactly<FormatException>(() => configuration.Write("float", float.NegativeInfinity));

        Assert.IsFalse(File.Exists(path));
    }

    [TestMethod]
    public void ValuesAreFormattedAndParsedWithInvariantCulture()
    {
        string path = CreatePath();
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        CultureInfo originalUICulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
            CultureInfo.CurrentUICulture = new CultureInfo("fr-FR");

            IConfiguration configuration = CreateInTemp();
            configuration.Write("double", 1.5d);
            configuration.Write("decimal", 2.25m);
            configuration.Write("dateTime", new DateTime(2026, 12, 26, 21, 43, 9));

            string jsonText = File.ReadAllText(path);
            StringAssert.Contains(jsonText, "\"double\": 1.5");
            StringAssert.Contains(jsonText, "\"decimal\": 2.25");
            StringAssert.Contains(jsonText, "\"dateTime\": \"12/26/2026 21:43:09\"");

            Assert.AreEqual(1.5d, configuration.Read<double>("double"));
            Assert.AreEqual(2.25m, configuration.Read<decimal>("decimal"));
            Assert.AreEqual(new DateTime(2026, 12, 26, 21, 43, 9), configuration.Read<DateTime>("dateTime"));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUICulture;
        }
    }

    [TestMethod]
    public void WrittenJsonIsIndentedWithoutEscapingUnicode()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();

        configuration.Write("server.port", 8080);
        configuration.Write("server.name", "测试<>&'");

        string expected =
            "{"
            + Environment.NewLine
            + "  \"server\": {"
            + Environment.NewLine
            + "    \"port\": 8080,"
            + Environment.NewLine
            + "    \"name\": \"测试<>&'\""
            + Environment.NewLine
            + "  }"
            + Environment.NewLine
            + "}";
        Assert.AreEqual(expected, File.ReadAllText(path));
    }

    [TestMethod]
    public void WrittenJsonEscapesSpecialCharacters()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();
        const string value = "quote\"backslash\\tab\tnewline\nreturn\rformfeed\fbackspace\bunit\u0001";

        configuration.Write("escaped", value);

        string jsonText = File.ReadAllText(path);
        StringAssert.Contains(jsonText, "\\\"");
        StringAssert.Contains(jsonText, "\\\\");
        StringAssert.Contains(jsonText, "\\t");
        StringAssert.Contains(jsonText, "\\n");
        StringAssert.Contains(jsonText, "\\r");
        StringAssert.Contains(jsonText, "\\f");
        StringAssert.Contains(jsonText, "\\b");
        StringAssert.Contains(jsonText, "\\u0001");

        using JsonDocument document = JsonDocument.Parse(jsonText);
        Assert.AreEqual(value, document.RootElement.GetProperty("escaped").GetString());
        Assert.AreEqual(value, configuration.Read<string>("escaped"));
    }

    [TestMethod]
    public void UnicodeAndEmojiRoundTripThroughFile()
    {
        IConfiguration configuration = CreateInTemp();
        const string value = "中文测试😀混合文本";

        configuration.Write("text", value);

        Assert.AreEqual(value, configuration.Read<string>("text"));
        IConfiguration reloaded = CreateAt(CreatePath());
        Assert.AreEqual(value, reloaded.Read<string>("text"));
    }

    [TestMethod]
    public void ReadResolvesJsonEscapeSequencesFromFile()
    {
        string path = CreatePath();
        File.WriteAllText(path, "{\"text\": \"\\u4e2d\\u6587\", \"path\": \"a\\/b\", \"lines\": \"one\\ntwo\", \"quote\": \"say \\\"hi\\\"\", \"emoji\": \"\\uD83D\\uDE00\"}");
        IConfiguration configuration = CreateInTemp();

        Assert.AreEqual("中文", configuration.Read<string>("text"));
        Assert.AreEqual("a/b", configuration.Read<string>("path"));
        Assert.AreEqual("one\ntwo", configuration.Read<string>("lines"));
        Assert.AreEqual("say \"hi\"", configuration.Read<string>("quote"));
        Assert.AreEqual("😀", configuration.Read<string>("emoji"));
    }

    [TestMethod]
    public void StoredValuesAreConvertedToRequestedType()
    {
        string path = CreatePath();
        File.WriteAllText(path, "{\"number\": 123, \"text\": \"456\", \"flag\": true, \"decimal\": 1.5, \"exponent\": 1e3, \"enum\": \"Friday\", \"numericEnum\": 5}");
        IConfiguration configuration = CreateInTemp();

        Assert.AreEqual("123", configuration.Read<string>("number"));
        Assert.AreEqual(123L, configuration.Read<long>("number"));
        Assert.AreEqual(123m, configuration.Read<decimal>("number"));
        Assert.AreEqual(123d, configuration.Read<double>("number"));
        Assert.AreEqual(456, configuration.Read<int>("text"));
        Assert.AreEqual("true", configuration.Read<string>("flag"));
        Assert.IsTrue(configuration.Read<bool>("flag"));
        Assert.AreEqual(1.5m, configuration.Read<decimal>("decimal"));
        Assert.AreEqual(1000d, configuration.Read<double>("exponent"));
        Assert.AreEqual(DayOfWeek.Friday, configuration.Read<DayOfWeek>("enum"));
        Assert.AreEqual(DayOfWeek.Friday, configuration.Read<DayOfWeek>("numericEnum"));
    }

    [TestMethod]
    public void InvalidStoredTextThrowsWhenRead()
    {
        File.WriteAllText(CreatePath(), "{\"text\": \"not-a-number\", \"enum\": \"Funday\"}");
        IConfiguration configuration = CreateInTemp();

        Assert.ThrowsExactly<ArgumentException>(() => configuration.Read<int>("text"));
        Assert.ThrowsExactly<FormatException>(() => configuration.Read<DayOfWeek>("enum"));
    }

    [TestMethod]
    [DataRow("{\"a\": 1}")]
    [DataRow("{ \"a\" : 1 , \"b\" : { \"c\" : 2 } }")]
    [DataRow("{\"a\": -0.5, \"b\": 1e3, \"c\": 2E-2}")]
    [DataRow("{\"a\": 1e400}")]
    [DataRow("{\"a\": \"\"}")]
    [DataRow("{\"a\": {}}")]
    public void ValidJsonEdgeCasesAreAccepted(string content)
    {
        string path = CreatePath();
        File.WriteAllText(path, content);

        IConfiguration configuration = CreateAt(path);

        Assert.IsNotNull(configuration);
        configuration.Write("marker", true);
        Assert.IsTrue(configuration.Read<bool>("marker"));
    }

    [TestMethod]
    public void ValidNumericFormatsAreParsed()
    {
        File.WriteAllText(CreatePath(), "{\"negative\": -0.5, \"exponent\": 1e3, \"negativeExponent\": 2E-2, \"zero\": -0}");
        IConfiguration configuration = CreateInTemp();

        Assert.AreEqual(-0.5d, configuration.Read<double>("negative"));
        Assert.AreEqual(1000d, configuration.Read<double>("exponent"));
        Assert.AreEqual(0.02d, configuration.Read<double>("negativeExponent"));
        Assert.AreEqual(0, configuration.Read<int>("zero"));
    }

    [TestMethod]
    [DataRow("{")]
    [DataRow("{\"a\":}")]
    [DataRow("{\"a\":1")]
    [DataRow("{\"a\" 1}")]
    [DataRow("{a:1}")]
    [DataRow("{\"a\":1,}")]
    [DataRow("{\"a\":1} extra")]
    [DataRow("{\"a\":1 \"b\":2}")]
    [DataRow("{\"a\":[1]}")]
    [DataRow("{\"a\":{\"b\":[true]}}")]
    [DataRow("[1,2]")]
    [DataRow("[]")]
    [DataRow("42")]
    [DataRow("\"text\"")]
    [DataRow("true")]
    [DataRow("null")]
    [DataRow("{\"a\":01}")]
    [DataRow("{\"a\":+1}")]
    [DataRow("{\"a\":.5}")]
    [DataRow("{\"a\":1.}")]
    [DataRow("{\"a\":1e}")]
    [DataRow("{\"a\":tru}")]
    [DataRow("{\"a\":NaN}")]
    [DataRow("{\"a\":Infinity}")]
    [DataRow("{\"a\":\"unterminated}")]
    [DataRow("{\"a\":\"bad\\qescape\"}")]
    [DataRow("{\"a\":\"raw\ncontrol\"}")]
    [DataRow("{/*comment*/\"a\":1}")]
    [DataRow("{\"a\":1 // comment\n}")]
    [DataRow("}")]
    [DataRow("{\"a\":{\"b\":1]")]
    public void MalformedJsonThrowsFormatException(string content)
    {
        string path = CreatePath();
        File.WriteAllText(path, content);

        Assert.ThrowsExactly<FormatException>(() => CreateConfiguration(new FileInfo(path), false));
    }

    [TestMethod]
    public void NullFileInfoThrowsArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => CreateConfiguration(null!, false));
    }
}
