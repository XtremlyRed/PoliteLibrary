using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Windows;

namespace Polite.Wpf;

public static class FluentWpf
{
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
        where TView : FrameworkElement
    {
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

    public static DataTemplateBuilder DataTemplate()
    {
        return new DataTemplateBuilder(new DataTemplate());
    }

    public static DataTemplateBuilder DataTemplate(Type dataType)
    {
        return DataTemplate().SetDataType(dataType);
    }

    public static DataTemplateBuilder DataTemplate<TData>()
    {
        return DataTemplate(typeof(TData));
    }

    public static StyleBuilder Style()
    {
        return new StyleBuilder(new Style());
    }

    public static StyleBuilder Style(Type targetType)
    {
        return Style().SetTargetType(targetType);
    }

    public static StyleBuilder Style<TTarget>()
    {
        return Style(typeof(TTarget));
    }

    public static ResourceDictionaryBuilder Resources()
    {
        return new ResourceDictionaryBuilder();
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

        if (unaryExpression?.Operand is MemberExpression memberExpression2)
        {
            return memberExpression2.Member.Name; //
        }

        return string.Empty;
    }
}
