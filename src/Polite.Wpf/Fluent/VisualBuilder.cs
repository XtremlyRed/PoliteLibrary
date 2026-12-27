using System.Windows;

namespace Polite.Wpf;

/// <summary>
/// Represents a fluent builder that wraps a WPF view together with its associated view model.
/// </summary>
/// <typeparam name="TView">The type of WPF element being configured.</typeparam>
/// <typeparam name="TViewModel">The type of view model associated with the view.</typeparam>
/// <remarks>
/// The builder stores direct references to the view and view model so extension methods can configure
/// the view without repeated casts. Non-generic consumers can access the underlying UI element through
/// <see cref="IVisualBuilder"/>.
/// </remarks>
public sealed class VisualBuilder<TView, TViewModel>(TView view, TViewModel viewModel) : IVisualBuilder
{
    // The explicit interface implementation performs the cast once so non-generic callers can treat
    // any configured view as a UIElement without knowing the concrete TView type.
    UIElement IVisualBuilder.View => (View as UIElement)!;

    internal readonly TView View = view;

    internal readonly TViewModel ViewModel = viewModel;
}

/// <summary>
/// Provides non-generic access to the WPF element managed by a visual builder.
/// </summary>
public interface IVisualBuilder
{
    /// <summary>
    /// Gets the underlying WPF UI element.
    /// </summary>
    UIElement View { get; }
}

/// <summary>
/// Creates child view builders that share the view model of a parent builder.
/// </summary>
/// <typeparam name="TView">The type of the parent view that owns the child element.</typeparam>
/// <typeparam name="TViewModel">The type of view model shared by the parent and child views.</typeparam>
/// <remarks>
/// Child builders are created with <c>replaceDataContext: false</c>, so the child element keeps its
/// inherited <see cref="FrameworkElement.DataContext"/> from the visual tree instead of receiving a new
/// data context assignment.
/// </remarks>
public sealed class SubVisualBuilder<TView, TViewModel>(TViewModel viewModel)
    where TView : FrameworkElement
{
    /// <summary>
    /// Creates a builder for a new child view that shares the parent builder's view model.
    /// </summary>
    /// <typeparam name="TNewView">The type of child WPF element to create.</typeparam>
    /// <returns>A builder wrapping the newly created child view and the shared view model.</returns>
    public VisualBuilder<TNewView, TViewModel> Build<TNewView>()
        where TNewView : FrameworkElement, new()
    {
        // The child inherits DataContext from the parent visual tree, so it must not be overwritten here.
        return FluentWpf.Build<TNewView, TViewModel>(new(), viewModel, false);
    }

    /// <summary>
    /// Creates a builder for an existing child view that shares the parent builder's view model.
    /// </summary>
    /// <typeparam name="TNewView">The type of child WPF element to configure.</typeparam>
    /// <param name="newView">The existing child view instance to wrap.</param>
    /// <returns>A builder wrapping <paramref name="newView"/> and the shared view model.</returns>
    public VisualBuilder<TNewView, TViewModel> Build<TNewView>(TNewView newView)
        where TNewView : FrameworkElement, new()
    {
        return FluentWpf.Build<TNewView, TViewModel>(newView, viewModel, false);
    }
}
