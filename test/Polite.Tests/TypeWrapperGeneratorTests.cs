using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Polite.Tests;

[TestClass]
public sealed class TypeWrapperGeneratorTests
{
    private static readonly MetadataReference[] References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Append(typeof(TypeWrapperAttribute).Assembly.Location)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Select(path => MetadataReference.CreateFromFile(path))
        .ToArray();

    [TestMethod]
    public void GeneratesConstructorsAndForwardsPublicMembers()
    {
        const string source = """
            using Polite;
            public class Wrapped
            {
                public Wrapped() { }
                public Wrapped(int value) { Value = value; }
                public int Value { get; set; }
                public string? Name { get; set; }
                public int ReadOnly => Value * 2;
                public Wrapped Self() => this;
                public Wrapped? MaybeSelf(bool value) => value ? this : null;
                public int Add(int a, int b = 1) => a + b + Value;
                public T Echo<T>(T value) where T : class => value;
                public static int StaticCount { get; set; }
                public static Wrapped Create() => new Wrapped();
                public static Wrapped? MaybeCreate() => null;
                public unsafe void UnsafeMethod(int* value) { }
                public void SafeMethod() { }
            }
            [TypeWrapper(typeof(Wrapped))]
            public partial class Wrapper { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);

        string generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "public Wrapper()");
        StringAssert.Contains(generated, "public Wrapper(global::Wrapped source)");
        StringAssert.Contains(generated, "public int Value");
        StringAssert.Contains(generated, "public string? Name");
        StringAssert.Contains(generated, "public int ReadOnly");
        StringAssert.Contains(generated, "public static int StaticCount");
        StringAssert.Contains(generated, "public global::Wrapper Self()");
        StringAssert.Contains(generated, "public global::Wrapper? MaybeSelf(bool value)");
        StringAssert.Contains(generated, "public int Add(int a, int b = 1)");
        StringAssert.Contains(generated, "public T Echo<T>(T value) where T : class");
        StringAssert.Contains(generated, "public static global::Wrapper Create()");
        StringAssert.Contains(generated, "public static global::Wrapper? MaybeCreate()");
        StringAssert.Contains(generated, "public void SafeMethod()");
        StringAssert.Contains(generated, "return this;");
        StringAssert.Contains(generated, "return new global::Wrapper(__typeWrapperResult);");
        StringAssert.Contains(generated, "/// Stores the wrapped Wrapped instance that the generated members forward to.");
        StringAssert.Contains(generated, "/// Initializes a new instance of the Wrapper class that wraps a new Wrapped instance.");
        StringAssert.Contains(generated, "/// Initializes a new instance of the Wrapper class that forwards members to the specified Wrapped instance.");
        StringAssert.Contains(generated, "/// <param name=\"source\">The Wrapped instance to wrap.</param>");
        StringAssert.Contains(generated, "/// Gets or sets the Value property value forwarded to the <see cref=\"global::Wrapped.Value\"/>.");
        StringAssert.Contains(generated, "/// Gets the ReadOnly property value forwarded to the <see cref=\"global::Wrapped.ReadOnly\"/>.");
        StringAssert.Contains(generated, "/// Invokes the SafeMethod method on the wrapped source.");
        StringAssert.Contains(generated, "/// <typeparam name=\"T\">The type argument passed to the wrapped source method.</typeparam>");
        StringAssert.Contains(generated, "/// <param name=\"a\">The value passed to the wrapped source method.</param>");
        StringAssert.Contains(generated, "/// <returns>The value returned by the wrapped source method.</returns>");
        Assert.IsFalse(generated.Contains("UnsafeMethod", StringComparison.Ordinal));
        Assert.AreEqual(1, generated.Split("public global::Wrapper Self()").Length - 1);
        Assert.AreEqual(1, generated.Split("public global::Wrapper? MaybeSelf(bool value)").Length - 1);
        Assert.AreEqual(1, generated.Split("public static global::Wrapper Create()").Length - 1);
    }

    [TestMethod]
    public void GeneratesOnlyWrappedConstructorWhenNoPublicParameterlessConstructorExists()
    {
        const string source = """
            using Polite;
            public class Wrapped
            {
                public Wrapped(int value) { Value = value; }
                public int Value { get; }
            }
            [TypeWrapper(typeof(Wrapped))]
            public partial class Wrapper { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "public Wrapper(global::Wrapped source)");
        Assert.IsFalse(generated.Contains("public Wrapper()", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ForwardsInheritedMembersIndexersKeywordsAndGenericTargets()
    {
        const string source = """
            using Polite;
            public class Base
            {
                public string BaseProperty { get; set; } = "";
                public int BaseMethod() => 1;
                public int Hidden() => 1;
            }
            public class Wrapped : Base
            {
                public new int Hidden() => 2;
                public int this[int index] { get => index; set { } }
                public string this[string key] => key;
                public string @class { get; set; } = "";
                public string @event() => "event";
                public static Wrapped Make() => new Wrapped();
            }
            [TypeWrapper(typeof(Wrapped))]
            public partial class Wrapper<T> where T : class { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "public partial class Wrapper<T> where T : class");
        StringAssert.Contains(generated, "((global::Base)this.wrapped!).BaseProperty");
        StringAssert.Contains(generated, "/// Gets or sets the BaseProperty property value forwarded to the <see cref=\"global::Base.BaseProperty\"/>.");
        StringAssert.Contains(generated, "((global::Base)this.wrapped!).BaseMethod()");
        StringAssert.Contains(generated, "this.wrapped!.Hidden()");
        StringAssert.Contains(generated, "public int this[int index]");
        StringAssert.Contains(generated, "public string this[string key]");
        StringAssert.Contains(generated, "public string @class");
        StringAssert.Contains(generated, "public string @event()");
        StringAssert.Contains(generated, "public static global::Wrapper<T> Make()");
        StringAssert.Contains(generated, "return new global::Wrapper<T>(__typeWrapperResult);");
    }

    [TestMethod]
    public void ReportsDiagnosticWhenSourceMemberConflictsWithWrapperMember()
    {
        const string source = """
            using Polite;
            public class Wrapped
            {
                public int Value { get; set; }
            }
            [TypeWrapper(typeof(Wrapped))]
            public partial class Wrapper
            {
                public int Value { get; set; }
            }
            """;
        (GeneratorDriverRunResult result, _) = Run(source);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE004");
        StringAssert.Contains(diagnostic.GetMessage(), "conflicts");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    [DataRow("public static class Wrapped { }")]
    [DataRow("public struct Wrapped { }")]
    public void ReportsDiagnosticForInvalidSourceType(string declaration)
    {
        string source = "using Polite; [TypeWrapper(typeof(Wrapped))] public partial class Wrapper { } " + declaration;
        (GeneratorDriverRunResult result, _) = Run(source);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE004");
        StringAssert.Contains(diagnostic.GetMessage(), "WrapperType");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    [DataRow("public class Wrapper { }")]
    [DataRow("public static partial class Wrapper { }")]
    [DataRow("public record Wrapper { }")]
    public void ReportsDiagnosticForInvalidTargetType(string declaration)
    {
        string source = "using Polite; public class Wrapped { } [TypeWrapper(typeof(Wrapped))] " + declaration;
        (GeneratorDriverRunResult result, _) = Run(source);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE004");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void ReportsDiagnosticWhenGeneratedConstructorConflictsWithExistingConstructor()
    {
        const string source = """
            using Polite;
            public class Wrapped { public Wrapped() { } }
            [TypeWrapper(typeof(Wrapped))]
            public partial class Wrapper
            {
                public Wrapper() { }
            }
            """;
        (GeneratorDriverRunResult result, _) = Run(source);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE004");
        StringAssert.Contains(diagnostic.GetMessage(), "constructor");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void OmitsUnsafePropertiesAndKeepsSafeProperties()
    {
        const string source = """
            using Polite;
            public class Wrapped
            {
                public unsafe int* Pointer { get; set; }
                public unsafe int UnsafeModifier { get; set; }
                public int Safe { get; set; }
            }
            [TypeWrapper(typeof(Wrapped))]
            public partial class Wrapper { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "public int Safe");
        Assert.IsFalse(generated.Contains("Pointer", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("UnsafeModifier", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ReportsDiagnosticWhenWrappedTypeIsLessAccessibleThanTarget()
    {
        const string source = """
            using Polite;
            internal class Wrapped { }
            [TypeWrapper(typeof(Wrapped))]
            public partial class Wrapper { }
            """;
        (GeneratorDriverRunResult result, _) = Run(source);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE004");
        StringAssert.Contains(diagnostic.GetMessage(), "accessible");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void ReportsDiagnosticWhenTargetIsNestedInRecord()
    {
        const string source = """
            using Polite;
            public class Wrapped { }
            public record Outer
            {
                [TypeWrapper(typeof(Wrapped))]
                public partial class Wrapper { }
            }
            """;
        (GeneratorDriverRunResult result, _) = Run(source);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE004");
        StringAssert.Contains(diagnostic.GetMessage(), "record");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void AvoidsFieldNameConflictsWithTargetName()
    {
        const string source = """
            using Polite;
            namespace Other
            {
                public class wrapper { public int Value { get; set; } }
            }
            [TypeWrapper(typeof(Other.wrapper))]
            public partial class wrapper { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        StringAssert.Contains(result.GeneratedTrees.Single().ToString(), "private readonly global::Other.wrapper? wrapper1;");
    }

    [TestMethod]
    public void UsesNewModifierForObjectMembersAndWrapsClosedGenericSources()
    {
        const string source = """
            using Polite;
            public class Box<T>
            {
                public T Value { get; set; } = default!;
                public new string ToString { get; set; } = "";
                public static new bool Equals(object? left, object? right) => ReferenceEquals(left, right);
                public Box<T> Set(T value) { Value = value; return this; }
                public static Box<T> Create(T value) => new() { Value = value };
            }
            [TypeWrapper(typeof(Box<int>))]
            public partial class IntBox { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "private readonly global::Box<int>? box;");
        StringAssert.Contains(generated, "/// Gets or sets the Value property value forwarded to the <see cref=\"global::Box{T}.Value\"/>.");
        StringAssert.Contains(generated, "public new string ToString");
        StringAssert.Contains(generated, "public new static bool Equals(object? left, object? right)");
        StringAssert.Contains(generated, "public global::IntBox Set(int value)");
        StringAssert.Contains(generated, "public static global::IntBox Create(int value)");
    }

    [TestMethod]
    public void GeneratedPropertyCommentsReferenceSourceMembersThatResolve()
    {
        const string source = """
            using Polite;
            public class Base
            {
                public int BaseValue { get; set; }
            }
            public class Box<T> : Base
            {
                public T Value { get; set; } = default!;
                public string @class { get; set; } = "";
                public int this[int index] => index;
            }
            [TypeWrapper(typeof(Box<int>))]
            public partial class IntBox { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        SyntaxTree generated = result.GeneratedTrees.Single();
        string text = generated.ToString();
        StringAssert.Contains(text, "/// Gets or sets the BaseValue property value forwarded to the <see cref=\"global::Base.BaseValue\"/>.");
        StringAssert.Contains(text, "/// Gets or sets the Value property value forwarded to the <see cref=\"global::Box{T}.Value\"/>.");
        StringAssert.Contains(text, "/// Gets or sets the class property value forwarded to the <see cref=\"global::Box{T}.@class\"/>.");
        StringAssert.Contains(text, "/// Gets the indexer value forwarded to the <see cref=\"global::Box{T}\"/>.");
        CSharpParseOptions options = ((CSharpParseOptions)generated.Options).WithDocumentationMode(DocumentationMode.Diagnose);
        output = output.ReplaceSyntaxTree(generated, CSharpSyntaxTree.ParseText(generated.GetText(), options));
        Assert.AreEqual(0, output.GetDiagnostics().Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error || diagnostic.Id == "CS1574"));
    }

    [TestMethod]
    public void CopiesDocumentationAndCommentsFromWrappedMembers()
    {
        const string source = """
            using Polite;
            public class Wrapped
            {
                // A normal comment.
                /// <summary>A title.</summary>
                /// <remarks>Property details.</remarks>
                public string Title { get; set; } = "";
                // A method comment.
                /// <summary>Gets a title.</summary>
                /// <param name="prefix">The prefix.</param>
                /// <returns>The title.</returns>
                public string GetTitle(string prefix) => prefix + Title;
            }
            [TypeWrapper(typeof(Wrapped))]
            public partial class Wrapper { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "// A normal comment.");
        StringAssert.Contains(generated, "/// <summary>A title.</summary>");
        StringAssert.Contains(generated, "/// <remarks>Property details.</remarks>");
        StringAssert.Contains(generated, "// A method comment.");
        StringAssert.Contains(generated, "/// <summary>Gets a title.</summary>");
        StringAssert.Contains(generated, "/// <param name=\"prefix\">The prefix.</param>");
        StringAssert.Contains(generated, "/// <returns>The title.</returns>");
        Assert.IsFalse(generated.Contains("/// <member", StringComparison.Ordinal));
        INamedTypeSymbol wrapper = output.GetTypeByMetadataName("Wrapper")!;
        string? propertyXml = wrapper.GetMembers("Title").OfType<IPropertySymbol>().Single().GetDocumentationCommentXml();
        string? methodXml = wrapper.GetMembers("GetTitle").OfType<IMethodSymbol>().Single().GetDocumentationCommentXml();
        Assert.IsNotNull(propertyXml);
        Assert.IsNotNull(methodXml);
        StringAssert.Contains(propertyXml, "<summary>A title.</summary>");
        StringAssert.Contains(propertyXml, "<remarks>Property details.</remarks>");
        StringAssert.Contains(methodXml, "<param name=\"prefix\">The prefix.</param>");
    }

    private static (GeneratorDriverRunResult Result, Compilation Compilation) Run(string source)
    {
        CSharpParseOptions options = new(LanguageVersion.Preview, documentationMode: DocumentationMode.Parse);
        CSharpCompilation compilation = CSharpCompilation.Create(
            "TypeWrapperTest",
            [CSharpSyntaxTree.ParseText(source, options)],
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, nullableContextOptions: NullableContextOptions.Enable)
        );
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new TypeWrapperGenerator().AsSourceGenerator()], parseOptions: options);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation? output, out _);
        return (driver.GetRunResult(), output);
    }

    private static void AssertNoErrors(GeneratorDriverRunResult result, Compilation compilation)
    {
        Diagnostic[] errors = result.Diagnostics.Concat(compilation.GetDiagnostics()).Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.AreEqual(0, errors.Length, string.Join("\n", errors.Select(d => d.ToString())));
    }
}
