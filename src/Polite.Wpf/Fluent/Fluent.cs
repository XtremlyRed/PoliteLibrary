using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

namespace Polite.Wpf;

public static class FluentWpf
{
    public static VisualBuilder<Target, object> Build<Target>(Target target)
    {
        return Build<Target, object>(target, null!, false);
    }

    public static VisualBuilder<TView, TViewModel> Build<TView, TViewModel>()
        where TView : FrameworkElement, new()
        where TViewModel : new()
    {
        return Build<TView, TViewModel>(new(), new());
    }

    public static VisualBuilder<TView, TViewModel> Build<TView, TViewModel>(TViewModel viewModel)
        where TView : FrameworkElement, new()
    {
        return Build<TView, TViewModel>(new(), viewModel);
    }

    public static VisualBuilder<TView, TViewModel> Build<TView, TViewModel>(TView view, TViewModel viewModel)
        where TView : FrameworkElement, new()
    {
        view.DataContext = viewModel;
        return Build<TView, TViewModel>(view, viewModel, true);
    }

    internal static VisualBuilder<TView, TViewModel> Build<TView, TViewModel>(TView view, TViewModel viewModel, bool replaceDataContext)
    {
        if (replaceDataContext && view is FrameworkElement element)
        {
            element.DataContext = viewModel;
        }
        return new VisualBuilder<TView, TViewModel>(view, viewModel);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string GetPropertyName<TSource, TPropertyType>(Expression<Func<TSource, TPropertyType>> propertySelector)
    {
        if (propertySelector is null)
        {
            return string.Empty;
        }

        if (propertySelector.Body is MemberExpression memberExpression)
        {
            return memberExpression.Member.Name;
        }

        UnaryExpression? unaryExpression = propertySelector.Body as UnaryExpression;

        return unaryExpression?.Operand is MemberExpression memberExpression2 ? memberExpression2.Member.Name : string.Empty;
    }
}

public interface IVisualBuilder
{
    UIElement View { get; }
}

public class VisualBuilder<TView, TViewModel>(TView view, TViewModel viewModel) : IVisualBuilder
{
    UIElement IVisualBuilder.View => (View as UIElement)!;

    internal readonly TView View = view;

    internal readonly TViewModel ViewModel = viewModel;
}

public class SubVisualBuilder<TView, TViewModel>(TViewModel viewModel)
    where TView : FrameworkElement
{
    public VisualBuilder<TNewView, TViewModel> Build<TNewView>()
        where TNewView : FrameworkElement, new()
    {
        return FluentWpf.Build<TNewView, TViewModel>(new(), viewModel, false);
    }

    public VisualBuilder<TNewView, TViewModel> Build<TNewView>(TNewView newView)
        where TNewView : FrameworkElement, new()
    {
        return FluentWpf.Build<TNewView, TViewModel>(newView, viewModel, false);
    }
}

public static class ContentControlExtensions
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

public static class PanelExtensions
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
    public static VisualBuilder<TView, TViewModel> SetRowIndex<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, int row)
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

public static class ItemsControlExtensions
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

public static class DecoratorExtensions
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

public static class PopupExtensions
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

public static class FrameworkElementExtensions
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
