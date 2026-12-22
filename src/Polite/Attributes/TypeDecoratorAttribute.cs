namespace Polite;

/// <summary>Generates methods and properties that forward to the source class.</summary>
/// <remarks>Apply to a partial class or partial interface. Enclosing types must also be partial. An interface name must begin with I; its implementation is named by removing that initial I.</remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, Inherited = false, AllowMultiple = false)]
public sealed class TypeDecoratorAttribute : Attribute
{
    /// <summary>Specifies the source class whose members are forwarded.</summary>
    /// <param name="wrapperType">The source class.</param>
    /// <param name="functionDecorator">Whether to generate forwarding methods for the class or interface.</param>
    /// <param name="canConvertBack">Whether a decorated class exposes its retained source instance; ignored for interfaces.</param>
    public TypeDecoratorAttribute(Type wrapperType, bool functionDecorator = true, bool canConvertBack = false)
    {
        WrapperType = wrapperType;
        FunctionDecorator = functionDecorator;
        CanConvertBack = canConvertBack;
    }

    /// <summary>Gets the source class.</summary>
    public Type WrapperType { get; }

    /// <summary>Gets whether forwarding methods are generated.</summary>
    public bool FunctionDecorator { get; }

    /// <summary>Gets whether a decorated class exposes its retained source instance.</summary>
    public bool CanConvertBack { get; }
}
