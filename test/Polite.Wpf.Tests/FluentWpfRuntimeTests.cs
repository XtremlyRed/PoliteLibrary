using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class FluentWpfRuntimeTests
{
    [TestMethod]
    public void GeneratedPropertyAndEventExtensionsConfigureButton()
    {
        StaTestHelper.Run(() =>
        {
            ViewLinked<Button, FluentWpfSampleViewModel> linked = FluentWpf.With<Button, FluentWpfSampleViewModel>();
            Button view = linked.View;
            FluentWpfSampleViewModel viewModel = linked.ViewModel;
            Assert.AreSame(viewModel, view.DataContext);

            int clickCount = 0;
            ViewLinked<Button, FluentWpfSampleViewModel> returned = linked
                .Width(120) //
                .Opacity(0.5)
                .CommandBind(x => x.Command!)
                .CommandParameterBind(x => null, x => x.Path.Path = ".")
                .Content(x => x.Fluent<TextBlock>())
                .IsDefault(true)
                .OnClick((sender, args) => clickCount++);

            Assert.AreSame(view, returned.View);
            Assert.AreSame(viewModel, returned.ViewModel);
            Assert.AreEqual(120d, view.Width);
            Assert.AreEqual(0.5d, view.Opacity);
            Assert.AreEqual("Save", view.Content);
            Assert.IsTrue(view.IsDefault);

            view.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, view));
            Assert.AreEqual(1, clickCount);
        });
    }

    [TestMethod]
    public void GeneratedBindingExtensionBindsDependencyProperty()
    {
        StaTestHelper.Run(() =>
        {
            ViewLinked<Button, FluentWpfSampleViewModel> linked = FluentWpf.With<Button, FluentWpfSampleViewModel>();
            Button view = linked.View;
            FluentWpfSampleViewModel viewModel = linked.ViewModel;
            viewModel.Width = 180;

            Binding? configuredBinding = null;
            ViewLinked<Button, FluentWpfSampleViewModel> returned = linked.WidthBind(
                model => model.Width,
                binding =>
                {
                    configuredBinding = binding;
                    binding.Mode = BindingMode.TwoWay;
                }
            );

            Assert.AreSame(view, returned.View);
            Assert.IsNotNull(configuredBinding);
            Assert.AreEqual("Width", configuredBinding.Path.Path);
            Assert.AreEqual(BindingMode.TwoWay, configuredBinding.Mode);

            BindingExpression? expression = view.GetBindingExpression(FrameworkElement.WidthProperty);
            Assert.IsNotNull(expression);
            Assert.AreSame(viewModel, expression.DataItem);
            Assert.AreEqual("Width", expression.ParentBinding.Path.Path);
            expression.UpdateTarget();
            Assert.AreEqual(180d, view.Width);

            viewModel.Width = 240;
            expression.UpdateTarget();
            Assert.AreEqual(240d, view.Width);
        });
    }

    [TestMethod]
    public void GeneratedExtensionsWorkForNonDependencyAndInheritedMembers()
    {
        StaTestHelper.Run(() =>
        {
            ViewLinked<TextBox, FluentWpfSampleViewModel> linked = FluentWpf.With<TextBox, FluentWpfSampleViewModel>();
            TextBox view = linked.View;
            FluentWpfSampleViewModel viewModel = linked.ViewModel;
            viewModel.Text = "Bound";

            ViewLinked<TextBox, FluentWpfSampleViewModel> returned = linked.Text("Hello").CaretIndex(1);
            Assert.AreSame(view, returned.View);
            Assert.AreEqual("Hello", view.Text);
            Assert.AreEqual(1, view.CaretIndex);

            returned.TextBind(model => model.Text);
            BindingExpression? expression = view.GetBindingExpression(TextBox.TextProperty);
            Assert.IsNotNull(expression);
            Assert.AreEqual("Text", expression.ParentBinding.Path.Path);
            expression.UpdateTarget();
            Assert.AreEqual("Bound", view.Text);
        });
    }

    [TestMethod]
    public void GeneratedExtensionsWorkForCustomControl()
    {
        StaTestHelper.Run(() =>
        {
            ViewLinked<FluentWpfCustomControl, FluentWpfSampleViewModel> linked = FluentWpf.With<FluentWpfCustomControl, FluentWpfSampleViewModel>();
            FluentWpfCustomControl view = linked.View;
            int eventCount = 0;

            ViewLinked<FluentWpfCustomControl, FluentWpfSampleViewModel> returned = linked.Caption("Title").OnCaptionChanged((sender, args) => eventCount++);
            Assert.AreSame(view, returned.View);
            Assert.AreEqual("Title", view.Caption);

            view.RaiseCaptionChanged();
            Assert.AreEqual(1, eventCount);
        });
    }

    [TestMethod]
    public void GeneratedExtensionsHandleHiddenPropertiesForDerivedViewbox()
    {
        StaTestHelper.Run(() =>
        {
            ViewLinked<FluentWpfDerivedViewbox, FluentWpfSampleViewModel> linked = FluentWpf.With<FluentWpfDerivedViewbox, FluentWpfSampleViewModel>();
            Border border = new();

            ViewLinked<FluentWpfDerivedViewbox, FluentWpfSampleViewModel> returned = linked.Child(border);

            Assert.AreSame(linked.View, returned.View);
            Assert.AreSame(border, linked.View.Child);
        });
    }
}

public sealed class FluentWpfSampleViewModel
{
    public double Width { get; set; }

    public string Text { get; set; } = string.Empty;

    public ICommand? Command { get; set; }
}

public sealed class FluentWpfCustomControl : FrameworkElement
{
    public string? Caption { get; set; }

    public event EventHandler? CaptionChanged;

    public void RaiseCaptionChanged()
    {
        CaptionChanged?.Invoke(this, EventArgs.Empty);
    }
}

public sealed class FluentWpfDerivedViewbox : Viewbox { }
