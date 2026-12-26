using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class FluentExtensionsRuntimeTests
{
    [TestMethod]
    public void FluentExtensionsAssignPropertiesAndReturnSameInstance()
    {
        StaTestHelper.Run(() =>
        {
            var window = Fluent.With<Window>();
            var configuredWindow = window.Title("Polite").Left(10).Top(20).Content("Body").Width(320).Height(200);
            Assert.AreSame(window, configuredWindow);
            Assert.AreEqual("Polite", window.Title);
            Assert.AreEqual(10d, window.Left);
            Assert.AreEqual(20d, window.Top);
            Assert.AreEqual("Body", window.Content);
            Assert.AreEqual(320d, window.Width);
            Assert.AreEqual(200d, window.Height);

            var button = Fluent.With(new Button());
            var configuredButton = button.IsDefault(true).Content("Click").Padding(new Thickness(4)).Width(120);
            Assert.AreSame(button, configuredButton);
            Assert.IsTrue(button.IsDefault);
            Assert.AreEqual("Click", button.Content);
            Assert.AreEqual(new Thickness(4), button.Padding);
            Assert.AreEqual(120d, button.Width);
        });
    }

    [TestMethod]
    public void FluentExtensionsSupportInternalGeneration()
    {
        StaTestHelper.Run(() =>
        {
            var border = Fluent.With(new Border(), internalGeneration: false);
            var configuredBorder = border.BorderThickness(new Thickness(2));
            Assert.AreSame(border, configuredBorder);
            Assert.AreEqual(new Thickness(2), border.BorderThickness);
        });
    }

    [TestMethod]
    public void FluentExtensionsSubscribeEvents()
    {
        StaTestHelper.Run(() =>
        {
            var button = new Button();
            var clicks = 0;
            Assert.AreSame(button, button.OnClick((sender, args) => clicks++));
            button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Assert.AreEqual(1, clicks);

            var menuItem = Fluent.With(new MenuItem());
            var checks = 0;
            Assert.AreSame(menuItem, menuItem.OnChecked((sender, args) => checks++));
            menuItem.RaiseEvent(new RoutedEventArgs(MenuItem.CheckedEvent));
            Assert.AreEqual(1, checks);
        });
    }
}
