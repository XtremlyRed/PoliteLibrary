using System.Reflection;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for <see cref="ReflectionExtensions.GetValue(object?, string)"/>.
/// </summary>
[TestClass]
public sealed class ReflectionExtensionsGetValueTests
{
    [TestMethod]
    public void GetValue_NullObjectOrBlankPath_ReturnsRootObject()
    {
        ReflectionTestNode node = new() { Name = "root" };

        Assert.IsNull(ReflectionExtensions.GetValue(null, "Name"));
        Assert.AreSame(node, ReflectionExtensions.GetValue(node, null!));
        Assert.AreSame(node, ReflectionExtensions.GetValue(node, string.Empty));
        Assert.AreSame(node, ReflectionExtensions.GetValue(node, "   "));
    }

    [TestMethod]
    public void GetValue_ReadsPropertiesFieldsAndPrivateMembersIgnoringCase()
    {
        ReflectionTestNode node = new() { Name = "node", Value = 12, Field = "field" };

        Assert.AreEqual("node", ReflectionExtensions.GetValue(node, "Name"));
        Assert.AreEqual("node", ReflectionExtensions.GetValue(node, "name"));
        Assert.AreEqual("node", ReflectionExtensions.GetValue(node, "NAME"));
        Assert.AreEqual(12, ReflectionExtensions.GetValue(node, "Value"));
        Assert.AreEqual("field", ReflectionExtensions.GetValue(node, "Field"));
        Assert.AreEqual("hidden", ReflectionExtensions.GetValue(node, "Secret"));
        Assert.AreEqual("hidden", ReflectionExtensions.GetValue(node, "sEcReT"));
        Assert.AreEqual(7, ReflectionExtensions.GetValue(node, "hiddenField"));
    }

    [TestMethod]
    public void GetValue_ReadsNestedMembersAndCollectionElements()
    {
        ReflectionTestNode node = new()
        {
            Name = "root",
            Numbers = [10, 20, 30],
            Items =
            [
                new ReflectionTestNode { Name = "first", Value = 1 },
                new ReflectionTestNode { Name = "second", Value = 2, Child = new ReflectionTestNode { Name = "nested" } },
            ],
            Child = new ReflectionTestNode { Name = "child" },
        };

        Assert.AreEqual("child", ReflectionExtensions.GetValue(node, "Child.Name"));
        Assert.AreEqual("first", ReflectionExtensions.GetValue(node, "Items.[0].Name"));
        Assert.AreEqual(2, ReflectionExtensions.GetValue(node, "Items.[1].Value"));
        Assert.AreEqual("nested", ReflectionExtensions.GetValue(node, "Items.[1].Child.Name"));
        Assert.AreEqual(20, ReflectionExtensions.GetValue(node, "Numbers.[1]"));

        List<ReflectionTestNode> nodes = [node];
        Assert.AreEqual("root", ReflectionExtensions.GetValue(nodes, "[0].Name"));
        Assert.AreEqual(2, ReflectionExtensions.GetValue(new[] { 1, 2, 3 }, "[1]"));
        Assert.AreEqual('b', ReflectionExtensions.GetValue("abc", "[1]"));
        Assert.AreEqual(2, ReflectionExtensions.GetValue(Enumerable.Range(1, 3), "[1]"));
        Assert.IsNull(ReflectionExtensions.GetValue(Enumerable.Range(1, 3), "[10]"));
    }

    [TestMethod]
    public void GetValue_IntermediateNull_ReturnsNull()
    {
        ReflectionTestNode node = new() { Name = "root" };

        Assert.IsNull(ReflectionExtensions.GetValue(node, "Child"));
        Assert.IsNull(ReflectionExtensions.GetValue(node, "Child.Name"));
        Assert.IsNull(ReflectionExtensions.GetValue(node, "Child.Items.[0].Name"));
    }

    [TestMethod]
    public void GetValue_InvalidPaths_ThrowExpectedExceptions()
    {
        ReflectionTestNode node = new() { Name = "root", Numbers = [1, 2] };

        ArgumentException missingMember = Assert.ThrowsExactly<ArgumentException>(() => ReflectionExtensions.GetValue(node, "Missing"));
        StringAssert.Contains(missingMember.Message, "Property or Field 'Missing' does not exist in object type");

        Assert.ThrowsExactly<ArgumentException>(() => ReflectionExtensions.GetValue(node, "Numbers[1]"));
        Assert.ThrowsExactly<ArgumentException>(() => ReflectionExtensions.GetValue(node, "Missing.Name"));

        IndexOutOfRangeException negativeIndex = Assert.ThrowsExactly<IndexOutOfRangeException>(() => ReflectionExtensions.GetValue(node.Numbers, "[-1]"));
        Assert.AreEqual("invalid index", negativeIndex.Message);

        IndexOutOfRangeException malformedIndex = Assert.ThrowsExactly<IndexOutOfRangeException>(() => ReflectionExtensions.GetValue(node.Numbers, "[abc]"));
        Assert.AreEqual("invalid index", malformedIndex.Message);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => ReflectionExtensions.GetValue(node.Numbers, "[5]"));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => ReflectionExtensions.GetValue(node, "Numbers.[5]"));
    }
}
