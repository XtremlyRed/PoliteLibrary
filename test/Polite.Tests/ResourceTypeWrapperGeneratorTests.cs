using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Polite.Tests;

[TestClass]
public sealed class ResourceTypeWrapperGeneratorTests
{
    private static readonly MetadataReference[] References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Append(typeof(ResourceTypeWrapperAttribute).Assembly.Location)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Select(path => MetadataReference.CreateFromFile(path))
        .ToArray();

    [TestMethod]
    public void ResourceMembersAreExcludedAndRefreshUpdatesCultureBeforeNotifications()
    {
        const string source = """
            using Polite;
            using System.Globalization;
            using System.Resources;
            [ResourceTypeWrapper(typeof(Resources))] public partial class View { }
            public static class Resources
            {
                public static ResourceManager ResourceManager { get; } = null!;
                public static CultureInfo? Culture { get; set; }
                public static string? Greeting => Culture?.Name;
            }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);

        Assert.AreEqual("View.g.cs", result.Results.Single().GeneratedSources.Single().HintName);
        string generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "void Refresh(global::System.Globalization.CultureInfo? Culture)");
        StringAssert.Contains(generated, "global::Resources.Culture = Culture;");
        StringAssert.Contains(generated, "PropertyChangedEventArgs Greeting = new(nameof(global::Resources.Greeting))");
        StringAssert.Contains(generated, "PropertyChangedEventArgsCache.Greeting");
        StringAssert.Contains(generated, "/// Identifies the values exposed by the <see cref=\"global::View\"/> wrapper.");
        StringAssert.Contains(generated, "/// Identifies the Greeting value exposed by <see cref=\"global::Resources.Greeting\"/>.");
        StringAssert.Contains(generated, "/// Occurs when the wrapped values change, for example after the wrapper is refreshed.");
        StringAssert.Contains(generated, "/// Provides the event arguments raised when the <see cref=\"global::Resources.Greeting\"/> value changes.");
        StringAssert.Contains(generated, "/// Gets the Greeting value from the <see cref=\"global::Resources.Greeting\"/>.");
        StringAssert.Contains(generated, "/// Returns the string value associated with the specified key.");
        StringAssert.Contains(generated, "/// <returns>The string value exposed by the <see cref=\"global::Resources\"/> type.</returns>");
        StringAssert.Contains(generated, "/// <remarks>Throws when the key does not map to an accessible string property of the <see cref=\"global::Resources\"/> type.</remarks>");
        StringAssert.Contains(generated, "/// Raises the change notification for every wrapped property so that bindings re-read their values.");
        StringAssert.Contains(generated, "/// <param name=\"Culture\">The culture applied to <see cref=\"global::Resources.Culture\"/>, or null to use the current UI culture.</param>");
        Assert.IsFalse(generated.Contains("new global::System.ComponentModel.PropertyChangedEventArgs(", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("public global::System.Globalization.CultureInfo? Culture"));
        Assert.IsFalse(generated.Contains("public global::System.Resources.ResourceManager ResourceManager"));
        INamedTypeSymbol keys = output.GetTypeByMetadataName("ViewKeys")!;
        Assert.IsNotNull(keys.GetMembers("Culture").SingleOrDefault());
        Assert.IsNotNull(keys.GetMembers("ResourceManager").SingleOrDefault());
        Assert.IsNotNull(keys.GetMembers("Greeting").SingleOrDefault());
    }

    [TestMethod]
    public void WrapperGenerationDoesNotRequireMarkupAttribute()
    {
        const string source = """
            using Polite;
            [ResourceTypeWrapper(typeof(Values))] public partial class View { }
            public static class Values { public static string Text => "value"; }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string generated = result.GeneratedTrees.Single().ToString();
        Assert.IsFalse(generated.Contains(" Instance", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("ResourceTypeMarkup", StringComparison.Ordinal));
        INamedTypeSymbol view = output.GetTypeByMetadataName("View")!;
        Assert.AreEqual(0, view.GetMembers("Instance").Length);
        Assert.IsNotNull(output.GetTypeByMetadataName("ViewKeys")!.GetMembers("Text").SingleOrDefault());
    }

    [TestMethod]
    public void CachedEventArgsUsePropertyNamesIncludingKeywords()
    {
        const string source = """
            using Polite;
            [ResourceTypeWrapper(typeof(Values))] public partial class View { }
            public static class Values
            {
                public static int Count => 1;
                public static string Title => "text";
                public static string @class => "keyword";
                public static string @event => "keyword";
            }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string generated = result.GeneratedTrees.Single().ToString();
        foreach (string name in new[] { "Count", "Title", "@class", "@event" })
        {
            StringAssert.Contains(generated, "PropertyChangedEventArgs " + name + " = new(nameof(global::Values." + name + "))");
            StringAssert.Contains(generated, "PropertyChangedEventArgsCache." + name + ");");
        }
        Assert.IsFalse(generated.Contains("PropertyChangedEventArgs Property0", StringComparison.Ordinal));
    }

    [TestMethod]
    public void DistinctTargetNamesProduceDistinctGeneratedFiles()
    {
        const string source = """
            using Polite;
            namespace A { [ResourceTypeWrapper(typeof(Values))] public partial class B { } }
            [ResourceTypeWrapper(typeof(Values))] public partial class A_002EB { }
            public static class Values { public static string Text => "value"; }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        Assert.AreEqual(2, result.GeneratedTrees.Length);
        Assert.IsNotNull(output.GetTypeByMetadataName("A.B")!.GetMembers("Text").SingleOrDefault());
        Assert.IsNotNull(output.GetTypeByMetadataName("A_002EB")!.GetMembers("Text").SingleOrDefault());
    }

    [TestMethod]
    public void SameClassNamesUseSeparateDirectories()
    {
        const string source = """
            using Polite;
            public static class Values { public static string Text => "value"; }
            namespace A { [ResourceTypeWrapper(typeof(Values))] public partial class View<T> { } }
            namespace B { [ResourceTypeWrapper(typeof(Values))] public partial class View<T, U> { } }
            namespace C { [ResourceTypeWrapper(typeof(Values))] public partial class View { } }
            [ResourceTypeWrapper(typeof(Values))] public partial class View { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        string[] names = result.Results.Single().GeneratedSources.Select(source => source.HintName.Replace('\\', '/')).ToArray();
        Assert.AreEqual(4, names.Length);
        Assert.AreEqual(4, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.IsTrue(names.All(name => name.EndsWith("/View.g.cs", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void OrdinarySourceWrapsReadablePropertiesButNotFields()
    {
        const string source = """
            using Polite;
            [ResourceTypeWrapper(typeof(Values))] public partial class View<T> where T : class { }
            public class Values
            {
                public static string Culture => "ordinary";
                public static string ResourceManager => "ordinary";
                public static int Field;
                private static string Hidden => "hidden";
            }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        INamedTypeSymbol view = output.GetTypeByMetadataName("View`1")!;
        Assert.IsNotNull(view.GetMembers("Culture").SingleOrDefault());
        Assert.IsNotNull(view.GetMembers("ResourceManager").SingleOrDefault());
        Assert.AreEqual(0, view.GetMembers("Field").Length);
        Assert.AreEqual(0, view.GetMembers("Hidden").Length);
        Assert.AreEqual(0, view.GetMembers("Refresh").OfType<IMethodSymbol>().Single().Parameters.Length);
    }

    [TestMethod]
    [DataRow("public class Source<T> { public static int Value => 1; } [ResourceTypeWrapper(typeof(Source<>))] public partial class View { }", "closed class")]
    [DataRow("file static class Source { public static int Value => 1; } [ResourceTypeWrapper(typeof(Source))] public partial class View { }", "closed class")]
    [DataRow("internal class Value { } internal class Source { public static Value Item => new(); } [ResourceTypeWrapper(typeof(Source))] public partial class View { }", "not sufficiently accessible")]
    [DataRow("public static class Source { public static System.Resources.ResourceManager ResourceManager = null!; public static System.Globalization.CultureInfo? Culture { get; private set; } } [ResourceTypeWrapper(typeof(Source))] public partial class View { }", "writable")]
    [DataRow("public static class Source { public static int View => 1; } [ResourceTypeWrapper(typeof(Source))] public partial class View { }", "conflicts")]
    [DataRow("public static class Source { public static string ViewKeys => \"value\"; } [ResourceTypeWrapper(typeof(Source))] public partial class View { }", "conflicts")]
    public void InvalidInputsProduceGeneratorDiagnostics(string declaration, string expected)
    {
        (GeneratorDriverRunResult result, _) = Run("using Polite; " + declaration);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE003");
        StringAssert.Contains(diagnostic.GetMessage(), expected);
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void InternalTargetCanWrapInternalPropertyTypes()
    {
        const string source = "using Polite; internal class Value { } internal class Source { public static Value Item => new(); } [ResourceTypeWrapper(typeof(Source))] internal partial class View { }";
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        Assert.IsNotNull(output.GetTypeByMetadataName("View")!.GetMembers("Item").SingleOrDefault());
    }

    [TestMethod]
    public void AbstractAndRecordTargetsAreSupported()
    {
        const string source = "using Polite; public static class Source { public static int Value => 1; } [ResourceTypeWrapper(typeof(Source))] public abstract partial class AbstractView { } [ResourceTypeWrapper(typeof(Source))] public partial record class RecordView { }";
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        Assert.IsNotNull(output.GetTypeByMetadataName("AbstractView")!.GetMembers("Value").SingleOrDefault());
        Assert.IsNotNull(output.GetTypeByMetadataName("RecordView")!.GetMembers("Value").SingleOrDefault());
    }

    [TestMethod]
    public void EachTargetInSameNamespaceGetsItsOwnEnum()
    {
        const string source = """
            using Polite;
            public static class Values { public static string Text => "value"; private static string Hidden => "hidden"; }
            [ResourceTypeWrapper(typeof(Values))] public partial class First { }
            [ResourceTypeWrapper(typeof(Values))] public partial class Second { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        foreach (string enumName in new[] { "FirstKeys", "SecondKeys" })
        {
            INamedTypeSymbol keys = output.GetTypeByMetadataName(enumName)!;
            Assert.IsNotNull(keys);
            Assert.IsNotNull(keys.GetMembers("Text").SingleOrDefault());
            Assert.IsNotNull(keys.GetMembers("Hidden").SingleOrDefault());
            Assert.AreEqual(1, result.GeneratedTrees.Count(tree => tree.ToString().Contains("enum " + enumName)));
        }
        Assert.IsNull(output.GetTypeByMetadataName("ValuesKeys"));
        Assert.AreEqual("FirstKeys", ((IMethodSymbol)output.GetTypeByMetadataName("First")!.GetMembers("GetString").Single()).Parameters.Single().Type.Name);
        Assert.AreEqual("SecondKeys", ((IMethodSymbol)output.GetTypeByMetadataName("Second")!.GetMembers("GetString").Single()).Parameters.Single().Type.Name);
    }

    [TestMethod]
    public void DifferentSourcesWithDistinctTargetsGetDistinctEnums()
    {
        const string source = """
            using Polite;
            namespace A { public static class Values { public static string Text => "a"; } }
            namespace B { public static class Values { public static string Text => "b"; } }
            [ResourceTypeWrapper(typeof(A.Values))] public partial class First { }
            [ResourceTypeWrapper(typeof(B.Values))] public partial class Second { }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        Assert.IsNotNull(output.GetTypeByMetadataName("FirstKeys")!.GetMembers("Text").SingleOrDefault());
        Assert.IsNotNull(output.GetTypeByMetadataName("SecondKeys")!.GetMembers("Text").SingleOrDefault());
    }

    [TestMethod]
    [DataRow("namespace A { [ResourceTypeWrapper(typeof(Values))] public partial class View<T> { } [ResourceTypeWrapper(typeof(Values))] public partial class View<T, U> { } }")]
    [DataRow("namespace A { public partial class Outer1 { [ResourceTypeWrapper(typeof(Values))] public partial class View { } } public partial class Outer2 { [ResourceTypeWrapper(typeof(Values))] public partial class View { } } }")]
    public void SameTargetNamesInSameNamespaceProduceDiagnostics(string declarations)
    {
        string source = "using Polite; public static class Values { public static string Text => \"value\"; } " + declarations;
        (GeneratorDriverRunResult result, _) = Run(source);
        Assert.AreEqual(2, result.Diagnostics.Count(diagnostic => diagnostic.Id == "POLITE003"));
        Assert.IsTrue(result.Diagnostics.All(diagnostic => diagnostic.GetMessage().Contains("conflicts")));
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void ExistingEnumNameInNamespaceProducesDiagnostics()
    {
        const string source = """
            using Polite;
            namespace A
            {
                public enum ViewKeys { }
                public static class Values { public static string Text => "value"; }
                [ResourceTypeWrapper(typeof(Values))] public partial class View { }
            }
            """;
        (GeneratorDriverRunResult result, _) = Run(source);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE003");
        StringAssert.Contains(diagnostic.GetMessage(), "conflicts");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    [DataRow(DocumentationMode.None)]
    [DataRow(DocumentationMode.Parse)]
    public void PropertyCommentsAndDocumentationAreCopiedToWrapperAndEnum(DocumentationMode documentationMode)
    {
        const string source = """
            using Polite;
            namespace Original
            {
                public static class Values
                {
                    // A normal comment.
                    /// <summary>A title with <see cref="Other"/> &amp; text.</summary>
                    /// <remarks>Important details.</remarks>
                    public static string Title => "hello";
                    public static string Other => "other";
                }
            }
            namespace Generated { [ResourceTypeWrapper(typeof(global::Original.Values))] public partial class View { } }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source, documentationMode);
        AssertNoErrors(result, output);
        SyntaxTree generated = result.GeneratedTrees.Single();
        Assert.AreEqual(2, generated.ToString().Split("// A normal comment.").Length - 1);
        CSharpParseOptions options = ((CSharpParseOptions)generated.Options).WithDocumentationMode(DocumentationMode.Diagnose);
        output = output.ReplaceSyntaxTree(generated, CSharpSyntaxTree.ParseText(generated.GetText(), options));
        Assert.AreEqual(0, output.GetDiagnostics().Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error || diagnostic.Id == "CS1574"));
        foreach (string typeName in new[] { "Generated.View", "Generated.ViewKeys" })
        {
            string? xml = output.GetTypeByMetadataName(typeName)!.GetMembers("Title").Single().GetDocumentationCommentXml();
            Assert.IsNotNull(xml);
            StringAssert.Contains(xml, "A title with");
            StringAssert.Contains(xml, "&amp; text");
            StringAssert.Contains(xml, "P:Original.Values.Other");
            StringAssert.Contains(xml, "Important details.");
        }
    }

    [TestMethod]
    public void GeneratedDefaultCommentsReferenceSourceAndWrapperTypesThatResolve()
    {
        const string source = """
            using Polite;
            using System.Globalization;
            using System.Resources;
            namespace Resources
            {
                public static class Values<T>
                {
                    public static ResourceManager ResourceManager { get; } = null!;
                    public static CultureInfo? Culture { get; set; }
                    public static T? Item => default;
                    public static string @class => "keyword";
                }
            }
            namespace Views
            {
                [ResourceTypeWrapper(typeof(global::Resources.Values<int>))]
                public partial class View<T> where T : class { }
            }
            """;
        (GeneratorDriverRunResult result, Compilation output) = Run(source);
        AssertNoErrors(result, output);
        SyntaxTree generated = result.GeneratedTrees.Single();
        string text = generated.ToString();
        StringAssert.Contains(text, "/// Identifies the values exposed by the <see cref=\"global::Views.View{T}\"/> wrapper.");
        StringAssert.Contains(text, "/// Identifies the Item value exposed by <see cref=\"global::Resources.Values{T}.Item\"/>.");
        StringAssert.Contains(text, "/// Provides the event arguments raised when the <see cref=\"global::Resources.Values{T}.Item\"/> value changes.");
        StringAssert.Contains(text, "/// Gets the Item value from the <see cref=\"global::Resources.Values{T}.Item\"/>.");
        StringAssert.Contains(text, "/// <returns>The string value exposed by the <see cref=\"global::Resources.Values{T}\"/> type.</returns>");
        StringAssert.Contains(text, "/// <remarks>Throws when the key does not map to an accessible string property of the <see cref=\"global::Resources.Values{T}\"/> type.</remarks>");
        StringAssert.Contains(text, "/// <param name=\"Culture\">The culture applied to <see cref=\"global::Resources.Values{T}.Culture\"/>, or null to use the current UI culture.</param>");
        StringAssert.Contains(text, "/// Identifies the class value exposed by <see cref=\"global::Resources.Values{T}.@class\"/>.");
        CSharpParseOptions options = ((CSharpParseOptions)generated.Options).WithDocumentationMode(DocumentationMode.Diagnose);
        output = output.ReplaceSyntaxTree(generated, CSharpSyntaxTree.ParseText(generated.GetText(), options));
        Assert.AreEqual(0, output.GetDiagnostics().Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error || diagnostic.Id is "CS1574" or "CS1584" or "CS1658"));
    }

    private static (GeneratorDriverRunResult Result, Compilation Compilation) Run(string source, DocumentationMode documentationMode = DocumentationMode.Parse)
    {
        CSharpParseOptions options = new(LanguageVersion.Preview, documentationMode: documentationMode);
        CSharpCompilation compilation = CSharpCompilation.Create("ResourceTypeWrapperTest", [CSharpSyntaxTree.ParseText(source, options)], References, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new ResourceTypeWrapperGenerator().AsSourceGenerator()], parseOptions: options);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation? output, out _);
        return (driver.GetRunResult(), output);
    }

    private static void AssertNoErrors(GeneratorDriverRunResult result, Compilation compilation)
    {
        Diagnostic[] errors = result.Diagnostics.Concat(compilation.GetDiagnostics()).Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.AreEqual(0, errors.Length, string.Join("\n", errors.Select(d => d.ToString())));
    }
}
