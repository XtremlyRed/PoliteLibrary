using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Polite.Tests;

[TestClass]
public sealed class TypeMappedGeneratorTests
{
    private static readonly MetadataReference[] References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Append(typeof(TypeMappedAttribute).Assembly.Location)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Select(path => MetadataReference.CreateFromFile(path))
        .ToArray();

    [TestMethod]
    public void GeneratesConstructorPropertiesAndToMethod()
    {
        const string source = """
            using Polite;
            namespace Models
            {
                public class Person
                {
                    public string Name { get; set; } = "";
                    public int Age { get; set; }
                    public string Id { get; } = "id";
                    public string Secret { set { } }
                    public int ReadOnlyField = 1;
                    public void Ignored() { }
                }
                [TypeMapped(typeof(Person))]
                public partial class PersonModel { }
            }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string generated = result.GeneratedTrees.Single().ToString();

        StringAssert.Contains(generated, "private readonly global::Models.Person person;");
        StringAssert.Contains(generated, "[global::System.Diagnostics.DebuggerBrowsableAttribute(global::System.Diagnostics.DebuggerBrowsableState.Never)]");
        StringAssert.Contains(generated, "[global::System.ComponentModel.EditorBrowsableAttribute(global::System.ComponentModel.EditorBrowsableState.Never)]");
        StringAssert.Contains(generated, "public PersonModel(global::Models.Person source)");
        StringAssert.Contains(generated, "this.person = source ?? throw new global::System.ArgumentNullException(nameof(source));");
        StringAssert.Contains(generated, "this.Name = source.Name;");
        StringAssert.Contains(generated, "this.Age = source.Age;");
        StringAssert.Contains(generated, "this.Id = source.Id;");
        StringAssert.Contains(generated, "public string Name");
        StringAssert.Contains(generated, "public int Age");
        StringAssert.Contains(generated, "public string Id");
        StringAssert.Contains(generated, "public string Secret");
        StringAssert.Contains(generated, "private string __Secret = default!;");
        StringAssert.Contains(generated, "public global::Models.Person ToPerson()");
        StringAssert.Contains(generated, "this.person.Name = this.Name;");
        StringAssert.Contains(generated, "this.person.Age = this.Age;");
        StringAssert.Contains(generated, "this.person.Secret = this.Secret;");
        StringAssert.Contains(generated, "return this.person;");
        StringAssert.Contains(generated, "/// Stores the mapped source instance whose values are exposed by this mapping.");
        StringAssert.Contains(generated, "/// Initializes a new instance of the PersonModel class from a mapped source instance.");
        StringAssert.Contains(generated, "/// <param name=\"source\">The mapped source instance.</param>");
        StringAssert.Contains(generated, "/// Gets or sets the mapped Name value.");
        StringAssert.Contains(generated, "/// Gets the mapped Id value.");
        StringAssert.Contains(generated, "/// Sets the mapped Secret value.");
        StringAssert.Contains(generated, "/// Stores the Secret value for mappings whose source property cannot be read.");
        StringAssert.Contains(generated, "/// Converts this instance back to a mapped source instance.");
        StringAssert.Contains(generated, "/// <returns>The mapped source instance.</returns>");
        Assert.IsFalse(generated.Contains("source.Secret", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("this.person.Id = ", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("Ignored", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("ReadOnlyField", StringComparison.Ordinal));
    }

    [TestMethod]
    public void MapsNestedObjectsAndCollections()
    {
        const string source = """
            using System.Collections.Generic;
            using Polite;
            public class Address
            {
                public string City { get; set; } = "";
            }
            public class Person
            {
                public Address Address { get; set; } = new();
                public Address? OptionalAddress { get; set; }
                public List<Address> Addresses { get; set; } = new();
                public Address[] AddressArray { get; set; } = [];
                public IReadOnlyList<Address?> MaybeAddresses { get; set; } = [];
                public HashSet<Address> AddressSet { get; set; } = new();
                public List<int> Scores { get; set; } = new();
                public List<Address>? NullableAddresses { get; set; }
            }
            [TypeMapped(typeof(Address))]
            public partial class AddressModel { }
            [TypeMapped(typeof(Person))]
            public partial class PersonModel { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string generated = result.GeneratedTrees.Single(tree => tree.FilePath.Contains("PersonModel", StringComparison.Ordinal)).ToString();

        StringAssert.Contains(generated, "public global::AddressModel Address");
        StringAssert.Contains(generated, "public global::AddressModel? OptionalAddress");
        StringAssert.Contains(generated, "public global::System.Collections.Generic.List<global::AddressModel> Addresses");
        StringAssert.Contains(generated, "public global::AddressModel[] AddressArray");
        StringAssert.Contains(generated, "public global::System.Collections.Generic.List<global::AddressModel?> MaybeAddresses");
        StringAssert.Contains(generated, "public global::System.Collections.Generic.HashSet<global::AddressModel> AddressSet");
        StringAssert.Contains(generated, "public global::System.Collections.Generic.List<int> Scores");
        StringAssert.Contains(generated, "public global::System.Collections.Generic.List<global::AddressModel>? NullableAddresses");

        StringAssert.Contains(generated, "this.Address = new global::AddressModel(source.Address);");
        StringAssert.Contains(generated, "this.OptionalAddress = source.OptionalAddress is null ? null : new global::AddressModel(source.OptionalAddress);");
        StringAssert.Contains(generated, "var __items0 = new global::System.Collections.Generic.List<global::AddressModel>();");
        StringAssert.Contains(generated, "__items0.Add(new global::AddressModel(__item));");
        StringAssert.Contains(generated, "var __items1 = new global::AddressModel[source.AddressArray.Length];");
        StringAssert.Contains(generated, "__items1[__items1Index] = new global::AddressModel(source.AddressArray[__items1Index]);");
        StringAssert.Contains(generated, "__items2.Add(__item is null ? null : new global::AddressModel(__item));");
        StringAssert.Contains(generated, "var __items3 = new global::System.Collections.Generic.HashSet<global::AddressModel>();");
        StringAssert.Contains(generated, "__items4.Add(__item);");
        StringAssert.Contains(generated, "if (source.NullableAddresses is null)");

        StringAssert.Contains(generated, "this.person.Address = this.Address.ToAddress();");
        StringAssert.Contains(generated, "this.person.OptionalAddress = this.OptionalAddress is null ? null : this.OptionalAddress.ToAddress();");
        StringAssert.Contains(generated, "var __items0 = new global::System.Collections.Generic.List<global::Address>();");
        StringAssert.Contains(generated, "__items0.Add(__item.ToAddress());");
        StringAssert.Contains(generated, "var __items1 = new global::Address[this.AddressArray.Length];");
        StringAssert.Contains(generated, "__items1[__items1Index] = this.AddressArray[__items1Index].ToAddress();");
        StringAssert.Contains(generated, "__items2.Add(__item is null ? null : __item.ToAddress());");
        StringAssert.Contains(generated, "var __items3 = new global::System.Collections.Generic.HashSet<global::Address>();");
        StringAssert.Contains(generated, "__items4.Add(__item);");
    }

    [TestMethod]
    public void UsesOriginalTypeWhenObjectPropertyHasNoMappingClass()
    {
        const string source = """
            using Polite;
            public class Address { public string City { get; set; } = ""; }
            public class Person { public Address Address { get; set; } = new(); }
            [TypeMapped(typeof(Person))]
            public partial class PersonModel { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "public global::Address Address");
        StringAssert.Contains(generated, "this.Address = source.Address;");
        StringAssert.Contains(generated, "this.person.Address = this.Address;");
    }

    [TestMethod]
    public void UsesOriginalTypeWhenCollectionElementHasNoMappingClass()
    {
        const string source = """
            using System.Collections.Generic;
            using Polite;
            public class Address { public string City { get; set; } = ""; }
            public class Person { public List<Address> Addresses { get; set; } = new(); }
            [TypeMapped(typeof(Person))]
            public partial class PersonModel { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "public global::System.Collections.Generic.List<global::Address> Addresses");
        StringAssert.Contains(generated, "var __items0 = new global::System.Collections.Generic.List<global::Address>();");
        StringAssert.Contains(generated, "__items0.Add(__item);");
        StringAssert.Contains(generated, "this.person.Addresses = __items0;");
    }

    [TestMethod]
    public void MapsAllCollectionAndReadOnlyCollectionTypes()
    {
        const string source = """
            using System.Collections.Concurrent;
            using System.Collections.Generic;
            using System.Collections.Immutable;
            using System.Collections.ObjectModel;
            using Polite;
            public class Address { public string City { get; set; } = ""; }
            public class Person
            {
                public Collection<Address> CollectionItems { get; set; } = new();
                public ObservableCollection<Address> ObservableItems { get; set; } = new();
                public ReadOnlyCollection<Address> ReadOnlyItems { get; set; } = new(new List<Address>());
                public ReadOnlyObservableCollection<Address> ReadOnlyObservableItems { get; set; } = new(new ObservableCollection<Address>());
                public Queue<Address> QueueItems { get; set; } = new();
                public Stack<Address> StackItems { get; set; } = new();
                public LinkedList<Address> LinkedListItems { get; set; } = new();
                public ConcurrentBag<Address> BagItems { get; set; } = new();
                public ImmutableArray<Address> ImmutableArrayItems { get; set; } = ImmutableArray<Address>.Empty;
                public ImmutableList<Address> ImmutableListItems { get; set; } = ImmutableList<Address>.Empty;
                public ImmutableHashSet<Address> ImmutableHashSetItems { get; set; } = ImmutableHashSet<Address>.Empty;
                public IReadOnlyCollection<Address> ReadOnlyCollectionInterface { get; set; } = [];
                public IReadOnlySet<Address> ReadOnlySetInterface { get; set; } = new HashSet<Address>();
            }
            [TypeMapped(typeof(Address))]
            public partial class AddressModel { }
            [TypeMapped(typeof(Person))]
            public partial class PersonModel { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string generated = result.GeneratedTrees.Single(tree => tree.FilePath.Contains("PersonModel", StringComparison.Ordinal)).ToString();

        StringAssert.Contains(generated, "public global::System.Collections.ObjectModel.Collection<global::AddressModel> CollectionItems");
        StringAssert.Contains(generated, "public global::System.Collections.ObjectModel.ObservableCollection<global::AddressModel> ObservableItems");
        StringAssert.Contains(generated, "public global::System.Collections.ObjectModel.ReadOnlyCollection<global::AddressModel> ReadOnlyItems");
        StringAssert.Contains(generated, "public global::System.Collections.ObjectModel.ReadOnlyObservableCollection<global::AddressModel> ReadOnlyObservableItems");
        StringAssert.Contains(generated, "public global::System.Collections.Generic.Queue<global::AddressModel> QueueItems");
        StringAssert.Contains(generated, "public global::System.Collections.Generic.Stack<global::AddressModel> StackItems");
        StringAssert.Contains(generated, "public global::System.Collections.Generic.LinkedList<global::AddressModel> LinkedListItems");
        StringAssert.Contains(generated, "public global::System.Collections.Concurrent.ConcurrentBag<global::AddressModel> BagItems");
        StringAssert.Contains(generated, "public global::System.Collections.Immutable.ImmutableArray<global::AddressModel> ImmutableArrayItems");
        StringAssert.Contains(generated, "public global::System.Collections.Immutable.ImmutableList<global::AddressModel> ImmutableListItems");
        StringAssert.Contains(generated, "public global::System.Collections.Immutable.ImmutableHashSet<global::AddressModel> ImmutableHashSetItems");
        StringAssert.Contains(generated, "public global::System.Collections.Generic.List<global::AddressModel> ReadOnlyCollectionInterface");
        StringAssert.Contains(generated, "public global::System.Collections.Generic.HashSet<global::AddressModel> ReadOnlySetInterface");

        StringAssert.Contains(generated, "var __items0 = new global::System.Collections.ObjectModel.Collection<global::AddressModel>();");
        StringAssert.Contains(generated, "__items0.Add(new global::AddressModel(__item));");
        StringAssert.Contains(generated, "this.ObservableItems = new global::System.Collections.ObjectModel.ObservableCollection<global::AddressModel>(__items1);");
        StringAssert.Contains(generated, "this.ReadOnlyItems = new global::System.Collections.ObjectModel.ReadOnlyCollection<global::AddressModel>(__items2);");
        StringAssert.Contains(generated, "this.ReadOnlyObservableItems = new global::System.Collections.ObjectModel.ReadOnlyObservableCollection<global::AddressModel>(new global::System.Collections.ObjectModel.ObservableCollection<global::AddressModel>(__items3));");
        StringAssert.Contains(generated, "var __items4 = new global::System.Collections.Generic.Queue<global::AddressModel>();");
        StringAssert.Contains(generated, "__items4.Enqueue(new global::AddressModel(__item));");
        StringAssert.Contains(generated, "var __items5 = new global::System.Collections.Generic.Stack<global::AddressModel>();");
        StringAssert.Contains(generated, "__items5.Push(new global::AddressModel(__item));");
        StringAssert.Contains(generated, "var __items6 = new global::System.Collections.Generic.LinkedList<global::AddressModel>();");
        StringAssert.Contains(generated, "__items6.AddLast(new global::AddressModel(__item));");
        StringAssert.Contains(generated, "this.ImmutableArrayItems = global::System.Collections.Immutable.ImmutableArray.CreateRange<global::AddressModel>(__items8);");
        StringAssert.Contains(generated, "this.ImmutableListItems = global::System.Collections.Immutable.ImmutableList.CreateRange<global::AddressModel>(__items9);");
        StringAssert.Contains(generated, "this.ImmutableHashSetItems = global::System.Collections.Immutable.ImmutableHashSet.CreateRange<global::AddressModel>(__items10);");

        StringAssert.Contains(generated, "this.person.CollectionItems = __items0;");
        StringAssert.Contains(generated, "this.person.ObservableItems = new global::System.Collections.ObjectModel.ObservableCollection<global::Address>(__items1);");
        StringAssert.Contains(generated, "this.person.ReadOnlyItems = new global::System.Collections.ObjectModel.ReadOnlyCollection<global::Address>(__items2);");
        StringAssert.Contains(generated, "this.person.ReadOnlyObservableItems = new global::System.Collections.ObjectModel.ReadOnlyObservableCollection<global::Address>(new global::System.Collections.ObjectModel.ObservableCollection<global::Address>(__items3));");
        StringAssert.Contains(generated, "__items4.Enqueue(__item.ToAddress());");
        StringAssert.Contains(generated, "__items5.Push(__item.ToAddress());");
        StringAssert.Contains(generated, "__items6.AddLast(__item.ToAddress());");
        StringAssert.Contains(generated, "this.person.ImmutableArrayItems = global::System.Collections.Immutable.ImmutableArray.CreateRange<global::Address>(__items8);");
        StringAssert.Contains(generated, "this.person.ImmutableListItems = global::System.Collections.Immutable.ImmutableList.CreateRange<global::Address>(__items9);");
        StringAssert.Contains(generated, "this.person.ImmutableHashSetItems = global::System.Collections.Immutable.ImmutableHashSet.CreateRange<global::Address>(__items10);");
    }

    [TestMethod]
    public void MapsAllDictionaryTypes()
    {
        const string source = """
            using System.Collections.Concurrent;
            using System.Collections.Generic;
            using System.Collections.Immutable;
            using System.Collections.ObjectModel;
            using Polite;
            public class Address { public string City { get; set; } = ""; }
            public class Person
            {
                public Dictionary<string, Address> Map { get; set; } = new();
                public IDictionary<string, Address> MapInterface { get; set; } = new Dictionary<string, Address>();
                public IReadOnlyDictionary<string, Address> ReadOnlyMapInterface { get; set; } = new Dictionary<string, Address>();
                public SortedDictionary<string, Address> SortedMap { get; set; } = new();
                public ConcurrentDictionary<string, Address> ConcurrentMap { get; set; } = new();
                public ReadOnlyDictionary<string, Address> ReadOnlyMap { get; set; } = new(new Dictionary<string, Address>());
                public ImmutableDictionary<string, Address> ImmutableMap { get; set; } = ImmutableDictionary<string, Address>.Empty;
            }
            [TypeMapped(typeof(Address))]
            public partial class AddressModel { }
            [TypeMapped(typeof(Person))]
            public partial class PersonModel { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string generated = result.GeneratedTrees.Single(tree => tree.FilePath.Contains("PersonModel", StringComparison.Ordinal)).ToString();

        StringAssert.Contains(generated, "public global::System.Collections.Generic.Dictionary<string, global::AddressModel> Map");
        StringAssert.Contains(generated, "public global::System.Collections.Generic.Dictionary<string, global::AddressModel> MapInterface");
        StringAssert.Contains(generated, "public global::System.Collections.Generic.Dictionary<string, global::AddressModel> ReadOnlyMapInterface");
        StringAssert.Contains(generated, "public global::System.Collections.Generic.SortedDictionary<string, global::AddressModel> SortedMap");
        StringAssert.Contains(generated, "public global::System.Collections.Concurrent.ConcurrentDictionary<string, global::AddressModel> ConcurrentMap");
        StringAssert.Contains(generated, "public global::System.Collections.ObjectModel.ReadOnlyDictionary<string, global::AddressModel> ReadOnlyMap");
        StringAssert.Contains(generated, "public global::System.Collections.Immutable.ImmutableDictionary<string, global::AddressModel> ImmutableMap");

        StringAssert.Contains(generated, "var __items0 = new global::System.Collections.Generic.Dictionary<string, global::AddressModel>();");
        StringAssert.Contains(generated, "__items0[__item.Key] = new global::AddressModel(__item.Value);");
        StringAssert.Contains(generated, "this.Map = __items0;");
        StringAssert.Contains(generated, "this.SortedMap = __items3;");
        StringAssert.Contains(generated, "this.ConcurrentMap = __items4;");
        StringAssert.Contains(generated, "this.ReadOnlyMap = new global::System.Collections.ObjectModel.ReadOnlyDictionary<string, global::AddressModel>(__items5);");
        StringAssert.Contains(generated, "this.ImmutableMap = global::System.Collections.Immutable.ImmutableDictionary.CreateRange<string, global::AddressModel>(__items6);");

        StringAssert.Contains(generated, "__items0[__item.Key] = __item.Value.ToAddress();");
        StringAssert.Contains(generated, "this.person.Map = __items0;");
        StringAssert.Contains(generated, "this.person.ReadOnlyMap = new global::System.Collections.ObjectModel.ReadOnlyDictionary<string, global::Address>(__items5);");
        StringAssert.Contains(generated, "this.person.ImmutableMap = global::System.Collections.Immutable.ImmutableDictionary.CreateRange<string, global::Address>(__items6);");
    }

    [TestMethod]
    public void UpdatesReadOnlyCollectionPropertiesInPlace()
    {
        const string source = """
            using System.Collections.Generic;
            using System.Collections.Immutable;
            using System.Collections.ObjectModel;
            using Polite;
            public class Address { public string City { get; set; } = ""; }
            public class Person
            {
                public List<Address> Items { get; } = new();
                public HashSet<Address> Set { get; } = new();
                public ObservableCollection<Address> Observable { get; } = new();
                public Queue<Address> QueueItems { get; } = new();
                public Dictionary<string, Address> Map { get; } = new();
                public IDictionary<string, Address> MapInterface { get; } = new Dictionary<string, Address>();
                public List<Address>? NullableItems { get; }
                public ReadOnlyCollection<Address> ReadOnlyItems { get; } = new(new List<Address>());
                public IReadOnlyList<Address> ReadOnlyInterface { get; } = new List<Address>();
                public IReadOnlyDictionary<string, Address> ReadOnlyMapInterface { get; } = new Dictionary<string, Address>();
                public ReadOnlyDictionary<string, Address> ReadOnlyMap { get; } = new(new Dictionary<string, Address>());
                public ImmutableList<Address> ImmutableItems { get; } = ImmutableList<Address>.Empty;
                public ImmutableDictionary<string, Address> ImmutableMap { get; } = ImmutableDictionary<string, Address>.Empty;
                public Address[] ArrayItems { get; } = [];
                public IEnumerable<Address> EnumerableItems { get; } = [];
            }
            [TypeMapped(typeof(Address))]
            public partial class AddressModel { }
            [TypeMapped(typeof(Person))]
            public partial class PersonModel { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string generated = result.GeneratedTrees.Single(tree => tree.FilePath.Contains("PersonModel", StringComparison.Ordinal)).ToString();

        StringAssert.Contains(generated, "this.person.Items.Clear();");
        StringAssert.Contains(generated, "foreach (var __item in this.Items)");
        StringAssert.Contains(generated, "this.person.Items.Add(__item.ToAddress());");
        StringAssert.Contains(generated, "this.person.Set.Clear();");
        StringAssert.Contains(generated, "this.person.Set.Add(__item.ToAddress());");
        StringAssert.Contains(generated, "this.person.Observable.Clear();");
        StringAssert.Contains(generated, "this.person.Observable.Add(__item.ToAddress());");
        StringAssert.Contains(generated, "this.person.QueueItems.Clear();");
        StringAssert.Contains(generated, "this.person.QueueItems.Enqueue(__item.ToAddress());");
        StringAssert.Contains(generated, "this.person.Map.Clear();");
        StringAssert.Contains(generated, "this.person.Map[__item.Key] = __item.Value.ToAddress();");
        StringAssert.Contains(generated, "this.person.MapInterface.Clear();");
        StringAssert.Contains(generated, "this.person.MapInterface[__item.Key] = __item.Value.ToAddress();");
        StringAssert.Contains(generated, "if (this.person.NullableItems is not null)");
        StringAssert.Contains(generated, "if (this.NullableItems is not null)");
        StringAssert.Contains(generated, "this.person.NullableItems.Add(__item.ToAddress());");
        StringAssert.Contains(generated, "this.ReadOnlyItems = new global::System.Collections.ObjectModel.ReadOnlyCollection<global::AddressModel>(__items7);");

        Assert.IsFalse(generated.Contains("this.person.ReadOnlyItems", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("this.person.ReadOnlyInterface", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("this.person.ReadOnlyMapInterface", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("this.person.ReadOnlyMap", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("this.person.ImmutableItems", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("this.person.ImmutableMap", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("this.person.ArrayItems", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("this.person.EnumerableItems", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("public class PersonModel { }")]
    [DataRow("public static partial class PersonModel { }")]
    [DataRow("public record PersonModel { }")]
    public void ReportsDiagnosticForInvalidTargetType(string declaration)
    {
        string source = "using Polite; public class Person { } [TypeMapped(typeof(Person))] " + declaration;
        (GeneratorDriverRunResult result, _) = Run(source);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE005");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    [DataRow("public static class Person { }")]
    [DataRow("public struct Person { }")]
    public void ReportsDiagnosticForInvalidMappedType(string declaration)
    {
        string source = "using Polite; [TypeMapped(typeof(Person))] public partial class PersonModel { } " + declaration;
        (GeneratorDriverRunResult result, _) = Run(source);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE005");
        StringAssert.Contains(diagnostic.GetMessage(), "MappedType");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void ReportsDiagnosticWhenMappedTypeIsMappedMultipleTimes()
    {
        const string source = """
            using Polite;
            public class Person { public string Name { get; set; } = ""; }
            [TypeMapped(typeof(Person))]
            public partial class PersonModel { }
            [TypeMapped(typeof(Person))]
            public partial class OtherPersonModel { }
            """;
        (GeneratorDriverRunResult result, _) = Run(source);
        Assert.AreEqual(2, result.Diagnostics.Count(d => d.Id == "POLITE005"));
        Assert.IsTrue(result.Diagnostics.Any(d => d.GetMessage().Contains("multiple target classes", StringComparison.Ordinal)));
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void ReportsDiagnosticWhenNestedMappingIsInvalid()
    {
        const string source = """
            using Polite;
            public class Address { public string City { get; set; } = ""; }
            public class Person { public Address Address { get; set; } = new(); }
            [TypeMapped(typeof(Address))]
            public class InvalidAddressModel { }
            [TypeMapped(typeof(Person))]
            public partial class PersonModel { }
            """;
        (GeneratorDriverRunResult result, _) = Run(source);
        Assert.IsTrue(result.Diagnostics.Any(d => d.Id == "POLITE005" && d.GetMessage().Contains("PersonModel", StringComparison.Ordinal)));
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void ReportsDiagnosticWhenCollectionElementIsNestedCollection()
    {
        const string source = """
            using System.Collections.Generic;
            using Polite;
            public class Person { public List<List<int>> Matrix { get; set; } = new(); }
            [TypeMapped(typeof(Person))]
            public partial class PersonModel { }
            """;
        (GeneratorDriverRunResult result, _) = Run(source);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE005");
        StringAssert.Contains(diagnostic.GetMessage(), "nested collections are not supported");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void ReportsDiagnosticWhenConstructorOrMemberConflicts()
    {
        const string constructorConflict = """
            using Polite;
            public class Person { public string Name { get; set; } = ""; }
            [TypeMapped(typeof(Person))]
            public partial class PersonModel
            {
                public PersonModel(Person person) { }
            }
            """;
        (GeneratorDriverRunResult result, _) = Run(constructorConflict);
        StringAssert.Contains(result.Diagnostics.Single(d => d.Id == "POLITE005").GetMessage(), "constructor");

        const string memberConflict = """
            using Polite;
            public class Person { public string Name { get; set; } = ""; }
            [TypeMapped(typeof(Person))]
            public partial class PersonModel
            {
                public int Name { get; set; }
            }
            """;
        (result, _) = Run(memberConflict);
        StringAssert.Contains(result.Diagnostics.Single(d => d.Id == "POLITE005").GetMessage(), "conflicts");
    }

    [TestMethod]
    public void ReportsDiagnosticWhenMappedTypeIsLessAccessibleThanTarget()
    {
        const string source = """
            using Polite;
            internal class Person { public string Name { get; set; } = ""; }
            [TypeMapped(typeof(Person))]
            public partial class PersonModel { }
            """;
        (GeneratorDriverRunResult result, _) = Run(source);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE005");
        StringAssert.Contains(diagnostic.GetMessage(), "accessible");
    }

    [TestMethod]
    public void GeneratesNestedTargetsAndClosedGenericSources()
    {
        const string source = """
            using Polite;
            public class Box<T>
            {
                public T Value { get; set; } = default!;
            }
            public class Holder
            {
                public Box<int> Box { get; set; } = new();
            }
            public partial class Outer
            {
                [TypeMapped(typeof(Box<int>))]
                public partial class IntBox { }
                [TypeMapped(typeof(Holder))]
                public partial class HolderModel { }
            }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string generated = result.GeneratedTrees.Single(tree => tree.FilePath.Contains("HolderModel", StringComparison.Ordinal)).ToString();
        StringAssert.Contains(generated, "public partial class Outer");
        StringAssert.Contains(generated, "public partial class HolderModel");
        StringAssert.Contains(generated, "public global::Outer.IntBox Box");
        StringAssert.Contains(generated, "this.Box = new global::Outer.IntBox(source.Box);");
        StringAssert.Contains(generated, "this.holder.Box = this.Box.ToBox();");
    }

    [TestMethod]
    public void CopiesDocumentationAndCommentsFromMappedProperties()
    {
        const string source = """
            using Polite;
            public class Person
            {
                /// <summary>
                /// A title.
                /// </summary>
                /// <remarks>Property details.</remarks>
                /* A block comment. */
                // A normal comment.
                public string Title { get; set; } = "";
            }
            [TypeMapped(typeof(Person))]
            public partial class PersonModel { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "/* A block comment. */");
        StringAssert.Contains(generated, "// A normal comment.");
        StringAssert.Contains(generated, "/// <summary>");
        StringAssert.Contains(generated, "/// A title.");
        StringAssert.Contains(generated, "/// <remarks>Property details.</remarks>");
        INamedTypeSymbol model = output.GetTypeByMetadataName("PersonModel")!;
        string? propertyXml = model.GetMembers("Title").OfType<IPropertySymbol>().Single().GetDocumentationCommentXml();
        Assert.IsNotNull(propertyXml);
        StringAssert.Contains(propertyXml, "A title.");
    }

    private static (GeneratorDriverRunResult Result, Compilation Compilation) Run(string source)
    {
        CSharpParseOptions options = new(LanguageVersion.Preview, documentationMode: DocumentationMode.Parse);
        CSharpCompilation compilation = CSharpCompilation.Create(
            "TypeMappedTest",
            [CSharpSyntaxTree.ParseText(source, options)],
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, nullableContextOptions: NullableContextOptions.Enable)
        );
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new TypeMappedGenerator().AsSourceGenerator()], parseOptions: options);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation? output, out _);
        return (driver.GetRunResult(), output);
    }

    private static void AssertNoErrors(GeneratorDriverRunResult result, Compilation compilation)
    {
        Diagnostic[] errors = result.Diagnostics.Concat(compilation.GetDiagnostics()).Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.AreEqual(0, errors.Length, string.Join("\n", errors.Select(d => d.ToString())));
    }
}
