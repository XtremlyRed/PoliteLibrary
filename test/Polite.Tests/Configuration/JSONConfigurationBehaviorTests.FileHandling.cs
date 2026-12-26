using System.Text;

namespace Polite.Tests.Configuration;

public abstract partial class JSONConfigurationBehaviorTests
{
    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("\r\n\t ")]
    public void EmptyOrWhitespaceFileLoadsAsEmptyDocument(string content)
    {
        string path = CreatePath();
        File.WriteAllText(path, content);

        IConfiguration configuration = CreateAt(path);

        Assert.IsNull(configuration.Read<string>("any"));
        Assert.AreEqual(0, configuration.Read<int>("any"));
        configuration.Write("created", 1);
        Assert.AreEqual(1, configuration.Read<int>("created"));
    }

    [TestMethod]
    public void BomPrefixedFileIsLoaded()
    {
        string path = CreatePath();
        File.WriteAllText(path, "{\"name\": \"中文\"}", new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        IConfiguration configuration = CreateAt(path);

        Assert.AreEqual("中文", configuration.Read<string>("name"));
    }

    [TestMethod]
    public void ReadAndReloadDoNotRewriteFile()
    {
        string path = CreatePath();
        const string originalText = "{  \"a\" : 1 }";
        File.WriteAllText(path, originalText);
        IConfiguration configuration = CreateAt(path);

        Assert.AreEqual(1, configuration.Read<int>("a"));
        Assert.AreEqual(originalText, File.ReadAllText(path));

        configuration.Reload();
        Assert.AreEqual(originalText, File.ReadAllText(path));
    }

    [TestMethod]
    public void ReloadLoadsExternalChanges()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();
        configuration.Write("a", 1);

        File.WriteAllText(path, "{\"a\": 2, \"b\": \"updated\"}");
        configuration.Reload();

        Assert.AreEqual(2, configuration.Read<int>("a"));
        Assert.AreEqual("updated", configuration.Read<string>("b"));
    }

    [TestMethod]
    public void ReloadRemovesKeysMissingFromFile()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();
        configuration.Write("old", 1);
        configuration.Write("kept", 2);

        File.WriteAllText(path, "{\"kept\": 3}");
        configuration.Reload();

        Assert.AreEqual(0, configuration.Read<int>("old"));
        Assert.AreEqual(3, configuration.Read<int>("kept"));
    }

    [TestMethod]
    [DataRow("{invalid")]
    [DataRow("[1,2]")]
    [DataRow("{\"a\":[1]}")]
    public void ReloadWithInvalidFileKeepsPreviousSnapshot(string invalidContent)
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();
        configuration.Write("a", 1);

        File.WriteAllText(path, invalidContent);

        Assert.ThrowsExactly<FormatException>(configuration.Reload);
        Assert.AreEqual(1, configuration.Read<int>("a"));
    }

    [TestMethod]
    public void ReloadEmptyFileClearsSnapshot()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();
        configuration.Write("a", 1);

        File.WriteAllText(path, "   ");
        configuration.Reload();

        Assert.AreEqual(0, configuration.Read<int>("a"));
        configuration.Write("b", 2);
        Assert.AreEqual(2, configuration.Read<int>("b"));
    }

    [TestMethod]
    public void ReloadDeletedFileThrowsAndKeepsSnapshot()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp();
        configuration.Write("a", 1);

        File.Delete(path);

        Assert.ThrowsExactly<FileNotFoundException>(configuration.Reload);
        Assert.AreEqual(1, configuration.Read<int>("a"));
    }

    [TestMethod]
    public void DisposedConfigurationThrowsObjectDisposedException()
    {
        IConfiguration configuration = CreateInTemp();
        configuration.Write("a", 1);

        ((IDisposable)configuration).Dispose();

        Assert.ThrowsExactly<ObjectDisposedException>(() => configuration.Read<int>("a"));
        Assert.ThrowsExactly<ObjectDisposedException>(() => configuration.Read("a", 2));
        Assert.ThrowsExactly<ObjectDisposedException>(() => configuration.Write("a", 2));
        Assert.ThrowsExactly<ObjectDisposedException>(configuration.Reload);
    }

    [TestMethod]
    public void ReloadAfterDisposeThrowsObjectDisposedException()
    {
        IConfiguration configuration = CreateInTemp();
        ((IDisposable)configuration).Dispose();

        Assert.ThrowsExactly<ObjectDisposedException>(configuration.Reload);
    }

    [TestMethod]
    public void DisposeIsIdempotent()
    {
        IConfiguration configuration = CreateInTemp();
        IDisposable disposable = (IDisposable)configuration;

        disposable.Dispose();
        disposable.Dispose();

        Assert.ThrowsExactly<ObjectDisposedException>(() => configuration.Read<int>("a"));
    }

    [TestMethod]
    public void AutoMonitorReloadsExternalFileChanges()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp(autoMonitor: true);
        configuration.Write("value", 1);

        File.WriteAllText(path, "{\"value\": 2}");

        Assert.IsTrue(WaitUntil(() => configuration.Read<int>("value") == 2), "The file watcher did not reload the external change within the timeout.");
    }

    [TestMethod]
    public void AutoMonitorKeepsPreviousSnapshotWhenExternalWriteIsMalformed()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp(autoMonitor: true);
        configuration.Write("value", 1);
        Thread.Sleep(250);

        File.WriteAllText(path, "{malformed");
        Thread.Sleep(400);

        Assert.AreEqual(1, configuration.Read<int>("value"));

        File.WriteAllText(path, "{\"value\": 3}");

        Assert.IsTrue(WaitUntil(() => configuration.Read<int>("value") == 3), "The file watcher did not recover after a valid external write.");
    }

    [TestMethod]
    public void NoAutoMonitorDoesNotReloadExternalFileChanges()
    {
        string path = CreatePath();
        IConfiguration configuration = CreateInTemp(autoMonitor: false);
        configuration.Write("value", 1);

        File.WriteAllText(path, "{\"value\": 2}");
        Thread.Sleep(400);

        Assert.AreEqual(1, configuration.Read<int>("value"));
        configuration.Reload();
        Assert.AreEqual(2, configuration.Read<int>("value"));
    }

    [TestMethod]
    public void ConcurrentWritesAndReadsAreSafe()
    {
        IConfiguration configuration = CreateInTemp();
        const int writers = 4;
        const int writesPerWriter = 20;

        Task[] tasks = new Task[writers + 2];
        for (int writer = 0; writer < writers; writer++)
        {
            int writerIndex = writer;
            tasks[writer] = Task.Run(() =>
            {
                for (int i = 0; i < writesPerWriter; i++)
                {
                    configuration.Write($"writer{writerIndex}.value{i}", i);
                }
            });
        }

        for (int reader = 0; reader < 2; reader++)
        {
            tasks[writers + reader] = Task.Run(() =>
            {
                for (int i = 0; i < writesPerWriter; i++)
                {
                    _ = configuration.Read<int>($"writer0.value{i}");
                    _ = configuration.Read<string>("missing");
                }
            });
        }

        Task.WaitAll(tasks);

        for (int writer = 0; writer < writers; writer++)
        {
            for (int i = 0; i < writesPerWriter; i++)
            {
                Assert.AreEqual(i, configuration.Read<int>($"writer{writer}.value{i}"));
            }
        }
    }
}
