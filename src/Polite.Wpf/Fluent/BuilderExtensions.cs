using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

namespace Polite.Wpf;

public static class _BuilderExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Resources<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, ResourceDictionaryBuilder resources)
        where TView : FrameworkElement
    {
        linked.View.Resources = resources.Build();
        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Resources<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, Func<ResourceDictionaryBuilder, ResourceDictionaryBuilder> configure)
        where TView : FrameworkElement
    {
        return linked.Resources(configure(new ResourceDictionaryBuilder()));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> Style<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, StyleBuilder style)
        where TView : FrameworkElement
    {
        linked.View.Style = style.Build();
        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> ContentTemplate<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, DataTemplateBuilder contentTemplate)
        where TView : ContentControl
    {
        linked.View.ContentTemplate = contentTemplate.Build();
        return linked;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VisualBuilder<TView, TViewModel> ItemTemplate<TView, TViewModel>(this VisualBuilder<TView, TViewModel> linked, DataTemplateBuilder itemTemplate)
        where TView : ItemsControl
    {
        linked.View.ItemTemplate = itemTemplate.Build();
        return linked;
    }
}
