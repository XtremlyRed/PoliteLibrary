using System.Windows;

namespace Polite.Wpf;

public sealed class VisualBuilder<TView, TViewModel>(TView view, TViewModel viewModel) : IVisualBuilder
{
    UIElement IVisualBuilder.View => (View as UIElement)!;

    internal readonly TView View = view;

    internal readonly TViewModel ViewModel = viewModel;
}

public interface IVisualBuilder
{
    UIElement View { get; }
}

public sealed class SubVisualBuilder<TView, TViewModel>(TViewModel viewModel)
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
