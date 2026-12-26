namespace Polite.Wpf;

/// <summary>
/// Generates a WPF markup extension that binds to a generated resource wrapper instance.
/// </summary>
/// <remarks>
/// Apply this attribute to a non-static partial class that is also annotated with
/// <c>Polite.ResourceTypeWrapperAttribute</c>. The generator creates a sealed
/// <c>&lt;ClassName&gt;Extension</c> markup extension in the same namespace. The extension owns a
/// <c>Binding</c> whose <c>Source</c> is the wrapper's <c>Instance</c> property, exposes a
/// <c>Key</c> property typed as the wrapper's generated <c>&lt;ClassName&gt;Keys</c> enum that rewrites the
/// binding path, and returns the binding from <c>ProvideValue</c>. The generator also emits assembly-level
/// <c>XmlnsDefinition</c> and <c>XmlnsPrefix</c> attributes for the namespace of <c>MarkupType</c>, or for the
/// target's namespace when <c>MarkupType</c> is not specified; each namespace is emitted only once. Invalid
/// declarations report <c>POLITE002</c>.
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
