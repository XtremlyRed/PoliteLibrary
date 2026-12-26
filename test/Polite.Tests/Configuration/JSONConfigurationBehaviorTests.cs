using System.Diagnostics;
using System.Text.Json;

namespace Polite.Tests.Configuration;

/// <summary>
/// Defines the behavioral contract shared by every JSON configuration implementation. Derived classes supply
/// the implementation under test so identical assertions verify parity across target frameworks.
/// </summary>
public abstract partial class JSONConfigurationBehaviorTests
{
    private readonly List<IDisposable> disposables = [];
    private string rootDirectory = null!;

    protected abstract IConfiguration CreateConfiguration(FileInfo configPath, bool autoMonitor);

    [TestInitialize]
    public void Initialize()
    {
        rootDirectory = Path.Combine(Path.GetTempPath(), "Polite.Tests", "Configuration", GetType().Name, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(rootDirectory);
    }

    [TestCleanup]
    public void Cleanup()
    {
        foreach (IDisposable disposable in disposables)
        {
            try
            {
                disposable.Dispose();
            }
            catch
            {
                // Cleanup must not mask test failures when disposal already happened.
            }
        }

        disposables.Clear();

        try
        {
            Directory.Delete(rootDirectory, recursive: true);
        }
        catch
        {
            // A lingering file watcher can briefly hold the directory; leaving the temp folder is acceptable.
        }
    }

    protected string CreatePath(string fileName = "config.json")
    {
        return Path.Combine(rootDirectory, fileName);
    }

    protected IConfiguration CreateAt(string filePath, bool autoMonitor = false)
    {
        IConfiguration configuration = CreateConfiguration(new FileInfo(filePath), autoMonitor);
        if (configuration is IDisposable disposable)
        {
            disposables.Add(disposable);
        }

        return configuration;
    }

    protected IConfiguration CreateInTemp(string fileName = "config.json", bool autoMonitor = false)
    {
        return CreateAt(CreatePath(fileName), autoMonitor);
    }

    protected static bool WaitUntil(Func<bool> condition, int timeoutMilliseconds = 5000)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        while (stopwatch.ElapsedMilliseconds < timeoutMilliseconds)
        {
            if (condition())
            {
                return true;
            }

            Thread.Sleep(50);
        }

        return condition();
    }

    [TestMethod]
    public void ReadMissingKeyReturnsTypeDefault()
    {
        IConfiguration configuration = CreateInTemp();

        Assert.IsNull(configuration.Read<string>("missing"));
        Assert.AreEqual(0, configuration.Read<int>("missing"));
        Assert.IsFalse(configuration.Read<bool>("missing"));
        Assert.IsNull(configuration.Read<int?>("missing"));
        Assert.AreEqual(0d, configuration.Read<double>("missing"));
        Assert.AreEqual(Guid.Empty, configuration.Read<Guid>("missing"));
        Assert.IsNull(configuration.Read<DayOfWeek?>("missing"));
        Assert.AreEqual(0, configuration.Read<int>("missing.nested"));
    }

    [TestMethod]
    public void ReadFallbackPersistsMissingValue()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();

        Assert.AreEqual(42, configuration.Read("server.port", 42));
        Assert.AreEqual("polite", configuration.Read("server.name", "polite"));

        Assert.IsTrue(File.Exists(path));
        using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(path)))
        {
            JsonElement server = document.RootElement.GetProperty("server");
            Assert.AreEqual(42, server.GetProperty("port").GetInt32());
            Assert.AreEqual("polite", server.GetProperty("name").GetString());
        }

        IConfiguration reloaded = CreateAt(path);
        Assert.AreEqual(42, reloaded.Read<int>("server.port"));
        Assert.AreEqual("polite", reloaded.Read<string>("server.name"));
    }

    [TestMethod]
    public void ReadFallbackReturnsExistingValueWithoutWritingFallback()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();
        configuration.Write("server.port", 8080);

        Assert.AreEqual(8080, configuration.Read("server.port", 9090));

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        Assert.AreEqual(8080, document.RootElement.GetProperty("server").GetProperty("port").GetInt32());
    }

    [TestMethod]
    public void ReadFallbackDoesNotReplaceExistingNullValue()
    {
        string path = CreatePath();
        File.WriteAllText(path, "{\"nullable\": null}");
        IConfiguration configuration = CreateInTemp();

        Assert.IsNull(configuration.Read<string>("nullable", "fallback"));
        Assert.AreEqual(0, configuration.Read("nullable", 7));

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        Assert.AreEqual(JsonValueKind.Null, document.RootElement.GetProperty("nullable").ValueKind);
    }

    [TestMethod]
    public void ReadFallbackDoesNotReplaceExistingObjectValue()
    {
        string path = CreatePath();
        File.WriteAllText(path, "{\"server\": {\"port\": 8080}}");
        IConfiguration configuration = CreateInTemp();

        Assert.AreEqual(0, configuration.Read("server", 7));
        Assert.IsNull(configuration.Read<string>("server", "fallback"));

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        Assert.AreEqual(8080, document.RootElement.GetProperty("server").GetProperty("port").GetInt32());
    }

    [TestMethod]
    public void ReadReturnsDefaultWhenPathDoesNotResolveToScalar()
    {
        File.WriteAllText(CreatePath(), "{\"scalar\": 1, \"nothing\": null, \"server\": {\"port\": 8080}}");
        IConfiguration configuration = CreateInTemp();

        Assert.AreEqual(0, configuration.Read<int>("scalar.child"));
        Assert.AreEqual(0, configuration.Read<int>("nothing.child"));
        Assert.AreEqual(0, configuration.Read<int>("server.port.child"));
        Assert.IsNull(configuration.Read<string>("server"));
        Assert.AreEqual(0, configuration.Read<int>("server"));
        Assert.IsNull(configuration.Read<string>("nothing"));
        Assert.IsNull(configuration.Read<string>("absent.child"));
    }

    [TestMethod]
    public void WriteCreatesMissingNestedObjects()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();

        configuration.Write("server.http.port", 8080);

        Assert.AreEqual(8080, configuration.Read<int>("server.http.port"));
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        Assert.AreEqual(8080, document.RootElement.GetProperty("server").GetProperty("http").GetProperty("port").GetInt32());
    }

    [TestMethod]
    public void WriteReplacesScalarIntermediateWithObject()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();
        configuration.Write("server", 5);

        configuration.Write("server.port", 8080);

        Assert.AreEqual(8080, configuration.Read<int>("server.port"));
        Assert.AreEqual(0, configuration.Read<int>("server"));
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        Assert.AreEqual(JsonValueKind.Object, document.RootElement.GetProperty("server").ValueKind);
        Assert.AreEqual(8080, document.RootElement.GetProperty("server").GetProperty("port").GetInt32());
    }

    [TestMethod]
    public void WriteReplacesObjectWithScalar()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();
        configuration.Write("server.port", 8080);

        configuration.Write("server", "disabled");

        Assert.AreEqual("disabled", configuration.Read<string>("server"));
        Assert.AreEqual(0, configuration.Read<int>("server.port"));
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        Assert.AreEqual(JsonValueKind.String, document.RootElement.GetProperty("server").ValueKind);
        Assert.AreEqual("disabled", document.RootElement.GetProperty("server").GetString());
    }

    [TestMethod]
    public void WriteNullStoresJsonNullAndClearsObject()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();
        configuration.Write("server.port", 8080);
        configuration.Write("other", 1);

        configuration.Write<string?>("server", null);
        configuration.Write<int?>("other", null);

        Assert.IsNull(configuration.Read<string>("server"));
        Assert.AreEqual(0, configuration.Read<int>("server.port"));
        Assert.IsNull(configuration.Read<int?>("other"));
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        Assert.AreEqual(JsonValueKind.Null, document.RootElement.GetProperty("server").ValueKind);
        Assert.AreEqual(JsonValueKind.Null, document.RootElement.GetProperty("other").ValueKind);
    }

    [TestMethod]
    public void WriteOverwritesValueAndPreservesSiblings()
    {
        IConfiguration configuration = CreateInTemp();
        configuration.Write("a", 1);
        configuration.Write("b", "two");

        configuration.Write("a", 3);

        Assert.AreEqual(3, configuration.Read<int>("a"));
        Assert.AreEqual("two", configuration.Read<string>("b"));
    }

    [TestMethod]
    public void WritePreservesExistingFileContent()
    {
        string path = CreatePath();
        File.WriteAllText(path, "{\"server\": {\"port\": 8080}, \"enabled\": true}");
        IConfiguration configuration = CreateInTemp();

        configuration.Write("server.name", "polite");

        Assert.AreEqual(8080, configuration.Read<int>("server.port"));
        Assert.IsTrue(configuration.Read<bool>("enabled"));
        Assert.AreEqual("polite", configuration.Read<string>("server.name"));
    }

    [TestMethod]
    public void KeySegmentsIgnoreEmptyParts()
    {
        IConfiguration configuration = CreateInTemp();

        configuration.Write("a.b", 1);

        Assert.AreEqual(1, configuration.Read<int>("a..b"));
        Assert.AreEqual(1, configuration.Read<int>(".a.b."));
        Assert.AreEqual(1, configuration.Read<int>("a...b"));

        configuration.Write(".a..b.", 2);

        Assert.AreEqual(2, configuration.Read<int>("a.b"));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("\t\r\n")]
    [DataRow(".")]
    [DataRow("..")]
    [DataRow("...")]
    public void InvalidKeysThrowArgumentException(string? key)
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();

        Assert.AreEqual("key", Assert.ThrowsExactly<ArgumentException>(() => configuration.Read<int>(key!)).ParamName);
        Assert.AreEqual("key", Assert.ThrowsExactly<ArgumentException>(() => configuration.Read(key!, 5)).ParamName);
        Assert.AreEqual("key", Assert.ThrowsExactly<ArgumentException>(() => configuration.Write(key!, 5)).ParamName);
        Assert.IsFalse(File.Exists(path));
    }

    [TestMethod]
    public void MissingFileStartsEmpty()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();

        Assert.IsFalse(File.Exists(path));
        Assert.IsNull(configuration.Read<string>("any"));
        Assert.AreEqual(0, configuration.Read<int>("any"));
    }

    [TestMethod]
    public void MissingDirectoryIsCreatedOnConstruction()
    {
        string path = Path.Combine(rootDirectory, "nested", "deeper", "config.json");

        IConfiguration configuration = CreateAt(path);

        Assert.IsTrue(Directory.Exists(Path.GetDirectoryName(path)));
        Assert.IsFalse(File.Exists(path));
        configuration.Write("created", true);
        Assert.IsTrue(File.Exists(path));
        Assert.IsTrue(configuration.Read<bool>("created"));
    }

    [TestMethod]
    public void ExistingFileIsLoadedOnConstruction()
    {
        string path = CreatePath();
        File.WriteAllText(path, "{\"server\": {\"port\": 8080, \"name\": \"polite\"}, \"enabled\": true}");
        IConfiguration configuration = CreateAt(path);

        Assert.AreEqual(8080, configuration.Read<int>("server.port"));
        Assert.AreEqual("polite", configuration.Read<string>("server.name"));
        Assert.IsTrue(configuration.Read<bool>("enabled"));
    }
}
