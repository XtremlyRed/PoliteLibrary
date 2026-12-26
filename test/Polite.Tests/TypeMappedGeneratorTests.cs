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
    public void ReportsDiagnosticWhenObjectPropertyHasNoMappingClass()
    {
        const string source = """
            using Polite;
            public class Address { public string City { get; set; } = ""; }
            public class Person { public Address Address { get; set; } = new(); }
            [TypeMapped(typeof(Person))]
            public partial class PersonModel { }
            """;
        (GeneratorDriverRunResult result, _) = Run(source);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE005");
        StringAssert.Contains(diagnostic.GetMessage(), "requires a class annotated with TypeMappedAttribute");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void ReportsDiagnosticWhenCollectionElementHasNoMappingClass()
    {
        const string source = """
            using System.Collections.Generic;
            using Polite;
            public class Address { public string City { get; set; } = ""; }
            public class Person { public List<Address> Addresses { get; set; } = new(); }
            [TypeMapped(typeof(Person))]
            public partial class PersonModel { }
            """;
        (GeneratorDriverRunResult result, _) = Run(source);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE005");
        StringAssert.Contains(diagnostic.GetMessage(), "collection element type");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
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
