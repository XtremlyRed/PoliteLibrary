using System.Reflection;
using System.Text;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for type naming, assembly resource lookup, and assignability helpers in <see cref="ReflectionExtensions"/>.
/// </summary>
[TestClass]
public sealed class ReflectionExtensionsTypeAndResourceTests
{
    [TestMethod]
    public void GetExplicitName_ReturnsExpandedGenericTypeNames()
    {
        Assert.AreEqual("Int32", typeof(int).GetExplicitName());
        Assert.AreEqual("String", typeof(string).GetExplicitName());
        Assert.AreEqual("ReflectionTestNode", typeof(ReflectionTestNode).GetExplicitName());
        Assert.AreEqual("Int32[]", typeof(int[]).GetExplicitName());
        Assert.AreEqual("Nullable<Int32>", typeof(int?).GetExplicitName());
        Assert.AreEqual("List<Int32>", typeof(List<int>).GetExplicitName());
        Assert.AreEqual("Dictionary<String,List<Int32>>", typeof(Dictionary<string, List<int>>).GetExplicitName());
        Assert.AreEqual("Dictionary<String,Dictionary<Int32,List<Double>>>", typeof(Dictionary<string, Dictionary<int, List<double>>>).GetExplicitName());
    }

    [TestMethod]
    public void GetAssemblyResource_FindsSingleResourceAndResetsStreamPosition()
    {
        Assembly assembly = typeof(ReflectionExtensionsTypeAndResourceTests).Assembly;

        using Stream? stream = ReflectionExtensions.GetAssemblyResource(assembly, "SampleResource");

        Assert.IsNotNull(stream);
        Assert.IsTrue(stream.CanRead);
        Assert.IsTrue(stream.CanSeek);
        Assert.AreEqual(0L, stream.Position);

        using StreamReader reader = new(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        Assert.AreEqual("Polite test resource content.", reader.ReadToEnd().Trim());
    }

    [TestMethod]
    public void GetAssemblyResource_RespectsComparisonAndReturnsNullWhenNotFound()
    {
        Assembly assembly = typeof(ReflectionExtensionsTypeAndResourceTests).Assembly;

        using Stream? insensitive = ReflectionExtensions.GetAssemblyResource(assembly, "sampleresource");
        Assert.IsNotNull(insensitive);

        Assert.IsNull(ReflectionExtensions.GetAssemblyResource(assembly, "sampleresource", StringComparison.Ordinal));
        Assert.IsNull(ReflectionExtensions.GetAssemblyResource(assembly, "DoesNotExist"));
        Assert.IsNull(ReflectionExtensions.GetAssemblyResource(assembly, "Polite.Tests.Resources"));

        using Stream? another = ReflectionExtensions.GetAssemblyResource(assembly, "AnotherResource");
        Assert.IsNotNull(another);
        using StreamReader reader = new(another, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        Assert.AreEqual("Another test resource.", reader.ReadToEnd().Trim());
    }

    [TestMethod]
    public void GetAssemblyResource_MultipleMatches_ThrowsInvalidOperationException()
    {
        Assembly assembly = typeof(ReflectionExtensionsTypeAndResourceTests).Assembly;

        Assert.ThrowsExactly<InvalidOperationException>(() => ReflectionExtensions.GetAssemblyResource(assembly, "Resources"));
    }

    [TestMethod]
    public void IsAssignableFrom_ChecksExactAndAssignableTypes()
    {
        object text = "abc";
        object derived = new ReflectionInvocationDerived();
        object baseObject = new ReflectionInvocationBase();

        Assert.IsTrue(text.IsAssignableFrom(typeof(string)));
        Assert.IsTrue(text.IsAssignableFrom(typeof(object)));
        Assert.IsTrue(text.IsAssignableFrom(typeof(IEnumerable<char>)));
        Assert.IsFalse(text.IsAssignableFrom(typeof(int)));

        Assert.IsTrue(derived.IsAssignableFrom(typeof(ReflectionInvocationBase)));
        Assert.IsTrue(derived.IsAssignableFrom(typeof(ReflectionInvocationDerived)));
        Assert.IsFalse(baseObject.IsAssignableFrom(typeof(ReflectionInvocationDerived)));
    }

    [TestMethod]
    public void IsAssignableFrom_NullTargetOrType_ThrowsArgumentNullException()
    {
        ArgumentNullException nullTarget = Assert.ThrowsExactly<ArgumentNullException>(() => ReflectionExtensions.IsAssignableFrom<string>(null!, typeof(string)));
        Assert.AreEqual("target", nullTarget.ParamName);

        ArgumentNullException nullType = Assert.ThrowsExactly<ArgumentNullException>(() => "abc".IsAssignableFrom(null!));
        Assert.AreEqual("type", nullType.ParamName);
    }
}
