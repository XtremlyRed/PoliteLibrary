using System.Diagnostics;
using System.Linq.Expressions;
using System.Windows;
using System.Windows.Controls;

namespace Polite.Wpf;

public static class FluentWpf
{
    public static ViewLinked<TView, TViewModel> With<TView, TViewModel>()
        where TView : FrameworkElement, new()
        where TViewModel : new()
    {
        return With<TView, TViewModel>(new(), new());
    }

    public static ViewLinked<TView, TViewModel> With<TView, TViewModel>(TViewModel viewModel)
        where TView : FrameworkElement, new()
    {
        return With<TView, TViewModel>(new(), viewModel);
    }

    public static ViewLinked<TView, TViewModel> With<TView, TViewModel>(TView view, TViewModel viewModel)
        where TView : FrameworkElement, new()
    {
        view.DataContext = viewModel;
        return With<TView, TViewModel>(view, viewModel, true);
    }

    internal static ViewLinked<TView, TViewModel> With<TView, TViewModel>(TView view, TViewModel viewModel, bool replaceDataContext)
        where TView : FrameworkElement, new()
    {
        if (replaceDataContext)
        {
            view.DataContext = viewModel;
        }
        return new ViewLinked<TView, TViewModel>(view, viewModel);
    }

    public static string GetPropertyName<TSource, TPropertyType>(Expression<Func<TSource, TPropertyType>> propertySelector)
    {
        if (propertySelector is null)
        {
            throw new ArgumentNullException(nameof(propertySelector));
        }

        if (propertySelector.Body is MemberExpression memberExpression)
        {
            return memberExpression.Member.Name;
        }

        UnaryExpression? unaryExpression = propertySelector.Body as UnaryExpression;

        return unaryExpression?.Operand is MemberExpression memberExpression2 ? memberExpression2.Member.Name : string.Empty;
    }
}

public readonly struct ViewLinked<TView, TViewModel>
    where TView : FrameworkElement
{
    public ViewLinked(TView view, TViewModel viewModel)
    {
        View = view;
        ViewModel = viewModel;
    }

    public TView View { get; }

    public TViewModel ViewModel { get; }
}

public readonly struct ViewChildLinked<TView, TViewModel>(TViewModel viewModel)
    where TView : FrameworkElement
{
    [DebuggerBrowsable(Never)]
    private readonly TViewModel viewModel = viewModel;

    public ViewLinked<TNewView, TViewModel> Fluent<TNewView>()
        where TNewView : FrameworkElement, new()
    {
        return Fluent<TNewView>(new());
    }

    public ViewLinked<TNewView, TViewModel> Fluent<TNewView>(TNewView newView)
        where TNewView : FrameworkElement, new()
    {
        return FluentWpf.With<TNewView, TViewModel>(newView, viewModel, false);
    }
}

public static class ContentControlExtensions
{
    public static ViewLinked<TView, TViewModel> Content<TView, TViewModel>(this ViewLinked<TView, TViewModel> linked, Action<ViewChildLinked<TView, TViewModel>> selector)
        where TView : ContentControl
    {
        ViewChildLinked<TView, TViewModel> newViewChildLinked = new(linked.ViewModel);

        selector(newViewChildLinked);

        return linked;
    }
}
