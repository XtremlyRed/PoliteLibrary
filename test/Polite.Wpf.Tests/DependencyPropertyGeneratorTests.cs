using Polite.Wpf;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class DependencyPropertyGeneratorTests
{
    [TestMethod]
    public void WritableAndReadOnlyPropertiesGenerateCompilableImplementations()
    {
        const string source = """
            using System.Windows;
            using Polite.Wpf;
            namespace Example;
            public partial class Outer<T> where T : class
            {
                public partial class Sample : DependencyObject
                {
                    [DependencyProperty(42)] public partial int Count { get; set; }
                    [DependencyProperty] public partial string? Name { get; }
                    [DependencyProperty(IsReadOnly = true)] public partial int State { get; private set; }
                }
            }
            """;
        var (result, compilation) = GeneratorTestHelper.Run(source, new DependencyPropertyGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        Assert.AreEqual(3, result.GeneratedTrees.Length);
        var files = result.GeneratedTrees.Select(tree => tree.ToString()).ToArray();
        var count = files.Single(text => text.Contains("@CountProperty ="));
        StringAssert.Contains(count, "DependencyProperty.Register(");
        StringAssert.Contains(count, "(int)(42)");
        StringAssert.Contains(count, "SetValue(@CountProperty, value)");
        var name = files.Single(text => text.Contains("@NamePropertyKey"));
        StringAssert.Contains(name, "DependencyProperty.RegisterReadOnly(");
        StringAssert.Contains(name, "string? @Name");
        var state = files.Single(text => text.Contains("@StatePropertyKey"));
        StringAssert.Contains(state, "private set => SetValue(@StatePropertyKey, value)");
        StringAssert.Contains(count, "/// Identifies the Count dependency property.");
        StringAssert.Contains(count, "/// Gets or sets the value of the Count dependency property.");
        StringAssert.Contains(state, "/// Stores the read-only dependency property key used to register the State property");
    }

    [TestMethod]
    public void MetadataExpressionsCallbacksOptionsAndTriggerAreGenerated()
    {
        const string source = """
            using System.Windows;
            using System.Windows.Data;
            using Polite.Wpf;
            namespace Example
            {
                using Values = System.Math;
                public partial class Sample : DependencyObject
                {
                    [DependencyProperty("Values.Max(3, 5)", nameof(Changed), nameof(Coerce), IsDefaultValueExpression = true,
                        MetadataOptions = FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                        UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged)]
                    public partial int Count { get; set; }
                    private static void Changed(DependencyObject d, DependencyPropertyChangedEventArgs e) { }
                    private static object Coerce(DependencyObject d, object value) => value;
                }
            }
            """;
        var (result, compilation) = GeneratorTestHelper.Run(source, new DependencyPropertyGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        var generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "using Values = System.Math;");
        StringAssert.Contains(generated, "Values.Max(3, 5)");
        StringAssert.Contains(generated, "@Changed, @Coerce");
        StringAssert.Contains(generated, "global::System.Windows.Data.UpdateSourceTrigger");
    }

    [TestMethod]
    public void InvalidPropertyDoesNotSuppressValidPropertyInSameType()
    {
        const string source = """
            using System.Windows;
            using Polite.Wpf;
            public partial class Sample : DependencyObject
            {
                [DependencyProperty] public partial int Valid { get; set; }
                [DependencyProperty] public static partial int Invalid { get; set; }
            }
            """;
        var (result, _) = GeneratorTestHelper.Run(source, new DependencyPropertyGenerator());
        Assert.AreEqual(1, result.Diagnostics.Count(diagnostic => diagnostic.Id == "POLITE003"));
        var generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "@ValidProperty");
        Assert.IsFalse(generated.Contains("@InvalidProperty"));
    }

    [TestMethod]
    [DataRow("public partial class Sample { [DependencyProperty] public partial int Value { get; set; } }", "must derive from DependencyObject")]
    [DataRow("public partial class Sample : DependencyObject { [DependencyProperty] public int Value { get; set; } }", "partial property")]
    [DataRow("public partial class Sample : DependencyObject { [DependencyProperty] public static partial int Value { get; set; } }", "instance partial property")]
    [DataRow("public partial class Sample : DependencyObject { public static object ValueProperty; [DependencyProperty] public partial int Value { get; set; } }", "field already exists")]
    [DataRow("public partial class Sample : DependencyObject { [DependencyProperty(IsReadOnly = true)] public partial int Value { get; set; } }", "optional private setter")]
    [DataRow("public partial class Sample : DependencyObject { [DependencyProperty(\"(\", IsDefaultValueExpression = true)] public partial int Value { get; set; } }", "valid C# expression")]
    [DataRow("public partial class Sample : DependencyObject { [DependencyProperty(PropertyChangedCallbackMethodName = \"not valid\")] public partial int Value { get; set; } }", "callback names")]
    [DataRow("public partial class Sample : DependencyObject { [DependencyProperty(UpdateSourceTrigger = (System.Windows.Data.UpdateSourceTrigger)99)] public partial int Value { get; set; } }", "UpdateSourceTrigger")]
    [DataRow("public class Outer { public partial class Sample : DependencyObject { [DependencyProperty] public partial int Value { get; set; } } }", "all enclosing types must be partial classes")]
    public void InvalidDeclarationsProduceDiagnostic(string declaration, string expected)
    {
        var (result, _) = GeneratorTestHelper.Run("using System.Windows; using Polite.Wpf; " + declaration, new DependencyPropertyGenerator());
        GeneratorTestHelper.AssertDiagnostic(result, "POLITE003", expected);
    }
}
