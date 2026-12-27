using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Polite.Wpf;

namespace Polite.Wpf.Tests;

internal static class GeneratorTestHelper
{
    private static readonly MetadataReference[] References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Where(path => !string.Equals(Path.GetFileName(path), typeof(GeneratorTestHelper).Assembly.GetName().Name + ".dll", StringComparison.OrdinalIgnoreCase))
        .Append(typeof(DependencyPropertyAttribute).Assembly.Location)
        .Append(typeof(Polite.ResourceTypeWrapperAttribute).Assembly.Location)
        .Append(typeof(System.Windows.DependencyObject).Assembly.Location)
        .Append(typeof(System.Windows.UIElement).Assembly.Location)
        .Append(typeof(System.Windows.FrameworkElement).Assembly.Location)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Select(path => MetadataReference.CreateFromFile(path))
        .ToArray();

    internal static (GeneratorDriverRunResult Result, Compilation Compilation) Run(string source, params IIncrementalGenerator[] generators) => RunSources([source], generators);

    internal static (GeneratorDriverRunResult Result, Compilation Compilation) RunSources(string[] sources, params IIncrementalGenerator[] generators)
    {
        var options = new CSharpParseOptions(LanguageVersion.Preview);
        var trees = sources.Select(source => CSharpSyntaxTree.ParseText(source, options));
        var compilation = CSharpCompilation.Create("GeneratorTest", trees, References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generators.Select(generator => generator.AsSourceGenerator()), parseOptions: options);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
        return (driver.GetRunResult(), output);
    }

    internal static (GeneratorDriverRunResult Result, Compilation Compilation) RunWithDocumentation(string[] sources, params IIncrementalGenerator[] generators)
    {
        var options = new CSharpParseOptions(LanguageVersion.Preview, DocumentationMode.Diagnose);
        var trees = sources.Select(source => CSharpSyntaxTree.ParseText(source, options));
        var compilation = CSharpCompilation.Create("GeneratorTest", trees, References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generators.Select(generator => generator.AsSourceGenerator()), parseOptions: options);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
        return (driver.GetRunResult(), output);
    }

    internal static void AssertNoErrors(GeneratorDriverRunResult result, Compilation compilation)
    {
        var errors = result.Diagnostics.Concat(compilation.GetDiagnostics()).Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.AreEqual(0, errors.Length, string.Join("\n", errors.Select(error => error.ToString())));
    }

    internal static void AssertDiagnostic(GeneratorDriverRunResult result, string id, string message)
    {
        var diagnostic = result.Diagnostics.Single(diagnostic => diagnostic.Id == id);
        StringAssert.Contains(diagnostic.GetMessage(), message);
        Assert.AreEqual(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }
}
