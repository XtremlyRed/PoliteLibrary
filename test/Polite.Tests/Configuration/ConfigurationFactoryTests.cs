namespace Polite.Tests.Configuration;

/// <summary>
/// Verifies the caching, validation, and lifetime rules of <see cref="ConfigurationFactory"/>.
/// </summary>
[TestClass]
public sealed class ConfigurationFactoryTests
{
    private readonly List<IDisposable> disposables = [];
    private string rootDirectory = null!;

    [TestInitialize]
    public void Initialize()
    {
        rootDirectory = Path.Combine(Path.GetTempPath(), "Polite.Tests", "Configuration", nameof(ConfigurationFactoryTests), Guid.NewGuid().ToString("N"));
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

    private string CreatePath(string fileName = "config.json")
    {
        return Path.Combine(rootDirectory, fileName);
    }

    private IConfiguration Get(string fileName = "config.json", bool autoMonitor = false, bool reload = false)
    {
        IConfiguration configuration = ConfigurationFactory.GetConfiguration(CreatePath(fileName), autoMonitor, reload);
        disposables.Add((IDisposable)configuration);
        return configuration;
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("config.txt")]
    [DataRow("config")]
    [DataRow("config.json.bak")]
    [DataRow("config.JSON.txt")]
    public void InvalidFileNamesThrowArgumentException(string? fileName)
    {
        Assert.AreEqual("configurationFileName", Assert.ThrowsExactly<ArgumentException>(() => ConfigurationFactory.GetConfiguration(fileName!)).ParamName);
    }

    [TestMethod]
    public void GetConfigurationAcceptsJsonExtensionCaseInsensitively()
    {
        string path = CreatePath("Config.JSON");
        IConfiguration configuration = Get("Config.JSON");

        configuration.Write("server.port", 8080);

        Assert.IsTrue(File.Exists(path));
        Assert.AreEqual(8080, configuration.Read<int>("server.port"));
    }

    [TestMethod]
    public void GetConfigurationReusesCachedInstanceForEquivalentPaths()
    {
        string directPath = CreatePath();
        string alternatePath = Path.Combine(rootDirectory, ".", "config.json");

        IConfiguration first = Get();
        IConfiguration second = ConfigurationFactory.GetConfiguration(alternatePath);
        disposables.Add((IDisposable)second);

        Assert.AreSame(first, second);
        Assert.AreEqual(new FileInfo(directPath).FullName, first.FileName);
    }

    [TestMethod]
    public void GetConfigurationWithReloadReplacesCachedInstance()
    {
        IConfiguration first = Get();
        first.Write("a", 1);

        IConfiguration second = Get(reload: true);

        Assert.AreNotSame(first, second);
        Assert.AreEqual(1, second.Read<int>("a"));
        Assert.ThrowsExactly<ObjectDisposedException>(() => first.Read<int>("a"));
    }

    [TestMethod]
    public void GetConfigurationReplacesDisposedCachedInstance()
    {
        IConfiguration first = Get();
        first.Write("a", 1);
        ((IDisposable)first).Dispose();

        IConfiguration second = Get();

        Assert.AreNotSame(first, second);
        Assert.AreEqual(1, second.Read<int>("a"));
    }

    [TestMethod]
    public void GetConfigurationCreatesMissingFileAndDirectory()
    {
        string path = Path.Combine(rootDirectory, "nested", "config.json");

        IConfiguration configuration = ConfigurationFactory.GetConfiguration(path);
        disposables.Add((IDisposable)configuration);

        configuration.Write("value", "created");

        Assert.IsTrue(File.Exists(path));
        Assert.AreEqual("created", configuration.Read<string>("value"));
        Assert.AreEqual(new FileInfo(path).FullName, configuration.FileName);
    }

    [TestMethod]
    public void FileNameThrowsForInstanceNotRegisteredByFactory()
    {
        IConfiguration configuration = ModernConfigurationAccessor.Create(new FileInfo(CreatePath()), false);
        disposables.Add((IDisposable)configuration);

        Assert.ThrowsExactly<ArgumentException>(() => _ = configuration.FileName);
    }

    [TestMethod]
    public void FileNameThrowsForNullReceiver()
    {
        IConfiguration? configuration = null;

        Assert.ThrowsExactly<ArgumentNullException>(() => _ = configuration!.FileName);
    }
}
