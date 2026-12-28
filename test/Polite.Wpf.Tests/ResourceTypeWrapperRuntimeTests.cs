using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace Polite.Wpf.Tests;

[ResourceTypeWrapper(typeof(TypeWrapperValues))]
[ResourceTypeMarkup(typeof(TypeWrapperValues))]
internal partial class ValuesView { }

[ResourceTypeWrapper(typeof(TypeWrapperResources))]
[ResourceTypeMarkup(typeof(TypeWrapperResources))]
internal partial class ResourceView
{
    public ResourceView()
    {
        var aaaa = new ResourceViewExtension();
    }
}

[ResourceTypeWrapper(typeof(TypeWrapperValues))]
internal partial class SecondValuesView { }

[ResourceTypeWrapper(typeof(TypeWrapperStaticValues))]
internal partial class StaticSourceHost { }

internal static class TypeWrapperValues
{
    public static string Title { get; set; } = "hello";
    /// <summary>
    /// /todo anything
    /// </summary>
    public static int Count => 4;
    /// <summary>
    /// / 4354354354
    /// </summary>
    public static string? Missing => null;

    private static string Hidden => "hidden";
}

internal static class TypeWrapperResources
{
    public static ResourceManager ResourceManager { get; } = new("Polite.Wpf.Tests.Properties.StaticLensResources", typeof(TypeWrapperResources).Assembly);
    public static CultureInfo? Culture;

    /// <summary>
    /// greee
    /// </summary>
    public static string? Greeting => ResourceManager.GetString("Greeting", Culture);
}

internal static class TypeWrapperStaticValues
{
    public static string Value => "static";
}

[TestClass]
[DoNotParallelize]
public sealed class ResourceTypeWrapperRuntimeTests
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
            TypeWrapperValues.Title = "updated";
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
            TypeWrapperValues.Title = "hello";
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
            CollectionAssert.DoesNotContain(Enum.GetNames<ResourceViewKeys>(), "Culture");
            CollectionAssert.DoesNotContain(Enum.GetNames<ResourceViewKeys>(), "ResourceManager");
            Assert.AreSame(CultureInfo.GetCultureInfo("fr"), TypeWrapperResources.Culture);
            CollectionAssert.AreEqual(new[] { "Greeting" }, changes);
            CollectionAssert.AreEqual(new[] { "Bonjour" }, valuesAtNotification);
            Assert.IsNull(typeof(ResourceView).GetProperty("Culture"));
            Assert.IsNull(typeof(ResourceView).GetProperty("ResourceManager"));
        }
        finally
        {
            TypeWrapperResources.Culture = null;
        }
    }
}
