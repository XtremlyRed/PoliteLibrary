using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using FontFamily = System.Windows.Media.FontFamily;
using FontStyle = System.Windows.FontStyle;

namespace Polite.Wpf;

public static class _ContentControlExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Content<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Func<SubVisualBuilder<TView, TViewModel>, IVisualBuilder> selector)
        where TView : ContentControl
    {
        SubVisualBuilder<TView, TViewModel> newViewChildLinked = new(linked.ViewModel);

        linked.View.Content = selector(newViewChildLinked).View;

        return linked;
    }
}

public static class _PanelExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Child<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Func<SubVisualBuilder<TView, TViewModel>, IVisualBuilder> selector)
        where TView : Panel
    {
        SubVisualBuilder<TView, TViewModel> newViewChildLinked = new(linked.ViewModel);

        linked.View.Children.Add(selector(newViewChildLinked).View);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> ZIndex<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int zindex)
        where TView : UIElement
    {
        Panel.SetZIndex(linked.View, zindex);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetLeft<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double left)
        where TView : UIElement
    {
        Canvas.SetLeft(linked.View, left);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetRight<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double right)
        where TView : UIElement
    {
        Canvas.SetRight(linked.View, right);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetTop<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double top)
        where TView : UIElement
    {
        Canvas.SetTop(linked.View, top);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetBottom<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double bottom)
        where TView : UIElement
    {
        Canvas.SetBottom(linked.View, bottom);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetColumnIndex<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int column)
        where TView : UIElement
    {
        Grid.SetColumn(linked.View, column);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetColumn<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int column)
        where TView : UIElement
    {
        Grid.SetColumn(linked.View, column);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetRowIndex<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int row)
        where TView : UIElement
    {
        Grid.SetRow(linked.View, row);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetRow<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int row)
        where TView : UIElement
    {
        Grid.SetRow(linked.View, row);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetColumnSpan<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int columnSpan)
        where TView : UIElement
    {
        Grid.SetColumnSpan(linked.View, columnSpan);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetRowSpan<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int rowSpan)
        where TView : UIElement
    {
        Grid.SetRowSpan(linked.View, rowSpan);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsSharedSizeScope<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isSharedSizeScope)
        where TView : UIElement
    {
        Grid.SetIsSharedSizeScope(linked.View, isSharedSizeScope);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> AddRowDefinition<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double row, GridUnitType gridUnitType, double? minHeight = null, double? maxHeight = null)
        where TView : Grid
    {
        RowDefinition rowDefinition = new()
        {
            Height = new GridLength(row, gridUnitType),
            MinHeight = minHeight ?? double.NaN,
            MaxHeight = maxHeight ?? double.NaN,
        };

        linked.View.RowDefinitions.Add(rowDefinition);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> AddColumnDefinition<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double column, GridUnitType gridUnitType, double? minWidth = null, double? maxWidth = null)
        where TView : Grid
    {
        ColumnDefinition columnDefinition = new()
        {
            Width = new GridLength(column, gridUnitType),
            MinWidth = minWidth ?? double.NaN,
            MaxWidth = maxWidth ?? double.NaN,
        };

        linked.View.ColumnDefinitions.Add(columnDefinition);

        return linked;
    }
}

public static class _ItemsControlExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Child<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Func<SubVisualBuilder<TView, TViewModel>, IVisualBuilder> selector)
        where TView : ItemsControl
    {
        SubVisualBuilder<TView, TViewModel> newViewChildLinked = new(linked.ViewModel);

        linked.View.Items.Add(selector(newViewChildLinked).View);

        return linked;
    }
}

public static class _DecoratorExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Child<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Func<SubVisualBuilder<TView, TViewModel>, IVisualBuilder> selector)
        where TView : Decorator
    {
        SubVisualBuilder<TView, TViewModel> newViewChildLinked = new(linked.ViewModel);

        linked.View.Child = selector(newViewChildLinked).View;

        return linked;
    }
}

public static class _PopupExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Child<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Func<SubVisualBuilder<TView, TViewModel>, IVisualBuilder> selector)
        where TView : Popup
    {
        SubVisualBuilder<TView, TViewModel> newViewChildLinked = new(linked.ViewModel);

        linked.View.Child = selector(newViewChildLinked).View;

        return linked;
    }
}

public static class _FrameworkElementExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Margin<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double uniformLength)
        where TView : FrameworkElement
    {
        linked.View.Margin = new Thickness(uniformLength);
        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Margin<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double left, double top, double right, double bottom)
        where TView : FrameworkElement
    {
        linked.View.Margin = new Thickness(left, top, right, bottom);
        return linked;
    }
}

public static class _DockPanelExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Dock<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, global::System.Windows.Controls.Dock dock)
        where TView : UIElement
    {
        DockPanel.SetDock(linked.View, dock);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetDock<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, global::System.Windows.Controls.Dock dock)
        where TView : UIElement
    {
        DockPanel.SetDock(linked.View, dock);

        return linked;
    }
}

public static class _ScrollViewerExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetCanContentScroll<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool canContentScroll)
        where TView : DependencyObject
    {
        ScrollViewer.SetCanContentScroll(linked.View, canContentScroll);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetHorizontalScrollBarVisibility<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, ScrollBarVisibility horizontalScrollBarVisibility)
        where TView : DependencyObject
    {
        ScrollViewer.SetHorizontalScrollBarVisibility(linked.View, horizontalScrollBarVisibility);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetVerticalScrollBarVisibility<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, ScrollBarVisibility verticalScrollBarVisibility)
        where TView : DependencyObject
    {
        ScrollViewer.SetVerticalScrollBarVisibility(linked.View, verticalScrollBarVisibility);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsDeferredScrollingEnabled<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isDeferredScrollingEnabled)
        where TView : DependencyObject
    {
        ScrollViewer.SetIsDeferredScrollingEnabled(linked.View, isDeferredScrollingEnabled);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetPanningMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, PanningMode panningMode)
        where TView : DependencyObject
    {
        ScrollViewer.SetPanningMode(linked.View, panningMode);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetPanningDeceleration<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double panningDeceleration)
        where TView : DependencyObject
    {
        ScrollViewer.SetPanningDeceleration(linked.View, panningDeceleration);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetPanningRatio<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double panningRatio)
        where TView : DependencyObject
    {
        ScrollViewer.SetPanningRatio(linked.View, panningRatio);

        return linked;
    }
}

public static class _ToolTipServiceExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTip<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, object? toolTip)
        where TView : DependencyObject
    {
        ToolTipService.SetToolTip(linked.View, toolTip);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipPlacement<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, PlacementMode placement)
        where TView : DependencyObject
    {
        ToolTipService.SetPlacement(linked.View, placement);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipPlacementTarget<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, UIElement? placementTarget)
        where TView : DependencyObject
    {
        ToolTipService.SetPlacementTarget(linked.View, placementTarget);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipPlacementRectangle<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Rect placementRectangle)
        where TView : DependencyObject
    {
        ToolTipService.SetPlacementRectangle(linked.View, placementRectangle);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipHorizontalOffset<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double horizontalOffset)
        where TView : DependencyObject
    {
        ToolTipService.SetHorizontalOffset(linked.View, horizontalOffset);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipVerticalOffset<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double verticalOffset)
        where TView : DependencyObject
    {
        ToolTipService.SetVerticalOffset(linked.View, verticalOffset);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipHasDropShadow<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool hasDropShadow)
        where TView : DependencyObject
    {
        ToolTipService.SetHasDropShadow(linked.View, hasDropShadow);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipInitialShowDelay<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int initialShowDelay)
        where TView : DependencyObject
    {
        ToolTipService.SetInitialShowDelay(linked.View, initialShowDelay);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipBetweenShowDelay<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int betweenShowDelay)
        where TView : DependencyObject
    {
        ToolTipService.SetBetweenShowDelay(linked.View, betweenShowDelay);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipShowDuration<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int showDuration)
        where TView : DependencyObject
    {
        ToolTipService.SetShowDuration(linked.View, showDuration);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipShowOnDisabled<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool showOnDisabled)
        where TView : DependencyObject
    {
        ToolTipService.SetShowOnDisabled(linked.View, showOnDisabled);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipIsEnabled<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isEnabled)
        where TView : DependencyObject
    {
        ToolTipService.SetIsEnabled(linked.View, isEnabled);

        return linked;
    }
}

public static class _ContextMenuServiceExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenu<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, global::System.Windows.Controls.ContextMenu? contextMenu)
        where TView : DependencyObject
    {
        ContextMenuService.SetContextMenu(linked.View, contextMenu);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenuPlacement<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, PlacementMode placement)
        where TView : DependencyObject
    {
        ContextMenuService.SetPlacement(linked.View, placement);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenuPlacementTarget<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, UIElement? placementTarget)
        where TView : DependencyObject
    {
        ContextMenuService.SetPlacementTarget(linked.View, placementTarget);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenuPlacementRectangle<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Rect placementRectangle)
        where TView : DependencyObject
    {
        ContextMenuService.SetPlacementRectangle(linked.View, placementRectangle);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenuHorizontalOffset<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double horizontalOffset)
        where TView : DependencyObject
    {
        ContextMenuService.SetHorizontalOffset(linked.View, horizontalOffset);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenuVerticalOffset<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double verticalOffset)
        where TView : DependencyObject
    {
        ContextMenuService.SetVerticalOffset(linked.View, verticalOffset);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenuHasDropShadow<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool hasDropShadow)
        where TView : DependencyObject
    {
        ContextMenuService.SetHasDropShadow(linked.View, hasDropShadow);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenuIsEnabled<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isEnabled)
        where TView : DependencyObject
    {
        ContextMenuService.SetIsEnabled(linked.View, isEnabled);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenuShowOnDisabled<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool showOnDisabled)
        where TView : DependencyObject
    {
        ContextMenuService.SetShowOnDisabled(linked.View, showOnDisabled);

        return linked;
    }
}

public static class _KeyboardNavigationExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetTabIndex<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int tabIndex)
        where TView : DependencyObject
    {
        KeyboardNavigation.SetTabIndex(linked.View, tabIndex);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsTabStop<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isTabStop)
        where TView : DependencyObject
    {
        KeyboardNavigation.SetIsTabStop(linked.View, isTabStop);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetTabNavigation<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, KeyboardNavigationMode tabNavigation)
        where TView : DependencyObject
    {
        KeyboardNavigation.SetTabNavigation(linked.View, tabNavigation);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetControlTabNavigation<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, KeyboardNavigationMode controlTabNavigation)
        where TView : DependencyObject
    {
        KeyboardNavigation.SetControlTabNavigation(linked.View, controlTabNavigation);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetDirectionalNavigation<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, KeyboardNavigationMode directionalNavigation)
        where TView : DependencyObject
    {
        KeyboardNavigation.SetDirectionalNavigation(linked.View, directionalNavigation);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAcceptsReturn<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool acceptsReturn)
        where TView : DependencyObject
    {
        KeyboardNavigation.SetAcceptsReturn(linked.View, acceptsReturn);

        return linked;
    }
}

public static class _FocusManagerExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsFocusScope<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isFocusScope)
        where TView : DependencyObject
    {
        FocusManager.SetIsFocusScope(linked.View, isFocusScope);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetFocusedElement<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, IInputElement? focusedElement)
        where TView : DependencyObject
    {
        FocusManager.SetFocusedElement(linked.View, focusedElement);

        return linked;
    }
}

public static class _ValidationExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetErrorTemplate<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, ControlTemplate? errorTemplate)
        where TView : DependencyObject
    {
        Validation.SetErrorTemplate(linked.View, errorTemplate);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetValidationAdornerSite<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, DependencyObject? adornerSite)
        where TView : DependencyObject
    {
        Validation.SetValidationAdornerSite(linked.View, adornerSite);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetValidationAdornerSiteFor<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, DependencyObject? adornerSiteFor)
        where TView : DependencyObject
    {
        Validation.SetValidationAdornerSiteFor(linked.View, adornerSiteFor);

        return linked;
    }
}

public static class _RenderOptionsExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetBitmapScalingMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, BitmapScalingMode bitmapScalingMode)
        where TView : DependencyObject
    {
        RenderOptions.SetBitmapScalingMode(linked.View, bitmapScalingMode);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetCachingHint<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, CachingHint cachingHint)
        where TView : DependencyObject
    {
        RenderOptions.SetCachingHint(linked.View, cachingHint);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetClearTypeHint<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, ClearTypeHint clearTypeHint)
        where TView : DependencyObject
    {
        RenderOptions.SetClearTypeHint(linked.View, clearTypeHint);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetEdgeMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, EdgeMode edgeMode)
        where TView : DependencyObject
    {
        RenderOptions.SetEdgeMode(linked.View, edgeMode);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetCacheInvalidationThresholdMinimum<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double cacheInvalidationThresholdMinimum)
        where TView : DependencyObject
    {
        RenderOptions.SetCacheInvalidationThresholdMinimum(linked.View, cacheInvalidationThresholdMinimum);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetCacheInvalidationThresholdMaximum<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double cacheInvalidationThresholdMaximum)
        where TView : DependencyObject
    {
        RenderOptions.SetCacheInvalidationThresholdMaximum(linked.View, cacheInvalidationThresholdMaximum);

        return linked;
    }
}

public static class _TextOptionsExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetTextFormattingMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, TextFormattingMode textFormattingMode)
        where TView : DependencyObject
    {
        TextOptions.SetTextFormattingMode(linked.View, textFormattingMode);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetTextRenderingMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, TextRenderingMode textRenderingMode)
        where TView : DependencyObject
    {
        TextOptions.SetTextRenderingMode(linked.View, textRenderingMode);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetTextHintingMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, TextHintingMode textHintingMode)
        where TView : DependencyObject
    {
        TextOptions.SetTextHintingMode(linked.View, textHintingMode);

        return linked;
    }
}

public static class _VirtualizingPanelExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsVirtualizing<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isVirtualizing)
        where TView : DependencyObject
    {
        VirtualizingPanel.SetIsVirtualizing(linked.View, isVirtualizing);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetVirtualizationMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, VirtualizationMode virtualizationMode)
        where TView : DependencyObject
    {
        VirtualizingPanel.SetVirtualizationMode(linked.View, virtualizationMode);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetCacheLength<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, VirtualizationCacheLength cacheLength)
        where TView : DependencyObject
    {
        VirtualizingPanel.SetCacheLength(linked.View, cacheLength);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetCacheLengthUnit<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, VirtualizationCacheLengthUnit cacheLengthUnit)
        where TView : DependencyObject
    {
        VirtualizingPanel.SetCacheLengthUnit(linked.View, cacheLengthUnit);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsContainerVirtualizable<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isContainerVirtualizable)
        where TView : DependencyObject
    {
        VirtualizingPanel.SetIsContainerVirtualizable(linked.View, isContainerVirtualizable);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsVirtualizingWhenGrouping<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isVirtualizingWhenGrouping)
        where TView : DependencyObject
    {
        VirtualizingPanel.SetIsVirtualizingWhenGrouping(linked.View, isVirtualizingWhenGrouping);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetScrollUnit<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, ScrollUnit scrollUnit)
        where TView : DependencyObject
    {
        VirtualizingPanel.SetScrollUnit(linked.View, scrollUnit);

        return linked;
    }
}

public static class _SelectorExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsSelected<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isSelected)
        where TView : DependencyObject
    {
        Selector.SetIsSelected(linked.View, isSelected);

        return linked;
    }
}

public static class _AutomationPropertiesExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationName<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, string? name)
        where TView : DependencyObject
    {
        AutomationProperties.SetName(linked.View, name);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationId<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, string? automationId)
        where TView : DependencyObject
    {
        AutomationProperties.SetAutomationId(linked.View, automationId);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationHelpText<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, string? helpText)
        where TView : DependencyObject
    {
        AutomationProperties.SetHelpText(linked.View, helpText);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationLabeledBy<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, UIElement? labeledBy)
        where TView : DependencyObject
    {
        AutomationProperties.SetLabeledBy(linked.View, labeledBy);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationIsRequiredForForm<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isRequiredForForm)
        where TView : DependencyObject
    {
        AutomationProperties.SetIsRequiredForForm(linked.View, isRequiredForForm);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationAcceleratorKey<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, string? acceleratorKey)
        where TView : DependencyObject
    {
        AutomationProperties.SetAcceleratorKey(linked.View, acceleratorKey);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationAccessKey<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, string? accessKey)
        where TView : DependencyObject
    {
        AutomationProperties.SetAccessKey(linked.View, accessKey);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationItemStatus<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, string? itemStatus)
        where TView : DependencyObject
    {
        AutomationProperties.SetItemStatus(linked.View, itemStatus);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationItemType<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, string? itemType)
        where TView : DependencyObject
    {
        AutomationProperties.SetItemType(linked.View, itemType);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationIsColumnHeader<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isColumnHeader)
        where TView : DependencyObject
    {
        AutomationProperties.SetIsColumnHeader(linked.View, isColumnHeader);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationIsRowHeader<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isRowHeader)
        where TView : DependencyObject
    {
        AutomationProperties.SetIsRowHeader(linked.View, isRowHeader);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationIsOffscreenBehavior<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, IsOffscreenBehavior isOffscreenBehavior)
        where TView : DependencyObject
    {
        AutomationProperties.SetIsOffscreenBehavior(linked.View, isOffscreenBehavior);

        return linked;
    }
}

public static class _TextElementExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetFontFamily<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, FontFamily fontFamily)
        where TView : DependencyObject
    {
        TextElement.SetFontFamily(linked.View, fontFamily);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetFontSize<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double fontSize)
        where TView : DependencyObject
    {
        TextElement.SetFontSize(linked.View, fontSize);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetFontStretch<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, FontStretch fontStretch)
        where TView : DependencyObject
    {
        TextElement.SetFontStretch(linked.View, fontStretch);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetFontStyle<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, FontStyle fontStyle)
        where TView : DependencyObject
    {
        TextElement.SetFontStyle(linked.View, fontStyle);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetFontWeight<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, FontWeight fontWeight)
        where TView : DependencyObject
    {
        TextElement.SetFontWeight(linked.View, fontWeight);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetForeground<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Brush foreground)
        where TView : DependencyObject
    {
        TextElement.SetForeground(linked.View, foreground);

        return linked;
    }
}

public static class _InputMethodExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetInputScope<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, InputScope inputScope)
        where TView : DependencyObject
    {
        InputMethod.SetInputScope(linked.View, inputScope);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsInputMethodEnabled<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isInputMethodEnabled)
        where TView : DependencyObject
    {
        InputMethod.SetIsInputMethodEnabled(linked.View, isInputMethodEnabled);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsInputMethodSuspended<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isInputMethodSuspended)
        where TView : DependencyObject
    {
        InputMethod.SetIsInputMethodSuspended(linked.View, isInputMethodSuspended);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetPreferredImeConversionMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, ImeConversionModeValues conversionMode)
        where TView : DependencyObject
    {
        InputMethod.SetPreferredImeConversionMode(linked.View, conversionMode);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetPreferredImeSentenceMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, ImeSentenceModeValues sentenceMode)
        where TView : DependencyObject
    {
        InputMethod.SetPreferredImeSentenceMode(linked.View, sentenceMode);

        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetPreferredImeState<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, InputMethodState preferredImeState)
        where TView : DependencyObject
    {
        InputMethod.SetPreferredImeState(linked.View, preferredImeState);

        return linked;
    }
}
