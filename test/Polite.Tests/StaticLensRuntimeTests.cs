using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace Polite.Tests;

[StaticTypeAdapter(typeof(StaticLensValues))]
internal partial class SettingsView
{
    public string Name => "settings";
}

[StaticTypeAdapter(typeof(StaticLensResources))]
internal partial class TextView { }

internal static partial class StaticLensValues
{
    public static string? Title { get; set; } = "Initial";
    public static int Count = 2;
    public const string Label = "label";

    /// <summary>
    /// 21424
    /// </summary>
    public static string Culture { get; set; } = "ordinary value";
    private static string Hidden => "hidden";
}

[GeneratedCode("System.Resources.Tools.StronglyTypedResourceBuilder", "1.0")]
internal class StaticLensResources
{
    private static readonly ResourceManager Manager = new("Polite.Tests.Properties.StaticLensResources", typeof(StaticLensResources).Assembly);
    internal static ResourceManager ResourceManager => Manager;
    internal static CultureInfo? Culture { get; set; }

    /// <summary>
    /// 3253545
    /// </summary>
    internal static string? Greeting => ResourceManager.GetString("Greeting", Culture);
}

[TestClass]
public sealed class StaticLensRuntimeTests
{
    [TestMethod]
    public void StaticLensExposesFieldsAndPropertiesWithoutResourceRefresh()
    {
        SettingsView lens = SettingsView.Instance;
        Assert.AreEqual("settings", new SettingsView().Name);
        Assert.AreSame(lens, SettingsView.Instance);
        Assert.IsInstanceOfType<INotifyPropertyChanged>(lens);
        Assert.AreEqual("Initial", lens.Title);
        Assert.AreEqual(2, lens.Count);
        Assert.AreEqual("label", SettingsView.GetString(SettingsViewKeys.Label));
        Assert.AreEqual("ordinary value", lens.Culture);
        StaticLensValues.Title = "Changed";
        try
        {
            Assert.AreEqual("Changed", lens.Title);
            Assert.AreEqual("Changed", SettingsView.GetString(SettingsViewKeys.Title));
            Assert.ThrowsExactly<InvalidOperationException>(() => SettingsView.GetString(SettingsViewKeys.Count));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => SettingsView.GetString((SettingsViewKeys)999));
            Assert.IsNotNull(typeof(SettingsView).GetMethod("Refresh", Type.EmptyTypes));
            Assert.IsNull(typeof(SettingsView).GetProperty("Hidden"));
        }
        finally
        {
            StaticLensValues.Title = "Initial";
        }
    }

    [TestMethod]
    public void OrdinaryRefreshNotifiesEveryGeneratedPropertyWithoutChangingSourceCulture()
    {
        SettingsView lens = new();
        List<string?> notifications = [];
        List<object?> senders = [];
        lens.PropertyChanged += (sender, args) =>
        {
            senders.Add(sender);
            notifications.Add(args.PropertyName);
        };

        lens.Refresh();
        CollectionAssert.AreEquivalent(new[] { "Title", "Count", "Label", "Culture" }, notifications);
        Assert.AreEqual(4, notifications.Count);
        Assert.IsTrue(senders.All(sender => ReferenceEquals(sender, lens)));
        Assert.AreEqual("ordinary value", StaticLensValues.Culture);
        Assert.AreEqual("ordinary value", lens.Culture);
        Assert.IsNull(typeof(SettingsView).GetMethod("Refresh", [typeof(CultureInfo)]));
    }

    [TestMethod]
    public void ResourceRefreshChangesCultureAndNotifiesBindings()
    {
        TextView lens = TextView.Instance;
        List<string?> changes = [];
        void handler(object? _, PropertyChangedEventArgs e)
        {
            changes.Add(e.PropertyName);
        }

        lens.PropertyChanged += handler;
        try
        {
            lens.Refresh(CultureInfo.GetCultureInfo("fr"));
            Assert.AreEqual("Bonjour", lens.Greeting);
            Assert.AreEqual("Bonjour", TextView.GetString(TextViewKeys.Greeting));
            Assert.AreEqual("fr", lens.Culture?.Name);
            CollectionAssert.AreEqual(new[] { "Culture", "Greeting" }, changes);
        }
        finally
        {
            lens.PropertyChanged -= handler;
            lens.Refresh(null);
        }
    }
}
