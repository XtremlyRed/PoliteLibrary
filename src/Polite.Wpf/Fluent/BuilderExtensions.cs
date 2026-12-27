using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

namespace Polite.Wpf;

/// <summary>
/// Adds fluent configuration methods that apply builder-produced resources, styles, and data templates
/// to WPF elements.
/// </summary>
/// <remarks>
/// These overloads accept builder types instead of the corresponding WPF instances. That keeps overload
/// resolution unambiguous alongside generated property extension methods such as <c>Style(Style)</c>,
/// <c>Resources(ResourceDictionary)</c>, and <c>ContentTemplate(DataTemplate)</c>.
/// </remarks>
public static class _BuilderExtensions
{
    /// <summary>
    /// Replaces the configured element's resource dictionary with the resources produced by the specified builder.
    /// </summary>
    /// <typeparam name="TView">The type of WPF element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of view model associated with the builder.</typeparam>
    /// <param name="linked">The fluent builder that owns the element being configured.</param>
    /// <param name="resources">The builder that produces the resource dictionary to assign.</param>
    /// <returns>The same <paramref name="linked"/> builder for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Resources<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, ResourceDictionaryBuilder resources)
        where TView : FrameworkElement
    {
        // Build() returns the dictionary owned by the builder, so no copy is created here.
        linked.View.Resources = resources.Build();
        return linked;
    }

    /// <summary>
    /// Creates and configures a resource dictionary, then assigns it as the configured element's resources.
    /// </summary>
    /// <typeparam name="TView">The type of WPF element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of view model associated with the builder.</typeparam>
    /// <param name="linked">The fluent builder that owns the element being configured.</param>
    /// <param name="configure">A callback that receives a new resource dictionary builder and returns the configured builder.</param>
    /// <returns>The same <paramref name="linked"/> builder for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Resources<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Func<ResourceDictionaryBuilder, ResourceDictionaryBuilder> configure)
        where TView : FrameworkElement
    {
        return linked.Resources(configure(new ResourceDictionaryBuilder()));
    }

    /// <summary>
    /// Assigns the style produced by the specified builder to the configured element.
    /// </summary>
    /// <typeparam name="TView">The type of WPF element being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of view model associated with the builder.</typeparam>
    /// <param name="linked">The fluent builder that owns the element being configured.</param>
    /// <param name="style">The builder that produces the style to assign.</param>
    /// <returns>The same <paramref name="linked"/> builder for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Style<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, StyleBuilder style)
        where TView : FrameworkElement
    {
        linked.View.Style = style.Build();
        return linked;
    }

    /// <summary>
    /// Assigns the data template produced by the specified builder as the content template of the configured content control.
    /// </summary>
    /// <typeparam name="TView">The type of content control being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of view model associated with the builder.</typeparam>
    /// <param name="linked">The fluent builder that owns the content control being configured.</param>
    /// <param name="contentTemplate">The builder that produces the content template to assign.</param>
    /// <returns>The same <paramref name="linked"/> builder for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> ContentTemplate<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, DataTemplateBuilder contentTemplate)
        where TView : ContentControl
    {
        linked.View.ContentTemplate = contentTemplate.Build();
        return linked;
    }

    /// <summary>
    /// Assigns the data template produced by the specified builder as the item template of the configured items control.
    /// </summary>
    /// <typeparam name="TView">The type of items control being configured.</typeparam>
    /// <typeparam name="TViewModel">The type of view model associated with the builder.</typeparam>
    /// <param name="linked">The fluent builder that owns the items control being configured.</param>
    /// <param name="itemTemplate">The builder that produces the item template to assign.</param>
    /// <returns>The same <paramref name="linked"/> builder for fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> ItemTemplate<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, DataTemplateBuilder itemTemplate)
        where TView : ItemsControl
    {
        linked.View.ItemTemplate = itemTemplate.Build();
        return linked;
    }
}
