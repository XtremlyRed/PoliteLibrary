using System.Reflection;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for <see cref="ReflectionExtensions.GetMemberValue(object, string, bool)"/> and
/// <see cref="ReflectionExtensions.SetMemberValue(object, string, object, bool)"/>.
/// </summary>
[TestClass]
public sealed class ReflectionExtensionsMemberTests
{
    [TestMethod]
    public void GetMemberValue_ReadsMembersAndIndexedCollections()
    {
        ReflectionTestNode node = new()
        {
            Name = "root",
            Value = 10,
            Field = "field",
            Numbers = [1, 2, 3],
            Items =
            [
                new ReflectionTestNode { Name = "first", Value = 100, Numbers = [7, 8] },
                new ReflectionTestNode { Name = "second", Value = 200, Child = new ReflectionTestNode { Name = "nested" } },
            ],
        };

        Assert.AreEqual("root", ReflectionExtensions.GetMemberValue(node, "Name"));
        Assert.AreEqual("root", ReflectionExtensions.GetMemberValue(node, "name", ignoreCase: true));
        Assert.AreEqual(10, ReflectionExtensions.GetMemberValue(node, "Value"));
        Assert.AreEqual("field", ReflectionExtensions.GetMemberValue(node, "Field"));
        Assert.AreEqual("hidden", ReflectionExtensions.GetMemberValue(node, "Secret"));
        Assert.AreEqual(7, ReflectionExtensions.GetMemberValue(node, "hiddenField"));

        Assert.AreEqual("first", ReflectionExtensions.GetMemberValue(node, "Items[0].Name"));
        Assert.AreEqual(100, ReflectionExtensions.GetMemberValue(node, "Items[0].Value"));
        Assert.AreEqual(8, ReflectionExtensions.GetMemberValue(node, "Items[0].Numbers[1]"));
        Assert.AreEqual("nested", ReflectionExtensions.GetMemberValue(node, "Items[1].Child.Name"));
        Assert.AreEqual(2, ReflectionExtensions.GetMemberValue(node, "Numbers[1]"));
    }

    [TestMethod]
    public void GetMemberValue_InvalidArgumentsAndPaths_ThrowExpectedExceptions()
    {
        ReflectionTestNode node = new() { Name = "root", Items = [new ReflectionTestNode()] };

        ArgumentNullException nullSource = Assert.ThrowsExactly<ArgumentNullException>(() => ReflectionExtensions.GetMemberValue(null!, "Name"));
        Assert.AreEqual("source", nullSource.ParamName);

        ArgumentException emptyPath = Assert.ThrowsExactly<ArgumentException>(() => ReflectionExtensions.GetMemberValue(node, "   "));
        Assert.AreEqual("memberPath", emptyPath.ParamName);
        StringAssert.Contains(emptyPath.Message, "Member path cannot be null or empty.");

        ArgumentException nullPath = Assert.ThrowsExactly<ArgumentException>(() => ReflectionExtensions.GetMemberValue(node, null!));
        Assert.AreEqual("memberPath", nullPath.ParamName);

        InvalidOperationException missingCase = Assert.ThrowsExactly<InvalidOperationException>(() => ReflectionExtensions.GetMemberValue(node, "name"));
        Assert.AreEqual("member variable:name not found", missingCase.Message);

        InvalidOperationException missing = Assert.ThrowsExactly<InvalidOperationException>(() => ReflectionExtensions.GetMemberValue(node, "Missing"));
        Assert.AreEqual("member variable:Missing not found", missing.Message);

        Assert.ThrowsExactly<InvalidOperationException>(() => ReflectionExtensions.GetMemberValue(node, "Items[0].Missing"));

        IndexOutOfRangeException outOfRange = Assert.ThrowsExactly<IndexOutOfRangeException>(() => ReflectionExtensions.GetMemberValue(node, "Items[5].Name"));
        Assert.AreEqual("5: out of range", outOfRange.Message);

        IndexOutOfRangeException negative = Assert.ThrowsExactly<IndexOutOfRangeException>(() => ReflectionExtensions.GetMemberValue(node, "Items[-1]"));
        Assert.AreEqual("-1: out of range", negative.Message);

        Assert.ThrowsExactly<FormatException>(() => ReflectionExtensions.GetMemberValue(node, "Items[abc].Name"));
    }

    [TestMethod]
    public void SetMemberValue_UpdatesMembersAndCollectionElements()
    {
        ReflectionTestNode node = new()
        {
            Name = "root",
            Field = "field",
            Child = new ReflectionTestNode { Name = "child" },
            Numbers = [1, 2, 3],
            Items = [new ReflectionTestNode { Name = "first", Value = 1 }],
        };

        ReflectionExtensions.SetMemberValue(node, "Name", "updated");
        Assert.AreEqual("updated", node.Name);

        ReflectionExtensions.SetMemberValue(node, "name", "case-insensitive", ignoreCase: true);
        Assert.AreEqual("case-insensitive", node.Name);

        ReflectionExtensions.SetMemberValue(node, "Field", "updated-field");
        Assert.AreEqual("updated-field", node.Field);

        ReflectionExtensions.SetMemberValue(node, "Secret", "changed");
        Assert.AreEqual("changed", ReflectionExtensions.GetMemberValue(node, "Secret"));

        ReflectionExtensions.SetMemberValue(node, "hiddenField", 42);
        Assert.AreEqual(42, node.ReadHiddenField());

        ReflectionExtensions.SetMemberValue(node, "Child.Name", "updated-child");
        Assert.AreEqual("updated-child", node.Child.Name);

        ReflectionExtensions.SetMemberValue(node, "Items[0].Name", "updated-item");
        Assert.AreEqual("updated-item", node.Items[0].Name);

        ReflectionExtensions.SetMemberValue(node, "Items[0].Numbers", new List<int> { 9 });
        Assert.AreEqual(9, node.Items[0].Numbers[0]);

        ReflectionExtensions.SetMemberValue(node, "Numbers[1]", 20);
        Assert.AreEqual(20, node.Numbers[1]);
    }

    [TestMethod]
    public void SetMemberValue_InvalidArgumentsAndTargets_ThrowExpectedExceptions()
    {
        ReflectionTestNode node = new()
        {
            Child = new ReflectionTestNode(),
            Numbers = [1, 2],
            Items = [new ReflectionTestNode { Name = "item" }],
        };

        ArgumentNullException nullSource = Assert.ThrowsExactly<ArgumentNullException>(() => ReflectionExtensions.SetMemberValue(null!, "Name", "x"));
        Assert.AreEqual("source", nullSource.ParamName);

        ArgumentException emptyPath = Assert.ThrowsExactly<ArgumentException>(() => ReflectionExtensions.SetMemberValue(node, "  ", "x"));
        Assert.AreEqual("memberPath", emptyPath.ParamName);

        ArgumentException nullPath = Assert.ThrowsExactly<ArgumentException>(() => ReflectionExtensions.SetMemberValue(node, null!, "x"));
        Assert.AreEqual("memberPath", nullPath.ParamName);

        InvalidOperationException missingCase = Assert.ThrowsExactly<InvalidOperationException>(() => ReflectionExtensions.SetMemberValue(node, "name", "x"));
        Assert.AreEqual("Member variable 'name' not found.", missingCase.Message);

        InvalidOperationException missingFinal = Assert.ThrowsExactly<InvalidOperationException>(() => ReflectionExtensions.SetMemberValue(node, "Missing", 1));
        Assert.AreEqual("Member variable 'Missing' not found.", missingFinal.Message);

        InvalidOperationException missingIntermediate = Assert.ThrowsExactly<InvalidOperationException>(() => ReflectionExtensions.SetMemberValue(node, "Missing.Name", 1));
        Assert.AreEqual("member variable:Missing not found", missingIntermediate.Message);

        InvalidOperationException nonList = Assert.ThrowsExactly<InvalidOperationException>(() => ReflectionExtensions.SetMemberValue(node, "Sequence[0]", 9));
        Assert.AreEqual("object type must be System.Collections.IList", nonList.Message);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => ReflectionExtensions.SetMemberValue(node, "Numbers[5]", 1));
        Assert.ThrowsExactly<IndexOutOfRangeException>(() => ReflectionExtensions.SetMemberValue(node, "Items[5].Name", "x"));
        Assert.ThrowsExactly<FormatException>(() => ReflectionExtensions.SetMemberValue(node, "Numbers[abc]", 1));
    }
}
