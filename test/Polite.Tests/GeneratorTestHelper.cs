using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Polite.Tests;

internal static class GeneratorTestHelper
{
    private static readonly MetadataReference[] References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Append(typeof(Polite.Fluent).Assembly.Location)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Select(path => MetadataReference.CreateFromFile(path))
        .ToArray();

    internal static (GeneratorDriverRunResult Result, Compilation Compilation) RunSources(string[] sources, params IIncrementalGenerator[] generators)
    {
        return RunSources(sources, DocumentationMode.Parse, generators);
    }

    internal static (GeneratorDriverRunResult Result, Compilation Compilation) RunWithDocumentation(string[] sources, params IIncrementalGenerator[] generators)
    {
        return RunSources(sources, DocumentationMode.Diagnose, generators);
    }

    internal static void AssertNoErrors(GeneratorDriverRunResult result, Compilation compilation)
    {
        Diagnostic[] errors = result.Diagnostics.Concat(compilation.GetDiagnostics()).Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.AreEqual(0, errors.Length, string.Join("\n", errors.Select(error => error.ToString())));
    }

    private static (GeneratorDriverRunResult Result, Compilation Compilation) RunSources(string[] sources, DocumentationMode documentationMode, params IIncrementalGenerator[] generators)
    {
        var options = new CSharpParseOptions(LanguageVersion.Preview, documentationMode);
        var trees = sources.Select(source => CSharpSyntaxTree.ParseText(source, options));
        var compilation = CSharpCompilation.Create(
            "GeneratorTest",
            trees,
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
        );
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generators.Select(generator => generator.AsSourceGenerator()), parseOptions: options);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation? output, out _);
        return (driver.GetRunResult(), output);
    }
}
