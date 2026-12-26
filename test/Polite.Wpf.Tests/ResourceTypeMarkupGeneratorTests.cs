using Microsoft.CodeAnalysis;
using Polite;
using Polite.Wpf;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class ResourceTypeMarkupGeneratorTests
{
    [TestMethod]
    public void GeneratesMarkupExtensionAndWrapperInstance()
    {
        const string source = """
            using Polite;
            using Polite.Wpf;
            namespace Example;
            public static class Strings
            {
                public static string? Title => "Hello";
            }
            [ResourceTypeWrapper(typeof(Strings))]
            [ResourceTypeMarkup]
            public partial class StringsView { }
            """;
        var (result, compilation) = GeneratorTestHelper.Run(source, new ResourceTypeMarkupGenerator(), new ResourceTypeWrapperGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        Assert.AreEqual(2, result.GeneratedTrees.Length);
        string wrapper = result.GeneratedTrees.Select(tree => tree.ToString()).Single(text => text.Contains("partial class StringsView", StringComparison.Ordinal));
        StringAssert.Contains(wrapper, "public static global::Example.StringsView Instance { get; } = new global::Example.StringsView();");
        string markup = result.GeneratedTrees.Select(tree => tree.ToString()).Single(text => text.Contains("class StringsViewExtension", StringComparison.Ordinal));
        StringAssert.Contains(markup, "[global::System.Windows.Markup.MarkupExtensionReturnType(typeof(global::System.Windows.Data.Binding))]");
        StringAssert.Contains(markup, "public sealed class StringsViewExtension : global::System.Windows.Markup.MarkupExtension");
        StringAssert.Contains(markup, "[global::System.Diagnostics.DebuggerBrowsable(global::System.Diagnostics.DebuggerBrowsableState.Never)]");
        StringAssert.Contains(markup, "private readonly global::System.Windows.Data.Binding binding = new global::System.Windows.Data.Binding(\".\") { Source = global::Example.StringsView.Instance };");
        StringAssert.Contains(markup, "public StringsViewExtension()");
        StringAssert.Contains(markup, "public StringsViewExtension(global::Example.StringsViewKeys keys)");
        StringAssert.Contains(markup, "Key = keys;");
        StringAssert.Contains(markup, "public global::Example.StringsViewKeys Key");
        StringAssert.Contains(markup, "set => binding.Path.Path = (field = value).ToString();");
        StringAssert.Contains(markup, "public override object ProvideValue(global::System.IServiceProvider serviceProvider)");
        StringAssert.Contains(markup, "return binding.ProvideValue(serviceProvider);");

        INamedTypeSymbol extension = compilation.GetTypeByMetadataName("Example.StringsViewExtension")!;
        Assert.IsTrue(extension.IsSealed);
        Assert.AreEqual("System.Windows.Markup.MarkupExtension", extension.BaseType!.ToDisplayString());
        Assert.AreEqual("object", extension.GetMembers("ProvideValue").OfType<IMethodSymbol>().Single().ReturnType.ToDisplayString());
        Assert.AreEqual("Example.StringsViewKeys", extension.GetMembers("Key").OfType<IPropertySymbol>().Single().Type.ToDisplayString());
    }

    [TestMethod]
    public void GeneratesNestedGenericExtensionWithConstraints()
    {
        const string source = """
            using Polite;
            using Polite.Wpf;
            namespace Example;
            public static class Strings
            {
                public static string? Title => "Hello";
            }
            public partial class Outer<T> where T : class
            {
                [ResourceTypeWrapper(typeof(Strings))]
                [ResourceTypeMarkup]
                public partial class View<U> where U : struct { }
            }
            """;
        var (result, compilation) = GeneratorTestHelper.Run(source, new ResourceTypeMarkupGenerator(), new ResourceTypeWrapperGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        string markup = result.GeneratedTrees.Select(tree => tree.ToString()).Single(text => text.Contains("class ViewExtension", StringComparison.Ordinal));
        StringAssert.Contains(markup, "public sealed class ViewExtension<T, U> : global::System.Windows.Markup.MarkupExtension where T : class where U : struct");
        StringAssert.Contains(markup, "public ViewExtension(global::Example.ViewKeys keys)");
        StringAssert.Contains(markup, "public global::Example.ViewKeys Key");
        StringAssert.Contains(markup, "Source = global::Example.Outer<T>.View<U>.Instance");
    }

    [TestMethod]
    public void UsesExistingAccessibleStaticInstance()
    {
        const string source = """
            using Polite;
            using Polite.Wpf;
            namespace Example;
            public static class Strings
            {
                public static string? Title => "Hello";
            }
            [ResourceTypeWrapper(typeof(Strings))]
            [ResourceTypeMarkup]
            public partial class View
            {
                public View(int value) { }
                public static View Instance { get; } = new(0);
            }
            """;
        var (result, compilation) = GeneratorTestHelper.Run(source, new ResourceTypeMarkupGenerator(), new ResourceTypeWrapperGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        string wrapper = result.GeneratedTrees.Select(tree => tree.ToString()).Single(text => text.Contains("partial class View", StringComparison.Ordinal));
        Assert.IsFalse(wrapper.Contains("public static global::Example.View Instance", StringComparison.Ordinal));
        string markup = result.GeneratedTrees.Select(tree => tree.ToString()).Single(text => text.Contains("class ViewExtension", StringComparison.Ordinal));
        StringAssert.Contains(markup, "Source = global::Example.View.Instance");
    }

    [TestMethod]
    public void EscapesKeywordsInNamespacesAndTypeNames()
    {
        const string source = """
            using Polite;
            using Polite.Wpf;
            namespace @class;
            public static class Source
            {
                public static string @event => "value";
            }
            [ResourceTypeWrapper(typeof(Source))]
            [ResourceTypeMarkup]
            public partial class @object { }
            """;
        var (result, compilation) = GeneratorTestHelper.Run(source, new ResourceTypeMarkupGenerator(), new ResourceTypeWrapperGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        string markup = result.GeneratedTrees.Select(tree => tree.ToString()).Single(text => text.Contains("class objectExtension", StringComparison.Ordinal));
        StringAssert.Contains(markup, "namespace @class");
        StringAssert.Contains(markup, "public objectExtension(global::@class.objectKeys keys)");
        StringAssert.Contains(markup, "Source = global::@class.@object.Instance");
    }

    [TestMethod]
    public void SameClassNameInDifferentNamespacesProducesDistinctFiles()
    {
        const string source = """
            using Polite;
            using Polite.Wpf;
            public static class Source
            {
                public static int Value => 1;
            }
            namespace A
            {
                [ResourceTypeWrapper(typeof(Source))]
                [ResourceTypeMarkup]
                public partial class View { }
            }
            namespace B
            {
                [ResourceTypeWrapper(typeof(Source))]
                [ResourceTypeMarkup]
                public partial class View { }
            }
            """;
        var (result, compilation) = GeneratorTestHelper.Run(source, new ResourceTypeMarkupGenerator(), new ResourceTypeWrapperGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        Assert.AreEqual(4, result.GeneratedTrees.Length);
        string[] markupTrees = result.GeneratedTrees.Select(tree => tree.ToString()).Where(text => text.Contains("class ViewExtension", StringComparison.Ordinal)).ToArray();
        Assert.AreEqual(2, markupTrees.Length);
        Assert.IsTrue(markupTrees.Any(text => text.Contains("namespace A", StringComparison.Ordinal)));
        Assert.IsTrue(markupTrees.Any(text => text.Contains("namespace B", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void DuplicateExtensionNamesInSameNamespaceProduceDiagnostics()
    {
        const string source = """
            using Polite;
            using Polite.Wpf;
            public static class Source
            {
                public static int Value => 1;
            }
            [ResourceTypeWrapper(typeof(Source))]
            [ResourceTypeMarkup]
            public partial class View { }
            [ResourceTypeWrapper(typeof(Source))]
            [ResourceTypeMarkup]
            public partial class View<T> { }
            """;
        var (result, _) = GeneratorTestHelper.Run(source, new ResourceTypeMarkupGenerator());
        Diagnostic[] diagnostics = result.Diagnostics.Where(diagnostic => diagnostic.Id == "POLITE002").ToArray();
        Assert.AreEqual(2, diagnostics.Length);
        Assert.IsTrue(diagnostics.All(diagnostic => diagnostic.GetMessage().Contains("conflicts with another target", StringComparison.Ordinal)));
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    [DataRow("[ResourceTypeMarkup] public partial class View { }", "must also be annotated with ResourceTypeWrapperAttribute")]
    [DataRow("[ResourceTypeWrapper(typeof(GenericSource<>))] [ResourceTypeMarkup] public partial class View { } public static class GenericSource<T> { public static int X => 1; }", "valid ResourceTypeWrapperAttribute")]
    [DataRow("[ResourceTypeWrapper(typeof(Source))] [ResourceTypeMarkup] public class View { }", "non-file-local partial classes")]
    [DataRow("[ResourceTypeWrapper(typeof(Source))] [ResourceTypeMarkup] file partial class View { }", "non-file-local partial classes")]
    [DataRow("[ResourceTypeWrapper(typeof(Source))] [ResourceTypeMarkup] public static partial class View { }", "non-static partial class")]
    [DataRow("[ResourceTypeWrapper(typeof(Source))] [ResourceTypeMarkup] public abstract partial class View { }", "parameterless constructor")]
    [DataRow("[ResourceTypeWrapper(typeof(Source))] [ResourceTypeMarkup] public partial class View { public View(int value) { } }", "parameterless constructor")]
    [DataRow("[ResourceTypeWrapper(typeof(Source))] [ResourceTypeMarkup] public partial class View { public required int Value { get; set; } }", "parameterless constructor")]
    [DataRow("[ResourceTypeWrapper(typeof(Source))] [ResourceTypeMarkup] public partial class View { private static View Instance { get; } = new(); }", "parameterless constructor")]
    [DataRow("[ResourceTypeWrapper(typeof(Source))] [ResourceTypeMarkup] public partial class View { public static object Instance { get; } = new(); }", "parameterless constructor")]
    [DataRow("[ResourceTypeWrapper(typeof(Source))] [ResourceTypeMarkup] public partial class Instance { }", "parameterless constructor")]
    [DataRow("[ResourceTypeWrapper(typeof(Source))] [ResourceTypeMarkup] public partial class View<field> { }", "must not be 'field'")]
    [DataRow("[ResourceTypeWrapper(typeof(InstanceSource))] [ResourceTypeMarkup] public partial class View { } public static class InstanceSource { public static int Instance => 1; }", "parameterless constructor")]
    [DataRow("public class ViewExtension { } [ResourceTypeWrapper(typeof(Source))] [ResourceTypeMarkup] public partial class View { }", "conflicts with an existing type")]
    [DataRow("public partial class Outer { [ResourceTypeWrapper(typeof(Source))] [ResourceTypeMarkup] private partial class View { } }", "accessible from the generated markup extension")]
    public void InvalidDeclarationsProduceDiagnostic(string declaration, string expected)
    {
        const string prefix = "using Polite; using Polite.Wpf; public static class Source { public static int X => 1; } ";
        var (result, _) = GeneratorTestHelper.Run(prefix + declaration, new ResourceTypeMarkupGenerator());
        GeneratorTestHelper.AssertDiagnostic(result, "POLITE002", expected);
    }
}
