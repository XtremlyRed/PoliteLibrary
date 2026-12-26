namespace Polite;

/// <summary>
/// Marks a non-static partial class as a mapping target for another class and instructs the
/// <c>Polite.TypeMappedGenerator</c> source generator to generate the mapping members.
/// </summary>
/// <remarks>
/// <para>
/// The annotated class must be a non-static, non-record <c>partial class</c> (and so must every
/// containing type). The generator reads the public instance properties of <see cref="MappedType"/>
/// and generates:
/// </para>
/// <list type="bullet">
///   <item><description>
///     A private readonly field that stores the mapped source instance. The field is decorated with
///     <see cref="System.Diagnostics.DebuggerBrowsableAttribute"/> and
///     <see cref="System.ComponentModel.EditorBrowsableAttribute"/> set to <c>Never</c> so it is
///     hidden from debuggers and IntelliSense.
///   </description></item>
///   <item><description>
///     A constructor that accepts an instance of <see cref="MappedType"/>, throws
///     <see cref="ArgumentNullException"/> when it is <see langword="null"/>, stores the reference in
///     the private field, and copies the readable source properties into the generated properties.
///   </description></item>
///   <item><description>
///     One plain auto-property for each public source property. The generated getters and setters do
///     not access the stored source instance; they only expose the copied value. A getter is generated
///     only when the source property is publicly readable, and a setter is generated only when the
///     source property is publicly writable. Source properties that only have a setter are emitted as
///     a readable and writable property backed by a private field (which is also hidden from debuggers
///     and IntelliSense) because C# does not allow set-only auto-properties. XML documentation comments
///     and regular comments on the source property are copied to the generated property.
///   </description></item>
///   <item><description>
///     A <c>To&lt;MappedTypeName&gt;()</c> method that writes the generated property values back to
///     the stored source instance and returns that instance.
///   </description></item>
/// </list>
/// <para>
/// Properties whose type is a class or interface are mapped to the corresponding mapping class
/// annotated with <see cref="TypeMappedAttribute"/> when one exists; when no mapping class exists
/// the property keeps the original source type and the value is copied directly. Collection, array,
/// and dictionary properties (for example <c>List&lt;T&gt;</c>, <c>IEnumerable&lt;T&gt;</c>,
/// <c>HashSet&lt;T&gt;</c>, <c>ObservableCollection&lt;T&gt;</c>,
/// <c>ReadOnlyCollection&lt;T&gt;</c>, <c>ImmutableArray&lt;T&gt;</c>,
/// <c>Dictionary&lt;TKey, TValue&gt;</c>, and arrays) are recreated and populated during mapping
/// while preserving the declared collection type whenever it can be constructed. Element, key, and
/// value types follow the same mapping rules. Nested collections are not supported. Only properties
/// are mapped; fields, methods, indexers, static members, and unsafe members are ignored.
/// </para>
/// <para>
/// Properties without a public setter are not written back by <c>To&lt;MappedTypeName&gt;()</c>,
/// except collection and dictionary properties whose collection type supports clearing and adding
/// items: those collections are cleared and repopulated in place. Collection properties whose type
/// cannot be cleared and populated (for example arrays, read-only or immutable collections, and
/// read-only collection interfaces) are treated as read-only collections and are not written back.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// using System.Collections.Generic;
/// using Polite;
///
/// public class Address
/// {
///     public string City { get; set; } = "";
/// }
///
/// public class Person
/// {
///     public string Name { get; set; } = "";
///     public Address Address { get; set; } = new();
///     public List&lt;Address&gt; Addresses { get; set; } = new();
/// }
///
/// [TypeMapped(typeof(Address))]
/// public partial class AddressModel { }
///
/// [TypeMapped(typeof(Person))]
/// public partial class PersonModel { }
///
/// var model = new PersonModel(person);
/// model.Name = "Updated";
/// Person result = model.ToPerson();
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public class TypeMappedAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TypeMappedAttribute"/> class with the class
    /// whose public properties are mapped to the annotated partial class.
    /// </summary>
    /// <param name="mappedType">
    /// The mapped source type. It must be an accessible, non-static, closed class type and must not
    /// be the annotated class itself. A mapping class must be at least as accessible as the annotated
    /// class, and the same source type cannot be mapped by more than one annotated class.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="mappedType"/> is <see langword="null"/>.
    /// </exception>
    public TypeMappedAttribute(Type mappedType)
    {
        MappedType = mappedType ?? throw new ArgumentNullException(nameof(mappedType));
    }

    /// <summary>
    /// Gets the mapped source type whose public instance properties are copied to and written back
    /// from the generated mapping class.
    /// </summary>
    /// <value>The source type supplied to the constructor.</value>
    public Type MappedType { get; }
}
