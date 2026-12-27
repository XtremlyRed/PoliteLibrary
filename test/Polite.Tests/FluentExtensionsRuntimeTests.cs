using Polite;

namespace Polite.Tests;

[TestClass]
public sealed class FluentExtensionsRuntimeTests
{
    [TestMethod]
    public void FluentExtensionsAssignPropertiesAndReturnSameInstance()
    {
        var panel = Fluent.With<SamplePanel>();
        var configuredPanel = panel.Title("Polite").Width(320).Height(200);
        Assert.AreSame(panel, configuredPanel);
        Assert.AreEqual("Polite", panel.Title);
        Assert.AreEqual(320d, panel.Width);
        Assert.AreEqual(200d, panel.Height);

        var existing = new SamplePanel();
        var reused = Fluent.With(existing);
        Assert.AreSame(existing, reused);
        Assert.AreSame(existing, reused.Title("Existing"));
        Assert.AreEqual("Existing", existing.Title);
    }

    [TestMethod]
    public void FluentWithNullTargetThrowsArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => Fluent.With<SamplePanel>(null!));
    }

    [TestMethod]
    public void FluentExtensionsConfigureMembersDeclaredByBaseTypes()
    {
        var panel = Fluent.With<SamplePanel>();
        var configuredPanel = panel.BaseCaption("Base");
        Assert.AreSame(panel, configuredPanel);
        Assert.AreEqual("Base", panel.BaseCaption);
    }

    [TestMethod]
    public void FluentExtensionsSupportInternalGeneration()
    {
        var border = Fluent.With(new SampleBorder(), internalGeneration: false);
        var configuredBorder = border.BorderThickness(2);
        Assert.AreSame(border, configuredBorder);
        Assert.AreEqual(2, border.BorderThickness);
    }

    [TestMethod]
    public void FluentExtensionsSubscribeEvents()
    {
        var panel = new SamplePanel();
        var clicks = 0;
        Assert.AreSame(panel, panel.OnClicked((sender, args) => clicks++));
        panel.RaiseClicked();
        Assert.AreEqual(1, clicks);
    }
}

public class SampleRoot
{
    public string? BaseCaption { get; set; }
}

public class SamplePanel : SampleRoot
{
    public string? Title { get; set; }

    public double Width { get; set; }

    public double Height { get; set; }

    public event EventHandler? Clicked;

    public void RaiseClicked() => Clicked?.Invoke(this, EventArgs.Empty);
}

public class SampleBorder
{
    public int BorderThickness { get; set; }
}
