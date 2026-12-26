using System.Windows;

namespace Polite.Wpf;

/// <summary>
/// Provides a XAML markup extension that looks up a resource by key through
/// <see cref="FrameworkElement.TryFindResource(object)"/> on the current <see cref="Application"/>.
/// </summary>
/// <remarks>
/// <para>
/// Use this extension in XAML to reference a resource dynamically by key, for example
/// <c>{wpf:ResourceExtension ResourceKey=MyBrush}</c> or the shorthand <c>{wpf:ResourceExtension MyBrush}</c>.
/// </para>
/// <para>
/// Lookups are performed against <see cref="Application.Current"/>, so application-scoped resources are resolved. If
/// the key is <see langword="null"/>, empty, or white space, or if no matching resource is found, the extension
/// returns <see cref="DependencyProperty.UnsetValue"/>, allowing the property system to apply its default
/// behavior.
/// </para>
/// </remarks>
public class ResourceExtension : MarkupExtension
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ResourceExtension"/> class with no resource key.
    /// </summary>
    public ResourceExtension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResourceExtension"/> class with the specified resource key.
    /// </summary>
    /// <param name="resourceKey">
    /// The key that identifies the resource to look up; may be <see langword="null"/> to indicate that no resource is
    /// requested.
    /// </param>
    public ResourceExtension(string? resourceKey)
    {
        ResourceKey = resourceKey;
    }

    /// <summary>
    /// Gets or sets the key that identifies the resource to look up.
    /// </summary>
    /// <value>
    /// The resource key, or <see langword="null"/> when no key has been supplied. Keys that are empty or white space
    /// are treated the same as <see langword="null"/> during lookup.
    /// </value>
    public string? ResourceKey { get; set; }

    /// <summary>
    /// Resolves the resource identified by <see cref="ResourceKey"/> and returns the value to assign to the target
    /// property.
    /// </summary>
    /// <param name="serviceProvider">
    /// The service provider supplied by the XAML parser; it is not used by this implementation.
    /// </param>
    /// <returns>
    /// The resource found for <see cref="ResourceKey"/> through <see cref="Application.Current"/>; otherwise,
    /// <see cref="DependencyProperty.UnsetValue"/> when the key is missing, blank, or not found.
    /// </returns>
    /// <remarks>
    /// Returning <see cref="DependencyProperty.UnsetValue"/> signals to the property system that no value was
    /// provided, so the target property keeps its default or inherited value instead of receiving an invalid
    /// <see langword="null"/> assignment.
    /// </remarks>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (string.IsNullOrWhiteSpace(ResourceKey) == false)
        {
            object? resource = Application.Current.TryFindResource(ResourceKey);

            if (resource is not null)
            {
                return resource;
            }
        }

        return DependencyProperty.UnsetValue;
    }
}
