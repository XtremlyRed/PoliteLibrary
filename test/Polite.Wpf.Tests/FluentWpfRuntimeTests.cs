using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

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
    public void GeneratedPropertyAndEventExtensionsConfigureButton()
    {
        StaTestHelper.Run(() =>
        {
            VisualBuilder<Button, FluentWpfSampleViewModel> linked = FluentWpf.Build<Button, FluentWpfSampleViewModel>();
            Button view = GetView(linked);
            FluentWpfSampleViewModel viewModel = Assert.IsInstanceOfType<FluentWpfSampleViewModel>(view.DataContext);
            int clickCount = 0;
            TextBlock? createdContent = null;

            VisualBuilder<Button, FluentWpfSampleViewModel> returned = FrameworkElementExtensions
                .Width<Button, FluentWpfSampleViewModel>(linked, 120)
                .Opacity<Button, FluentWpfSampleViewModel>(0.5)
                .Command<Button, FluentWpfSampleViewModel>(x => x.Command!)
                .Content<Button, FluentWpfSampleViewModel>(child =>
                {
                    VisualBuilder<TextBlock, FluentWpfSampleViewModel> childLinked = TextBlockExtensions.Text<TextBlock, FluentWpfSampleViewModel>(child.Build<TextBlock>(), "Save");
                    createdContent = GetView(childLinked);
                    return childLinked;
                })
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
        });
    }

    [TestMethod]
    public void ContentExtensionAssignsChildCreatedByBuildGenericOverload()
    {
        StaTestHelper.Run(() =>
        {
            VisualBuilder<Button, FluentWpfSampleViewModel> linked = FluentWpf.Build<Button, FluentWpfSampleViewModel>();
            Button view = GetView(linked);
            FluentWpfSampleViewModel viewModel = Assert.IsInstanceOfType<FluentWpfSampleViewModel>(view.DataContext);
            TextBlock? createdChild = null;

            VisualBuilder<Button, FluentWpfSampleViewModel> returned = linked.Content(child =>
            {
                VisualBuilder<TextBlock, FluentWpfSampleViewModel> childLinked = TextBlockExtensions.Text<TextBlock, FluentWpfSampleViewModel>(child.Build<TextBlock>(), "Created");
                createdChild = GetView(childLinked);
                return childLinked;
            });

            Assert.AreSame(linked, returned);
            Assert.IsNotNull(createdChild);
            Assert.AreSame(viewModel, createdChild.DataContext);
            Assert.AreSame(createdChild, view.Content);
            Assert.AreEqual("Created", createdChild.Text);
        });
    }

    [TestMethod]
    public void ContentExtensionUsesProvidedChildViewWithoutReplacingDataContext()
    {
        StaTestHelper.Run(() =>
        {
            FluentWpfSampleViewModel viewModel = new();
            Button view = new();
            VisualBuilder<Button, FluentWpfSampleViewModel> linked = FluentWpf.Build(view, viewModel);
            TextBlock childView = new() { Text = "Initial" };
            object childDataContext = new();
            childView.DataContext = childDataContext;
            VisualBuilder<TextBlock, FluentWpfSampleViewModel>? childLinked = null;

            VisualBuilder<Button, FluentWpfSampleViewModel> returned = linked.Content(child =>
            {
                VisualBuilder<TextBlock, FluentWpfSampleViewModel> childBuilder = TextBlockExtensions.Text<TextBlock, FluentWpfSampleViewModel>(child.Build(childView), "Updated");
                childLinked = childBuilder;
                return childBuilder;
            });

            Assert.AreSame(linked, returned);
            Assert.AreSame(childView, view.Content);
            Assert.IsNotNull(childLinked);
            Assert.AreSame(childView, GetView(childLinked));
            Assert.AreEqual("Updated", childView.Text);
            Assert.AreSame(childDataContext, childView.DataContext);
        });
    }

    [TestMethod]
    public void GeneratedBindingExtensionBindsDependencyProperty()
    {
        StaTestHelper.Run(() =>
        {
            VisualBuilder<Button, FluentWpfSampleViewModel> linked = FluentWpf.Build<Button, FluentWpfSampleViewModel>();
            Button view = GetView(linked);
            FluentWpfSampleViewModel viewModel = Assert.IsInstanceOfType<FluentWpfSampleViewModel>(view.DataContext);
            viewModel.Width = 180;
            Binding? configuredBinding = null;

            VisualBuilder<Button, FluentWpfSampleViewModel> returned = FrameworkElementExtensions.Width<Button, FluentWpfSampleViewModel>(
                linked,
                model => model.Width,
                binding =>
                {
                    configuredBinding = binding;
                    binding.Mode = BindingMode.TwoWay;
                }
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
        });
    }

    [TestMethod]
    public void GeneratedExtensionsWorkForNonDependencyAndInheritedMembers()
    {
        StaTestHelper.Run(() =>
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
        });
    }

    [TestMethod]
    public void GeneratedExtensionsWorkForCustomControl()
    {
        StaTestHelper.Run(() =>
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
        });
    }

    [TestMethod]
    public void GeneratedExtensionsHandleHiddenPropertiesForDerivedViewbox()
    {
        StaTestHelper.Run(() =>
        {
            VisualBuilder<FluentWpfDerivedViewbox, FluentWpfSampleViewModel> linked = FluentWpf.Build<FluentWpfDerivedViewbox, FluentWpfSampleViewModel>();
            FluentWpfDerivedViewbox view = GetView(linked);
            Border border = new();

            VisualBuilder<FluentWpfDerivedViewbox, FluentWpfSampleViewModel> returned = linked.Child(border);

            Assert.AreSame(linked, returned);
            Assert.AreSame(view, GetView(returned));
            Assert.AreSame(border, view.Child);
        });
    }

    [TestMethod]
    public void AttachedPropertyExtensionsConfigureDockPanelGridAndCanvas()
    {
        StaTestHelper.Run(() =>
        {
            VisualBuilder<DockPanel, FluentWpfSampleViewModel> dockPanelLinked = FluentWpf.Build<DockPanel, FluentWpfSampleViewModel>();
            DockPanel dockPanel = GetView(dockPanelLinked);
            Button? topChild = null;
            Button? leftChild = null;

            VisualBuilder<DockPanel, FluentWpfSampleViewModel> returnedDockPanel = dockPanelLinked
                .Child(child =>
                {
                    VisualBuilder<Button, FluentWpfSampleViewModel> childLinked = child.Build<Button>().SetDock(Dock.Top);
                    topChild = GetView(childLinked);
                    return childLinked;
                })
                .Child(child =>
                {
                    VisualBuilder<Button, FluentWpfSampleViewModel> childLinked = child.Build<Button>().Dock(Dock.Left);
                    leftChild = GetView(childLinked);
                    return childLinked;
                });

            Assert.AreSame(dockPanelLinked, returnedDockPanel);
            Assert.AreSame(dockPanel, GetView(returnedDockPanel));
            Assert.IsNotNull(topChild);
            Assert.IsNotNull(leftChild);
            Assert.AreEqual(Dock.Top, DockPanel.GetDock(topChild));
            Assert.AreEqual(Dock.Left, DockPanel.GetDock(leftChild));

            VisualBuilder<Button, FluentWpfSampleViewModel> gridChildLinked = FluentWpf.Build<Button, FluentWpfSampleViewModel>();
            Button gridChild = GetView(gridChildLinked);
            VisualBuilder<Button, FluentWpfSampleViewModel> returnedGridChild = gridChildLinked
                .SetIsSharedSizeScope(true)
                .SetColumn(1)
                .SetRow(2)
                .SetColumnSpan(3)
                .SetRowSpan(4);

            Assert.AreSame(gridChildLinked, returnedGridChild);
            Assert.AreSame(gridChild, GetView(returnedGridChild));
            Assert.IsTrue(Grid.GetIsSharedSizeScope(gridChild));
            Assert.AreEqual(1, Grid.GetColumn(gridChild));
            Assert.AreEqual(2, Grid.GetRow(gridChild));
            Assert.AreEqual(3, Grid.GetColumnSpan(gridChild));
            Assert.AreEqual(4, Grid.GetRowSpan(gridChild));

            VisualBuilder<Button, FluentWpfSampleViewModel> gridAliasLinked = FluentWpf.Build<Button, FluentWpfSampleViewModel>();
            Button gridAliasChild = GetView(gridAliasLinked);
            gridAliasLinked.SetColumnIndex(5).SetRowIndex(6);
            Assert.AreEqual(5, Grid.GetColumn(gridAliasChild));
            Assert.AreEqual(6, Grid.GetRow(gridAliasChild));

            VisualBuilder<Button, FluentWpfSampleViewModel> canvasChildLinked = FluentWpf.Build<Button, FluentWpfSampleViewModel>();
            Button canvasChild = GetView(canvasChildLinked);
            canvasChildLinked.SetLeft(10).SetTop(20).SetRight(30).SetBottom(40).ZIndex(2);
            Assert.AreEqual(10d, Canvas.GetLeft(canvasChild));
            Assert.AreEqual(20d, Canvas.GetTop(canvasChild));
            Assert.AreEqual(30d, Canvas.GetRight(canvasChild));
            Assert.AreEqual(40d, Canvas.GetBottom(canvasChild));
            Assert.AreEqual(2, Panel.GetZIndex(canvasChild));
        });
    }

    [TestMethod]
    public void AttachedPropertyExtensionsConfigureScrollingToolTipAndContextMenu()
    {
        StaTestHelper.Run(() =>
        {
            VisualBuilder<Button, FluentWpfSampleViewModel> linked = FluentWpf.Build<Button, FluentWpfSampleViewModel>();
            Button view = GetView(linked);
            UIElement placementTarget = new Button();
            ContextMenu contextMenu = new();
            Rect placementRectangle = new(1, 2, 3, 4);

            VisualBuilder<Button, FluentWpfSampleViewModel> returned = linked
                .SetCanContentScroll(true)
                .SetHorizontalScrollBarVisibility(ScrollBarVisibility.Auto)
                .SetVerticalScrollBarVisibility(ScrollBarVisibility.Hidden)
                .SetIsDeferredScrollingEnabled(true)
                .SetPanningMode(PanningMode.HorizontalOnly)
                .SetPanningDeceleration(0.25)
                .SetPanningRatio(1.5)
                .SetToolTip("Tip")
                .SetToolTipPlacement(PlacementMode.Top)
                .SetToolTipPlacementTarget(placementTarget)
                .SetToolTipPlacementRectangle(placementRectangle)
                .SetToolTipHorizontalOffset(5)
                .SetToolTipVerticalOffset(6)
                .SetToolTipHasDropShadow(true)
                .SetToolTipInitialShowDelay(100)
                .SetToolTipBetweenShowDelay(200)
                .SetToolTipShowDuration(300)
                .SetToolTipShowOnDisabled(true)
                .SetToolTipIsEnabled(false)
                .SetContextMenu(contextMenu)
                .SetContextMenuPlacement(PlacementMode.Bottom)
                .SetContextMenuPlacementTarget(placementTarget)
                .SetContextMenuPlacementRectangle(placementRectangle)
                .SetContextMenuHorizontalOffset(7)
                .SetContextMenuVerticalOffset(8)
                .SetContextMenuHasDropShadow(true)
                .SetContextMenuIsEnabled(false)
                .SetContextMenuShowOnDisabled(true);

            Assert.AreSame(linked, returned);
            Assert.AreSame(view, GetView(returned));
            Assert.IsTrue(ScrollViewer.GetCanContentScroll(view));
            Assert.AreEqual(ScrollBarVisibility.Auto, ScrollViewer.GetHorizontalScrollBarVisibility(view));
            Assert.AreEqual(ScrollBarVisibility.Hidden, ScrollViewer.GetVerticalScrollBarVisibility(view));
            Assert.IsTrue(ScrollViewer.GetIsDeferredScrollingEnabled(view));
            Assert.AreEqual(PanningMode.HorizontalOnly, ScrollViewer.GetPanningMode(view));
            Assert.AreEqual(0.25d, ScrollViewer.GetPanningDeceleration(view));
            Assert.AreEqual(1.5d, ScrollViewer.GetPanningRatio(view));
            Assert.AreEqual("Tip", ToolTipService.GetToolTip(view));
            Assert.AreEqual(PlacementMode.Top, ToolTipService.GetPlacement(view));
            Assert.AreSame(placementTarget, ToolTipService.GetPlacementTarget(view));
            Assert.AreEqual(placementRectangle, ToolTipService.GetPlacementRectangle(view));
            Assert.AreEqual(5d, ToolTipService.GetHorizontalOffset(view));
            Assert.AreEqual(6d, ToolTipService.GetVerticalOffset(view));
            Assert.IsTrue(ToolTipService.GetHasDropShadow(view));
            Assert.AreEqual(100, ToolTipService.GetInitialShowDelay(view));
            Assert.AreEqual(200, ToolTipService.GetBetweenShowDelay(view));
            Assert.AreEqual(300, ToolTipService.GetShowDuration(view));
            Assert.IsTrue(ToolTipService.GetShowOnDisabled(view));
            Assert.IsFalse(ToolTipService.GetIsEnabled(view));
            Assert.AreSame(contextMenu, ContextMenuService.GetContextMenu(view));
            Assert.AreEqual(PlacementMode.Bottom, ContextMenuService.GetPlacement(view));
            Assert.AreSame(placementTarget, ContextMenuService.GetPlacementTarget(view));
            Assert.AreEqual(placementRectangle, ContextMenuService.GetPlacementRectangle(view));
            Assert.AreEqual(7d, ContextMenuService.GetHorizontalOffset(view));
            Assert.AreEqual(8d, ContextMenuService.GetVerticalOffset(view));
            Assert.IsTrue(ContextMenuService.GetHasDropShadow(view));
            Assert.IsFalse(ContextMenuService.GetIsEnabled(view));
            Assert.IsTrue(ContextMenuService.GetShowOnDisabled(view));
        });
    }

    [TestMethod]
    public void AttachedPropertyExtensionsConfigureKeyboardFocusValidationAndRendering()
    {
        StaTestHelper.Run(() =>
        {
            VisualBuilder<Button, FluentWpfSampleViewModel> linked = FluentWpf.Build<Button, FluentWpfSampleViewModel>();
            Button view = GetView(linked);
            Button focusTarget = new();
            ControlTemplate errorTemplate = new();
            DependencyObject adornerSite = new Border();
            DependencyObject adornerSiteFor = new Border();

            VisualBuilder<Button, FluentWpfSampleViewModel> returned = linked
                .SetTabIndex(3)
                .SetIsTabStop(false)
                .SetTabNavigation(KeyboardNavigationMode.Cycle)
                .SetControlTabNavigation(KeyboardNavigationMode.Local)
                .SetDirectionalNavigation(KeyboardNavigationMode.Contained)
                .SetAcceptsReturn(true)
                .SetIsFocusScope(true)
                .SetFocusedElement(focusTarget)
                .SetErrorTemplate(errorTemplate)
                .SetValidationAdornerSite(adornerSite)
                .SetValidationAdornerSiteFor(adornerSiteFor)
                .SetBitmapScalingMode(BitmapScalingMode.HighQuality)
                .SetCachingHint(CachingHint.Cache)
                .SetClearTypeHint(ClearTypeHint.Enabled)
                .SetEdgeMode(EdgeMode.Aliased)
                .SetCacheInvalidationThresholdMinimum(0.1)
                .SetCacheInvalidationThresholdMaximum(0.9)
                .SetTextFormattingMode(TextFormattingMode.Display)
                .SetTextRenderingMode(TextRenderingMode.Grayscale)
                .SetTextHintingMode(TextHintingMode.Animated);

            Assert.AreSame(linked, returned);
            Assert.AreSame(view, GetView(returned));
            Assert.AreEqual(3, KeyboardNavigation.GetTabIndex(view));
            Assert.IsFalse(KeyboardNavigation.GetIsTabStop(view));
            Assert.AreEqual(KeyboardNavigationMode.Cycle, KeyboardNavigation.GetTabNavigation(view));
            Assert.AreEqual(KeyboardNavigationMode.Local, KeyboardNavigation.GetControlTabNavigation(view));
            Assert.AreEqual(KeyboardNavigationMode.Contained, KeyboardNavigation.GetDirectionalNavigation(view));
            Assert.IsTrue(KeyboardNavigation.GetAcceptsReturn(view));
            Assert.IsTrue(FocusManager.GetIsFocusScope(view));
            Assert.AreSame(focusTarget, FocusManager.GetFocusedElement(view));
            Assert.AreSame(errorTemplate, Validation.GetErrorTemplate(view));
            Assert.AreSame(adornerSite, Validation.GetValidationAdornerSite(view));
            Assert.AreSame(adornerSiteFor, Validation.GetValidationAdornerSiteFor(view));
            Assert.AreEqual(BitmapScalingMode.HighQuality, RenderOptions.GetBitmapScalingMode(view));
            Assert.AreEqual(CachingHint.Cache, RenderOptions.GetCachingHint(view));
            Assert.AreEqual(ClearTypeHint.Enabled, RenderOptions.GetClearTypeHint(view));
            Assert.AreEqual(EdgeMode.Aliased, RenderOptions.GetEdgeMode(view));
            Assert.AreEqual(0.1d, RenderOptions.GetCacheInvalidationThresholdMinimum(view));
            Assert.AreEqual(0.9d, RenderOptions.GetCacheInvalidationThresholdMaximum(view));
            Assert.AreEqual(TextFormattingMode.Display, TextOptions.GetTextFormattingMode(view));
            Assert.AreEqual(TextRenderingMode.Grayscale, TextOptions.GetTextRenderingMode(view));
            Assert.AreEqual(TextHintingMode.Animated, TextOptions.GetTextHintingMode(view));
        });
    }

    [TestMethod]
    public void AttachedPropertyExtensionsConfigureVirtualizationSelectionAndAutomation()
    {
        StaTestHelper.Run(() =>
        {
            VisualBuilder<ListBox, FluentWpfSampleViewModel> linked = FluentWpf.Build<ListBox, FluentWpfSampleViewModel>();
            ListBox view = GetView(linked);
            VirtualizationCacheLength cacheLength = new(2);
            UIElement labeledBy = new TextBlock();

            VisualBuilder<ListBox, FluentWpfSampleViewModel> returned = linked
                .SetIsVirtualizing(true)
                .SetVirtualizationMode(VirtualizationMode.Recycling)
                .SetCacheLengthUnit(VirtualizationCacheLengthUnit.Page)
                .SetCacheLength(cacheLength)
                .SetIsContainerVirtualizable(true)
                .SetIsVirtualizingWhenGrouping(true)
                .SetScrollUnit(ScrollUnit.Pixel)
                .SetAutomationName("Items")
                .SetAutomationId("itemsList")
                .SetAutomationHelpText("Help")
                .SetAutomationLabeledBy(labeledBy)
                .SetAutomationIsRequiredForForm(true)
                .SetAutomationAcceleratorKey("Ctrl+L")
                .SetAutomationAccessKey("L")
                .SetAutomationItemStatus("Ready")
                .SetAutomationItemType("List")
                .SetAutomationIsColumnHeader(false)
                .SetAutomationIsRowHeader(false)
                .SetAutomationIsOffscreenBehavior(IsOffscreenBehavior.Onscreen);

            Assert.AreSame(linked, returned);
            Assert.AreSame(view, GetView(returned));
            Assert.IsTrue(VirtualizingPanel.GetIsVirtualizing(view));
            Assert.AreEqual(VirtualizationMode.Recycling, VirtualizingPanel.GetVirtualizationMode(view));
            Assert.AreEqual(cacheLength, VirtualizingPanel.GetCacheLength(view));
            Assert.AreEqual(VirtualizationCacheLengthUnit.Page, VirtualizingPanel.GetCacheLengthUnit(view));
            Assert.IsTrue(VirtualizingPanel.GetIsContainerVirtualizable(view));
            Assert.IsTrue(VirtualizingPanel.GetIsVirtualizingWhenGrouping(view));
            Assert.AreEqual(ScrollUnit.Pixel, VirtualizingPanel.GetScrollUnit(view));
            Assert.AreEqual("Items", AutomationProperties.GetName(view));
            Assert.AreEqual("itemsList", AutomationProperties.GetAutomationId(view));
            Assert.AreEqual("Help", AutomationProperties.GetHelpText(view));
            Assert.AreSame(labeledBy, AutomationProperties.GetLabeledBy(view));
            Assert.IsTrue(AutomationProperties.GetIsRequiredForForm(view));
            Assert.AreEqual("Ctrl+L", AutomationProperties.GetAcceleratorKey(view));
            Assert.AreEqual("L", AutomationProperties.GetAccessKey(view));
            Assert.AreEqual("Ready", AutomationProperties.GetItemStatus(view));
            Assert.AreEqual("List", AutomationProperties.GetItemType(view));
            Assert.IsFalse(AutomationProperties.GetIsColumnHeader(view));
            Assert.IsFalse(AutomationProperties.GetIsRowHeader(view));
            Assert.AreEqual(IsOffscreenBehavior.Onscreen, AutomationProperties.GetIsOffscreenBehavior(view));

            VisualBuilder<ListBoxItem, FluentWpfSampleViewModel> itemLinked = FluentWpf.Build<ListBoxItem, FluentWpfSampleViewModel>();
            ListBoxItem item = GetView(itemLinked);
            itemLinked.SetIsSelected(true);
            Assert.IsTrue(Selector.GetIsSelected(item));
        });
    }

    [TestMethod]
    public void AttachedPropertyExtensionsConfigureTextAndInputMethod()
    {
        StaTestHelper.Run(() =>
        {
            VisualBuilder<Button, FluentWpfSampleViewModel> linked = FluentWpf.Build<Button, FluentWpfSampleViewModel>();
            Button view = GetView(linked);
            FontFamily fontFamily = new("Segoe UI");
            SolidColorBrush foreground = new(Colors.Red);
            InputScope inputScope = new();

            VisualBuilder<Button, FluentWpfSampleViewModel> returned = linked
                .SetFontFamily(fontFamily)
                .SetFontSize(18)
                .SetFontStretch(FontStretches.Condensed)
                .SetFontStyle(FontStyles.Italic)
                .SetFontWeight(FontWeights.Bold)
                .SetForeground(foreground)
                .SetInputScope(inputScope)
                .SetIsInputMethodEnabled(false)
                .SetIsInputMethodSuspended(true)
                .SetPreferredImeConversionMode(ImeConversionModeValues.Alphanumeric)
                .SetPreferredImeSentenceMode(ImeSentenceModeValues.SingleConversion)
                .SetPreferredImeState(InputMethodState.Off);

            Assert.AreSame(linked, returned);
            Assert.AreSame(view, GetView(returned));
            Assert.AreSame(fontFamily, TextElement.GetFontFamily(view));
            Assert.AreEqual(18d, TextElement.GetFontSize(view));
            Assert.AreEqual(FontStretches.Condensed, TextElement.GetFontStretch(view));
            Assert.AreEqual(FontStyles.Italic, TextElement.GetFontStyle(view));
            Assert.AreEqual(FontWeights.Bold, TextElement.GetFontWeight(view));
            Assert.AreSame(foreground, TextElement.GetForeground(view));
            Assert.AreSame(inputScope, InputMethod.GetInputScope(view));
            Assert.IsFalse(InputMethod.GetIsInputMethodEnabled(view));
            Assert.IsTrue(InputMethod.GetIsInputMethodSuspended(view));
            Assert.AreEqual(ImeConversionModeValues.Alphanumeric, InputMethod.GetPreferredImeConversionMode(view));
            Assert.AreEqual(ImeSentenceModeValues.SingleConversion, InputMethod.GetPreferredImeSentenceMode(view));
            Assert.AreEqual(InputMethodState.Off, InputMethod.GetPreferredImeState(view));
        });
    }

    [TestMethod]
    public void StyleBuilderBuildsStyleWithBasedOnSettersAndResources()
    {
        StaTestHelper.Run(() =>
        {
            Style baseStyle = FluentWpf.Style<Button>()
                .Setter(Control.PaddingProperty, new Thickness(1))
                .Build();

            StyleBuilder builder = FluentWpf.Style<Button>()
                .BasedOn(baseStyle)
                .Setter(Control.BackgroundProperty, Brushes.Red)
                .Setter(Control.FontSizeProperty, 14d)
                .Resources(r => r.Add("Accent", Brushes.Blue));

            Style style = builder.Build();

            Assert.AreEqual(typeof(Button), style.TargetType);
            Assert.AreSame(baseStyle, style.BasedOn);
            Assert.AreEqual(2, style.Setters.Count);
            Assert.AreSame(Brushes.Blue, style.Resources["Accent"]);

            VisualBuilder<Button, FluentWpfSampleViewModel> linked = FluentWpf.Build<Button, FluentWpfSampleViewModel>();
            Button button = GetView(linked);
            linked.Style(builder);

            Assert.AreSame(style, button.Style);
            Assert.AreSame(Brushes.Red, button.Background);
            Assert.AreEqual(14d, button.FontSize);
            Assert.AreEqual(new Thickness(1), button.Padding);
        });
    }

    [TestMethod]
    public void StyleBuilderBuildsTriggersAndEventSetters()
    {
        StaTestHelper.Run(() =>
        {
            int clickCount = 0;
            RoutedEventHandler handler = (sender, args) => clickCount++;
            BeginStoryboard beginStoryboard = new() { Storyboard = new Storyboard() };

            StyleBuilder builder = FluentWpf.Style<Button>()
                .EventSetter(ButtonBase.ClickEvent, handler)
                .Trigger(Button.IsDefaultProperty, true, trigger => trigger
                    .Setter(Control.ForegroundProperty, Brushes.White)
                    .EnterAction(beginStoryboard)
                    .ExitAction(beginStoryboard))
                .DataTrigger(nameof(FluentWpfSampleViewModel.Text), "Active", trigger => trigger
                    .Setter(Control.ForegroundProperty, Brushes.Green))
                .MultiTrigger(trigger => trigger
                    .Condition(Button.IsEnabledProperty, true)
                    .Condition(Button.IsDefaultProperty, true)
                    .Setter(Control.BorderBrushProperty, Brushes.Black))
                .MultiDataTrigger(trigger => trigger
                    .Condition(nameof(FluentWpfSampleViewModel.Text), "Active")
                    .Condition(nameof(FluentWpfSampleViewModel.Width), 10d)
                    .Setter(Control.BorderThicknessProperty, new Thickness(2)))
                .EventTrigger(ButtonBase.ClickEvent, trigger => trigger
                    .Action(beginStoryboard));

            Style style = builder.Build();

            Assert.AreEqual(1, style.Setters.Count);
            EventSetter eventSetter = Assert.IsInstanceOfType<EventSetter>(style.Setters[0]);
            Assert.AreEqual(ButtonBase.ClickEvent, eventSetter.Event);
            Assert.AreSame(handler, eventSetter.Handler);

            Assert.AreEqual(5, style.Triggers.Count);

            Trigger trigger = Assert.IsInstanceOfType<Trigger>(style.Triggers[0]);
            Assert.AreEqual(Button.IsDefaultProperty, trigger.Property);
            Assert.AreEqual(true, trigger.Value);
            Assert.AreEqual(1, trigger.Setters.Count);
            Assert.AreEqual(1, trigger.EnterActions.Count);
            Assert.AreEqual(1, trigger.ExitActions.Count);
            Assert.AreSame(beginStoryboard, trigger.EnterActions[0]);

            DataTrigger dataTrigger = Assert.IsInstanceOfType<DataTrigger>(style.Triggers[1]);
            Assert.AreEqual(nameof(FluentWpfSampleViewModel.Text), Assert.IsInstanceOfType<Binding>(dataTrigger.Binding).Path.Path);
            Assert.AreEqual("Active", dataTrigger.Value);
            Assert.AreEqual(1, dataTrigger.Setters.Count);

            MultiTrigger multiTrigger = Assert.IsInstanceOfType<MultiTrigger>(style.Triggers[2]);
            Assert.AreEqual(2, multiTrigger.Conditions.Count);
            Assert.AreEqual(1, multiTrigger.Setters.Count);

            MultiDataTrigger multiDataTrigger = Assert.IsInstanceOfType<MultiDataTrigger>(style.Triggers[3]);
            Assert.AreEqual(2, multiDataTrigger.Conditions.Count);
            Assert.AreEqual(1, multiDataTrigger.Setters.Count);

            EventTrigger eventTrigger = Assert.IsInstanceOfType<EventTrigger>(style.Triggers[4]);
            Assert.AreEqual(ButtonBase.ClickEvent, eventTrigger.RoutedEvent);
            Assert.AreEqual(1, eventTrigger.Actions.Count);
            Assert.AreSame(beginStoryboard, eventTrigger.Actions[0]);

            Style runtimeStyle = FluentWpf.Style<Button>()
                .EventSetter(ButtonBase.ClickEvent, handler)
                .Trigger(Button.IsDefaultProperty, true, trigger => trigger
                    .Setter(Control.BackgroundProperty, Brushes.Green))
                .Build();

            Button button = new() { Style = runtimeStyle };
            Assert.AreNotSame(Brushes.Green, button.Background);

            button.IsDefault = true;
            Assert.AreSame(Brushes.Green, button.Background);

            button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
            Assert.AreEqual(1, clickCount);
        });
    }

    [TestMethod]
    public void DataTemplateBuilderBuildsVisualTreeWithBindingsAndResources()
    {
        StaTestHelper.Run(() =>
        {
            DataTemplateBuilder builder = FluentWpf.DataTemplate<FluentWpfSampleViewModel>()
                .Resources(r => r.Add("Accent", Brushes.Blue))
                .Root<StackPanel>(panel => panel
                    .Name("Root")
                    .SetValue(StackPanel.OrientationProperty, Orientation.Horizontal)
                    .Child<TextBlock>(text => text
                        .Name("TextBlock")
                        .SetBinding(TextBlock.TextProperty, nameof(FluentWpfSampleViewModel.Text))
                        .SetResourceReference(TextBlock.ForegroundProperty, "Accent"))
                    .Child<Border>(border => border
                        .Name("Border")
                        .SetValue(FrameworkElement.WidthProperty, 20d)))
                .DataTrigger(nameof(FluentWpfSampleViewModel.Text), "Active", trigger => trigger
                    .Setter(TextBlock.ForegroundProperty, Brushes.Green))
                .EventTrigger(ButtonBase.ClickEvent, trigger => trigger
                    .Action(new BeginStoryboard { Storyboard = new Storyboard() }));

            DataTemplate template = builder.Build();

            Assert.AreEqual(typeof(FluentWpfSampleViewModel), template.DataType);
            Assert.AreEqual(2, template.Triggers.Count);
            Assert.AreEqual("Active", Assert.IsInstanceOfType<DataTrigger>(template.Triggers[0]).Value);
            Assert.AreEqual(ButtonBase.ClickEvent, Assert.IsInstanceOfType<EventTrigger>(template.Triggers[1]).RoutedEvent);
            Assert.IsNotNull(template.VisualTree);
            Assert.AreEqual(typeof(StackPanel), template.VisualTree.Type);
            Assert.AreEqual("Root", template.VisualTree.Name);
            Assert.IsNotNull(template.VisualTree.FirstChild);
            Assert.AreEqual(typeof(TextBlock), template.VisualTree.FirstChild.Type);
            Assert.AreEqual("TextBlock", template.VisualTree.FirstChild.Name);
            Assert.IsNotNull(template.VisualTree.FirstChild.NextSibling);
            Assert.AreEqual(typeof(Border), template.VisualTree.FirstChild.NextSibling.Type);
            Assert.AreSame(Brushes.Blue, template.Resources["Accent"]);

            ContentControl contentControl = new();
            Window window = new()
            {
                Content = contentControl,
                ShowActivated = false,
                ShowInTaskbar = false,
                Visibility = Visibility.Hidden,
            };

            try
            {
                contentControl.Content = new FluentWpfSampleViewModel { Text = "Hello" };
                contentControl.ContentTemplate = template;
                window.Show();
                window.UpdateLayout();

                StackPanel root = FindVisualChild<StackPanel>(contentControl)!;
                Assert.IsNotNull(root);
                Assert.AreEqual("Root", root.Name);
                TextBlock textBlock = Assert.IsInstanceOfType<TextBlock>(root.Children[0]);
                Border border = Assert.IsInstanceOfType<Border>(root.Children[1]);

                Assert.AreEqual("TextBlock", textBlock.Name);
                Assert.AreEqual("Hello", textBlock.Text);
                Assert.AreSame(Brushes.Blue, textBlock.Foreground);
                Assert.AreEqual(20d, border.Width);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod]
    public void ResourceDictionaryBuilderAddsResourcesAndExtensionsApplyBuilders()
    {
        StaTestHelper.Run(() =>
        {
            StyleBuilder styleBuilder = FluentWpf.Style<Button>().Setter(Control.FontSizeProperty, 12d);
            DataTemplateBuilder templateBuilder = FluentWpf.DataTemplate<FluentWpfSampleViewModel>()
                .Root<TextBlock>(text => text.SetBinding(TextBlock.TextProperty, nameof(FluentWpfSampleViewModel.Text)));
            ResourceDictionary merged = new() { ["MergedValue"] = 42 };
            ResourceDictionaryBuilder builder = FluentWpf.Resources()
                .Add("Accent", Brushes.Blue)
                .Add("TitleStyle", styleBuilder)
                .Add("TitleTemplate", templateBuilder)
                .Add(styleBuilder)
                .Add(templateBuilder)
                .MergedDictionary(merged);

            Assert.AreEqual(5, builder.Count);

            ResourceDictionary resources = builder.Build();
            Assert.AreSame(resources, builder.Build());
            Assert.AreSame(Brushes.Blue, resources["Accent"]);
            Assert.AreSame(styleBuilder.Build(), resources["TitleStyle"]);
            Assert.AreSame(templateBuilder.Build(), resources["TitleTemplate"]);
            Assert.AreSame(styleBuilder.Build(), resources[typeof(Button)]);
            Assert.AreSame(templateBuilder.Build(), resources[typeof(FluentWpfSampleViewModel)]);
            Assert.AreEqual(1, resources.MergedDictionaries.Count);
            Assert.AreSame(merged, resources.MergedDictionaries[0]);

            VisualBuilder<Border, FluentWpfSampleViewModel> borderLinked = FluentWpf.Build<Border, FluentWpfSampleViewModel>();
            Border border = GetView(borderLinked);
            borderLinked.Resources(r => r.Add("Accent", Brushes.Blue));
            Assert.AreSame(Brushes.Blue, border.Resources["Accent"]);
            borderLinked.Resources(builder);
            Assert.AreSame(resources, border.Resources);
            Assert.AreSame(Brushes.Blue, border.FindResource("Accent"));

            VisualBuilder<Button, FluentWpfSampleViewModel> buttonLinked = FluentWpf.Build<Button, FluentWpfSampleViewModel>();
            Button button = GetView(buttonLinked);
            buttonLinked.Style(styleBuilder);
            Assert.AreSame(styleBuilder.Build(), button.Style);
            Assert.AreEqual(12d, button.FontSize);

            VisualBuilder<ContentControl, FluentWpfSampleViewModel> contentLinked = FluentWpf.Build<ContentControl, FluentWpfSampleViewModel>();
            ContentControl contentControl = GetView(contentLinked);
            contentLinked.ContentTemplate(templateBuilder);
            Assert.AreSame(templateBuilder.Build(), contentControl.ContentTemplate);

            VisualBuilder<ListBox, FluentWpfSampleViewModel> itemsLinked = FluentWpf.Build<ListBox, FluentWpfSampleViewModel>();
            ListBox listBox = GetView(itemsLinked);
            itemsLinked.ItemTemplate(templateBuilder);
            Assert.AreSame(templateBuilder.Build(), listBox.ItemTemplate);

            Assert.IsTrue(builder.Remove("Accent").Build().Contains("TitleStyle"));
            Assert.AreEqual(0, builder.Clear().Count);
        });
    }

    private static TView GetView<TView, TViewModel>(VisualBuilder<TView, TViewModel> linked)
        where TView : FrameworkElement
    {
        return (TView)((IVisualBuilder)linked).View;
    }

    private static T? FindVisualChild<T>(DependencyObject parent, string? name = null)
        where T : FrameworkElement
    {
        int count = VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < count; i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);
            if (child is T element && (name is null || element.Name == name))
            {
                return element;
            }

            T? result = FindVisualChild<T>(child, name);
            if (result is not null)
            {
                return result;
            }
        }

        return null;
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
