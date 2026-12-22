using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Polite.Generator;

namespace Polite.Tests;

[TestClass]
public sealed class TypeDecoratorGeneratorTests
{
    private static readonly MetadataReference[] References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator).Append(typeof(TypeDecoratorAttribute).Assembly.Location).Distinct(StringComparer.OrdinalIgnoreCase)
        .Select(path => MetadataReference.CreateFromFile(path)).ToArray();

    [TestMethod]
    public void InterfaceMethodsAndPrivateFieldHaveGeneratedMetadata()
    {
        const string source = """
            using Polite;
            public class Source
            {
                /// <summary>Returns a value.</summary>
                public int Read(int value = 3) => value;
            }
            [TypeDecorator(typeof(Source))] public partial interface IView { }
            """;
        var (result, compilation) = Run(source);
        AssertNoErrors(result, compilation);
        var contract = compilation.GetTypeByMetadataName("IView")!;
        var method = contract.GetMembers("Read").OfType<IMethodSymbol>().Single();
        Assert.AreEqual(3, method.Parameters[0].ExplicitDefaultValue);
        Assert.IsTrue(method.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.CodeDom.Compiler.GeneratedCodeAttribute"));
        var generated = compilation.GetTypeByMetadataName("View")!;
        Assert.IsNotNull(generated);
        var field = (IFieldSymbol)generated.GetMembers("source").Single();
        Assert.AreEqual(Accessibility.Private, field.DeclaredAccessibility);
        Assert.IsTrue(field.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.Diagnostics.DebuggerBrowsableAttribute" && (int)a.ConstructorArguments[0].Value! == (int)System.Diagnostics.DebuggerBrowsableState.Never));
        Assert.IsTrue(field.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.ComponentModel.EditorBrowsableAttribute" && (int)a.ConstructorArguments[0].Value! == (int)System.ComponentModel.EditorBrowsableState.Never));
        string generatedText = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generatedText, "Returns a value.");
        StringAssert.Contains(generatedText, "this.source!.Read(value)");
        Assert.IsFalse(generatedText.Contains("((global::Source)this.source!)"));
        Assert.IsFalse(generatedText.Contains("InvalidOperationException"));
    }

    [TestMethod]
    [DataRow(DocumentationMode.None)]
    [DataRow(DocumentationMode.Parse)]
    public void SourceCommentsAppearOnWrapperInterfaceAndImplementation(DocumentationMode mode)
    {
        const string source = """
            using Polite;
            namespace Original
            {
                public class Base
                {
                    /// <summary>Inherited &amp; documented.</summary>
                    public int Inherited() => 1;
                }
                // Source comment
                /* Source details */
                /// <summary>Source &amp; <see cref="Base"/>.</summary>
                /// <remarks>First line.
                /// Second line.</remarks>
                public class Source : Base
                {
                    // Method comment
                    /// <summary>Invokes <see cref="Base.Inherited"/>.</summary>
                    /// <param name="value">The value.</param>
                    /// <returns>The result.</returns>
                    public int Read(int value) => value;
                }
            }
            namespace Generated
            {
                public class Original { }
                [TypeDecorator(typeof(global::Original.Source))] public partial class Direct { }
                [TypeDecorator(typeof(global::Original.Source))] public partial interface IView { }
                /// <summary>Existing class documentation.</summary>
                [TypeDecorator(typeof(global::Original.Source))] public partial class Documented { }
                /// <summary>Existing interface documentation.</summary>
                [TypeDecorator(typeof(global::Original.Source))] public partial interface IOwn { }
            }
            """;
        var (result, compilation) = Run(source, mode);
        AssertNoErrors(result, compilation);
        string[] generated = result.GeneratedTrees.Select(t => t.ToString()).ToArray();
        string interfaceText = generated.Single(s => s.Contains("partial interface IView"));
        Assert.AreEqual(2, interfaceText.Split("// Source comment").Length - 1);
        Assert.AreEqual(2, interfaceText.Split("/* Source details */").Length - 1);
        Assert.AreEqual(2, interfaceText.Split("// Method comment").Length - 1);
        StringAssert.Contains(generated.Single(s => s.Contains("partial class Direct")), "// Source comment");
        SyntaxTree original = compilation.SyntaxTrees.First();
        compilation = compilation.ReplaceSyntaxTree(original, CSharpSyntaxTree.ParseText(original.GetText(), ((CSharpParseOptions)original.Options).WithDocumentationMode(DocumentationMode.Parse)));
        foreach (SyntaxTree tree in result.GeneratedTrees)
        {
            CSharpParseOptions options = ((CSharpParseOptions)tree.Options).WithDocumentationMode(DocumentationMode.Diagnose);
            compilation = compilation.ReplaceSyntaxTree(tree, CSharpSyntaxTree.ParseText(tree.GetText(), options));
        }
        Diagnostic[] errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error || d.Id == "CS1574" || d.Id == "CS1587").ToArray();
        Assert.AreEqual(0, errors.Length, string.Join("\n", errors.Select(d => d.ToString())));
        foreach (string typeName in new[] { "Generated.Direct", "Generated.IView", "Generated.View" })
        {
            INamedTypeSymbol type = compilation.GetTypeByMetadataName(typeName)!;
            string? typeDocumentation = type.GetDocumentationCommentXml();
            StringAssert.Contains(typeDocumentation, "Source &amp;");
            StringAssert.Contains(typeDocumentation, "T:Original.Base");
            StringAssert.Contains(typeDocumentation, "Second line.");
            string? methodDocumentation = type.GetMembers("Read").Single().GetDocumentationCommentXml();
            StringAssert.Contains(methodDocumentation, "M:Original.Base.Inherited");
            StringAssert.Contains(methodDocumentation, "The value.");
            StringAssert.Contains(methodDocumentation, "The result.");
            StringAssert.Contains(type.GetMembers("Inherited").Single().GetDocumentationCommentXml(), "Inherited &amp; documented.");
        }
        StringAssert.Contains(compilation.GetTypeByMetadataName("Generated.Documented")!.GetDocumentationCommentXml(), "Existing class documentation.");
        StringAssert.Contains(compilation.GetTypeByMetadataName("Generated.IOwn")!.GetDocumentationCommentXml(), "Existing interface documentation.");
        StringAssert.Contains(compilation.GetTypeByMetadataName("Generated.Own")!.GetDocumentationCommentXml(), "Source &amp;");
    }

    [TestMethod]
    public void PropertiesAreForwardedWithAccessorsHidingAndMetadata()
    {
        const string source = """
            using Polite;
            public class Base
            {
                /// <summary>Base hidden property.</summary>
                public int Hidden { get; set; }
            }
            /// <summary>Source documentation.</summary>
            public unsafe class Source : Base
            {
                private int writeOnly;
                /// <summary>Read/write property documentation.</summary>
                public string Value { get; set; } = string.Empty;
                public int ReadOnly => 7;
                public int WriteOnly { set => writeOnly = value; }
                public int InitOnly { get; init; }
                public int InitOnlyWrite { init { } }
                public static int StaticValue { get; set; }
                public int this[int index] { get => index; set { } }
                public new string Hidden { get; set; } = "derived";
                public int* Unsafe { get; set; }
            }
            [TypeDecorator(typeof(Source))] public partial class Direct { }
            [TypeDecorator(typeof(Source))] public partial interface IView { }
            """;
        var (result, compilation) = Run(source, allowUnsafe: true);
        AssertNoErrors(result, compilation);
        Assert.AreEqual(0, result.Diagnostics.Length);

        foreach (string typeName in new[] { "IView", "Direct", "View" })
        {
            INamedTypeSymbol type = compilation.GetTypeByMetadataName(typeName)!;
            IPropertySymbol value = type.GetMembers("Value").OfType<IPropertySymbol>().Single();
            IPropertySymbol sourceValue = compilation.GetTypeByMetadataName("Source")!.GetMembers("Value").OfType<IPropertySymbol>().Single();
            Assert.IsTrue(SymbolEqualityComparer.Default.Equals(sourceValue.Type, value.Type));
            Assert.IsNotNull(value.GetMethod);
            Assert.IsNotNull(value.SetMethod);
            IPropertySymbol readOnly = type.GetMembers("ReadOnly").OfType<IPropertySymbol>().Single();
            Assert.IsNotNull(readOnly.GetMethod);
            Assert.IsNull(readOnly.SetMethod);
            IPropertySymbol writeOnly = type.GetMembers("WriteOnly").OfType<IPropertySymbol>().Single();
            Assert.IsNull(writeOnly.GetMethod);
            Assert.IsNotNull(writeOnly.SetMethod);
            IPropertySymbol initOnly = type.GetMembers("InitOnly").OfType<IPropertySymbol>().Single();
            Assert.IsNotNull(initOnly.GetMethod);
            Assert.IsNull(initOnly.SetMethod);
            Assert.AreEqual(0, type.GetMembers("InitOnlyWrite").Length);
            Assert.AreEqual(0, type.GetMembers("Unsafe").Length);
            Assert.AreEqual(SpecialType.System_String, type.GetMembers("Hidden").OfType<IPropertySymbol>().Single().Type.SpecialType);
            IPropertySymbol staticValue = type.GetMembers("StaticValue").OfType<IPropertySymbol>().Single();
            Assert.IsFalse(staticValue.IsStatic);
            Assert.IsNotNull(staticValue.GetMethod);
            Assert.IsNotNull(staticValue.SetMethod);
            Assert.IsTrue(type.GetMembers().OfType<IPropertySymbol>().Any(p => p.IsIndexer));
            AttributeData generatedCode = value.GetAttributes().Single(a => a.AttributeClass?.ToDisplayString() == "System.CodeDom.Compiler.GeneratedCodeAttribute");
            Assert.AreEqual("Polite.Generator.TypeDecoratorGenerator", generatedCode.ConstructorArguments[0].Value);
            StringAssert.Contains(type.GetDocumentationCommentXml(), "Source documentation.");
            StringAssert.Contains(value.GetDocumentationCommentXml(), "Read/write property documentation.");
        }

        string generated = string.Join("\n", result.GeneratedTrees.Select(t => t.ToString()));
        StringAssert.Contains(generated, "global::Source.StaticValue");
        StringAssert.Contains(generated, "this.source![index]");
        Assert.IsFalse(generated.Contains("InitOnlyWrite"));
        Assert.IsFalse(generated.Contains("Unsafe"));
        Assert.IsTrue(compilation.GetTypeByMetadataName("Direct")!.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.CodeDom.Compiler.GeneratedCodeAttribute"));
    }

    [TestMethod]
    public void AdaptedPropertiesRespectHiddenMethodsAndIndexerOverloads()
    {
        const string source = "using Polite; public class Base { public int Value => 1; public int this[int index] => index; } public class Source : Base { public new int Value() => 2; public int this[string key] => key.Length; } [TypeDecorator(typeof(Source))] public partial interface IView { }";
        var (result, compilation) = Run(source);
        AssertNoErrors(result, compilation);
        foreach (string typeName in new[] { "IView", "View" })
        {
            var type = compilation.GetTypeByMetadataName(typeName)!;
            Assert.AreEqual(1, type.GetMembers("Value").OfType<IMethodSymbol>().Count(m => m.MethodKind == MethodKind.Ordinary));
            Assert.AreEqual(0, type.GetMembers("Value").OfType<IPropertySymbol>().Count());
            Assert.AreEqual(2, type.GetMembers().OfType<IPropertySymbol>().Count(p => p.IsIndexer));
        }
    }

    [TestMethod]
    public void DerivedPropertyHidesInheritedMethod()
    {
        const string source = "using Polite; public class Base { public int Read() => 1; } public class Source : Base { public new int Read => 2; } [TypeDecorator(typeof(Source))] public partial class Direct { } [TypeDecorator(typeof(Source))] public partial interface IView { }";
        var (result, compilation) = Run(source);
        AssertNoErrors(result, compilation);
        foreach (string typeName in new[] { "Direct", "IView", "View" })
        {
            var members = compilation.GetTypeByMetadataName(typeName)!.GetMembers("Read");
            Assert.AreEqual(1, members.OfType<IPropertySymbol>().Count());
            Assert.AreEqual(0, members.OfType<IMethodSymbol>().Count());
        }
    }

    [TestMethod]
    public void RefPropertyAndOptionalIndexerAreAdapted()
    {
        const string source = "using Polite; public class Source { private int value; public ref int Value => ref value; public int this[int index = 2] => index; public string this[params string[] keys] => string.Join(\",\", keys); } [TypeDecorator(typeof(Source))] public partial interface IView { }";
        var (result, compilation) = Run(source);
        AssertNoErrors(result, compilation);
        var type = compilation.GetTypeByMetadataName("IView")!;
        Assert.IsTrue(type.GetMembers("Value").OfType<IPropertySymbol>().Single().ReturnsByRef);
        var indexers = type.GetMembers().OfType<IPropertySymbol>().Where(p => p.IsIndexer).ToArray();
        Assert.AreEqual(2, indexers.Single(p => p.Parameters[0].Type.SpecialType == SpecialType.System_Int32).Parameters[0].ExplicitDefaultValue);
        Assert.IsTrue(indexers.Single(p => p.Parameters[0].Type is IArrayTypeSymbol).Parameters[0].IsParams);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void StringBuilderMethodsGenerateWithOrWithoutUnsafe(bool allowUnsafe)
    {
        const string source = "using Polite; using System.Text; [TypeDecorator(typeof(StringBuilder))] public partial interface IBuilder { }";
        var (result, compilation) = Run(source, allowUnsafe: allowUnsafe);
        AssertNoErrors(result, compilation);
        var contract = compilation.GetTypeByMetadataName("IBuilder")!;
        var methods = contract.GetMembers().OfType<IMethodSymbol>().Where(m => m.Name == "Append").ToArray();
        Assert.IsTrue(methods.Any(m => m.Parameters.Length == 1 && m.Parameters[0].Type.SpecialType == SpecialType.System_String));
        Assert.IsFalse(methods.Any(m => m.Parameters.Any(p => p.Type.TypeKind == TypeKind.Pointer)));
        string generatedText = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generatedText, "private readonly global::System.Text.StringBuilder? stringBuilder;");
        StringAssert.Contains(generatedText, "this.stringBuilder!.Append(value);\n        return this;");
        Assert.IsFalse(generatedText.Contains("((global::System.Text.StringBuilder)this.stringBuilder!)"));
        Assert.IsFalse(generatedText.Contains("ReferenceEquals"));
        Assert.IsFalse(generatedText.Contains("return null!"));
        var sourceMethods = compilation.GetTypeByMetadataName("System.Text.StringBuilder")!.GetMembers().OfType<IMethodSymbol>()
            .Where(m => m.MethodKind == MethodKind.Ordinary && m.DeclaredAccessibility == Accessibility.Public && !m.IsImplicitlyDeclared)
            .Where(m => m.ReturnType.TypeKind != TypeKind.Pointer && m.Parameters.All(p => p.Type.TypeKind != TypeKind.Pointer)).ToArray();
        Assert.AreEqual(sourceMethods.Length, contract.GetMembers().OfType<IMethodSymbol>().Count(m => m.MethodKind == MethodKind.Ordinary));
        Assert.AreEqual(0, result.Diagnostics.Length);
    }

    [TestMethod]
    public void InheritedOverloadsKeepTheirDeclaringType()
    {
        const string source = "using Polite; public class Base { public string Read(int value) => \"base\"; } public class Source : Base { public string Read(string value) => \"derived\"; } [TypeDecorator(typeof(Source))] public partial class View { }";
        var (result, compilation) = Run(source);
        AssertNoErrors(result, compilation);
        string generatedText = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generatedText, "this.source!.Read(value)");
        StringAssert.Contains(generatedText, "((global::Base)this.source!).Read(value)");
    }

    [TestMethod]
    public void SourceFieldAvoidsMethodMemberAndTypeParameterConflicts()
    {
        const string source = "using Polite; public class Source { public int source(int source) => source; } [TypeDecorator(typeof(Source))] public partial class View<source1> { private int source2; } [TypeDecorator(typeof(Source))] public partial interface IContract { } public partial class Contract { private int source1; }";
        var (result, compilation) = Run(source);
        AssertNoErrors(result, compilation);
        string classText = result.GeneratedTrees.Single(t => t.ToString().Contains("partial class View<")).ToString();
        StringAssert.Contains(classText, "private readonly global::Source? source3;");
        StringAssert.Contains(classText, "this.source3!.source(source)");
        string interfaceText = result.GeneratedTrees.Single(t => t.ToString().Contains("partial interface IContract")).ToString();
        StringAssert.Contains(interfaceText, "private readonly global::Source? source2;");
        StringAssert.Contains(interfaceText, "this.source2!.source(source)");
    }

    [TestMethod]
    public void SourceFieldEscapesKeywordsAndNormalizesAcronyms()
    {
        const string source = "using Polite; public class Class { public int Read(int @class) => @class; } public class XMLReader { public int Read() => 5; } [TypeDecorator(typeof(Class))] public partial class View { } [TypeDecorator(typeof(XMLReader))] public partial interface IReader { }";
        var (result, compilation) = Run(source);
        AssertNoErrors(result, compilation);
        string classText = result.GeneratedTrees.Single(t => t.ToString().Contains("partial class View")).ToString();
        StringAssert.Contains(classText, "private readonly global::Class? @class;");
        StringAssert.Contains(classText, "this.@class!.Read(@class)");
        string interfaceText = result.GeneratedTrees.Single(t => t.ToString().Contains("partial interface IReader")).ToString();
        StringAssert.Contains(interfaceText, "private readonly global::XMLReader? xmlReader;");
    }

    [TestMethod]
    public void SourceReturnsUseWrapperTypeAndPreserveNullability()
    {
        const string source = "using Polite; public class Source { public Source Self() => this; public Source? Maybe() => null; public Source Generic<Direct>() => this; } public partial class Outer<__typeDecoratorResult> { [TypeDecorator(typeof(Source))] public partial class Direct<U> { } [TypeDecorator(typeof(Source))] public partial interface IView<U> { } }";
        var (result, compilation) = Run(source);
        AssertNoErrors(result, compilation);
        foreach ((string typeName, string returnType) in new[] { ("Outer`1+Direct`1", "Direct"), ("Outer`1+IView`1", "IView"), ("Outer`1+View`1", "IView") })
        {
            var type = compilation.GetTypeByMetadataName(typeName)!;
            var self = (IMethodSymbol)type.GetMembers("Self").Single();
            var maybe = (IMethodSymbol)type.GetMembers("Maybe").Single();
            Assert.AreEqual(returnType, self.ReturnType.Name);
            Assert.AreEqual(NullableAnnotation.NotAnnotated, self.ReturnNullableAnnotation);
            Assert.AreEqual(returnType, maybe.ReturnType.Name);
            Assert.AreEqual(NullableAnnotation.Annotated, maybe.ReturnNullableAnnotation);
        }
        Assert.AreEqual(0, compilation.GetDiagnostics().Count(d => d.Id.StartsWith("CS86", StringComparison.Ordinal)));
    }

    [TestMethod]
    [DataRow("public ref Source Get() => ref value;")]
    [DataRow("public ref readonly Source Get() => ref value;")]
    public void SourceReturnByReferenceIsSkipped(string method)
    {
        var (result, compilation) = Run("using Polite; public class Source { private Source value = null!; " + method + " public Source Self() => this; public int Read() => 5; } [TypeDecorator(typeof(Source))] public partial class Direct { } [TypeDecorator(typeof(Source))] public partial interface IView { }");
        AssertNoErrors(result, compilation);
        Assert.AreEqual(0, result.Diagnostics.Length);
        foreach (string typeName in new[] { "Direct", "IView", "View" })
        {
            var type = compilation.GetTypeByMetadataName(typeName)!;
            Assert.AreEqual(0, type.GetMembers("Get").Length);
            Assert.AreEqual(1, type.GetMembers("Self").Length);
            Assert.AreEqual(1, type.GetMembers("Read").Length);
        }
    }

    [TestMethod]
    public void AbstractWrapperGeneratesInstanceReturnButSkipsStaticReturn()
    {
        var (result, compilation) = Run("using Polite; public class Source { public Source Self() => this; public static Source Create() => new(); public int Read() => 5; } [TypeDecorator(typeof(Source))] public abstract partial class View { }");
        AssertNoErrors(result, compilation);
        Assert.AreEqual(0, result.Diagnostics.Length);
        var type = compilation.GetTypeByMetadataName("View")!;
        Assert.AreEqual(1, type.GetMembers("Self").Length);
        Assert.AreEqual(0, type.GetMembers("Create").Length);
        Assert.AreEqual(1, type.GetMembers("Read").Length);
    }

    [TestMethod]
    public void WrapperWithRequiredMembersGeneratesInstanceReturnButSkipsStaticReturn()
    {
        var (result, compilation) = Run("using Polite; public class Source { public Source Self() => this; public static Source Create() => new(); public int Read() => 5; } [TypeDecorator(typeof(Source))] public partial interface IView { } public partial class View { public required string Name { get; set; } }");
        AssertNoErrors(result, compilation);
        Assert.AreEqual(0, result.Diagnostics.Length);
        foreach (string typeName in new[] { "IView", "View" })
        {
            var type = compilation.GetTypeByMetadataName(typeName)!;
            Assert.AreEqual(1, type.GetMembers("Self").Length);
            Assert.AreEqual(0, type.GetMembers("Create").Length);
            Assert.AreEqual(1, type.GetMembers("Read").Length);
        }
    }

    [TestMethod]
    public void ShadowedWrapperTypeParameterSkipsSourceReturn()
    {
        var (result, compilation) = Run("using Polite; public class Source { public Source Self<T>() => this; public Source Other() => this; public int Read() => 5; } [TypeDecorator(typeof(Source))] public partial class View<T> { }");
        AssertNoErrors(result, compilation);
        Assert.AreEqual(0, result.Diagnostics.Length);
        var type = compilation.GetTypeByMetadataName("View`1")!;
        Assert.AreEqual(0, type.GetMembers("Self").Length);
        Assert.AreEqual(1, type.GetMembers("Other").Length);
        Assert.AreEqual(1, type.GetMembers("Read").Length);
    }

    [TestMethod]
    public void SkippedSourceReturnDoesNotConflictWithWrapperMembers()
    {
        var (result, compilation) = Run("using Polite; public class Source { private Source value = null!; public ref Source View() => ref value; public int Read() => 5; } [TypeDecorator(typeof(Source))] public partial class View { }");
        AssertNoErrors(result, compilation);
        Assert.AreEqual(0, result.Diagnostics.Length);
        Assert.AreEqual(1, compilation.GetTypeByMetadataName("View")!.GetMembers("Read").Length);
    }

    [TestMethod]
    public void UnsafeSignaturesAreSkippedBeforeConflictChecks()
    {
        const string source = "using Polite; public unsafe class Source { public int* View() => null; public void Read(delegate*<void> callback) { } public int Read() => 5; } [TypeDecorator(typeof(Source))] public partial class View { } [TypeDecorator(typeof(Source))] public partial interface IContract { }";
        var (result, compilation) = Run(source, allowUnsafe: true);
        AssertNoErrors(result, compilation);
        foreach (string typeName in new[] { "View", "IContract", "Contract" })
        {
            var type = compilation.GetTypeByMetadataName(typeName)!;
            Assert.AreEqual(0, type.GetMembers("View").OfType<IMethodSymbol>().Count());
            Assert.AreEqual(1, type.GetMembers("Read").OfType<IMethodSymbol>().Count());
            Assert.AreEqual(0, type.GetMembers("Read").OfType<IMethodSymbol>().Single().Parameters.Length);
        }
        Assert.AreEqual(0, result.Diagnostics.Length);
    }

    [TestMethod]
    public void UnsupportedMethodSignaturesAreSkippedWithoutDiagnostics()
    {
        const string source = "using Polite; public class Source { public void View(__arglist) { } public void Read(ref readonly int value) { } public int Read() => 5; } [TypeDecorator(typeof(Source))] public partial class View { } [TypeDecorator(typeof(Source))] public partial interface IContract { }";
        var (result, compilation) = Run(source);
        AssertNoErrors(result, compilation);
        Assert.AreEqual(0, result.Diagnostics.Length);
        foreach (string typeName in new[] { "View", "IContract", "Contract" })
        {
            var type = compilation.GetTypeByMetadataName(typeName)!;
            Assert.AreEqual(0, type.GetMembers("View").OfType<IMethodSymbol>().Count());
            var read = type.GetMembers("Read").OfType<IMethodSymbol>().Single();
            Assert.AreEqual(0, read.Parameters.Length);
        }
    }

    [TestMethod]
    public void ScopedParametersKeepTheirEscapeConstraints()
    {
        const string source = "using Polite; using System; public class Source { public int Read(scoped ReadOnlySpan<char> value) => value.Length; public void Change(scoped ref int value) { } } [TypeDecorator(typeof(Source))] public partial interface IView { }";
        var (result, compilation) = Run(source);
        AssertNoErrors(result, compilation);
        foreach (string typeName in new[] { "IView", "View" })
        {
            var type = compilation.GetTypeByMetadataName(typeName)!;
            Assert.AreEqual(ScopedKind.ScopedValue, ((IMethodSymbol)type.GetMembers("Read").Single()).Parameters[0].ScopedKind);
            Assert.AreEqual(ScopedKind.ScopedRef, ((IMethodSymbol)type.GetMembers("Change").Single()).Parameters[0].ScopedKind);
        }
    }

    [TestMethod]
    public void NestedGenericTargetsAndInterfaceConstraintsCompile()
    {
        const string source = """
            using Polite;
            public class Source { public int Read() => 5; }
            public partial class Outer<T> where T : class
            {
                [TypeDecorator(typeof(Source))] public partial class ClassView<U> where U : struct { }
                [TypeDecorator(typeof(Source))] public partial interface IView<out U> where U : class, new() { }
            }
            """;
        var (result, compilation) = Run(source);
        AssertNoErrors(result, compilation);
        var implementation = compilation.GetTypeByMetadataName("Outer`1+View`1");
        Assert.IsNotNull(implementation);
        Assert.IsTrue(implementation.TypeParameters[0].HasReferenceTypeConstraint);
        Assert.IsTrue(implementation.TypeParameters[0].HasConstructorConstraint);
        Assert.AreEqual(1, implementation.AllInterfaces.Length);
    }

    [TestMethod]
    public void KeywordImplementationNameIsEscaped()
    {
        const string source = "using Polite; public class Source { public void Run() { } } [TypeDecorator(typeof(Source))] public partial interface Iclass { }";
        var (result, compilation) = Run(source);
        AssertNoErrors(result, compilation);
        Assert.IsNotNull(compilation.GetTypeByMetadataName("class"));
        StringAssert.Contains(result.GeneratedTrees.Single().ToString(), "sealed partial class @class : Iclass");
    }

    [TestMethod]
    public void FunctionDecoratorControlsMethodsButNotPropertiesOrConvertBack()
    {
        const string source = """
            using Polite;
            public class Base { public void Inherited() { } }
            public class Source : Base
            {
                public int Value { get; set; }
                public int Read() => Value;
                public static void StaticMethod() { }
                public void ToDisabled() { }
            }
            [TypeDecorator(typeof(Source))] public partial class DefaultView { }
            [TypeDecorator(typeof(Source), true)] public partial interface IEnabled { }
            [TypeDecorator(typeof(Source), false, true)] public partial class Disabled { public int Read() => 7; }
            [TypeDecorator(typeof(Source), canConvertBack: true, functionDecorator: false)] public partial interface INoMethods { }
            """;
        var (result, compilation) = Run(source);
        AssertNoErrors(result, compilation);
        foreach (string typeName in new[] { "DefaultView", "IEnabled", "Enabled" })
        {
            var type = compilation.GetTypeByMetadataName(typeName)!;
            Assert.AreEqual(1, type.GetMembers("Read").OfType<IMethodSymbol>().Count());
            Assert.AreEqual(1, type.GetMembers("Inherited").OfType<IMethodSymbol>().Count());
            Assert.AreEqual(1, type.GetMembers("StaticMethod").OfType<IMethodSymbol>().Count());
            Assert.AreEqual(1, type.GetMembers("Value").OfType<IPropertySymbol>().Count());
        }
        foreach (string typeName in new[] { "Disabled", "INoMethods", "NoMethods" })
        {
            var type = compilation.GetTypeByMetadataName(typeName)!;
            Assert.AreEqual(0, type.GetMembers("Inherited").Length);
            Assert.AreEqual(0, type.GetMembers("StaticMethod").Length);
            Assert.AreEqual(1, type.GetMembers("Value").OfType<IPropertySymbol>().Count());
            Assert.AreEqual(typeName == "Disabled" ? 1 : 0, type.GetMembers("Read").Length);
        }
        Assert.AreEqual("Source", ((IMethodSymbol)compilation.GetTypeByMetadataName("Disabled")!.GetMembers("ToDisabled").Single()).ReturnType.Name);
        Assert.AreEqual(0, compilation.GetTypeByMetadataName("INoMethods")!.GetMembers("ToINoMethods").Length);
        Assert.AreEqual(0, compilation.GetTypeByMetadataName("NoMethods")!.GetMembers("ToNoMethods").Length);
    }

    [TestMethod]
    public void ConvertBackUsesDecoratedClassNameAndIgnoresInterfaces()
    {
        const string source = "using Polite; public class Source { public int Read() => 5; } public partial class Outer<T> { [TypeDecorator(typeof(Source), true, true)] public partial class View<U> { } } [TypeDecorator(typeof(Source), canConvertBack: false)] public partial class Disabled { } [TypeDecorator(typeof(Source))] public partial class Default { } [TypeDecorator(typeof(Source), canConvertBack: true)] public partial interface IContract { }";
        var (result, compilation) = Run(source);
        AssertNoErrors(result, compilation);
        var view = compilation.GetTypeByMetadataName("Outer`1+View`1")!;
        var method = view.GetMembers("ToView").OfType<IMethodSymbol>().Single();
        Assert.AreEqual(Accessibility.Public, method.DeclaredAccessibility);
        Assert.AreEqual("Source", method.ReturnType.Name);
        Assert.AreEqual(0, method.Parameters.Length);
        Assert.IsTrue(method.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.CodeDom.Compiler.GeneratedCodeAttribute"));
        foreach (string typeName in new[] { "Disabled", "Default", "IContract", "Contract" })
        {
            var type = compilation.GetTypeByMetadataName(typeName)!;
            Assert.AreEqual(0, type.GetMembers("To" + type.Name).Length);
            Assert.AreEqual(0, type.GetMembers("ToIContract").Length);
        }
    }

    [TestMethod]
    [DataRow("public class Source { } [TypeDecorator(typeof(Source), canConvertBack: true)] public partial class View { public int ToView => 1; }")]
    [DataRow("public class Source { public int ToView() => 1; } [TypeDecorator(typeof(Source), canConvertBack: true)] public partial class View { }")]
    [DataRow("public class Source { public int ToView => 1; } [TypeDecorator(typeof(Source), canConvertBack: true)] public partial class View { }")]
    [DataRow("public class Source { } [TypeDecorator(typeof(Source), canConvertBack: true)] public partial class View<ToView> { }")]
    public void ConvertBackNameConflictProducesDiagnostic(string source)
    {
        var (result, _) = Run("using Polite; " + source);
        StringAssert.Contains(result.Diagnostics.Single(d => d.Id == "POLITE004").GetMessage(), "conversion method 'ToView'");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void ExistingPartialImplementationCanAddMembers()
    {
        const string source = "using Polite; public class Source { public int Read() => 5; } [TypeDecorator(typeof(Source))] public partial interface IView<T> where T : class { } [System.CodeDom.Compiler.GeneratedCode(\"Custom\", \"1\")] public partial class View<T> where T : class { public int Extra() => Read() + 1; }";
        var (result, compilation) = Run(source);
        AssertNoErrors(result, compilation);
        var implementation = compilation.GetTypeByMetadataName("View`1")!;
        Assert.AreEqual(2, implementation.DeclaringSyntaxReferences.Length);
        Assert.AreEqual(1, implementation.GetMembers("Read").Length);
        Assert.AreEqual(1, implementation.GetMembers("Extra").Length);
        Assert.AreEqual(1, implementation.GetAttributes().Count(a => a.AttributeClass?.ToDisplayString() == "System.CodeDom.Compiler.GeneratedCodeAttribute"));
    }

    [TestMethod]
    public void ExistingPartialImplementationWithConflictingMemberProducesDiagnostic()
    {
        const string source = "using Polite; public class Source { public int Read() => 5; } [TypeDecorator(typeof(Source))] public partial interface IView { } public partial class View { public int Read() => 0; }";
        var (result, _) = Run(source);
        StringAssert.Contains(result.Diagnostics.Single(d => d.Id == "POLITE004").GetMessage(), "conflicts with a wrapper member");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    [DataRow("public partial interface View { }")]
    [DataRow("public partial interface I { }")]
    public void InterfaceWithoutUsablePrefixProducesDiagnostic(string declaration)
    {
        var (result, _) = Run("using Polite; public class Source { } [TypeDecorator(typeof(Source))] " + declaration);
        StringAssert.Contains(result.Diagnostics.Single(d => d.Id == "POLITE004").GetMessage(), "interface name must start with I");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void ExistingImplementationNameProducesDiagnostic()
    {
        const string source = "using Polite; public class Source { } public class View { } [TypeDecorator(typeof(Source))] public partial interface IView { }";
        var (result, _) = Run(source);
        StringAssert.Contains(result.Diagnostics.Single(d => d.Id == "POLITE004").GetMessage(), "implementation name must be available");
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void OnlyTypeDecoratorAttributeIsPubliclyAvailable()
    {
        Assert.IsNotNull(typeof(TypeDecoratorAttribute).Assembly.GetType("Polite.TypeDecoratorAttribute"));
        Assert.IsNull(typeof(TypeDecoratorAttribute).Assembly.GetType("Polite.TypeAdapterAttribute"));
        Assert.IsNull(typeof(TypeDecoratorAttribute).Assembly.GetType("Polite.MethodForwarderAttribute"));
        Assert.IsNull(typeof(TypeDecoratorAttribute).Assembly.GetType("Polite.MethodWrapperAttribute"));
    }

    [TestMethod]
    [DataRow("public class View { }")]
    [DataRow("public interface View { }")]
    [DataRow("public partial interface IView { void Existing(); }")]
    [DataRow("public partial class View { public View(Source source) { } }")]
    public void InvalidDeclarationsProduceDiagnostic(string declaration)
    {
        var (result, _) = Run("using Polite; public class Source { public void Run() {} } [TypeDecorator(typeof(Source))] " + declaration);
        Assert.AreEqual(1, result.Diagnostics.Count(d => d.Id == "POLITE004"));
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    private static (GeneratorDriverRunResult Result, Compilation Compilation) Run(string source, DocumentationMode documentationMode = DocumentationMode.Parse, bool allowUnsafe = false)
    {
        CSharpParseOptions options = new(LanguageVersion.Preview, documentationMode: documentationMode);
        var compilation = CSharpCompilation.Create("TypeDecoratorTest", [CSharpSyntaxTree.ParseText(source, options)], References, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable, allowUnsafe: allowUnsafe));
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new TypeDecoratorGenerator().AsSourceGenerator()], parseOptions: options);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out _);
        return (driver.GetRunResult(), output);
    }

    private static void AssertNoErrors(GeneratorDriverRunResult result, Compilation compilation)
    {
        Diagnostic[] errors = result.Diagnostics.Concat(compilation.GetDiagnostics()).Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.AreEqual(0, errors.Length, string.Join("\n", errors.Select(d => d.ToString())) + "\n" + string.Join("\n", result.GeneratedTrees));
    }
}
