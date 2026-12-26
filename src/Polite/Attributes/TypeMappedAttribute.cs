namespace Polite;

/// <summary>
/// Identifies a non-static partial class as a mapping model for another type and asks the
/// <c>Polite.TypeMappedGenerator</c> source generator to emit the mapping members.
/// </summary>
/// <remarks>
/// <para>
/// The annotated class must be a non-static, non-record <c>partial class</c>, and every containing type
/// must also be partial. The generator inspects the public instance properties of
/// <see cref="MappedType"/> and emits the following members:
/// </para>
/// <list type="bullet">
///   <item><description>
///     A private readonly field holding the mapped source instance. The field is marked with
///     <see cref="System.Diagnostics.DebuggerBrowsableAttribute"/> and
///     <see cref="System.ComponentModel.EditorBrowsableAttribute"/> set to <c>Never</c>, hiding it from
///     debuggers and IntelliSense.
///   </description></item>
///   <item><description>
///     A constructor taking an instance of <see cref="MappedType"/>. It throws
///     <see cref="ArgumentNullException"/> for a <see langword="null"/> argument, stores the reference
///     in the private field, and copies readable source property values into the generated properties.
///   </description></item>
///   <item><description>
///     One plain auto-property per public source property. Generated accessors expose only the copied
///     value and never read or write the stored source instance directly. A getter is emitted only when
///     the source property is publicly readable, and a setter only when it is publicly writable. A source
///     property with only a setter becomes a readable and writable property backed by a private field
///     (also hidden from debuggers and IntelliSense), because C# has no set-only auto-properties. XML
///     documentation and regular comments from the source property are copied to the generated property.
///   </description></item>
///   <item><description>
///     A <c>To&lt;MappedTypeName&gt;()</c> method that copies the generated values back to the stored
///     source instance and returns that instance.
///   </description></item>
/// </list>
/// <para>
/// Class or interface properties are mapped to a corresponding class annotated with
/// <see cref="TypeMappedAttribute"/> when one exists; otherwise the property keeps its original source
/// type and the value is copied as-is. Collection, array, and dictionary properties (such as
/// <c>List&lt;T&gt;</c>, <c>IEnumerable&lt;T&gt;</c>, <c>HashSet&lt;T&gt;</c>,
/// <c>ObservableCollection&lt;T&gt;</c>, <c>ReadOnlyCollection&lt;T&gt;</c>,
/// <c>ImmutableArray&lt;T&gt;</c>, <c>Dictionary&lt;TKey, TValue&gt;</c>, and arrays) are recreated and
/// populated during mapping, preserving the declared collection type whenever it can be constructed.
/// Element, key, and value types follow the same mapping rules. Nested collections are unsupported.
/// Only properties are mapped; fields, methods, indexers, static members, and unsafe members are skipped.
/// </para>
/// <para>
/// <c>To&lt;MappedTypeName&gt;()</c> does not write back properties that lack a public setter, except for
/// collection and dictionary properties whose type supports clearing and adding items; those collections
/// are cleared and repopulated in place. Collection properties whose type cannot be cleared and populated
/// (for example arrays, read-only or immutable collections, and read-only collection interfaces) are
/// treated as read-only and are not written back.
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
    /// Creates the attribute and associates it with the source class whose public properties are mapped
    /// to the annotated partial class.
    /// </summary>
    /// <param name="mappedType">
    /// The source type to map. It must be an accessible, non-static, closed class type and cannot be the
    /// annotated class itself. The mapping class must be at least as accessible as the annotated class,
    /// and only one annotated class may map a given source type.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="mappedType"/> is <see langword="null"/>.
    /// </exception>
    public TypeMappedAttribute(Type mappedType)
    {
        MappedType = mappedType ?? throw new ArgumentNullException(nameof(mappedType));
    }

    /// <summary>
    /// Gets the source type whose public instance properties are copied into the generated mapping class
    /// and written back from it.
    /// </summary>
    /// <value>The source type passed to the constructor.</value>
    public Type MappedType { get; }
}
