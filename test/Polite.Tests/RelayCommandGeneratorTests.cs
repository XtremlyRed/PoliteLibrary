using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Polite;

namespace Polite.Tests;

[TestClass]
public sealed class RelayCommandGeneratorTests
{
    private static readonly MetadataReference[] References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Append(typeof(RelayCommandAttribute).Assembly.Location)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Select(path => MetadataReference.CreateFromFile(path))
        .ToArray();

    [TestMethod]
    public void ValidCommandsCompileInNestedGenericTypesAndPreserveNullableTypes()
    {
        const string source = """
            #nullable enable
            using System.Threading.Tasks;
            using Polite;
            namespace @class;
            public partial interface IOuter<T> where T : class
            {
                public partial class Inner<U> where U : class
                {
                    [RelayCommand] private void Save(U? value) { }
                    [RelayCommand("class", "event")] private Task LoadAsync() => Task.CompletedTask;
                    private bool @event() => true;
                }
            }
            """;

        (GeneratorDriverRunResult? result, Compilation? compilation) = RunGenerator(source);
        AssertNoErrors(result, compilation);
        Assert.AreEqual(1, result.GeneratedTrees.Length);
        var generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "IRelayCommand<U?>");
        StringAssert.Contains(generated, "@class");
        StringAssert.Contains(generated, "this.@event");
        StringAssert.Contains(generated, "/// Gets the command that invokes the Save method.");
        StringAssert.Contains(generated, "/// Stores the command instance backing the class property.");
        Assert.IsFalse(compilation.GetDiagnostics().Any(d => d.Id is "CS8619" or "CS8622"), string.Join("\n", compilation.GetDiagnostics()));
    }

    [TestMethod]
    [DataRow("public partial record Outer")]
    [DataRow("public readonly partial struct Outer")]
    [DataRow("public ref partial struct Outer")]
    [DataRow("public partial record struct Outer")]
    public void CommandsCompileInsideDifferentPartialContainingTypes(string outerDeclaration)
    {
        var source = "using Polite; " + outerDeclaration + " { public partial class Inner { [RelayCommand] private void Run() { } } }";
        (GeneratorDriverRunResult? result, Compilation? compilation) = RunGenerator(source);
        AssertNoErrors(result, compilation);
        Assert.AreEqual(1, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void MultipleCommandsDetectGeneratedAndExistingMemberConflicts()
    {
        const string source = """
            using Polite;
            public partial class Example
            {
                [RelayCommand("Duplicate")] private void First() { }
                [RelayCommand("Duplicate")] private void Second() { }
                [RelayCommand("Existing")] private void Third() { }
                public int Existing { get; set; }
                [RelayCommand("__RelayCommand_Duplicate")] private void Fourth() { }
            }
            """;

        (GeneratorDriverRunResult? result, Compilation _) = RunGenerator(source);
        Assert.AreEqual(1, result.GeneratedTrees.Length);
        Assert.AreEqual(3, result.Diagnostics.Count(d => d.Id == "POLITE001"));
    }

    [TestMethod]
    public void CommandsAreGroupedByExactTypeAcrossPartialDeclarations()
    {
        const string source = """
            using Polite;
            namespace A
            {
                public partial class Example
                {
                    [RelayCommand] private void First() { }
                    [RelayCommand] private void Broken(int x, int y) { }
                    public partial class Nested { [RelayCommand] private void Inner() { } }
                }
                public partial class Example<T> { [RelayCommand] private void Generic() { } }
            }
            namespace B { public partial class Example { [RelayCommand] private void Other() { } } }
            """;
        const string otherPart = "using Polite; namespace A { public partial class Example { [RelayCommand] private void Second() { } } }";

        (GeneratorDriverRunResult? result, Compilation? compilation) = RunGenerator(source, additionalSource: otherPart);
        Assert.AreEqual(4, result.GeneratedTrees.Length);
        Assert.AreEqual(1, result.Diagnostics.Count(d => d.Id == "POLITE001"));
        Assert.IsFalse(compilation.GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error), string.Join("\n", compilation.GetDiagnostics()));
        var files = result.GeneratedTrees.Select(tree => tree.ToString()).ToArray();
        var combined = files.Single(text => text.Contains("FirstCommand"));
        StringAssert.Contains(combined, "SecondCommand");
        Assert.IsFalse(combined.Contains("BrokenCommand"));
        Assert.IsFalse(combined.Contains("InnerCommand"));
        Assert.IsFalse(combined.Contains("GenericCommand"));
        Assert.IsFalse(combined.Contains("OtherCommand"));
        Assert.AreEqual(1, files.Count(text => text.Contains("InnerCommand")));
        Assert.AreEqual(1, files.Count(text => text.Contains("GenericCommand")));
        Assert.AreEqual(1, files.Count(text => text.Contains("OtherCommand")));
    }

    [TestMethod]
    [DataRow("public class Example { [RelayCommand] void Run() { } }", "partial")]
    [DataRow("public partial class Example { [RelayCommand] static void Run() { } }", "non-static")]
    [DataRow("public partial class Example { [RelayCommand] void Run(int x, int y) { } }", "zero or one")]
    [DataRow("public partial class Example { [RelayCommand] void Run(ref int x) { } }", "by-value")]
    [DataRow("public partial class Example { [RelayCommand] async void Run() { await System.Threading.Tasks.Task.Yield(); } }", "async void")]
    [DataRow("public partial class Example { [RelayCommand] int Run() => 0; }", "return void")]
    [DataRow("public partial class Example { [RelayCommand(\"bad name\")] void Run() { } }", "identifier")]
    [DataRow("public partial class Example { [RelayCommand(\"Example\")] void Run() { } }", "containing type")]
    [DataRow("public partial class Example<T> { [RelayCommand(\"T\")] void Run() { } }", "type parameter")]
    [DataRow("public partial class Example<__RelayCommand_RunCommand> { [RelayCommand] void Run() { } }", "backing field")]
    [DataRow("public partial class Example { [RelayCommand(\"RunCommand\", \"CanRun\")] void Run(int x) { } bool CanRun(string x) => true; }", "CanExecute")]
    [DataRow("public partial class Example { private bool value; [RelayCommand(\"RunCommand\", \"CanRun\")] void Run() { } ref bool CanRun() => ref value; }", "CanExecute")]
    [DataRow("public partial class Example { [RelayCommand] partial void Run(); }", "implementation")]
    [DataRow("public partial class Example { [RelayCommand] void Run(System.Span<int> value) { } }", "generic type argument")]
    [DataRow("public partial class Example { [RelayCommand] void Run(System.TypedReference value) { } }", "generic type argument")]
    [DataRow("public partial class Example<T> where T : allows ref struct { [RelayCommand] void Run(T value) { } }", "generic type argument")]
    public void InvalidCommandsProduceActionableDiagnostic(string declaration, string expectedMessage)
    {
        (GeneratorDriverRunResult? result, Compilation _) = RunGenerator("using Polite; " + declaration);
        Diagnostic diagnostic = result.Diagnostics.Single(d => d.Id == "POLITE001");
        StringAssert.Contains(diagnostic.GetMessage(), expectedMessage);
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void ValidCommandsCompileAgainstTaskBasedAsyncContract()
    {
        const string source = """
            using System;
            using System.Threading.Tasks;
            namespace Polite
            {
                [AttributeUsage(AttributeTargets.Method)] public sealed class RelayCommandAttribute : Attribute { }
                public interface IRelayCommandAsync { }
                public interface IRelayCommandAsync<T> { }
                public sealed class RelayCommandAsync : IRelayCommandAsync { public RelayCommandAsync(Func<Task> execute) { } public object? Owner { get; set; } }
                public sealed class RelayCommandAsync<T> : IRelayCommandAsync<T> { public RelayCommandAsync(Func<T, Task> execute) { } public object? Owner { get; set; } }
            }
            public partial class Example
            {
                [Polite.RelayCommand] private ValueTask RunAsync() => default;
                [Polite.RelayCommand] private Task<int> SaveAsync(int value) => Task.FromResult(value);
            }
            """;
        (GeneratorDriverRunResult? result, Compilation? compilation) = RunGenerator(source, includePoliteReference: false);
        AssertNoErrors(result, compilation);
        Assert.AreEqual(1, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void GeneratedCommandsAssignOwnerToContainingInstance()
    {
        const string source = """
            using System.Threading.Tasks;
            using Polite;
            public partial class Example
            {
                [RelayCommand] private void Run() { }
                [RelayCommand] private Task SaveAsync(string value) => Task.CompletedTask;
            }
            """;

        (GeneratorDriverRunResult? result, Compilation? compilation) = RunGenerator(source);
        AssertNoErrors(result, compilation);
        var generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "new global::Polite.RelayCommand(this.Run) { Owner = (object)this }");
        StringAssert.Contains(generated, "new global::Polite.RelayCommandAsync<string>(");
        StringAssert.Contains(generated, "}) { Owner = (object)this }");
        StringAssert.Contains(generated, "/// Its Owner property is set to the current instance.");
    }

    private static (GeneratorDriverRunResult Result, Compilation Compilation) RunGenerator(string source, bool includePoliteReference = true, string? additionalSource = null)
    {
        IEnumerable<MetadataReference> references = includePoliteReference ? References : References.Where(reference => reference.Display != typeof(RelayCommandAttribute).Assembly.Location);
        var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
        var trees = new List<SyntaxTree> { CSharpSyntaxTree.ParseText(source, parseOptions) };
        if (additionalSource is not null)
        {
            trees.Add(CSharpSyntaxTree.ParseText(additionalSource, parseOptions));
        }
        var compilation = CSharpCompilation.Create("GeneratorTest", trees, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new RelayCommandGenerator().AsSourceGenerator()], parseOptions: parseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation? output, out _);
        return (driver.GetRunResult(), output);
    }

    private static void AssertNoErrors(GeneratorDriverRunResult result, Compilation compilation)
    {
        Diagnostic[] errors = result.Diagnostics.Concat(compilation.GetDiagnostics()).Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.AreEqual(0, errors.Length, string.Join("\n", errors.Select(d => d.ToString())));
    }
}
