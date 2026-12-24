using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace Polite.Tests;

[ResourceTypeEnveloper(typeof(TypeEnveloperValues))]
internal partial class ValuesView { }

[ResourceTypeEnveloper(typeof(TypeEnveloperResources))]
internal partial class ResourceView { }

[ResourceTypeEnveloper(typeof(TypeEnveloperValues))]
internal partial class SecondValuesView { }

[ResourceTypeEnveloper(typeof(TypeEnveloperStaticValues))]
internal partial class StaticSourceHost { }

internal static class TypeEnveloperValues
{
    public static string Title { get; set; } = "hello";
    public static int Count => 4;
    public static string? Missing => null;
    private static string Hidden => "hidden";
}

internal static class TypeEnveloperResources
{
    public static ResourceManager ResourceManager { get; } = new("Polite.Tests.Properties.StaticLensResources", typeof(TypeEnveloperResources).Assembly);
    public static CultureInfo? Culture;

    /// <summary>
    /// greee
    /// </summary>
    public static string? Greeting => ResourceManager.GetString("Greeting", Culture);
}

internal static class TypeEnveloperStaticValues
{
    public static string Value => "static";
}

[TestClass]
[DoNotParallelize]
public sealed class ResourceTypeEnveloperRuntimeTests
{
    [TestMethod]
    public void WrapsStaticPropertiesAndNotifiesEveryPropertyOnRefresh()
    {
        ValuesView view = new();
        List<string?> changes = [];
        List<PropertyChangedEventArgs> eventArgs = [];
        view.PropertyChanged += (_, args) =>
        {
            changes.Add(args.PropertyName);
            eventArgs.Add(args);
        };

        Assert.AreEqual("hello", view.Title);
        Assert.AreEqual(4, view.Count);
        try
        {
            TypeEnveloperValues.Title = "updated";
            Assert.AreEqual("updated", view.Title);
            view.Refresh();
            view.Refresh();

            CollectionAssert.AreEqual(new[] { "Count", "Missing", "Title", "Count", "Missing", "Title" }, changes);
            Assert.AreSame(eventArgs[0], eventArgs[3]);
            Assert.AreSame(eventArgs[1], eventArgs[4]);
            Assert.AreSame(eventArgs[2], eventArgs[5]);
        }
        finally
        {
            TypeEnveloperValues.Title = "hello";
        }
    }

    [TestMethod]
    public void GetStringUsesTargetNamedKeysAndRejectsUnsupportedValues()
    {
        Assert.AreEqual("hello", ValuesView.GetString(ValuesViewKeys.Title));
        Assert.AreEqual("hello", SecondValuesView.GetString(SecondValuesViewKeys.Title));
        Assert.IsNull(ValuesView.GetString(ValuesViewKeys.Missing));
        Assert.ThrowsExactly<InvalidOperationException>(() => ValuesView.GetString(ValuesViewKeys.Count));
        Assert.ThrowsExactly<InvalidOperationException>(() => ValuesView.GetString(ValuesViewKeys.Hidden));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => ValuesView.GetString((ValuesViewKeys)999));
    }

    [TestMethod]
    public void ResourceRefreshAssignsCultureAndNotifiesWrappedProperties()
    {
        ResourceView view = new();
        List<string?> changes = [];
        List<string?> valuesAtNotification = [];
        view.PropertyChanged += (_, args) =>
        {
            changes.Add(args.PropertyName);
            valuesAtNotification.Add(view.Greeting);
        };

        try
        {
            view.Refresh(CultureInfo.GetCultureInfo("fr"));

            Assert.AreEqual("Bonjour", view.Greeting);
            Assert.AreEqual("Bonjour", ResourceView.GetString(ResourceViewKeys.Greeting));
            Assert.ThrowsExactly<InvalidOperationException>(() => ResourceView.GetString(ResourceViewKeys.ResourceManager));
            Assert.AreSame(CultureInfo.GetCultureInfo("fr"), TypeEnveloperResources.Culture);
            CollectionAssert.AreEqual(new[] { "Greeting" }, changes);
            CollectionAssert.AreEqual(new[] { "Bonjour" }, valuesAtNotification);
            Assert.IsNull(typeof(ResourceView).GetProperty("Culture"));
            Assert.IsNull(typeof(ResourceView).GetProperty("ResourceManager"));
        }
        finally
        {
            TypeEnveloperResources.Culture = null;
        }
    }
}
