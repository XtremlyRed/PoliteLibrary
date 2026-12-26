using Polite.Wpf;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class RoutedEventGeneratorTests
{
    [TestMethod]
    [DataRow("UIElement", "Tunnel", 0)]
    [DataRow("ContentElement", "Bubble", 1)]
    [DataRow("UIElement3D", "Direct", 2)]
    public void ValidEventGeneratesCompilableRegistrationAndAccessors(string baseType, string routing, int value)
    {
        var source = $$"""
            using System.Windows;
            using Polite.Wpf;
            namespace Example;
            public partial class Outer<T> where T : class
            {
                public partial class Sample : {{baseType}}
                {
                    [RoutedEvent(RoutingStrategy.{{routing}})] public partial event RoutedEventHandler? Clicked;
                }
            }
            """;
        var (result, compilation) = GeneratorTestHelper.Run(source, new RoutedEventGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        var generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "RegisterRoutedEvent(\"Clicked\", (global::System.Windows.RoutingStrategy)" + value);
        StringAssert.Contains(generated, "add => AddHandler(@ClickedEvent, value)");
        StringAssert.Contains(generated, "remove => RemoveHandler(@ClickedEvent, value)");
        StringAssert.Contains(generated, "partial class Outer<T>");
        StringAssert.Contains(generated, "/// Identifies the Clicked routed event.");
        StringAssert.Contains(generated, "/// Occurs when the Clicked routed event is raised on this element.");
    }

    [TestMethod]
    public void EventsAreGroupedByExactTypeAcrossPartialFiles()
    {
        const string first = """
            using System.Windows;
            using Polite.Wpf;
            namespace A
            {
                public partial class Sample : UIElement
                {
                    [RoutedEvent] public partial event RoutedEventHandler? First;
                    public partial class Nested : UIElement { [RoutedEvent] public partial event RoutedEventHandler? Inner; }
                }
                public partial class Sample<T> : UIElement { [RoutedEvent] public partial event RoutedEventHandler? Generic; }
            }
            namespace B { public partial class Sample : UIElement { [RoutedEvent] public partial event RoutedEventHandler? Other; } }
            """;
        const string second = """
            using System.Windows;
            using Polite.Wpf;
            namespace A { public partial class Sample { [RoutedEvent] public partial event RoutedEventHandler? Second; } }
            """;
        var (result, compilation) = GeneratorTestHelper.RunSources([first, second], new RoutedEventGenerator());
        GeneratorTestHelper.AssertNoErrors(result, compilation);
        Assert.AreEqual(4, result.GeneratedTrees.Length);
        var files = result.GeneratedTrees.Select(tree => tree.ToString()).ToArray();
        var combined = files.Single(text => text.Contains("@FirstEvent"));
        StringAssert.Contains(combined, "@SecondEvent");
        Assert.IsFalse(combined.Contains("@InnerEvent"));
        Assert.IsFalse(combined.Contains("@GenericEvent"));
        Assert.IsFalse(combined.Contains("@OtherEvent"));
        Assert.AreEqual(1, files.Count(text => text.Contains("@InnerEvent")));
        Assert.AreEqual(1, files.Count(text => text.Contains("@GenericEvent")));
        Assert.AreEqual(1, files.Count(text => text.Contains("@OtherEvent")));
    }

    [TestMethod]
    public void InvalidEventDoesNotSuppressValidEventInSameType()
    {
        const string source = """
            using System.Windows;
            using Polite.Wpf;
            public partial class Sample : UIElement
            {
                [RoutedEvent] public partial event RoutedEventHandler? Valid;
                [RoutedEvent] public static partial event RoutedEventHandler? Invalid;
            }
            """;
        var (result, _) = GeneratorTestHelper.Run(source, new RoutedEventGenerator());
        Assert.AreEqual(1, result.Diagnostics.Count(diagnostic => diagnostic.Id == "POLITE001"));
        var generated = result.GeneratedTrees.Single().ToString();
        StringAssert.Contains(generated, "@ValidEvent");
        Assert.IsFalse(generated.Contains("@InvalidEvent"));
    }

    [TestMethod]
    [DataRow("public partial class Sample { [RoutedEvent] public partial event RoutedEventHandler? Clicked; }", "must derive from UIElement")]
    [DataRow("public partial class Sample : UIElement { [RoutedEvent] public event RoutedEventHandler? Clicked; }", "partial event")]
    [DataRow("public partial class Sample : UIElement { [RoutedEvent] public static partial event RoutedEventHandler? Clicked; }", "non-static")]
    [DataRow("public partial class Sample : UIElement { public static object ClickedEvent; [RoutedEvent] public partial event RoutedEventHandler? Clicked; }", "identifier already exists")]
    [DataRow("public partial class Sample : UIElement { [RoutedEvent((RoutingStrategy)99)] public partial event RoutedEventHandler? Clicked; }", "RoutingStrategy must be")]
    [DataRow("public class Outer { public partial class Sample : UIElement { [RoutedEvent] public partial event RoutedEventHandler? Clicked; } }", "all enclosing types must be partial classes")]
    public void InvalidDeclarationsProduceDiagnostic(string declaration, string expected)
    {
        var (result, _) = GeneratorTestHelper.Run("using System.Windows; using Polite.Wpf; " + declaration, new RoutedEventGenerator());
        GeneratorTestHelper.AssertDiagnostic(result, "POLITE001", expected);
    }
}
