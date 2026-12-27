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

/// <summary>
/// Provides fluent content helpers for <see cref="ContentControl"/> views.
/// </summary>
public static class _ContentControlExtensions
{
    /// <summary>
    /// Replaces the content of a content control with the view produced by a nested visual builder.
    /// </summary>
    /// <typeparam name="TView">The type of content control being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="selector">A selector that receives a sub-builder sharing the current view model and returns the child visual.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Content<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Func<SubVisualBuilder<TView, TViewModel>, IVisualBuilder> selector)
        where TView : ContentControl
    {
        SubVisualBuilder<TView, TViewModel> newViewChildLinked = new(linked.ViewModel);

        linked.View.Content = selector(newViewChildLinked).View;

        return linked;
    }
}

/// <summary>
/// Provides fluent child and layout helpers for <see cref="Panel"/> views, including Canvas and Grid attached properties.
/// </summary>
public static class _PanelExtensions
{
    /// <summary>
    /// Appends the view produced by a nested visual builder to the panel's children.
    /// </summary>
    /// <typeparam name="TView">The type of panel being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="selector">A selector that receives a sub-builder sharing the current view model and returns the child visual.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Child<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Func<SubVisualBuilder<TView, TViewModel>, IVisualBuilder> selector)
        where TView : Panel
    {
        SubVisualBuilder<TView, TViewModel> newViewChildLinked = new(linked.ViewModel);

        linked.View.Children.Add(selector(newViewChildLinked).View);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="Panel.ZIndexProperty"/> attached property that controls the element's rendering order within a panel.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="zindex">The rendering order index; higher values render on top.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> ZIndex<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int zindex)
        where TView : UIElement
    {
        Panel.SetZIndex(linked.View, zindex);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="Canvas.LeftProperty"/> attached property that positions the element within a canvas.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="left">The distance in device-independent units between the element and the left edge of the canvas.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetLeft<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double left)
        where TView : UIElement
    {
        Canvas.SetLeft(linked.View, left);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="Canvas.RightProperty"/> attached property that positions the element within a canvas.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="right">The distance in device-independent units between the element and the right edge of the canvas.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetRight<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double right)
        where TView : UIElement
    {
        Canvas.SetRight(linked.View, right);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="Canvas.TopProperty"/> attached property that positions the element within a canvas.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="top">The distance in device-independent units between the element and the top edge of the canvas.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetTop<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double top)
        where TView : UIElement
    {
        Canvas.SetTop(linked.View, top);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="Canvas.BottomProperty"/> attached property that positions the element within a canvas.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="bottom">The distance in device-independent units between the element and the bottom edge of the canvas.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetBottom<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double bottom)
        where TView : UIElement
    {
        Canvas.SetBottom(linked.View, bottom);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="Grid.ColumnProperty"/> attached property that assigns the element to a grid column.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="column">The zero-based column index.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetColumnIndex<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int column)
        where TView : UIElement
    {
        Grid.SetColumn(linked.View, column);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="Grid.ColumnProperty"/> attached property that assigns the element to a grid column.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="column">The zero-based column index.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetColumn<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int column)
        where TView : UIElement
    {
        Grid.SetColumn(linked.View, column);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="Grid.RowProperty"/> attached property that assigns the element to a grid row.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="row">The zero-based row index.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetRowIndex<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int row)
        where TView : UIElement
    {
        Grid.SetRow(linked.View, row);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="Grid.RowProperty"/> attached property that assigns the element to a grid row.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="row">The zero-based row index.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetRow<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int row)
        where TView : UIElement
    {
        Grid.SetRow(linked.View, row);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="Grid.ColumnSpanProperty"/> attached property that controls how many grid columns the element spans.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="columnSpan">The number of columns spanned by the element.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetColumnSpan<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int columnSpan)
        where TView : UIElement
    {
        Grid.SetColumnSpan(linked.View, columnSpan);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="Grid.RowSpanProperty"/> attached property that controls how many grid rows the element spans.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="rowSpan">The number of rows spanned by the element.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetRowSpan<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int rowSpan)
        where TView : UIElement
    {
        Grid.SetRowSpan(linked.View, rowSpan);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="Grid.IsSharedSizeScopeProperty"/> attached property that enables shared sizing for a grid subtree.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="isSharedSizeScope"><see langword="true"/> to enable shared sizing for the grid subtree; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsSharedSizeScope<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isSharedSizeScope)
        where TView : UIElement
    {
        Grid.SetIsSharedSizeScope(linked.View, isSharedSizeScope);

        return linked;
    }

    /// <summary>
    /// Adds a row definition to a grid using the specified size and optional height constraints.
    /// </summary>
    /// <typeparam name="TView">The type of grid being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose grid receives the row definition.</param>
    /// <param name="row">The row height value interpreted according to <paramref name="gridUnitType"/>.</param>
    /// <param name="gridUnitType">The unit type used to interpret the size value.</param>
    /// <param name="minHeight">The optional minimum height, or <see langword="null"/> for no constraint.</param>
    /// <param name="maxHeight">The optional maximum height, or <see langword="null"/> for no constraint.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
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

    /// <summary>
    /// Adds a column definition to a grid using the specified size and optional width constraints.
    /// </summary>
    /// <typeparam name="TView">The type of grid being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose grid receives the column definition.</param>
    /// <param name="column">The column width value interpreted according to <paramref name="gridUnitType"/>.</param>
    /// <param name="gridUnitType">The unit type used to interpret the size value.</param>
    /// <param name="minWidth">The optional minimum width, or <see langword="null"/> for no constraint.</param>
    /// <param name="maxWidth">The optional maximum width, or <see langword="null"/> for no constraint.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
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

/// <summary>
/// Provides fluent item helpers for <see cref="ItemsControl"/> views.
/// </summary>
public static class _ItemsControlExtensions
{
    /// <summary>
    /// Adds the view produced by a nested visual builder to the items control's items collection.
    /// </summary>
    /// <typeparam name="TView">The type of items control being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="selector">A selector that receives a sub-builder sharing the current view model and returns the item visual.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Child<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Func<SubVisualBuilder<TView, TViewModel>, IVisualBuilder> selector)
        where TView : ItemsControl
    {
        SubVisualBuilder<TView, TViewModel> newViewChildLinked = new(linked.ViewModel);

        linked.View.Items.Add(selector(newViewChildLinked).View);

        return linked;
    }
}

/// <summary>
/// Provides fluent child helpers for <see cref="Decorator"/> views.
/// </summary>
public static class _DecoratorExtensions
{
    /// <summary>
    /// Assigns the view produced by a nested visual builder as the decorator's child.
    /// </summary>
    /// <typeparam name="TView">The type of decorator being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="selector">A selector that receives a sub-builder sharing the current view model and returns the child visual.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Child<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Func<SubVisualBuilder<TView, TViewModel>, IVisualBuilder> selector)
        where TView : Decorator
    {
        SubVisualBuilder<TView, TViewModel> newViewChildLinked = new(linked.ViewModel);

        linked.View.Child = selector(newViewChildLinked).View;

        return linked;
    }
}

/// <summary>
/// Provides fluent child helpers for <see cref="Popup"/> views.
/// </summary>
public static class _PopupExtensions
{
    /// <summary>
    /// Assigns the view produced by a nested visual builder as the popup's child.
    /// </summary>
    /// <typeparam name="TView">The type of popup being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose popup is configured.</param>
    /// <param name="selector">A selector that receives a sub-builder sharing the current view model and returns the child visual.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Child<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Func<SubVisualBuilder<TView, TViewModel>, IVisualBuilder> selector)
        where TView : Popup
    {
        SubVisualBuilder<TView, TViewModel> newViewChildLinked = new(linked.ViewModel);

        linked.View.Child = selector(newViewChildLinked).View;

        return linked;
    }
}

/// <summary>
/// Provides fluent layout helpers for <see cref="FrameworkElement"/> views.
/// </summary>
public static class _FrameworkElementExtensions
{
    /// <summary>
    /// Sets a uniform margin around the framework element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="uniformLength">The uniform margin applied to all four sides.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Margin<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double uniformLength)
        where TView : FrameworkElement
    {
        linked.View.Margin = new Thickness(uniformLength);
        return linked;
    }

    /// <summary>
    /// Sets the left, top, right, and bottom margins of the framework element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="left">The left margin.</param>
    /// <param name="top">The top margin.</param>
    /// <param name="right">The right margin.</param>
    /// <param name="bottom">The bottom margin.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Margin<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double left, double top, double right, double bottom)
        where TView : FrameworkElement
    {
        linked.View.Margin = new Thickness(left, top, right, bottom);
        return linked;
    }
}

/// <summary>
/// Provides fluent helpers for the <see cref="DockPanel.DockProperty"/> attached property.
/// </summary>
public static class _DockPanelExtensions
{
    /// <summary>
    /// Sets the <see cref="DockPanel.DockProperty"/> attached property that determines where the element is docked.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="dock">The side of the dock panel where the element is docked.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Dock<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, global::System.Windows.Controls.Dock dock)
        where TView : UIElement
    {
        DockPanel.SetDock(linked.View, dock);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="DockPanel.DockProperty"/> attached property that determines where the element is docked.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="dock">The side of the dock panel where the element is docked.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetDock<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, global::System.Windows.Controls.Dock dock)
        where TView : UIElement
    {
        DockPanel.SetDock(linked.View, dock);

        return linked;
    }
}

/// <summary>
/// Provides fluent helpers for <see cref="ScrollViewer"/> attached properties.
/// </summary>
public static class _ScrollViewerExtensions
{
    /// <summary>
    /// Sets the <see cref="ScrollViewer.CanContentScrollProperty"/> attached property that controls whether scrolling is item-based or pixel-based.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="canContentScroll"><see langword="true"/> to scroll by item; <see langword="false"/> to scroll by pixel.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetCanContentScroll<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool canContentScroll)
        where TView : DependencyObject
    {
        ScrollViewer.SetCanContentScroll(linked.View, canContentScroll);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ScrollViewer.HorizontalScrollBarVisibilityProperty"/> attached property.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="horizontalScrollBarVisibility">The visibility of the horizontal scroll bar.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetHorizontalScrollBarVisibility<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, ScrollBarVisibility horizontalScrollBarVisibility)
        where TView : DependencyObject
    {
        ScrollViewer.SetHorizontalScrollBarVisibility(linked.View, horizontalScrollBarVisibility);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ScrollViewer.VerticalScrollBarVisibilityProperty"/> attached property.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="verticalScrollBarVisibility">The visibility of the vertical scroll bar.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetVerticalScrollBarVisibility<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, ScrollBarVisibility verticalScrollBarVisibility)
        where TView : DependencyObject
    {
        ScrollViewer.SetVerticalScrollBarVisibility(linked.View, verticalScrollBarVisibility);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ScrollViewer.IsDeferredScrollingEnabledProperty"/> attached property that delays content updates until the scrollbar thumb is released.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="isDeferredScrollingEnabled"><see langword="true"/> to defer content updates while scrolling; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsDeferredScrollingEnabled<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isDeferredScrollingEnabled)
        where TView : DependencyObject
    {
        ScrollViewer.SetIsDeferredScrollingEnabled(linked.View, isDeferredScrollingEnabled);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ScrollViewer.PanningModeProperty"/> attached property that configures touch panning behavior.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="panningMode">The touch panning mode.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetPanningMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, PanningMode panningMode)
        where TView : DependencyObject
    {
        ScrollViewer.SetPanningMode(linked.View, panningMode);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ScrollViewer.PanningDecelerationProperty"/> attached property that controls how quickly touch panning decelerates.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="panningDeceleration">The rate at which touch panning decelerates.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetPanningDeceleration<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double panningDeceleration)
        where TView : DependencyObject
    {
        ScrollViewer.SetPanningDeceleration(linked.View, panningDeceleration);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ScrollViewer.PanningRatioProperty"/> attached property that controls the ratio of panning distance to finger movement.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="panningRatio">The ratio of panning distance to finger movement.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetPanningRatio<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double panningRatio)
        where TView : DependencyObject
    {
        ScrollViewer.SetPanningRatio(linked.View, panningRatio);

        return linked;
    }
}

/// <summary>
/// Provides fluent helpers for <see cref="ToolTipService"/> attached properties.
/// </summary>
public static class _ToolTipServiceExtensions
{
    /// <summary>
    /// Sets the <see cref="ToolTipService.ToolTipProperty"/> attached property that provides a tooltip for the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="toolTip">The tooltip content, or <see langword="null"/> to remove the tooltip.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTip<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, object? toolTip)
        where TView : DependencyObject
    {
        ToolTipService.SetToolTip(linked.View, toolTip);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ToolTipService.PlacementProperty"/> attached property that controls where the tooltip appears relative to the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="placement">The placement mode that determines where the tooltip appears relative to its target.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipPlacement<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, PlacementMode placement)
        where TView : DependencyObject
    {
        ToolTipService.SetPlacement(linked.View, placement);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ToolTipService.PlacementTargetProperty"/> attached property that identifies the element relative to which the tooltip is positioned.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="placementTarget">The element relative to which the tooltip is positioned, or <see langword="null"/> to use the configured element.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipPlacementTarget<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, UIElement? placementTarget)
        where TView : DependencyObject
    {
        ToolTipService.SetPlacementTarget(linked.View, placementTarget);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ToolTipService.PlacementRectangleProperty"/> attached property that defines the area used to position the tooltip.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="placementRectangle">The rectangle that defines the area used to position the tooltip.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipPlacementRectangle<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Rect placementRectangle)
        where TView : DependencyObject
    {
        ToolTipService.SetPlacementRectangle(linked.View, placementRectangle);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ToolTipService.HorizontalOffsetProperty"/> attached property that adjusts the tooltip's horizontal position.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="horizontalOffset">The horizontal offset applied to the tooltip position.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipHorizontalOffset<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double horizontalOffset)
        where TView : DependencyObject
    {
        ToolTipService.SetHorizontalOffset(linked.View, horizontalOffset);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ToolTipService.VerticalOffsetProperty"/> attached property that adjusts the tooltip's vertical position.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="verticalOffset">The vertical offset applied to the tooltip position.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipVerticalOffset<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double verticalOffset)
        where TView : DependencyObject
    {
        ToolTipService.SetVerticalOffset(linked.View, verticalOffset);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ToolTipService.HasDropShadowProperty"/> attached property that determines whether the tooltip displays a drop shadow.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="hasDropShadow"><see langword="true"/> to display a drop shadow; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipHasDropShadow<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool hasDropShadow)
        where TView : DependencyObject
    {
        ToolTipService.SetHasDropShadow(linked.View, hasDropShadow);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ToolTipService.InitialShowDelayProperty"/> attached property that specifies the delay before the tooltip opens.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="initialShowDelay">The delay in milliseconds before the tooltip initially opens.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipInitialShowDelay<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int initialShowDelay)
        where TView : DependencyObject
    {
        ToolTipService.SetInitialShowDelay(linked.View, initialShowDelay);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ToolTipService.BetweenShowDelayProperty"/> attached property that specifies the time between tooltips before the initial delay is used again.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="betweenShowDelay">The delay in milliseconds between tooltips before the initial delay is used again.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipBetweenShowDelay<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int betweenShowDelay)
        where TView : DependencyObject
    {
        ToolTipService.SetBetweenShowDelay(linked.View, betweenShowDelay);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ToolTipService.ShowDurationProperty"/> attached property that specifies how long the tooltip remains visible.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="showDuration">The time in milliseconds that the tooltip remains visible.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipShowDuration<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int showDuration)
        where TView : DependencyObject
    {
        ToolTipService.SetShowDuration(linked.View, showDuration);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ToolTipService.ShowOnDisabledProperty"/> attached property that determines whether the tooltip is shown for a disabled element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="showOnDisabled"><see langword="true"/> to show the tooltip for disabled elements; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipShowOnDisabled<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool showOnDisabled)
        where TView : DependencyObject
    {
        ToolTipService.SetShowOnDisabled(linked.View, showOnDisabled);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ToolTipService.IsEnabledProperty"/> attached property that enables or disables the tooltip service for the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="isEnabled"><see langword="true"/> to enable the tooltip service for the element; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetToolTipIsEnabled<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isEnabled)
        where TView : DependencyObject
    {
        ToolTipService.SetIsEnabled(linked.View, isEnabled);

        return linked;
    }
}

/// <summary>
/// Provides fluent helpers for <see cref="ContextMenuService"/> attached properties.
/// </summary>
public static class _ContextMenuServiceExtensions
{
    /// <summary>
    /// Sets the <see cref="ContextMenuService.ContextMenuProperty"/> attached property that provides a context menu for the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="contextMenu">The context menu to display, or <see langword="null"/> to remove the context menu.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenu<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, global::System.Windows.Controls.ContextMenu? contextMenu)
        where TView : DependencyObject
    {
        ContextMenuService.SetContextMenu(linked.View, contextMenu);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ContextMenuService.PlacementProperty"/> attached property that controls where the context menu appears relative to the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="placement">The placement mode that determines where the context menu appears relative to its target.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenuPlacement<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, PlacementMode placement)
        where TView : DependencyObject
    {
        ContextMenuService.SetPlacement(linked.View, placement);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ContextMenuService.PlacementTargetProperty"/> attached property that identifies the element relative to which the context menu is positioned.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="placementTarget">The element relative to which the context menu is positioned, or <see langword="null"/> to use the configured element.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenuPlacementTarget<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, UIElement? placementTarget)
        where TView : DependencyObject
    {
        ContextMenuService.SetPlacementTarget(linked.View, placementTarget);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ContextMenuService.PlacementRectangleProperty"/> attached property that defines the area used to position the context menu.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="placementRectangle">The rectangle that defines the area used to position the context menu.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenuPlacementRectangle<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Rect placementRectangle)
        where TView : DependencyObject
    {
        ContextMenuService.SetPlacementRectangle(linked.View, placementRectangle);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ContextMenuService.HorizontalOffsetProperty"/> attached property that adjusts the context menu's horizontal position.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="horizontalOffset">The horizontal offset applied to the context menu position.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenuHorizontalOffset<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double horizontalOffset)
        where TView : DependencyObject
    {
        ContextMenuService.SetHorizontalOffset(linked.View, horizontalOffset);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ContextMenuService.VerticalOffsetProperty"/> attached property that adjusts the context menu's vertical position.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="verticalOffset">The vertical offset applied to the context menu position.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenuVerticalOffset<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double verticalOffset)
        where TView : DependencyObject
    {
        ContextMenuService.SetVerticalOffset(linked.View, verticalOffset);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ContextMenuService.HasDropShadowProperty"/> attached property that determines whether the context menu displays a drop shadow.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="hasDropShadow"><see langword="true"/> to display a drop shadow; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenuHasDropShadow<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool hasDropShadow)
        where TView : DependencyObject
    {
        ContextMenuService.SetHasDropShadow(linked.View, hasDropShadow);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ContextMenuService.IsEnabledProperty"/> attached property that enables or disables the context menu service for the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="isEnabled"><see langword="true"/> to enable the context menu service for the element; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenuIsEnabled<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isEnabled)
        where TView : DependencyObject
    {
        ContextMenuService.SetIsEnabled(linked.View, isEnabled);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="ContextMenuService.ShowOnDisabledProperty"/> attached property that determines whether the context menu is shown for a disabled element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="showOnDisabled"><see langword="true"/> to show the context menu for disabled elements; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetContextMenuShowOnDisabled<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool showOnDisabled)
        where TView : DependencyObject
    {
        ContextMenuService.SetShowOnDisabled(linked.View, showOnDisabled);

        return linked;
    }
}

/// <summary>
/// Provides fluent helpers for <see cref="KeyboardNavigation"/> attached properties.
/// </summary>
public static class _KeyboardNavigationExtensions
{
    /// <summary>
    /// Sets the <see cref="KeyboardNavigation.TabIndexProperty"/> attached property that determines the tab order of the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="tabIndex">The zero-based position of the element in the tab order.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetTabIndex<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int tabIndex)
        where TView : DependencyObject
    {
        KeyboardNavigation.SetTabIndex(linked.View, tabIndex);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="KeyboardNavigation.IsTabStopProperty"/> attached property that determines whether the element is included in tab navigation.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="isTabStop"><see langword="true"/> to include the element in tab navigation; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsTabStop<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isTabStop)
        where TView : DependencyObject
    {
        KeyboardNavigation.SetIsTabStop(linked.View, isTabStop);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="KeyboardNavigation.TabNavigationProperty"/> attached property that controls how Tab and Shift+Tab navigate through child elements.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="tabNavigation">The keyboard navigation mode applied to tab navigation.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetTabNavigation<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, KeyboardNavigationMode tabNavigation)
        where TView : DependencyObject
    {
        KeyboardNavigation.SetTabNavigation(linked.View, tabNavigation);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="KeyboardNavigation.ControlTabNavigationProperty"/> attached property that controls how Ctrl+Tab navigates through child elements.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="controlTabNavigation">The keyboard navigation mode applied to Ctrl+Tab navigation.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetControlTabNavigation<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, KeyboardNavigationMode controlTabNavigation)
        where TView : DependencyObject
    {
        KeyboardNavigation.SetControlTabNavigation(linked.View, controlTabNavigation);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="KeyboardNavigation.DirectionalNavigationProperty"/> attached property that controls how arrow keys navigate through child elements.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="directionalNavigation">The keyboard navigation mode applied to directional navigation.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetDirectionalNavigation<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, KeyboardNavigationMode directionalNavigation)
        where TView : DependencyObject
    {
        KeyboardNavigation.SetDirectionalNavigation(linked.View, directionalNavigation);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="KeyboardNavigation.AcceptsReturnProperty"/> attached property that determines whether the Enter key is accepted by the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="acceptsReturn"><see langword="true"/> if the element accepts the Enter key; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAcceptsReturn<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool acceptsReturn)
        where TView : DependencyObject
    {
        KeyboardNavigation.SetAcceptsReturn(linked.View, acceptsReturn);

        return linked;
    }
}

/// <summary>
/// Provides fluent helpers for <see cref="FocusManager"/> attached properties.
/// </summary>
public static class _FocusManagerExtensions
{
    /// <summary>
    /// Sets the <see cref="FocusManager.IsFocusScopeProperty"/> attached property that determines whether the element is a focus scope.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="isFocusScope"><see langword="true"/> to make the element a focus scope; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsFocusScope<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isFocusScope)
        where TView : DependencyObject
    {
        FocusManager.SetIsFocusScope(linked.View, isFocusScope);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="FocusManager.FocusedElementProperty"/> attached property that designates the element that receives logical focus within a focus scope.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="focusedElement">The element that receives logical focus, or <see langword="null"/> to clear the focused element.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetFocusedElement<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, IInputElement? focusedElement)
        where TView : DependencyObject
    {
        FocusManager.SetFocusedElement(linked.View, focusedElement);

        return linked;
    }
}

/// <summary>
/// Provides fluent helpers for <see cref="Validation"/> attached properties.
/// </summary>
public static class _ValidationExtensions
{
    /// <summary>
    /// Sets the <see cref="Validation.ErrorTemplateProperty"/> attached property that defines the template used to render validation errors for the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="errorTemplate">The control template used to render validation errors, or <see langword="null"/> to use the default template.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetErrorTemplate<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, ControlTemplate? errorTemplate)
        where TView : DependencyObject
    {
        Validation.SetErrorTemplate(linked.View, errorTemplate);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="Validation.ValidationAdornerSiteProperty"/> attached property that identifies the element that displays validation errors for the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="adornerSite">The element that serves as the validation adorner site, or <see langword="null"/> to clear it.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetValidationAdornerSite<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, DependencyObject? adornerSite)
        where TView : DependencyObject
    {
        Validation.SetValidationAdornerSite(linked.View, adornerSite);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="Validation.ValidationAdornerSiteForProperty"/> attached property that identifies the element whose validation errors are displayed by this adorner site.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="adornerSiteFor">The element whose validation errors are displayed, or <see langword="null"/> to clear it.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetValidationAdornerSiteFor<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, DependencyObject? adornerSiteFor)
        where TView : DependencyObject
    {
        Validation.SetValidationAdornerSiteFor(linked.View, adornerSiteFor);

        return linked;
    }
}

/// <summary>
/// Provides fluent helpers for <see cref="RenderOptions"/> attached properties.
/// </summary>
public static class _RenderOptionsExtensions
{
    /// <summary>
    /// Sets the <see cref="RenderOptions.BitmapScalingModeProperty"/> attached property that selects the algorithm used to scale bitmap images.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="bitmapScalingMode">The bitmap scaling mode to apply.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetBitmapScalingMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, BitmapScalingMode bitmapScalingMode)
        where TView : DependencyObject
    {
        RenderOptions.SetBitmapScalingMode(linked.View, bitmapScalingMode);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="RenderOptions.CachingHintProperty"/> attached property that indicates whether rendered content is cached.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="cachingHint">The caching hint that controls whether rendered content is cached.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetCachingHint<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, CachingHint cachingHint)
        where TView : DependencyObject
    {
        RenderOptions.SetCachingHint(linked.View, cachingHint);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="RenderOptions.ClearTypeHintProperty"/> attached property that controls how ClearType text is rendered.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="clearTypeHint">The ClearType hint to apply to the element.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetClearTypeHint<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, ClearTypeHint clearTypeHint)
        where TView : DependencyObject
    {
        RenderOptions.SetClearTypeHint(linked.View, clearTypeHint);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="RenderOptions.EdgeModeProperty"/> attached property that controls how edges of non-text visual content are rendered.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="edgeMode">The edge rendering mode to apply.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetEdgeMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, EdgeMode edgeMode)
        where TView : DependencyObject
    {
        RenderOptions.SetEdgeMode(linked.View, edgeMode);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="RenderOptions.CacheInvalidationThresholdMinimumProperty"/> attached property that defines the lower threshold at which a cached representation is regenerated.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="cacheInvalidationThresholdMinimum">The minimum scale change that invalidates a cached representation.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetCacheInvalidationThresholdMinimum<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double cacheInvalidationThresholdMinimum)
        where TView : DependencyObject
    {
        RenderOptions.SetCacheInvalidationThresholdMinimum(linked.View, cacheInvalidationThresholdMinimum);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="RenderOptions.CacheInvalidationThresholdMaximumProperty"/> attached property that defines the upper threshold at which a cached representation is regenerated.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="cacheInvalidationThresholdMaximum">The maximum scale change that invalidates a cached representation.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetCacheInvalidationThresholdMaximum<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double cacheInvalidationThresholdMaximum)
        where TView : DependencyObject
    {
        RenderOptions.SetCacheInvalidationThresholdMaximum(linked.View, cacheInvalidationThresholdMaximum);

        return linked;
    }
}

/// <summary>
/// Provides fluent helpers for <see cref="TextOptions"/> attached properties.
/// </summary>
public static class _TextOptionsExtensions
{
    /// <summary>
    /// Sets the <see cref="TextOptions.TextFormattingModeProperty"/> attached property that selects the text formatting mode used to render the element's text.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="textFormattingMode">The text formatting mode to apply.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetTextFormattingMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, TextFormattingMode textFormattingMode)
        where TView : DependencyObject
    {
        TextOptions.SetTextFormattingMode(linked.View, textFormattingMode);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="TextOptions.TextRenderingModeProperty"/> attached property that selects the text rendering mode used to render the element's text.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="textRenderingMode">The text rendering mode to apply.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetTextRenderingMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, TextRenderingMode textRenderingMode)
        where TView : DependencyObject
    {
        TextOptions.SetTextRenderingMode(linked.View, textRenderingMode);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="TextOptions.TextHintingModeProperty"/> attached property that selects the text hinting mode used to render the element's text.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="textHintingMode">The text hinting mode to apply.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetTextHintingMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, TextHintingMode textHintingMode)
        where TView : DependencyObject
    {
        TextOptions.SetTextHintingMode(linked.View, textHintingMode);

        return linked;
    }
}

/// <summary>
/// Provides fluent helpers for <see cref="VirtualizingPanel"/> attached properties.
/// </summary>
public static class _VirtualizingPanelExtensions
{
    /// <summary>
    /// Sets the <see cref="VirtualizingPanel.IsVirtualizingProperty"/> attached property that determines whether the panel virtualizes its child items.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="isVirtualizing"><see langword="true"/> to virtualize child items; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsVirtualizing<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isVirtualizing)
        where TView : DependencyObject
    {
        VirtualizingPanel.SetIsVirtualizing(linked.View, isVirtualizing);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="VirtualizingPanel.VirtualizationModeProperty"/> attached property that selects between standard and recycling virtualization.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="virtualizationMode">The virtualization mode to use for the panel.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetVirtualizationMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, VirtualizationMode virtualizationMode)
        where TView : DependencyObject
    {
        VirtualizingPanel.SetVirtualizationMode(linked.View, virtualizationMode);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="VirtualizingPanel.CacheLengthProperty"/> attached property that defines the size of the cache before and after the viewport.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="cacheLength">The cache length before and after the viewport.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetCacheLength<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, VirtualizationCacheLength cacheLength)
        where TView : DependencyObject
    {
        VirtualizingPanel.SetCacheLength(linked.View, cacheLength);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="VirtualizingPanel.CacheLengthUnitProperty"/> attached property that defines the unit used by the cache length.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="cacheLengthUnit">The unit used to interpret the cache length.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetCacheLengthUnit<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, VirtualizationCacheLengthUnit cacheLengthUnit)
        where TView : DependencyObject
    {
        VirtualizingPanel.SetCacheLengthUnit(linked.View, cacheLengthUnit);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="VirtualizingPanel.IsContainerVirtualizableProperty"/> attached property that determines whether the container itself can be virtualized.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="isContainerVirtualizable"><see langword="true"/> to allow the container to be virtualized; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsContainerVirtualizable<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isContainerVirtualizable)
        where TView : DependencyObject
    {
        VirtualizingPanel.SetIsContainerVirtualizable(linked.View, isContainerVirtualizable);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="VirtualizingPanel.IsVirtualizingWhenGroupingProperty"/> attached property that determines whether grouped items are virtualized.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="isVirtualizingWhenGrouping"><see langword="true"/> to virtualize grouped items; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsVirtualizingWhenGrouping<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isVirtualizingWhenGrouping)
        where TView : DependencyObject
    {
        VirtualizingPanel.SetIsVirtualizingWhenGrouping(linked.View, isVirtualizingWhenGrouping);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="VirtualizingPanel.ScrollUnitProperty"/> attached property that determines whether scrolling moves by item or by pixel.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="scrollUnit">The scroll unit used when scrolling through virtualized content.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetScrollUnit<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, ScrollUnit scrollUnit)
        where TView : DependencyObject
    {
        VirtualizingPanel.SetScrollUnit(linked.View, scrollUnit);

        return linked;
    }
}

/// <summary>
/// Provides fluent helpers for <see cref="Selector"/> attached properties.
/// </summary>
public static class _SelectorExtensions
{
    /// <summary>
    /// Sets the <see cref="Selector.IsSelectedProperty"/> attached property that determines whether the element is selected.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="isSelected"><see langword="true"/> to select the element; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsSelected<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isSelected)
        where TView : DependencyObject
    {
        Selector.SetIsSelected(linked.View, isSelected);

        return linked;
    }
}

/// <summary>
/// Provides fluent helpers for <see cref="AutomationProperties"/> attached properties.
/// </summary>
public static class _AutomationPropertiesExtensions
{
    /// <summary>
    /// Sets the <see cref="AutomationProperties.NameProperty"/> attached property that provides the accessible name of the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="name">The accessible name of the element, or <see langword="null"/> to clear it.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationName<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, string? name)
        where TView : DependencyObject
    {
        AutomationProperties.SetName(linked.View, name);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="AutomationProperties.AutomationIdProperty"/> attached property that provides the UI Automation identifier of the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="automationId">The UI Automation identifier of the element, or <see langword="null"/> to clear it.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationId<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, string? automationId)
        where TView : DependencyObject
    {
        AutomationProperties.SetAutomationId(linked.View, automationId);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="AutomationProperties.HelpTextProperty"/> attached property that provides descriptive help text for the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="helpText">The help text associated with the element, or <see langword="null"/> to clear it.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationHelpText<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, string? helpText)
        where TView : DependencyObject
    {
        AutomationProperties.SetHelpText(linked.View, helpText);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="AutomationProperties.LabeledByProperty"/> attached property that identifies the element that labels the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="labeledBy">The element that contains the label for the element, or <see langword="null"/> to clear it.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationLabeledBy<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, UIElement? labeledBy)
        where TView : DependencyObject
    {
        AutomationProperties.SetLabeledBy(linked.View, labeledBy);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="AutomationProperties.IsRequiredForFormProperty"/> attached property that indicates whether the element is required to be filled out in a form.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="isRequiredForForm"><see langword="true"/> if the element is required for a form; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationIsRequiredForForm<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isRequiredForForm)
        where TView : DependencyObject
    {
        AutomationProperties.SetIsRequiredForForm(linked.View, isRequiredForForm);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="AutomationProperties.AcceleratorKeyProperty"/> attached property that provides the keyboard shortcut that activates the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="acceleratorKey">The accelerator key string, or <see langword="null"/> to clear it.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationAcceleratorKey<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, string? acceleratorKey)
        where TView : DependencyObject
    {
        AutomationProperties.SetAcceleratorKey(linked.View, acceleratorKey);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="AutomationProperties.AccessKeyProperty"/> attached property that provides the access key for the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="accessKey">The access key string, or <see langword="null"/> to clear it.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationAccessKey<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, string? accessKey)
        where TView : DependencyObject
    {
        AutomationProperties.SetAccessKey(linked.View, accessKey);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="AutomationProperties.ItemStatusProperty"/> attached property that describes the status of an item within an element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="itemStatus">The item status description, or <see langword="null"/> to clear it.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationItemStatus<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, string? itemStatus)
        where TView : DependencyObject
    {
        AutomationProperties.SetItemStatus(linked.View, itemStatus);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="AutomationProperties.ItemTypeProperty"/> attached property that describes the type of an item within an element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="itemType">The item type description, or <see langword="null"/> to clear it.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationItemType<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, string? itemType)
        where TView : DependencyObject
    {
        AutomationProperties.SetItemType(linked.View, itemType);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="AutomationProperties.IsColumnHeaderProperty"/> attached property that indicates whether the element is a column header.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="isColumnHeader"><see langword="true"/> if the element is a column header; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationIsColumnHeader<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isColumnHeader)
        where TView : DependencyObject
    {
        AutomationProperties.SetIsColumnHeader(linked.View, isColumnHeader);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="AutomationProperties.IsRowHeaderProperty"/> attached property that indicates whether the element is a row header.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="isRowHeader"><see langword="true"/> if the element is a row header; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationIsRowHeader<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isRowHeader)
        where TView : DependencyObject
    {
        AutomationProperties.SetIsRowHeader(linked.View, isRowHeader);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="AutomationProperties.IsOffscreenBehaviorProperty"/> attached property that determines how UI Automation reports whether the element is offscreen.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="isOffscreenBehavior">The behavior that determines how the offscreen state is reported.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetAutomationIsOffscreenBehavior<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, IsOffscreenBehavior isOffscreenBehavior)
        where TView : DependencyObject
    {
        AutomationProperties.SetIsOffscreenBehavior(linked.View, isOffscreenBehavior);

        return linked;
    }
}

/// <summary>
/// Provides fluent helpers for <see cref="TextElement"/> attached properties.
/// </summary>
public static class _TextElementExtensions
{
    /// <summary>
    /// Sets the <see cref="TextElement.FontFamilyProperty"/> attached property that specifies the font family for the element's text.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="fontFamily">The font family to apply to the element's text.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetFontFamily<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, FontFamily fontFamily)
        where TView : DependencyObject
    {
        TextElement.SetFontFamily(linked.View, fontFamily);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="TextElement.FontSizeProperty"/> attached property that specifies the font size for the element's text.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="fontSize">The font size to apply to the element's text.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetFontSize<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, double fontSize)
        where TView : DependencyObject
    {
        TextElement.SetFontSize(linked.View, fontSize);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="TextElement.FontStretchProperty"/> attached property that specifies the font stretch for the element's text.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="fontStretch">The font stretch to apply to the element's text.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetFontStretch<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, FontStretch fontStretch)
        where TView : DependencyObject
    {
        TextElement.SetFontStretch(linked.View, fontStretch);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="TextElement.FontStyleProperty"/> attached property that specifies the font style for the element's text.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="fontStyle">The font style to apply to the element's text.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetFontStyle<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, FontStyle fontStyle)
        where TView : DependencyObject
    {
        TextElement.SetFontStyle(linked.View, fontStyle);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="TextElement.FontWeightProperty"/> attached property that specifies the font weight for the element's text.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="fontWeight">The font weight to apply to the element's text.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetFontWeight<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, FontWeight fontWeight)
        where TView : DependencyObject
    {
        TextElement.SetFontWeight(linked.View, fontWeight);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="TextElement.ForegroundProperty"/> attached property that specifies the brush used to paint the element's text.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="foreground">The brush used to paint the element's text.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetForeground<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Brush foreground)
        where TView : DependencyObject
    {
        TextElement.SetForeground(linked.View, foreground);

        return linked;
    }
}

/// <summary>
/// Provides fluent helpers for <see cref="InputMethod"/> attached properties.
/// </summary>
public static class _InputMethodExtensions
{
    /// <summary>
    /// Sets the <see cref="InputMethod.InputScopeProperty"/> attached property that specifies the input scope used by the input method.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="inputScope">The input scope that describes the expected input for the element.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetInputScope<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, InputScope inputScope)
        where TView : DependencyObject
    {
        InputMethod.SetInputScope(linked.View, inputScope);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="InputMethod.IsInputMethodEnabledProperty"/> attached property that determines whether input methods are enabled for the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="isInputMethodEnabled"><see langword="true"/> to enable input methods; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsInputMethodEnabled<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isInputMethodEnabled)
        where TView : DependencyObject
    {
        InputMethod.SetIsInputMethodEnabled(linked.View, isInputMethodEnabled);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="InputMethod.IsInputMethodSuspendedProperty"/> attached property that determines whether input method processing is suspended for the element.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="isInputMethodSuspended"><see langword="true"/> to suspend input method processing; otherwise <see langword="false"/>.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetIsInputMethodSuspended<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, bool isInputMethodSuspended)
        where TView : DependencyObject
    {
        InputMethod.SetIsInputMethodSuspended(linked.View, isInputMethodSuspended);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="InputMethod.PreferredImeConversionModeProperty"/> attached property that specifies the preferred conversion mode for the input method editor.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="conversionMode">The preferred IME conversion mode.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetPreferredImeConversionMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, ImeConversionModeValues conversionMode)
        where TView : DependencyObject
    {
        InputMethod.SetPreferredImeConversionMode(linked.View, conversionMode);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="InputMethod.PreferredImeSentenceModeProperty"/> attached property that specifies the preferred sentence mode for the input method editor.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="sentenceMode">The preferred IME sentence mode.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetPreferredImeSentenceMode<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, ImeSentenceModeValues sentenceMode)
        where TView : DependencyObject
    {
        InputMethod.SetPreferredImeSentenceMode(linked.View, sentenceMode);

        return linked;
    }

    /// <summary>
    /// Sets the <see cref="InputMethod.PreferredImeStateProperty"/> attached property that specifies the preferred enabled state of the input method editor.
    /// </summary>
    /// <typeparam name="TView">The type of element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of the view model associated with the view.</typeparam>
    /// <param name="linked">The builder whose view is configured.</param>
    /// <param name="preferredImeState">The preferred IME state.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> SetPreferredImeState<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, InputMethodState preferredImeState)
        where TView : DependencyObject
    {
        InputMethod.SetPreferredImeState(linked.View, preferredImeState);

        return linked;
    }
}
