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
    public void BuildExposesViewThroughIVisualBuilderAndSetsDataContext()
    {
        StaTestHelper.Run(() =>
        {
            FluentWpfSampleViewModel viewModel = new();
            Button view = new();
            VisualBuilder<Button, FluentWpfSampleViewModel> linked = FluentWpf.Build(view, viewModel);

            Assert.AreSame(view, ((IVisualBuilder)linked).View);
            Assert.AreSame(view, GetView(linked));
            Assert.AreSame(viewModel, view.DataContext);

            VisualBuilder<Button, FluentWpfSampleViewModel> linkedWithViewModel = FluentWpf.Build<Button, FluentWpfSampleViewModel>(viewModel);
            Button viewWithViewModel = GetView(linkedWithViewModel);
            Assert.IsNotNull(viewWithViewModel);
            Assert.AreNotSame(view, viewWithViewModel);
            Assert.AreSame(viewModel, viewWithViewModel.DataContext);

            VisualBuilder<Button, FluentWpfSampleViewModel> linkedWithDefaults = FluentWpf.Build<Button, FluentWpfSampleViewModel>();
            Button defaultView = GetView(linkedWithDefaults);
            Assert.IsNotNull(defaultView);
            Assert.IsInstanceOfType<FluentWpfSampleViewModel>(defaultView.DataContext);
        });
    }

    [TestMethod]
    public void BuildTargetExposesTargetWithoutSettingDataContext()
    {
        StaTestHelper.Run(
            (Action)(
                () =>
                {
                    Button view = new();
                    int clickCount = 0;

                    VisualBuilder<Button, object> linked = FrameworkElementExtensions.Width<Button, object>(FluentWpf.Build(view), (double)140).OnClick<Button, object>((sender, args) => clickCount++);

                    Assert.AreSame(view, ((IVisualBuilder)linked).View);
                    Assert.AreSame(view, GetView(linked));
                    Assert.IsNull(view.DataContext);
                    Assert.AreEqual(140d, view.Width);

                    view.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, view));
                    Assert.AreEqual(1, clickCount);
                }
            )
        );
    }

    [TestMethod]
    public void GeneratedPropertyAndEventExtensionsConfigureButton()
    {
        StaTestHelper.Run(
            (Action)(
                () =>
                {
                    VisualBuilder<Button, FluentWpfSampleViewModel> linked = FluentWpf.Build<Button, FluentWpfSampleViewModel>();
                    Button view = GetView(linked);
                    FluentWpfSampleViewModel viewModel = Assert.IsInstanceOfType<FluentWpfSampleViewModel>(view.DataContext);
                    int clickCount = 0;
                    TextBlock? createdContent = null;

                    VisualBuilder<Button, FluentWpfSampleViewModel> returned = FrameworkElementExtensions
                        .Width<Button, FluentWpfSampleViewModel>(linked, (double)120)
                        .Opacity<Button, FluentWpfSampleViewModel>(0.5)
                        .Command<Button, FluentWpfSampleViewModel>(x => x.Command!)
                        .Content<Button, FluentWpfSampleViewModel>(
                            (Func<SubVisualBuilder<Button, FluentWpfSampleViewModel>, IVisualBuilder>)(
                                child =>
                                {
                                    VisualBuilder<TextBlock, FluentWpfSampleViewModel> childLinked = TextBlockExtensions.Text<TextBlock, FluentWpfSampleViewModel>(child.Build<TextBlock>(), "Save");
                                    createdContent = GetView(childLinked);
                                    return childLinked;
                                }
                            )
                        )
                        .IsDefault<Button, FluentWpfSampleViewModel>(true)
                        .OnClick<Button, FluentWpfSampleViewModel>((sender, args) => clickCount++);

                    Assert.AreSame(linked, returned);
                    Assert.AreSame(view, GetView(returned));
                    Assert.AreSame(viewModel, view.DataContext);
                    Assert.AreEqual(120d, view.Width);
                    Assert.AreEqual(0.5d, view.Opacity);
                    Assert.AreSame(createdContent, view.Content);
                    Assert.IsInstanceOfType<TextBlock>(view.Content);
                    Assert.AreEqual("Save", ((TextBlock)view.Content).Text);
                    Assert.IsTrue(view.IsDefault);

                    BindingExpression? commandExpression = view.GetBindingExpression(ButtonBase.CommandProperty);
                    Assert.IsNotNull(commandExpression);
                    Assert.AreSame(viewModel, commandExpression.DataItem);
                    Assert.AreEqual("Command", commandExpression.ParentBinding.Path.Path);

                    view.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, view));
                    Assert.AreEqual(1, clickCount);
                }
            )
        );
    }

    [TestMethod]
    public void ContentExtensionAssignsChildCreatedByBuildGenericOverload()
    {
        StaTestHelper.Run(
            (Action)(
                () =>
                {
                    VisualBuilder<Button, FluentWpfSampleViewModel> linked = FluentWpf.Build<Button, FluentWpfSampleViewModel>();
                    Button view = GetView(linked);
                    FluentWpfSampleViewModel viewModel = Assert.IsInstanceOfType<FluentWpfSampleViewModel>(view.DataContext);
                    TextBlock? createdChild = null;

                    VisualBuilder<Button, FluentWpfSampleViewModel> returned = linked.Content(
                        (Func<SubVisualBuilder<Button, FluentWpfSampleViewModel>, IVisualBuilder>)(
                            child =>
                            {
                                VisualBuilder<TextBlock, FluentWpfSampleViewModel> childLinked = TextBlockExtensions.Text<TextBlock, FluentWpfSampleViewModel>(child.Build<TextBlock>(), "Created");
                                createdChild = GetView(childLinked);
                                return childLinked;
                            }
                        )
                    );

                    Assert.AreSame(linked, returned);
                    Assert.IsNotNull(createdChild);
                    Assert.AreSame(viewModel, createdChild.DataContext);
                    Assert.AreSame(createdChild, view.Content);
                    Assert.AreEqual("Created", createdChild.Text);
                }
            )
        );
    }

    [TestMethod]
    public void ContentExtensionUsesProvidedChildViewWithoutReplacingDataContext()
    {
        StaTestHelper.Run(
            (Action)(
                () =>
                {
                    FluentWpfSampleViewModel viewModel = new();
                    Button view = new();
                    VisualBuilder<Button, FluentWpfSampleViewModel> linked = FluentWpf.Build(view, viewModel);
                    TextBlock childView = new() { Text = "Initial" };
                    object childDataContext = new();
                    childView.DataContext = childDataContext;
                    VisualBuilder<TextBlock, FluentWpfSampleViewModel>? childLinked = null;

                    VisualBuilder<Button, FluentWpfSampleViewModel> returned = linked.Content(
                        (Func<SubVisualBuilder<Button, FluentWpfSampleViewModel>, IVisualBuilder>)(
                            child =>
                            {
                                VisualBuilder<TextBlock, FluentWpfSampleViewModel> childBuilder = TextBlockExtensions.Text<TextBlock, FluentWpfSampleViewModel>(child.Build(childView), "Updated");
                                childLinked = childBuilder;
                                return childBuilder;
                            }
                        )
                    );

                    Assert.AreSame(linked, returned);
                    Assert.AreSame(childView, view.Content);
                    Assert.IsNotNull(childLinked);
                    Assert.AreSame(childView, GetView(childLinked));
                    Assert.AreEqual("Updated", childView.Text);
                    Assert.AreSame(childDataContext, childView.DataContext);
                }
            )
        );
    }

    [TestMethod]
    public void GeneratedBindingExtensionBindsDependencyProperty()
    {
        StaTestHelper.Run(
            (Action)(
                () =>
                {
                    VisualBuilder<Button, FluentWpfSampleViewModel> linked = FluentWpf.Build<Button, FluentWpfSampleViewModel>();
                    Button view = GetView(linked);
                    FluentWpfSampleViewModel viewModel = Assert.IsInstanceOfType<FluentWpfSampleViewModel>(view.DataContext);
                    viewModel.Width = 180;
                    Binding? configuredBinding = null;

                    VisualBuilder<Button, FluentWpfSampleViewModel> returned = FrameworkElementExtensions.Width<Button, FluentWpfSampleViewModel>(
                        linked,
                        model => model.Width,
                        (Action<Binding>?)(
                            binding =>
                            {
                                configuredBinding = binding;
                                binding.Mode = BindingMode.TwoWay;
                            }
                        )
                    );

                    Assert.AreSame(linked, returned);
                    Assert.AreSame(view, GetView(returned));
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
                }
            )
        );
    }

    [TestMethod]
    public void GeneratedExtensionsWorkForNonDependencyAndInheritedMembers()
    {
        StaTestHelper.Run(
            (Action)(
                () =>
                {
                    VisualBuilder<TextBox, FluentWpfSampleViewModel> linked = FluentWpf.Build<TextBox, FluentWpfSampleViewModel>();
                    TextBox view = GetView(linked);
                    FluentWpfSampleViewModel viewModel = Assert.IsInstanceOfType<FluentWpfSampleViewModel>(view.DataContext);
                    viewModel.Text = "Bound";

                    VisualBuilder<TextBox, FluentWpfSampleViewModel> returned = TextBoxExtensions.Text<TextBox, FluentWpfSampleViewModel>(linked, "Hello").CaretIndex<TextBox, FluentWpfSampleViewModel>(1);
                    Assert.AreSame(linked, returned);
                    Assert.AreSame(view, GetView(returned));
                    Assert.AreEqual("Hello", view.Text);
                    Assert.AreEqual(1, view.CaretIndex);

                    TextBoxExtensions.Text<TextBox, FluentWpfSampleViewModel>(returned, model => model.Text);
                    BindingExpression? expression = view.GetBindingExpression(TextBox.TextProperty);
                    Assert.IsNotNull(expression);
                    Assert.AreSame(viewModel, expression.DataItem);
                    Assert.AreEqual("Text", expression.ParentBinding.Path.Path);
                    expression.UpdateTarget();
                    Assert.AreEqual("Bound", view.Text);
                }
            )
        );
    }

    [TestMethod]
    public void GeneratedExtensionsWorkForCustomControl()
    {
        StaTestHelper.Run(
            (Action)(
                () =>
                {
                    VisualBuilder<FluentWpfCustomControl, FluentWpfSampleViewModel> linked = FluentWpf.Build<FluentWpfCustomControl, FluentWpfSampleViewModel>();
                    FluentWpfCustomControl view = GetView(linked);
                    int eventCount = 0;

                    VisualBuilder<FluentWpfCustomControl, FluentWpfSampleViewModel> returned = FluentWpfCustomControlExtensions.Caption<FluentWpfSampleViewModel>(linked, "Title").OnCaptionChanged<FluentWpfSampleViewModel>((sender, args) => eventCount++);

                    Assert.AreSame(linked, returned);
                    Assert.AreSame(view, GetView(returned));
                    Assert.AreEqual("Title", view.Caption);

                    view.RaiseCaptionChanged();
                    Assert.AreEqual(1, eventCount);
                }
            )
        );
    }

    [TestMethod]
    public void GeneratedExtensionsHandleHiddenPropertiesForDerivedViewbox()
    {
        StaTestHelper.Run(
            (Action)(
                () =>
                {
                    VisualBuilder<FluentWpfDerivedViewbox, FluentWpfSampleViewModel> linked = FluentWpf.Build<FluentWpfDerivedViewbox, FluentWpfSampleViewModel>();
                    FluentWpfDerivedViewbox view = GetView(linked);
                    Border border = new();

                    VisualBuilder<FluentWpfDerivedViewbox, FluentWpfSampleViewModel> returned = linked.Child((UIElement)border);

                    Assert.AreSame(linked, returned);
                    Assert.AreSame(view, GetView(returned));
                    Assert.AreSame(border, view.Child);
                }
            )
        );
    }

    private static TView GetView<TView, TViewModel>(VisualBuilder<TView, TViewModel> linked)
        where TView : FrameworkElement
    {
        return (TView)((IVisualBuilder)linked).View;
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
