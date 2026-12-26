namespace Polite.Wpf;

/// <summary>
/// Provides the entry points for creating or reusing objects that are configured through a fluent,
/// chainable API.
/// </summary>
/// <remarks>
/// <para>
/// Calling <see cref="With{T}(bool)"/> or <see cref="With{T}(T, bool)"/> registers the specified type
/// with the <c>Polite.Wpf.Generator</c> source generator. For every registered type, the generator emits
/// a static extension class containing fluent extension methods for the type's public writable
/// properties and public events. Extension classes are also generated for each base class in the
/// registered type's inheritance chain, stopping before <see cref="object"/>.
/// </para>
/// <para>
/// Only types that are actually used with these methods are processed; types that are never passed to
/// <see cref="With{T}(bool)"/> or <see cref="With{T}(T, bool)"/> are not generated. Members marked with
/// <see cref="ObsoleteAttribute"/> are excluded from the generated extension methods.
/// </para>
/// <para>
/// The <c>internalGeneration</c> argument controls the accessibility and name of the generated
/// extension class. When it is <see langword="true"/> (the default), the generator emits
/// <c>public static class _&lt;TypeName&gt;PublicExtension</c>. When it is <see langword="false"/>, the
/// generator emits <c>internal static class _&lt;TypeName&gt;InternalExtension</c>. If the same type is
/// used with both values, the public variant is generated so the fluent API remains accessible to all
/// callers.
/// </para>
/// <para>
/// Each <c>With</c> call returns the object itself, allowing generated extension methods to be chained
/// in a single fluent expression, for example <c>Fluent.With(new Button()).Content("Save").OnClick(handler)</c>.
/// </para>
/// </remarks>
public static class Fluent
{
    /// <summary>
    /// Creates a new instance of <typeparamref name="T"/> and registers <typeparamref name="T"/> for
    /// fluent extension method generation.
    /// </summary>
    /// <typeparam name="T">
    /// The type of object to create. The type must be a reference type with a public parameterless
    /// constructor.
    /// </typeparam>
    /// <param name="internalGeneration">
    /// <see langword="true"/> to generate a public extension class named
    /// <c>_&lt;TypeName&gt;PublicExtension</c>; <see langword="false"/> to generate an internal
    /// extension class named <c>_&lt;TypeName&gt;InternalExtension</c>. The default value is
    /// <see langword="true"/>.
    /// </param>
    /// <returns>
    /// A newly created instance of <typeparamref name="T"/> that can be configured with the generated
    /// fluent extension methods.
    /// </returns>
    public static T With<T>(bool internalGeneration = true)
        where T : class, new()
    {
        return new T();
    }

    /// <summary>
    /// Returns an existing instance of <typeparamref name="T"/> and registers <typeparamref name="T"/>
    /// for fluent extension method generation.
    /// </summary>
    /// <typeparam name="T">
    /// The type of the instance. This type argument is normally inferred from
    /// <paramref name="target"/>.
    /// </typeparam>
    /// <param name="target">The instance to configure with the generated fluent extension methods.</param>
    /// <param name="internalGeneration">
    /// <see langword="true"/> to generate a public extension class named
    /// <c>_&lt;TypeName&gt;PublicExtension</c>; <see langword="false"/> to generate an internal
    /// extension class named <c>_&lt;TypeName&gt;InternalExtension</c>. The default value is
    /// <see langword="true"/>.
    /// </param>
    /// <returns>The same <paramref name="target"/> instance, allowing fluent method calls to be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="target"/> is <see langword="null"/>.
    /// </exception>
    public static T With<T>(T target, bool internalGeneration = true)
        where T : class
    {
        return target ?? throw new ArgumentNullException(nameof(target), "target cannot be null.");
    }
}
