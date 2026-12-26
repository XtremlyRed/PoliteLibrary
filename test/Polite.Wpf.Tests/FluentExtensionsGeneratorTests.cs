using Polite.Wpf;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class FluentExtensionsGeneratorTests
{
    private const string FluentSource = """
        using System;
        using System.Windows;

        namespace Polite.Wpf
        {
            public static class Fluent
            {
                public static T With<T>() where T : DependencyObject, new() => new T();

                public static T With<T>(T dependencyObject) where T : DependencyObject
                {
                    return dependencyObject ?? throw new ArgumentNullException(nameof(dependencyObject));
                }
            }
        }
        """;

    private const string SampleSource = """
        using System;
        using System.Windows.Controls;

        namespace Samples
        {
            public interface IHasEvent
            {
                event EventHandler? Raised;
            }

            public class SampleControl : Control, IHasEvent
            {
                public string? Caption { get; set; }

                public int ReadOnlyValue { get; }

                public int PrivateSetter { get; private set; }

                public static int Shared { get; set; }

                public int this[int index]
                {
                    get => index;
                    set { }
                }

                public event EventHandler? Saved;

                public static event EventHandler? SharedChanged;

                private event EventHandler? Hidden;

                event EventHandler? IHasEvent.Raised
                {
                    add { }
                    remove { }
                }
            }
        }
        """;

    [TestMethod]
    public void GeneratesExtensionsForDependencyObjectTypesAndTheirBaseChain()
    {
        var (result, compilation) = GeneratorTestHelper.RunSources([FluentSource, SampleSource], new FluentExtensionsGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        string generated = result.GeneratedTrees.Single().ToString();

        StringAssert.Contains(generated, "public static class _SampleControlExtensions");
        StringAssert.Contains(generated, "/// Provides fluent extension methods for the members declared by <see cref=\"global::Samples.SampleControl\"/>.");
        StringAssert.Contains(generated, "Sets the <see cref=\"global::Samples.SampleControl.Caption\"/> property and returns the same instance.");
        StringAssert.Contains(generated, "public static global::Samples.SampleControl Caption(this global::Samples.SampleControl sampleControl, string caption)");
        StringAssert.Contains(generated, "sampleControl.Caption = caption;");
        StringAssert.Contains(generated, "return sampleControl;");
        StringAssert.Contains(generated, "Subscribes to the <see cref=\"global::Samples.SampleControl.Saved\"/> event and returns the same instance.");
        StringAssert.Contains(generated, "public static global::Samples.SampleControl OnSaved(this global::Samples.SampleControl sampleControl, global::System.EventHandler eventHandler)");
        StringAssert.Contains(generated, "sampleControl.Saved += eventHandler;");

        StringAssert.Contains(generated, "public static class _ControlExtensions");
        StringAssert.Contains(generated, "public static global::System.Windows.Controls.Control BorderThickness(this global::System.Windows.Controls.Control control, global::System.Windows.Thickness borderThickness)");
        StringAssert.Contains(generated, "public static class _FrameworkElementExtensions");
        StringAssert.Contains(generated, "public static class _UIElementExtensions");
        StringAssert.Contains(generated, "public static class _VisualExtensions");
        StringAssert.Contains(generated, "public static class _ContentControlExtensions");
        StringAssert.Contains(generated, "public static global::System.Windows.Controls.ContentControl Content(this global::System.Windows.Controls.ContentControl contentControl, object content)");
        StringAssert.Contains(generated, "public static class _WindowExtensions");
        StringAssert.Contains(generated, "public static global::System.Windows.Window Title(this global::System.Windows.Window window, string title)");
        StringAssert.Contains(generated, "public static global::System.Windows.Window OnActivated(this global::System.Windows.Window window, global::System.EventHandler eventHandler)");

        Assert.AreEqual(1, CountOccurrences(generated, "public static class _ControlExtensions"));
        Assert.AreEqual(1, CountOccurrences(generated, "public static class _WindowExtensions"));

        string sampleClass = GetGeneratedClass(generated, "_SampleControlExtensions");
        Assert.IsFalse(sampleClass.Contains("BorderThickness(", StringComparison.Ordinal), "Unexpected text: BorderThickness(");
    }

    [TestMethod]
    public void GeneratesNothingWhenFluentIsNotDeclared()
    {
        var (result, compilation) = GeneratorTestHelper.Run(SampleSource, new FluentExtensionsGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void SkipsMembersThatCannotBeSetOrSubscribed()
    {
        var (result, compilation) = GeneratorTestHelper.RunSources([FluentSource, SampleSource], new FluentExtensionsGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        string generated = result.GeneratedTrees.Single().ToString();

        string sampleClass = GetGeneratedClass(generated, "_SampleControlExtensions");
        Assert.IsFalse(sampleClass.Contains("ReadOnlyValue", StringComparison.Ordinal), "Unexpected text: ReadOnlyValue");
        Assert.IsFalse(sampleClass.Contains("PrivateSetter", StringComparison.Ordinal), "Unexpected text: PrivateSetter");
        Assert.IsFalse(sampleClass.Contains("Shared", StringComparison.Ordinal), "Unexpected text: Shared");
        Assert.IsFalse(sampleClass.Contains("Hidden", StringComparison.Ordinal), "Unexpected text: Hidden");
        Assert.IsFalse(sampleClass.Contains("Raised", StringComparison.Ordinal), "Unexpected text: Raised");
        Assert.IsFalse(sampleClass.Contains("int index", StringComparison.Ordinal), "Unexpected text: int index");
    }

    [TestMethod]
    public void SkipsExtensionClassAlreadyDeclaredInSource()
    {
        const string existing = """
            namespace Polite.Wpf
            {
                public static class _WindowExtensions
                {
                }
            }
            """;
        var (result, compilation) = GeneratorTestHelper.RunSources([FluentSource, SampleSource, existing], new FluentExtensionsGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        string generated = result.GeneratedTrees.Single().ToString();

        Assert.IsFalse(generated.Contains("public static class _WindowExtensions", StringComparison.Ordinal), "Unexpected text: public static class _WindowExtensions");
        StringAssert.Contains(generated, "public static class _ContentControlExtensions");
    }

    [TestMethod]
    public void EscapesKeywordIdentifiersAndResolvesParameterNameConflicts()
    {
        const string source = """
            using System;
            using System.Windows.Controls;

            namespace Samples
            {
                public class KeywordControl : Control
                {
                    public string @event { get; set; } = string.Empty;

                    public string OnSaved { get; set; } = string.Empty;

                    public event EventHandler? Saved;
                }

                public class LowerControl : Control
                {
                    public string lowerControl { get; set; } = string.Empty;
                }
            }
            """;
        var (result, compilation) = GeneratorTestHelper.RunSources([FluentSource, source], new FluentExtensionsGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        string generated = result.GeneratedTrees.Single().ToString();

        StringAssert.Contains(generated, "public static global::Samples.KeywordControl @event(this global::Samples.KeywordControl keywordControl, string @event)");
        StringAssert.Contains(generated, "keywordControl.@event = @event;");
        StringAssert.Contains(generated, "public static global::Samples.KeywordControl OnSaved(this global::Samples.KeywordControl keywordControl, string onSaved)");
        StringAssert.Contains(generated, "public static global::Samples.KeywordControl OnSaved(this global::Samples.KeywordControl keywordControl, global::System.EventHandler eventHandler)");
        StringAssert.Contains(generated, "public static global::Samples.LowerControl lowerControl(this global::Samples.LowerControl lowerControl, string lowerControlValue)");
    }

    [TestMethod]
    public void GeneratedDocumentationCommentsResolve()
    {
        var (result, compilation) = GeneratorTestHelper.RunWithDocumentation([FluentSource, SampleSource], new FluentExtensionsGenerator());
        string[] ids = ["CS1570", "CS1571", "CS1572", "CS1573", "CS1574", "CS1584", "CS1585", "CS1658"];
        var diagnostics = result.Diagnostics.Concat(compilation.GetDiagnostics()).Where(diagnostic => ids.Contains(diagnostic.Id)).ToArray();
        Assert.AreEqual(0, diagnostics.Length, string.Join("\n", diagnostics.Select(diagnostic => diagnostic.ToString())));
    }

    private static int CountOccurrences(string text, string value)
    {
        int count = 0;
        int index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

    private static string GetGeneratedClass(string generated, string className)
    {
        int start = generated.IndexOf("public static class " + className, StringComparison.Ordinal);
        Assert.IsTrue(start >= 0, $"The generated source does not contain the '{className}' class.");
        int end = generated.IndexOf("\n    public static class _", start + 1, StringComparison.Ordinal);
        return end < 0 ? generated[start..] : generated[start..end];
    }
}
