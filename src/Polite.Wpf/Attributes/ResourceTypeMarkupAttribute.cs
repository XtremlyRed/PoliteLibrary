namespace Polite.Wpf;

/// <summary>
/// Generates a WPF markup extension that binds to a generated resource wrapper instance.
/// </summary>
/// <remarks>
/// Apply this attribute to a non-static partial class. The attribute does not require
/// <c>Polite.ResourceTypeWrapperAttribute</c>; when both attributes are present, the wrapper supplies the
/// resource properties. When the wrapper attribute is absent, the generator emits the
/// <c>&lt;ClassName&gt;Keys</c> enum itself, using the static properties of <c>MarkupType</c> as keys when
/// specified, and emits a public static <c>Instance</c> singleton when no accessible static <c>Instance</c>
/// exists. The generator creates a sealed <c>&lt;ClassName&gt;Extension</c> markup extension in the same
/// namespace. The extension owns a <c>Binding</c> whose <c>Source</c> is the target's <c>Instance</c>
/// property, exposes a <c>Key</c> property typed as <c>&lt;ClassName&gt;Keys</c> that rewrites the binding
/// path, and returns the binding from <c>ProvideValue</c>. The generator also emits assembly-level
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
