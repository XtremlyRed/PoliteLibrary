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
                public static T With<T>(bool internalGeneration = true) where T : class, new() => new T();

                public static T With<T>(T target, bool internalGeneration = true) where T : class
                {
                    return target ?? throw new ArgumentNullException(nameof(target));
                }
            }
        }
        """;

    private const string SampleSource = """
        using System;
        using System.Windows.Controls;
        using Polite.Wpf;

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

            public static class Usage
            {
                public static SampleControl Create() => Polite.Wpf.Fluent.With<SampleControl>();
            }
        }
        """;

    [TestMethod]
    public void GeneratesExtensionsForUsedTypesAndTheirBaseChain()
    {
        var (result, compilation) = GeneratorTestHelper.RunSources([FluentSource, SampleSource], new FluentExtensionsGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        string generated = result.GeneratedTrees.Single().ToString();

        StringAssert.Contains(generated, "public static class _SampleControlPublicExtension");
        StringAssert.Contains(generated, "/// Provides fluent extension methods for the members declared by <see cref=\"global::Samples.SampleControl\"/>.");
        StringAssert.Contains(generated, "Sets the <see cref=\"global::Samples.SampleControl.Caption\"/> property and returns the same instance.");
        StringAssert.Contains(generated, "public static global::Samples.SampleControl Caption(this global::Samples.SampleControl sampleControl, string caption)");
        StringAssert.Contains(generated, "sampleControl.Caption = caption;");
        StringAssert.Contains(generated, "return sampleControl;");
        StringAssert.Contains(generated, "Subscribes to the <see cref=\"global::Samples.SampleControl.Saved\"/> event and returns the same instance.");
        StringAssert.Contains(generated, "public static global::Samples.SampleControl OnSaved(this global::Samples.SampleControl sampleControl, global::System.EventHandler eventHandler)");
        StringAssert.Contains(generated, "sampleControl.Saved += eventHandler;");

        StringAssert.Contains(generated, "public static class _ControlPublicExtension");
        StringAssert.Contains(generated, "public static global::System.Windows.Controls.Control BorderThickness(this global::System.Windows.Controls.Control control, global::System.Windows.Thickness borderThickness)");
        StringAssert.Contains(generated, "public static class _FrameworkElementPublicExtension");
        StringAssert.Contains(generated, "public static class _UIElementPublicExtension");
        StringAssert.Contains(generated, "public static class _VisualPublicExtension");

        string uiElementClass = GetGeneratedClass(generated, "_UIElementPublicExtension");
        Assert.IsFalse(uiElementClass.Contains("BitmapEffect", StringComparison.Ordinal), "Unexpected text: BitmapEffect");

        Assert.IsFalse(generated.Contains("public static class _ContentControlPublicExtension", StringComparison.Ordinal), "Unexpected text: public static class _ContentControlPublicExtension");
        Assert.IsFalse(generated.Contains("public static class _WindowPublicExtension", StringComparison.Ordinal), "Unexpected text: public static class _WindowPublicExtension");
        Assert.IsFalse(generated.Contains("public static class _ObjectPublicExtension", StringComparison.Ordinal), "Unexpected text: public static class _ObjectPublicExtension");
        Assert.AreEqual(1, CountOccurrences(generated, "public static class _ControlPublicExtension"));

        string sampleClass = GetGeneratedClass(generated, "_SampleControlPublicExtension");
        Assert.IsFalse(sampleClass.Contains("BorderThickness(", StringComparison.Ordinal), "Unexpected text: BorderThickness(");
    }

    [TestMethod]
    public void GeneratesExtensionsForTypeInferredFromArgument()
    {
        const string source = """
            using System.Windows.Controls;
            using Polite.Wpf;

            namespace Samples
            {
                public class InferredControl : Control
                {
                    public string? Caption { get; set; }
                }

                public static class Usage
                {
                    public static InferredControl Create() => Polite.Wpf.Fluent.With(new InferredControl());
                }
            }
            """;
        var (result, compilation) = GeneratorTestHelper.RunSources([FluentSource, source], new FluentExtensionsGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        string generated = result.GeneratedTrees.Single().ToString();

        StringAssert.Contains(generated, "public static class _InferredControlPublicExtension");
        StringAssert.Contains(generated, "public static global::Samples.InferredControl Caption(this global::Samples.InferredControl inferredControl, string caption)");
        StringAssert.Contains(generated, "public static class _ControlPublicExtension");
    }

    [TestMethod]
    public void GeneratesExtensionsForNonDependencyObjectTypes()
    {
        const string source = """
            using Polite.Wpf;

            namespace Samples
            {
                public class Plain
                {
                    public string? Name { get; set; }
                }

                public static class Usage
                {
                    public static Plain Create() => Polite.Wpf.Fluent.With<Plain>();
                }
            }
            """;
        var (result, compilation) = GeneratorTestHelper.RunSources([FluentSource, source], new FluentExtensionsGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        string generated = result.GeneratedTrees.Single().ToString();

        StringAssert.Contains(generated, "public static class _PlainPublicExtension");
        StringAssert.Contains(generated, "public static global::Samples.Plain Name(this global::Samples.Plain plain, string name)");
        Assert.IsFalse(generated.Contains("public static class _ObjectPublicExtension", StringComparison.Ordinal), "Unexpected text: public static class _ObjectPublicExtension");
    }

    [TestMethod]
    public void GeneratesNothingWhenFluentWithIsNotUsed()
    {
        const string unusedSource = """
            using System.Windows.Controls;

            namespace Samples
            {
                public class UnusedControl : Control
                {
                    public string? Caption { get; set; }
                }
            }
            """;
        var (result, compilation) = GeneratorTestHelper.RunSources([FluentSource, unusedSource], new FluentExtensionsGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void GeneratesInternalExtensionClassesWhenInternalGenerationIsFalse()
    {
        const string source = """
            using System.Windows.Controls;
            using Polite.Wpf;

            namespace Samples
            {
                public class FirstControl : Control
                {
                    public string? Caption { get; set; }
                }

                public class SecondControl : Control
                {
                    public string? Caption { get; set; }
                }

                public class ThirdControl : Control
                {
                    public string? Caption { get; set; }
                }

                public class FourthControl : Control
                {
                    public string? Caption { get; set; }
                }

                public static class Usage
                {
                    public static FirstControl CreateFirst() => Polite.Wpf.Fluent.With<FirstControl>(internalGeneration: false);

                    public static SecondControl CreateSecond() => Polite.Wpf.Fluent.With(new SecondControl(), internalGeneration: false);

                    public static ThirdControl CreateThird() => Polite.Wpf.Fluent.With<ThirdControl>(false);

                    public static FourthControl CreateFourth() => Polite.Wpf.Fluent.With(new FourthControl(), false);
                }
            }
            """;
        var (result, compilation) = GeneratorTestHelper.RunSources([FluentSource, source], new FluentExtensionsGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        string generated = result.GeneratedTrees.Single().ToString();

        StringAssert.Contains(generated, "internal static class _FirstControlInternalExtension");
        StringAssert.Contains(generated, "internal static class _SecondControlInternalExtension");
        StringAssert.Contains(generated, "internal static class _ThirdControlInternalExtension");
        StringAssert.Contains(generated, "internal static class _FourthControlInternalExtension");
        StringAssert.Contains(generated, "internal static class _ControlInternalExtension");
        StringAssert.Contains(generated, "internal static class _FrameworkElementInternalExtension");
        Assert.AreEqual(1, CountOccurrences(generated, "internal static class _ControlInternalExtension"));
        Assert.IsFalse(generated.Contains("public static class _", StringComparison.Ordinal), "Unexpected text: public static class _");
    }

    [TestMethod]
    public void GeneratesPublicExtensionClassesByDefaultAndWhenInternalGenerationIsTrue()
    {
        const string source = """
            using Polite.Wpf;

            namespace Samples
            {
                public class DefaultControl
                {
                    public string? Caption { get; set; }
                }

                public class ExplicitControl
                {
                    public string? Caption { get; set; }
                }

                public static class Usage
                {
                    public static DefaultControl CreateDefault() => Polite.Wpf.Fluent.With<DefaultControl>();

                    public static ExplicitControl CreateExplicit() => Polite.Wpf.Fluent.With<ExplicitControl>(internalGeneration: true);
                }
            }
            """;
        var (result, compilation) = GeneratorTestHelper.RunSources([FluentSource, source], new FluentExtensionsGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        string generated = result.GeneratedTrees.Single().ToString();

        StringAssert.Contains(generated, "public static class _DefaultControlPublicExtension");
        StringAssert.Contains(generated, "public static class _ExplicitControlPublicExtension");
        Assert.IsFalse(generated.Contains("internal static class _", StringComparison.Ordinal), "Unexpected text: internal static class _");
    }

    [TestMethod]
    public void PrefersPublicExtensionClassWhenTypeHasBothPublicAndInternalUsages()
    {
        const string source = """
            using System.Windows.Controls;
            using Polite.Wpf;

            namespace Samples
            {
                public class InternalDerivedControl : Control
                {
                    public string? Caption { get; set; }
                }

                public class PublicMixedControl : Control
                {
                    public string? Caption { get; set; }
                }

                public static class Usage
                {
                    public static InternalDerivedControl CreateInternal() => Polite.Wpf.Fluent.With<InternalDerivedControl>(internalGeneration: false);

                    public static Control CreatePublicBase() => Polite.Wpf.Fluent.With<Control>();

                    public static PublicMixedControl CreateInternalMixed() => Polite.Wpf.Fluent.With<PublicMixedControl>(internalGeneration: false);

                    public static PublicMixedControl CreatePublicMixed() => Polite.Wpf.Fluent.With<PublicMixedControl>(internalGeneration: true);
                }
            }
            """;
        var (result, compilation) = GeneratorTestHelper.RunSources([FluentSource, source], new FluentExtensionsGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        string generated = result.GeneratedTrees.Single().ToString();

        StringAssert.Contains(generated, "internal static class _InternalDerivedControlInternalExtension");
        StringAssert.Contains(generated, "public static class _ControlPublicExtension");
        StringAssert.Contains(generated, "public static class _PublicMixedControlPublicExtension");
        Assert.IsFalse(generated.Contains("internal static class _PublicMixedControlInternalExtension", StringComparison.Ordinal), "Unexpected text: internal static class _PublicMixedControlInternalExtension");
    }

    [TestMethod]
    public void SkipsObsoleteTypesMembersAndValues()
    {
        const string source = """
            using System;
            using System.Windows.Controls;
            using Polite.Wpf;

            namespace Samples
            {
                [Obsolete("Legacy control.")]
                public class LegacyControl : Control
                {
                    public string? Caption { get; set; }
                }

                public class ObsoleteMemberControl : Control
                {
                    public string? Current { get; set; }

                    [Obsolete("Use Current instead.")]
                    public string? Legacy { get; set; }

                    [Obsolete("Use Current instead.", true)]
                    public string? Removed { get; set; }

                    [Obsolete("Use CurrentChanged instead.")]
                    public event EventHandler? LegacyChanged;

                    public event EventHandler? CurrentChanged;

                    [Obsolete("Legacy type.")]
                    public class LegacyNested
                    {
                    }

                    public LegacyNested? Nested { get; set; }
                }

                public static class Usage
                {
                    public static ObsoleteMemberControl Create() => Polite.Wpf.Fluent.With<ObsoleteMemberControl>();

                    public static LegacyControl CreateLegacy() => Polite.Wpf.Fluent.With<LegacyControl>();
                }
            }
            """;
        var (result, compilation) = GeneratorTestHelper.RunSources([FluentSource, source], new FluentExtensionsGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        string generated = result.GeneratedTrees.Single().ToString();

        string controlClass = GetGeneratedClass(generated, "_ObsoleteMemberControlPublicExtension");
        StringAssert.Contains(controlClass, "Current(");
        StringAssert.Contains(controlClass, "OnCurrentChanged(");
        Assert.IsFalse(controlClass.Contains("Legacy(", StringComparison.Ordinal), "Unexpected text: Legacy(");
        Assert.IsFalse(controlClass.Contains("Removed(", StringComparison.Ordinal), "Unexpected text: Removed(");
        Assert.IsFalse(controlClass.Contains("LegacyChanged", StringComparison.Ordinal), "Unexpected text: LegacyChanged");
        Assert.IsFalse(controlClass.Contains("Nested", StringComparison.Ordinal), "Unexpected text: Nested");
        Assert.IsFalse(generated.Contains("public static class _LegacyControlPublicExtension", StringComparison.Ordinal), "Unexpected text: public static class _LegacyControlPublicExtension");
    }

    [TestMethod]
    public void SkipsMembersThatCannotBeSetOrSubscribed()
    {
        var (result, compilation) = GeneratorTestHelper.RunSources([FluentSource, SampleSource], new FluentExtensionsGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        string generated = result.GeneratedTrees.Single().ToString();

        string sampleClass = GetGeneratedClass(generated, "_SampleControlPublicExtension");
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
                public static class _ControlPublicExtension
                {
                }
            }
            """;
        var (result, compilation) = GeneratorTestHelper.RunSources([FluentSource, SampleSource, existing], new FluentExtensionsGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        string generated = result.GeneratedTrees.Single().ToString();

        Assert.IsFalse(generated.Contains("public static class _ControlPublicExtension", StringComparison.Ordinal), "Unexpected text: public static class _ControlPublicExtension");
        StringAssert.Contains(generated, "public static class _SampleControlPublicExtension");
    }

    [TestMethod]
    public void EscapesKeywordIdentifiersAndResolvesParameterNameConflicts()
    {
        const string source = """
            using System;
            using System.Windows.Controls;
            using Polite.Wpf;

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

                public static class Usage
                {
                    public static KeywordControl CreateKeyword() => Polite.Wpf.Fluent.With<KeywordControl>();

                    public static LowerControl CreateLower() => Polite.Wpf.Fluent.With<LowerControl>();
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
