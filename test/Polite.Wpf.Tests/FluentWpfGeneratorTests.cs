using Microsoft.CodeAnalysis;
using Polite.Wpf;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class FluentWpfGeneratorTests
{
    private const string SampleSource = """
        using System;
        using System.Windows;
        using System.Windows.Controls;
        using Polite.Wpf;

        public sealed class SampleViewModel
        {
            public double Width { get; set; }
            public string? Text { get; set; }
        }

        public static class Usage
        {
            public static void Configure()
            {
                var button = FluentWpf.Build<Button, SampleViewModel>();
                button.Width(120).Width(viewModel => viewModel.Width).Content("Save").OnClick((sender, args) => { });
                var textBox = FluentWpf.Build<TextBox, SampleViewModel>();
                textBox.Text("Hello").CaretIndex(1);
            }
        }
        """;

    [TestMethod]
    public void GeneratesPropertyBindingAndEventExtensionsForBaseTypes()
    {
        var (result, compilation) = GeneratorTestHelper.Run(SampleSource, new FluentWpfExtensionsGenerator());

        GeneratorTestHelper.AssertNoErrors(result, compilation);

        string generated = result.GeneratedTrees.Single().GetText().ToString();
        StringAssert.Contains(generated, "public static class ButtonExtensions");
        StringAssert.Contains(generated, "public static class ButtonBaseExtensions");
        StringAssert.Contains(generated, "public static class ContentControlExtensions");
        StringAssert.Contains(generated, "public static class FrameworkElementExtensions");
        StringAssert.Contains(generated, "public static class UIElementExtensions");
        StringAssert.Contains(generated, "public static class DependencyObjectExtensions");
        StringAssert.Contains(generated, "Width<TView, TViewModel>");
        StringAssert.Contains(generated, "Width<TView, TViewModel>(this global::Polite.Wpf.VisualBuilder<TView, TViewModel> viewLinked, global::System.Linq.Expressions.Expression<global::System.Func<TViewModel, double>> selector");
        Assert.IsFalse(generated.Contains("WidthBind", StringComparison.Ordinal));
        StringAssert.Contains(generated, "where TView : global::System.Windows.FrameworkElement");
        Assert.IsFalse(generated.Contains("where TViewModel : new()", StringComparison.Ordinal));
        StringAssert.Contains(generated, "global::Polite.Wpf.FluentWpf.GetPropertyName(selector)");
        StringAssert.Contains(generated, "global::System.Windows.FrameworkElement.WidthProperty");
        StringAssert.Contains(generated, "OnClick<TView, TViewModel>");
        StringAssert.Contains(generated, "global::System.Windows.RoutedEventHandler eventHandler");
        StringAssert.Contains(generated, "((TView)((global::Polite.Wpf.IVisualBuilder)viewLinked).View).Width = width;");
        StringAssert.Contains(generated, "((TView)((global::Polite.Wpf.IVisualBuilder)viewLinked).View).SetBinding(global::System.Windows.FrameworkElement.WidthProperty, binding);");
        StringAssert.Contains(generated, "((TView)((global::Polite.Wpf.IVisualBuilder)viewLinked).View).Click += eventHandler;");
    }

    [TestMethod]
    public void DoesNotGenerateBindingExtensionForNonDependencyProperty()
    {
        var (result, compilation) = GeneratorTestHelper.Run(SampleSource, new FluentWpfExtensionsGenerator());

        GeneratorTestHelper.AssertNoErrors(result, compilation);

        string generated = result.GeneratedTrees.Single().GetText().ToString();
        StringAssert.Contains(generated, "CaretIndex<TView, TViewModel>");
        Assert.IsFalse(generated.Contains("CaretIndex<TView, TViewModel>(this global::Polite.Wpf.VisualBuilder<TView, TViewModel> viewLinked, global::System.Linq.Expressions.Expression", StringComparison.Ordinal));
    }

    [TestMethod]
    public void GeneratedExtensionsWorkWithViewModelsWithoutParameterlessConstructor()
    {
        const string source = """
            using System.Windows.Controls;
            using Polite.Wpf;

            public sealed class SampleViewModel
            {
            }

            public sealed class NoDefaultConstructorViewModel
            {
                public NoDefaultConstructorViewModel(int value)
                {
                    Value = value;
                }

                public int Value { get; }
            }

            public static class Usage
            {
                public static void Configure()
                {
                    FluentWpf.Build<Button, SampleViewModel>().Width(120);
                    VisualBuilder<Button, NoDefaultConstructorViewModel> linked = new(new Button(), new(42));
                    linked.Width(120).Width(viewModel => (double)viewModel.Value).OnClick((sender, args) => { });
                }
            }
            """;

        var (result, compilation) = GeneratorTestHelper.Run(source, new FluentWpfExtensionsGenerator());

        GeneratorTestHelper.AssertNoErrors(result, compilation);
        Assert.IsFalse(result.GeneratedTrees.Single().GetText().ToString().Contains("where TViewModel : new()", StringComparison.Ordinal));
    }

    [TestMethod]
    public void GeneratesExtensionsWhenBuildArgumentsAreInferred()
    {
        const string source = """
            using System.Windows.Controls;
            using Polite.Wpf;

            public sealed class SampleViewModel
            {
            }

            public static class Usage
            {
                public static void Configure()
                {
                    var button = new Button();
                    FluentWpf.Build(button, new SampleViewModel()).IsDefault(true);
                }
            }
            """;

        var (result, compilation) = GeneratorTestHelper.Run(source, new FluentWpfExtensionsGenerator());

        GeneratorTestHelper.AssertNoErrors(result, compilation);
        StringAssert.Contains(result.GeneratedTrees.Single().GetText().ToString(), "IsDefault<TView, TViewModel>");
    }

    [TestMethod]
    public void GeneratesExtensionsWhenBuildTargetIsUsed()
    {
        const string source = """
            using System.Windows.Controls;
            using Polite.Wpf;

            public static class Usage
            {
                public static void Configure()
                {
                    var button = new Button();
                    FluentWpf.Build(button).IsDefault(true).OnClick((sender, args) => { });
                }
            }
            """;

        var (result, compilation) = GeneratorTestHelper.Run(source, new FluentWpfExtensionsGenerator());

        GeneratorTestHelper.AssertNoErrors(result, compilation);

        string generated = result.GeneratedTrees.Single().GetText().ToString();
        StringAssert.Contains(generated, "IsDefault<TView, TViewModel>");
        StringAssert.Contains(generated, "OnClick<TView, TViewModel>");
    }

    [TestMethod]
    public void GeneratesExtensionsForSubVisualBuilderBuild()
    {
        const string source = """
            using System.Windows.Controls;
            using Polite.Wpf;

            public sealed class SampleViewModel
            {
            }

            public static class Usage
            {
                public static void Configure()
                {
                    FluentWpf.Build<ContentControl, SampleViewModel>()
                        .Content(child => child.Build<TextBlock>().Text("Hello").Width(120));
                }
            }
            """;

        var (result, compilation) = GeneratorTestHelper.Run(source, new FluentWpfExtensionsGenerator());

        GeneratorTestHelper.AssertNoErrors(result, compilation);

        string generated = result.GeneratedTrees.Single().GetText().ToString();
        StringAssert.Contains(generated, "public static class TextBlockExtensions");
        StringAssert.Contains(generated, "public static class FrameworkElementExtensions");
        StringAssert.Contains(generated, "Text<TView, TViewModel>");
        StringAssert.Contains(generated, "Width<TView, TViewModel>");
    }

    [TestMethod]
    public void GeneratesExtensionsForSubVisualBuilderBuildWithInferredViewType()
    {
        const string source = """
            using System.Windows.Controls;
            using Polite.Wpf;

            public sealed class SampleViewModel
            {
            }

            public static class Usage
            {
                public static void Configure()
                {
                    FluentWpf.Build<ContentControl, SampleViewModel>()
                        .Content(child => child.Build(new TextBlock()).Text("Hello"));
                }
            }
            """;

        var (result, compilation) = GeneratorTestHelper.Run(source, new FluentWpfExtensionsGenerator());

        GeneratorTestHelper.AssertNoErrors(result, compilation);

        string generated = result.GeneratedTrees.Single().GetText().ToString();
        StringAssert.Contains(generated, "public static class TextBlockExtensions");
        StringAssert.Contains(generated, "Text<TView, TViewModel>");
    }

    [TestMethod]
    public void SkipsUnsupportedMembers()
    {
        const string source = """
            using System;
            using System.Windows;
            using Polite.Wpf;

            public sealed class SampleViewModel
            {
            }

            public class CustomControl : FrameworkElement
            {
                public static int StaticProperty { get; set; }
                public int ReadOnlyProperty { get; }
                public int InitOnlyProperty { get; init; }
                public int PrivateSetterProperty { get; private set; }
                public int this[int index] { get => 0; set { } }
                public int WritableProperty { get; set; }
                public event EventHandler? CustomEvent;

                public static void Configure()
                {
                    FluentWpf.Build<CustomControl, SampleViewModel>().WritableProperty(1).OnCustomEvent((sender, args) => { });
                }
            }
            """;

        var (result, compilation) = GeneratorTestHelper.Run(source, new FluentWpfExtensionsGenerator());

        GeneratorTestHelper.AssertNoErrors(result, compilation);

        string generated = result.GeneratedTrees.Single().GetText().ToString();
        StringAssert.Contains(generated, "WritableProperty<TView, TViewModel>");
        StringAssert.Contains(generated, "OnCustomEvent<TView, TViewModel>");
        Assert.IsFalse(generated.Contains("WritableProperty<TView, TViewModel>(this global::Polite.Wpf.VisualBuilder<TView, TViewModel> viewLinked, global::System.Linq.Expressions.Expression", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("StaticProperty", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("ReadOnlyProperty", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("InitOnlyProperty", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("PrivateSetterProperty", StringComparison.Ordinal));
        Assert.IsFalse(generated.Contains("Item<TView, TViewModel>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void SkipsOverriddenPropertiesWithoutAmbiguousExtensionCalls()
    {
        const string source = """
            using System.Windows.Controls;
            using Polite.Wpf;

            public sealed class SampleViewModel
            {
            }

            public static class Usage
            {
                public static void Configure()
                {
                    FluentWpf.Build<Viewbox, SampleViewModel>().Child(new Border()).Stretch(System.Windows.Media.Stretch.Fill);
                }
            }
            """;

        var (result, compilation) = GeneratorTestHelper.Run(source, new FluentWpfExtensionsGenerator());

        GeneratorTestHelper.AssertNoErrors(result, compilation);

        string generated = result.GeneratedTrees.Single().GetText().ToString();
        StringAssert.Contains(generated, "public static class DecoratorExtensions");
        StringAssert.Contains(generated, "public static class ViewboxExtensions");
        StringAssert.Contains(generated, "Stretch<TView, TViewModel>");
        Assert.IsFalse(generated.Contains("VisualBuilder<global::System.Windows.Controls.Viewbox, TViewModel> Child", StringComparison.Ordinal));
    }

    [TestMethod]
    public void HandlesNewHiddenPropertiesWithConcreteReceiver()
    {
        const string source = """
            using System.Windows;
            using Polite.Wpf;

            public sealed class SampleViewModel
            {
            }

            public class BaseControl : FrameworkElement
            {
                public int Value { get; set; }
            }

            public class DerivedControl : BaseControl
            {
                public new string Value { get; set; } = string.Empty;
            }

            public static class Usage
            {
                public static void Configure()
                {
                    FluentWpf.Build<DerivedControl, SampleViewModel>().Value("text");
                }
            }
            """;

        var (result, compilation) = GeneratorTestHelper.Run(source, new FluentWpfExtensionsGenerator());

        GeneratorTestHelper.AssertNoErrors(result, compilation);

        string generated = result.GeneratedTrees.Single().GetText().ToString();
        StringAssert.Contains(generated, "public static global::Polite.Wpf.VisualBuilder<global::DerivedControl, TViewModel> Value<TViewModel>(this global::Polite.Wpf.VisualBuilder<global::DerivedControl, TViewModel> viewLinked, string value)");
        Assert.IsFalse(generated.Contains("where TViewModel : new()", StringComparison.Ordinal));
        StringAssert.Contains(generated, "((global::DerivedControl)((global::Polite.Wpf.IVisualBuilder)viewLinked).View).Value = value;");
    }

    [TestMethod]
    public void GeneratesConcreteReceiverForSealedViewTypes()
    {
        const string source = """
            using System.Windows;
            using Polite.Wpf;

            public sealed class SampleViewModel
            {
            }

            public sealed class SealedControl : FrameworkElement
            {
                public string Caption { get; set; } = string.Empty;
            }

            public static class Usage
            {
                public static void Configure()
                {
                    FluentWpf.Build<SealedControl, SampleViewModel>().Caption("Title");
                }
            }
            """;

        var (result, compilation) = GeneratorTestHelper.Run(source, new FluentWpfExtensionsGenerator());

        GeneratorTestHelper.AssertNoErrors(result, compilation);

        string generated = result.GeneratedTrees.Single().GetText().ToString();
        StringAssert.Contains(generated, "public static global::Polite.Wpf.VisualBuilder<global::SealedControl, TViewModel> Caption<TViewModel>(this global::Polite.Wpf.VisualBuilder<global::SealedControl, TViewModel> viewLinked, string caption)");
        Assert.IsFalse(generated.Contains("where TView : global::SealedControl", StringComparison.Ordinal));
        StringAssert.Contains(generated, "((global::SealedControl)((global::Polite.Wpf.IVisualBuilder)viewLinked).View).Caption = caption;");
    }

    [TestMethod]
    public void DoesNotGenerateWhenFluentWpfIsNotUsed()
    {
        const string source = """
            public sealed class SampleViewModel
            {
            }
            """;

        var (result, _) = GeneratorTestHelper.Run(source, new FluentWpfExtensionsGenerator());

        Assert.AreEqual(0, result.GeneratedTrees.Length);
    }

    [TestMethod]
    public void GeneratedDocumentationCommentsResolve()
    {
        var (result, compilation) = GeneratorTestHelper.RunWithDocumentation([SampleSource], new FluentWpfExtensionsGenerator());
        string[] ids = ["CS1570", "CS1571", "CS1572", "CS1573", "CS1574", "CS1584", "CS1585", "CS1658"];
        var diagnostics = result.Diagnostics.Concat(compilation.GetDiagnostics()).Where(diagnostic => ids.Contains(diagnostic.Id)).ToArray();
        Assert.AreEqual(0, diagnostics.Length, string.Join("\n", diagnostics.Select(diagnostic => diagnostic.ToString())));
    }
}
