namespace Polite;

/// <summary>Generates a bindable partial class and key enum for a static class or strongly typed resource class.</summary>
/// <remarks>Apply once to a non-static, non-abstract, non-generic, top-level partial class with a parameterless constructor. The annotated class exposes Instance and GetString as well as read-only properties for accessible source fields and properties. Call Refresh to notify bindings after ordinary static source values change; resource sources use Refresh with a culture parameter.</remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class StaticTypeAdapterAttribute : Attribute
{
    /// <summary>Specifies the source type for the annotated partial class.</summary>
    /// <param name="staticLensType">An accessible non-generic static class or strongly typed resource class.</param>
    public StaticTypeAdapterAttribute(Type staticLensType)
    {
        StaticLensType = staticLensType;
    }

    /// <summary>Gets the source type.</summary>
    public Type StaticLensType { get; }
}
