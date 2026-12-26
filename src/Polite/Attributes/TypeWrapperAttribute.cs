namespace Polite;

/// <summary>
/// Generates a forwarding wrapper that exposes the public properties and methods of another class.
/// </summary>
/// <remarks>
/// <para>
/// Place this attribute on a non-static, non-record partial class; the class and every enclosing type
/// must be non-file-local, non-record partial classes. <see cref="WrapperType"/> must be an accessible,
/// non-static, closed class type that is at least as accessible as the annotated class.
/// </para>
/// <para>
/// When <see cref="WrapperType"/> has an accessible public parameterless constructor, the generator emits
/// a public parameterless constructor that creates a new wrapped instance, together with a public
/// constructor that accepts a wrapped instance. Otherwise only the constructor accepting a wrapped
/// instance is emitted. Any generated constructor that conflicts with an existing constructor produces a
/// <c>POLITE004</c> diagnostic.
/// </para>
/// <para>
/// The generator emits forwarding properties for public properties and forwarding methods for public
/// methods declared by <see cref="WrapperType"/> and its base classes. Instance members forward to the
/// wrapped instance, while static members stay static and forward to the wrapped type. Unsafe methods
/// and members with unsafe signatures are omitted. For a method returning <see cref="WrapperType"/>, the
/// generated method returns the current wrapper instance when the source method is an instance method,
/// or wraps the returned instance when the source method is static. Public setters marked
/// <see langword="init"/> are not forwarded.
/// </para>
/// <para>
/// Member names that conflict with the annotated class, its type parameters, or other generated members
/// produce a <c>POLITE004</c> diagnostic.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public class Person
/// {
///     public Person() { }
///     public string Name { get; set; } = "";
///     public Person Rename(string name)
///     {
///         Name = name;
///         return this;
///     }
/// }
///
/// [TypeWrapper(typeof(Person))]
/// public partial class PersonWrapper { }
///
/// // var wrapper = new PersonWrapper();
/// // wrapper.Name = "Ada";
/// // PersonWrapper same = wrapper.Rename("Grace");
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public class TypeWrapperAttribute : Attribute
{
    /// <summary>
    /// Creates the attribute and identifies the class whose public properties and methods the generated
    /// wrapper exposes.
    /// </summary>
    /// <param name="wrapperType">An accessible, non-static, closed class type to wrap.</param>
    public TypeWrapperAttribute(Type wrapperType)
    {
        WrapperType = wrapperType;
    }

    /// <summary>
    /// Gets the class whose public properties and methods are forwarded by the generated wrapper.
    /// </summary>
    /// <value>The wrapped class type supplied to the constructor.</value>
    public Type WrapperType { get; }
}
