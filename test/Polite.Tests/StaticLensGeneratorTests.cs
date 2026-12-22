using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Polite.Generator;

namespace Polite.Tests;

[TestClass]
public sealed class StaticLensGeneratorTests
{
    private static readonly MetadataReference[] References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Append(typeof(StaticTypeAdapterAttribute).Assembly.Location)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Select(path => MetadataReference.CreateFromFile(path))
        .ToArray();

    [TestMethod]
    public void OldAttributeNameIsNotAvailable()
    {
        Assert.IsNotNull(typeof(StaticTypeAdapterAttribute).Assembly.GetType("Polite.StaticTypeAdapterAttribute"));
        Assert.IsNull(typeof(StaticTypeAdapterAttribute).Assembly.GetType("Polite.ObservableStaticTypeAdapterAttribute"));
        Assert.IsNull(typeof(StaticTypeAdapterAttribute).Assembly.GetType("Polite.ObservableStaticAttribute"));
    }

    [TestMethod]
    public void DefaultAndCustomNamesCreateDistinctLenses()
    {
        const string source = """
            using Polite;
            namespace Demo
            {
                [StaticTypeAdapterAttribute(typeof(Values))] internal partial class MyValues { public int State { get; set; } }
                public static class Values { public static string Text => "text"; public static int Number = 1; public static dynamic Data => 1; }
                public class Outer { public static class Other { public static string Label => "label"; } }
            }
            namespace New.Namespace { [StaticTypeAdapter(typeof(Demo.Outer.Other))] public sealed partial class CustomView { } }
            """;
        (GeneratorDriverRunResult? result, Compilation? compilation) = Run(source);
        AssertNoErrors(result, compilation);
        Assert.AreEqual(2, result.GeneratedTrees.Length);
        string text = string.Join("\n", result.GeneratedTrees.Select(t => t.ToString()));
        StringAssert.Contains(text, "partial class MyValues : global::System.ComponentModel.INotifyPropertyChanged");
        StringAssert.Contains(text, "enum MyValuesKeys");
        StringAssert.Contains(text, "partial class CustomView : global::System.ComponentModel.INotifyPropertyChanged");
        StringAssert.Contains(text, "enum CustomViewKeys");
        StringAssert.Contains(text, "GeneratedCodeAttribute(\"Polite.Generator.StaticTypeAdapterGenerator\"");
        Assert.IsFalse(text.Contains("class CustomViewLens"));
        StringAssert.Contains(text, "public static CustomView Instance");
        Assert.IsNull(compilation.GetTypeByMetadataName("Demo.MyValuesLens"));
        Assert.IsNull(compilation.GetTypeByMetadataName("New.Namespace.CustomViewLens"));
        StringAssert.Contains(text, "namespace New.Namespace");
        Assert.AreEqual(2, result.GeneratedTrees.Count(tree => tree.ToString().Contains("public void Refresh()")));
    }

    [TestMethod]
    public void ResourceAndNonResourceCulturePropertiesAreDistinguished()
    {
        const string source = """
            using Polite;
            using System.Globalization;
            using System.CodeDom.Compiler;
            namespace Source
            {
                [StaticTypeAdapter(typeof(Resource))] public partial class ResourceView { }
                [StaticTypeAdapter(typeof(Other))] public partial class OtherView { }
                [GeneratedCode("System.Resources.Tools.StronglyTypedResourceBuilder", "1")]
                public class Resource
                {
                    public static CultureInfo? Culture { get; set; }
                    public static string Text => "x";
                }
                public static class Other
                {
                    public static CultureInfo? Culture { get; set; }
                    public static string ResourceManager => "ordinary";
                }
            }
            """;
        (GeneratorDriverRunResult? result, Compilation? compilation) = Run(source);
        AssertNoErrors(result, compilation);
        string[] files = result.GeneratedTrees.Select(t => t.ToString()).ToArray();
        string resource = files.Single(t => t.Contains("partial class ResourceView "));
        string ordinary = files.Single(t => t.Contains("partial class OtherView "));
        StringAssert.Contains(resource, "void Refresh(global::System.Globalization.CultureInfo? culture)");
        Assert.IsFalse(resource.Contains("void Refresh()"));
        StringAssert.Contains(ordinary, "void Refresh()");
        Assert.IsFalse(ordinary.Contains("void Refresh(global::System.Globalization.CultureInfo? culture)"));
        Assert.IsFalse(ordinary.Contains("global::Source.Other.Culture = "));
        StringAssert.Contains(ordinary, " OtherViewKeys");
        StringAssert.Contains(ordinary, "global::Source.Other.ResourceManager");
    }

    [TestMethod]
    [DataRow(DocumentationMode.None)]
    [DataRow(DocumentationMode.Parse)]
    public void SourceDocumentationIsCopiedToLensPropertiesAndEnumMembers(DocumentationMode documentationMode)
    {
        const string source = """
            using Polite;
            namespace Original
            {
                public static class Values
                {
                    /// <summary>A title with <see cref="Other"/> &amp; text.</summary>
                    /// <remarks>First line.
                    /// Second line.</remarks>
                    public static string Title => "hello";
                    /// <summary>A field value.</summary>
                    public static readonly int Count = 1;
                    /// <summary>Another property.</summary>
                    public static string Other => "other";
                }
            }
            namespace Generated { public class Original { } [StaticTypeAdapter(typeof(global::Original.Values))] public partial class View { } }
            """;
        (GeneratorDriverRunResult? result, Compilation? compilation) = Run(source, documentationMode);
        AssertNoErrors(result, compilation);
        SyntaxTree generated = result.GeneratedTrees.Single();
        CSharpParseOptions parseOptions = ((CSharpParseOptions)generated.Options).WithDocumentationMode(DocumentationMode.Diagnose);
        compilation = compilation.ReplaceSyntaxTree(generated, CSharpSyntaxTree.ParseText(generated.GetText(), parseOptions));
        Diagnostic[] errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error || d.Id == "CS1574").ToArray();
        Assert.AreEqual(0, errors.Length, string.Join("\n", errors.Select(d => d.ToString())));

        foreach (string? typeName in new[] { "Generated.View", "Generated.ViewKeys" })
        {
            INamedTypeSymbol type = compilation.GetTypeByMetadataName(typeName)!;
            string? title = type.GetMembers("Title").Single().GetDocumentationCommentXml();
            StringAssert.Contains(title, "A title with");
            StringAssert.Contains(title, "&amp; text.");
            StringAssert.Contains(title, "P:Original.Values.Other");
            StringAssert.Contains(title, "Second line.");
            StringAssert.Contains(type.GetMembers("Count").Single().GetDocumentationCommentXml(), "A field value.");
        }
    }

    [TestMethod]
    [DataRow(DocumentationMode.None)]
    [DataRow(DocumentationMode.Parse)]
    public void ResourcePropertyDocumentationIsCopied(DocumentationMode documentationMode)
    {
        const string source = """
            using Polite;
            [StaticTypeAdapter(typeof(Resource))] internal partial class View { }
            [System.CodeDom.Compiler.GeneratedCode("System.Resources.Tools.StronglyTypedResourceBuilder", "1")]
            internal class Resource
            {
                internal static System.Globalization.CultureInfo? Culture { get; set; }
                /// <summary>A localized greeting.</summary>
                internal static string Greeting => "hello";
            }
            """;
        (GeneratorDriverRunResult? result, Compilation? compilation) = Run(source, documentationMode);
        AssertNoErrors(result, compilation);
        SyntaxTree generated = result.GeneratedTrees.Single();
        CSharpParseOptions options = ((CSharpParseOptions)generated.Options).WithDocumentationMode(DocumentationMode.Parse);
        compilation = compilation.ReplaceSyntaxTree(generated, CSharpSyntaxTree.ParseText(generated.GetText(), options));
        foreach (string? typeName in new[] { "View", "ViewKeys" })
        {
            ISymbol member = compilation.GetTypeByMetadataName(typeName)!.GetMembers("Greeting").Single();
            StringAssert.Contains(member.GetDocumentationCommentXml(), "A localized greeting.");
        }
    }

    [TestMethod]
    public void ConflictsBetweenGeneratedLensesAreDiagnosed()
    {
        const string source = """
            using Polite;
            [StaticTypeAdapter(typeof(A))] public partial class Duplicate { }
            public class DuplicateKeys { }
            public static class A { public static string Value => "a"; }
            """;
        (GeneratorDriverRunResult? result, Compilation _) = Run(source);
        Assert.AreEqual(1, result.Diagnostics.Count(d => d.Id == "POLITE002"));
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    [DataRow("public class Source { public static string Value => \"x\"; }", "static class")]
    [DataRow("file static class Source { public static string Value => \"x\"; }", "static class")]
    [DataRow("public static class Source { public static string Instance => \"x\"; }", "conflict")]
    [DataRow("public static class Source { public static string Refresh => \"x\"; }", "conflict")]
    [DataRow("public static class Source { public static System.Span<int> Value => default; }", "publicly accessible")]
    [DataRow("[System.CodeDom.Compiler.GeneratedCode(\"System.Resources.Tools.StronglyTypedResourceBuilder\", \"1\")] public class Source { public static string Value => \"x\"; }", "Culture")]
    public void InvalidSourcesProduceDiagnostic(string declaration, string expected)
    {
        (GeneratorDriverRunResult? result, Compilation _) = Run("using Polite; [StaticTypeAdapter(typeof(Source))] public partial class View { } " + declaration);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE002");
        StringAssert.Contains(diagnostic.GetMessage(), expected);
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    [DataRow("public class View { }", "partial class")]
    [DataRow("public partial class View<T> { }", "partial class")]
    [DataRow("public static partial class View { }", "non-static")]
    [DataRow("public abstract partial class View { }", "non-abstract")]
    [DataRow("public partial class View { public View(int value) { } }", "parameterless")]
    [DataRow("public partial class View { public int Instance => 1; }", "conflicts")]
    [DataRow("public partial class View { public event System.EventHandler PropertyChanged; }", "conflicts")]
    [DataRow("public partial class View { public void Refresh() { } }", "conflicts")]
    [DataRow("public partial class Refresh { }", "conflicts")]
    [DataRow("public partial class GetString { }", "conflicts")]
    [DataRow("public partial class Instance { }", "conflicts")]
    public void InvalidLensDeclarationsProduceDiagnostic(string declaration, string expected)
    {
        string source = "using Polite; public static class Source { } [StaticTypeAdapter(typeof(Source))] " + declaration;
        (GeneratorDriverRunResult? result, Compilation _) = Run(source);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE002");
        StringAssert.Contains(diagnostic.GetMessage(), expected);
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void EmptyStaticSourceGeneratesValidParameterlessRefresh()
    {
        const string source = "using Polite; public static class Source { } [StaticTypeAdapter(typeof(Source))] public partial class View { }";
        (GeneratorDriverRunResult? result, Compilation? compilation) = Run(source);
        AssertNoErrors(result, compilation);
        StringAssert.Contains(result.GeneratedTrees.Single().ToString(), "public void Refresh()");
        Assert.IsFalse(compilation.GetDiagnostics().Any(d => d.Id == "CS0067"));
    }

    [TestMethod]
    public void ExistingTargetPropertyConflictingWithSourceIsDiagnosed()
    {
        const string source = """
            using Polite;
            public static class Source { public static string Text => "value"; }
            [StaticTypeAdapter(typeof(Source))] public partial class View { public string Text => "existing"; }
            """;
        (GeneratorDriverRunResult? result, Compilation _) = Run(source);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE002");
        StringAssert.Contains(diagnostic.GetMessage(), "Text");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    [DataRow("Culture")]
    [DataRow("Refresh")]
    public void ExistingResourceMembersConflictingWithGeneratedMembersAreDiagnosed(string member)
    {
        string source =
            """
                using Polite;
                [System.CodeDom.Compiler.GeneratedCode("System.Resources.Tools.StronglyTypedResourceBuilder", "1")]
                public class Source { public static System.Globalization.CultureInfo? Culture { get; set; } }
                [StaticTypeAdapter(typeof(Source))] public partial class View { public int
                """
            + " "
            + member
            + " => 1; }";
        (GeneratorDriverRunResult? result, Compilation _) = Run(source);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE002");
        StringAssert.Contains(diagnostic.GetMessage(), "Culture or Refresh");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void ExistingPrivateConstructorAndKeywordClassNameCompile()
    {
        const string source = """
            using Polite;
            public static class Source { public static string Text => "value"; }
            [StaticTypeAdapter(typeof(Source))] public partial class @class { private @class() { } }
            """;
        (GeneratorDriverRunResult? result, Compilation? compilation) = Run(source);
        AssertNoErrors(result, compilation);
        INamedTypeSymbol target = compilation.GetTypeByMetadataName("class")!;
        Assert.IsNotNull(target.GetMembers("Instance").OfType<IPropertySymbol>().Single());
        Assert.IsNotNull(target.GetMembers("Text").OfType<IPropertySymbol>().Single());
        Assert.IsNotNull(compilation.GetTypeByMetadataName("classKeys"));
        Assert.IsNull(compilation.GetTypeByMetadataName("classLens"));
    }

    [TestMethod]
    public void MultipleAttributesOnOneClassAreDiagnosed()
    {
        const string source = """
            using Polite;
            public static class First { }
            public static class Second { }
            [StaticTypeAdapter(typeof(First)), StaticTypeAdapter(typeof(Second))]
            public partial class View { }
            """;
        (GeneratorDriverRunResult? result, Compilation _) = Run(source);
        Assert.AreEqual(1, result.Diagnostics.Count(d => d.Id == "POLITE002"));
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void LegacyWpfAttributeKeepsPrefixNamingAndRefresh()
    {
        const string source = """
            using System;
            [assembly: Polite.Wpf.LocationResource(typeof(Source), "Generated", "App")]
            namespace Polite.Wpf
            {
                [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                public sealed class LocationResourceAttribute : Attribute
                {
                    public LocationResourceAttribute(Type source, string ns, string prefix) { }
                }
            }
            public class Source
            {
                public static System.Globalization.CultureInfo? Culture { get; set; }
                public static string Value => "value";
            }
            """;
        (GeneratorDriverRunResult? result, Compilation? compilation) = Run(source);
        AssertNoErrors(result, compilation);
        string generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "class AppLocationResource");
        StringAssert.Contains(generated, "enum AppLocationResourceKeys");
        StringAssert.Contains(generated, "void Refresh(");
    }

    private static (GeneratorDriverRunResult Result, Compilation Compilation) Run(string source, DocumentationMode documentationMode = DocumentationMode.Parse)
    {
        CSharpParseOptions options = new(LanguageVersion.Preview, documentationMode: documentationMode);
        CSharpCompilation compilation = CSharpCompilation.Create("StaticLensTest", [CSharpSyntaxTree.ParseText(source, options)], References, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new StaticTypeAdapterGenerator().AsSourceGenerator()], parseOptions: options);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation? output, out _);
        return (driver.GetRunResult(), output);
    }

    private static void AssertNoErrors(GeneratorDriverRunResult result, Compilation compilation)
    {
        Diagnostic[] errors = result.Diagnostics.Concat(compilation.GetDiagnostics()).Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.AreEqual(0, errors.Length, string.Join("\n", errors.Select(d => d.ToString())));
    }
}
