namespace Polite.Wpf;

/// <summary>
/// Generates a WPF markup extension that binds to a generated resource wrapper instance.
/// </summary>
/// <remarks>
/// Apply this attribute to a non-static partial class that is also annotated with
/// <c>Polite.ResourceTypeWrapperAttribute</c>. The generator creates a sealed
/// <c>&lt;ClassName&gt;Extension</c> markup extension in the same namespace. The extension exposes a
/// <c>Key</c> property typed as the wrapper's generated <c>&lt;ClassName&gt;Keys</c> enum and binds to the
/// wrapper's <c>Instance</c> property. Invalid declarations report <c>POLITE002</c>.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public class ResourceTypeMarkupAttribute : Attribute
{
    /// <summary>Initializes the attribute with no associated resource type.</summary>
    public ResourceTypeMarkupAttribute() { }

    /// <summary>Initializes the attribute with an optional associated resource type.</summary>
    /// <param name="markupType">An optional resource type associated with the markup extension.</param>
    public ResourceTypeMarkupAttribute(Type? markupType)
    {
        MarkupType = markupType;
    }

    /// <summary>Gets the optional resource type associated with the markup extension.</summary>
    public Type? MarkupType { get; }
}
