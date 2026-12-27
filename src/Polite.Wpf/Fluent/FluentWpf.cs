using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Windows;

namespace Polite.Wpf;

/// <summary>
/// Provides entry points for creating fluent WPF visual builders and reusable style, data template,
/// and resource dictionary builders.
/// </summary>
public static class FluentWpf
{
    /// <summary>
    /// Creates a builder for a new view and a new view model and assigns the view model as the view's data context.
    /// </summary>
    /// <typeparam name="TView">The type of WPF element to create and configure.</typeparam>
    /// <typeparam name="TViewModel">The type of view model to create and associate with the view.</typeparam>
    /// <returns>A builder wrapping the newly created view and view model.</returns>
    public static VisualBuilder<TView, TViewModel> Build<TView, TViewModel>()
        where TView : FrameworkElement, new()
        where TViewModel : new()
    {
        return Build<TView, TViewModel>(new(), new());
    }

    /// <summary>
    /// Creates a builder for a new view using the supplied view model and assigns that view model as the view's data context.
    /// </summary>
    /// <typeparam name="TView">The type of WPF element to create and configure.</typeparam>
    /// <typeparam name="TViewModel">The type of view model associated with the view.</typeparam>
    /// <param name="viewModel">The view model instance to associate with the newly created view.</param>
    /// <returns>A builder wrapping the newly created view and <paramref name="viewModel"/>.</returns>
    public static VisualBuilder<TView, TViewModel> Build<TView, TViewModel>(TViewModel viewModel)
        where TView : FrameworkElement, new()
    {
        return Build<TView, TViewModel>(new(), viewModel);
    }

    /// <summary>
    /// Creates a builder for an existing view and view model and assigns the view model as the view's data context.
    /// </summary>
    /// <typeparam name="TView">The type of WPF element to configure.</typeparam>
    /// <typeparam name="TViewModel">The type of view model associated with the view.</typeparam>
    /// <param name="view">The existing view instance to configure.</param>
    /// <param name="viewModel">The view model instance to assign to <paramref name="view"/>.</param>
    /// <returns>A builder wrapping <paramref name="view"/> and <paramref name="viewModel"/>.</returns>
    public static VisualBuilder<TView, TViewModel> Build<TView, TViewModel>(TView view, TViewModel viewModel)
        where TView : FrameworkElement
    {
        return Build<TView, TViewModel>(view, viewModel, true);
    }

    /// <summary>
    /// Creates a builder for a view and optionally assigns its data context.
    /// </summary>
    /// <remarks>
    /// Child builders created by <see cref="SubVisualBuilder{TView, TViewModel}"/> pass
    /// <see langword="false"/> so child elements inherit the parent's data context instead of replacing it.
    /// </remarks>
    internal static VisualBuilder<TView, TViewModel> Build<TView, TViewModel>(TView view, TViewModel viewModel, bool replaceDataContext)
    {
        if (replaceDataContext && view is FrameworkElement element)
        {
            element.DataContext = viewModel;
        }
        return new VisualBuilder<TView, TViewModel>(view, viewModel);
    }

    /// <summary>
    /// Creates a builder for a new, empty data template.
    /// </summary>
    /// <returns>A data template builder that can configure a data type, visual tree, resources, and triggers.</returns>
    /// <remarks>
    /// A data template must have a root element before it can be built. Configure the root with
    /// <see cref="DataTemplateBuilder.Root{TElement}"/> or <see cref="DataTemplateBuilder.Root(Type, Action{TemplateElementBuilder}?)"/>.
    /// </remarks>
    public static DataTemplateBuilder DataTemplate()
    {
        return new DataTemplateBuilder(new DataTemplate());
    }

    /// <summary>
    /// Creates a builder for a new data template with the specified data type.
    /// </summary>
    /// <param name="dataType">The type of data that the template is designed to display.</param>
    /// <returns>A data template builder whose <see cref="DataTemplateBuilder.DataType"/> is set to <paramref name="dataType"/>.</returns>
    public static DataTemplateBuilder DataTemplate(Type dataType)
    {
        return DataTemplate().SetDataType(dataType);
    }

    /// <summary>
    /// Creates a builder for a new data template whose data type is <typeparamref name="TData"/>.
    /// </summary>
    /// <typeparam name="TData">The type of data that the template is designed to display.</typeparam>
    /// <returns>A data template builder with its data type set to <typeparamref name="TData"/>.</returns>
    public static DataTemplateBuilder DataTemplate<TData>()
    {
        return DataTemplate(typeof(TData));
    }

    /// <summary>
    /// Creates a builder for a new, empty style.
    /// </summary>
    /// <returns>A style builder that can configure a target type, setters, triggers, and resources.</returns>
    /// <remarks>
    /// A target type is required when the style is added to a resource dictionary without an explicit key,
    /// or when WPF applies the style implicitly.
    /// </remarks>
    public static StyleBuilder Style()
    {
        return new StyleBuilder(new Style());
    }

    /// <summary>
    /// Creates a builder for a new style targeting the specified type.
    /// </summary>
    /// <param name="targetType">The type of element that the style targets.</param>
    /// <returns>A style builder whose target type is set to <paramref name="targetType"/>.</returns>
    public static StyleBuilder Style(Type targetType)
    {
        return Style().SetTargetType(targetType);
    }

    /// <summary>
    /// Creates a builder for a new style targeting <typeparamref name="TTarget"/>.
    /// </summary>
    /// <typeparam name="TTarget">The type of element that the style targets.</typeparam>
    /// <returns>A style builder whose target type is set to <typeparamref name="TTarget"/>.</returns>
    public static StyleBuilder Style<TTarget>()
    {
        return Style(typeof(TTarget));
    }

    /// <summary>
    /// Creates a builder for a new resource dictionary.
    /// </summary>
    /// <returns>A resource dictionary builder that can add resources and merged dictionaries.</returns>
    public static ResourceDictionaryBuilder Resources()
    {
        return new ResourceDictionaryBuilder();
    }

    /// <summary>
    /// Extracts the property name from a lambda expression that selects a property.
    /// </summary>
    /// <typeparam name="TSource">The type that declares the selected property.</typeparam>
    /// <typeparam name="TPropertyType">The type of the selected property.</typeparam>
    /// <param name="propertySelector">An expression such as <c>x =&gt; x.Name</c> that selects a property.</param>
    /// <returns>
    /// The selected property's name, or an empty string when <paramref name="propertySelector"/> is
    /// <see langword="null"/> or does not contain a supported member access expression.
    /// </returns>
    /// <remarks>
    /// In addition to direct member access, the method unwraps a unary conversion around member access.
    /// WPF binding expressions often produce this shape when a value-type property is converted to
    /// <see cref="object"/> or another compatible type.
    /// </remarks>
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

        // Boxing, nullable, and implicit conversions wrap the member access in a unary expression.
        UnaryExpression? unaryExpression = propertySelector.Body as UnaryExpression;

        if (unaryExpression?.Operand is MemberExpression memberExpression2)
        {
            return memberExpression2.Member.Name;
        }

        return string.Empty;
    }
}
