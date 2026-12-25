namespace Polite;

/// <summary>
/// Generates a forwarding wrapper for the public properties and methods of another class.
/// </summary>
/// <remarks>
/// <para>
/// Apply this attribute to a non-static, non-record partial class. The class and all enclosing types
/// must be non-file-local, non-record partial classes. <see cref="WrapperType"/> must be an accessible,
/// non-static, closed class type that is at least as accessible as the annotated class.
/// </para>
/// <para>
/// If <see cref="WrapperType"/> has an accessible public parameterless constructor, the generator
/// adds a public parameterless constructor that creates a new wrapped instance and a public
/// constructor that accepts a wrapped instance. Otherwise, only the constructor that accepts a
/// wrapped instance is generated. Generated constructors that conflict with existing constructors
/// produce a <c>POLITE004</c> diagnostic.
/// </para>
/// <para>
/// The generator adds forwarding properties for public properties and forwarding methods for public
/// methods declared by <see cref="WrapperType"/> and its base classes. Instance members forward to
/// the wrapped instance; static members remain static and forward to the wrapped type. Unsafe
/// methods and members with unsafe signatures are omitted. When a method returns
/// <see cref="WrapperType"/>, the generated method returns the current wrapper instance for an
/// instance method, or wraps the returned instance for a static method. Public setters marked
/// <see langword="init"/> are not forwarded.
/// </para>
/// <para>
/// Member name conflicts with the annotated class, its type parameters, or generated members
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
    /// <summary>Specifies the class whose public properties and methods are exposed by the generated wrapper.</summary>
    /// <param name="wrapperType">An accessible, non-static, closed class type to wrap.</param>
    public TypeWrapperAttribute(Type wrapperType)
    {
        WrapperType = wrapperType;
    }

    /// <summary>Gets the class whose public properties and methods are exposed by the generated wrapper.</summary>
    public Type WrapperType { get; }
}



