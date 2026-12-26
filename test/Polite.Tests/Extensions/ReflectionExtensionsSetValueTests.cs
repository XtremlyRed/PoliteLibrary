using System.Reflection;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for <see cref="ReflectionExtensions.SetValue(object?, string, object?)"/>.
/// </summary>
[TestClass]
public sealed class ReflectionExtensionsSetValueTests
{
    [TestMethod]
    public void SetValue_NullObjectBlankPathOrNullIntermediate_ReturnsFalse()
    {
        ReflectionTestNode node = new() { Name = "root" };

        Assert.IsFalse(ReflectionExtensions.SetValue(null, "Name", "updated"));
        Assert.IsFalse(ReflectionExtensions.SetValue(node, null!, "updated"));
        Assert.IsFalse(ReflectionExtensions.SetValue(node, string.Empty, "updated"));
        Assert.IsFalse(ReflectionExtensions.SetValue(node, "   ", "updated"));
        Assert.IsFalse(ReflectionExtensions.SetValue(node, "Child.Name", "updated"));
        Assert.IsNull(node.Child);
        Assert.AreEqual("root", node.Name);
    }

    [TestMethod]
    public void SetValue_SetsPropertiesFieldsAndPrivateMembersIgnoringCase()
    {
        ReflectionTestNode node = new();

        Assert.IsTrue(ReflectionExtensions.SetValue(node, "Name", "updated"));
        Assert.AreEqual("updated", node.Name);

        Assert.IsTrue(ReflectionExtensions.SetValue(node, "name", "case-insensitive"));
        Assert.AreEqual("case-insensitive", node.Name);

        Assert.IsTrue(ReflectionExtensions.SetValue(node, "Field", "field-value"));
        Assert.AreEqual("field-value", node.Field);

        Assert.IsTrue(ReflectionExtensions.SetValue(node, "Value", 42));
        Assert.AreEqual(42, node.Value);

        Assert.IsTrue(ReflectionExtensions.SetValue(node, "Secret", "changed"));
        Assert.AreEqual("changed", ReflectionExtensions.GetValue(node, "Secret"));

        Assert.IsTrue(ReflectionExtensions.SetValue(node, "hiddenField", 99));
        Assert.AreEqual(99, node.ReadHiddenField());
    }

    [TestMethod]
    public void SetValue_SetsNestedMembersAndCollectionElements()
    {
        ReflectionTestNode child = new()
        {
            Name = "child",
            Numbers = [10, 20],
            Items = [new ReflectionTestNode { Name = "item", Value = 1 }],
        };
        ReflectionTestNode node = new() { Name = "root" };

        Assert.IsTrue(ReflectionExtensions.SetValue(node, "Child", child));
        Assert.AreSame(child, node.Child);

        Assert.IsTrue(ReflectionExtensions.SetValue(node, "Child.Name", "updated-child"));
        Assert.AreEqual("updated-child", child.Name);

        Assert.IsTrue(ReflectionExtensions.SetValue(node, "Child.Numbers.[1]", 99));
        Assert.AreEqual(99, child.Numbers[1]);

        Assert.IsTrue(ReflectionExtensions.SetValue(node, "Child.Items.[0].Name", "updated-item"));
        Assert.IsTrue(ReflectionExtensions.SetValue(node, "Child.Items.[0].Value", 7));
        Assert.IsTrue(ReflectionExtensions.SetValue(node, "Child.Items.[0].Field", "item-field"));
        Assert.AreEqual("updated-item", child.Items[0].Name);
        Assert.AreEqual(7, child.Items[0].Value);
        Assert.AreEqual("item-field", child.Items[0].Field);

        List<string> list = ["a", "b"];
        Assert.IsTrue(ReflectionExtensions.SetValue(list, "[1]", "updated"));
        Assert.AreEqual("updated", list[1]);

        int[] array = [1, 2, 3];
        Assert.IsTrue(ReflectionExtensions.SetValue(array, "[0]", 5));
        Assert.AreEqual(5, array[0]);
    }

    [TestMethod]
    public void SetValue_InvalidTargets_ThrowExpectedExceptions()
    {
        ReflectionTestNode node = new()
        {
            Child = new ReflectionTestNode(),
            Items = [new ReflectionTestNode()],
            Numbers = [1, 2],
        };

        Assert.ThrowsExactly<IndexOutOfRangeException>(() => ReflectionExtensions.SetValue(node.Numbers, "[5]", 1));
        Assert.ThrowsExactly<IndexOutOfRangeException>(() => ReflectionExtensions.SetValue(node.Numbers, "[-1]", 1));

        InvalidOperationException nonListException = Assert.ThrowsExactly<InvalidOperationException>(() => ReflectionExtensions.SetValue(Enumerable.Range(1, 3), "[0]", 9));
        Assert.AreEqual("The data type must be System.Collections.IList", nonListException.Message);

        InvalidOperationException stringException = Assert.ThrowsExactly<InvalidOperationException>(() => ReflectionExtensions.SetValue("abc", "[0]", 'x'));
        Assert.AreEqual("The data type must be System.Collections.IList", stringException.Message);

        InvalidOperationException sequenceException = Assert.ThrowsExactly<InvalidOperationException>(() => ReflectionExtensions.SetValue(node, "Sequence.[0]", 9));
        Assert.AreEqual("The data type must be System.Collections.IList", sequenceException.Message);

        ArgumentException missingFinal = Assert.ThrowsExactly<ArgumentException>(() => ReflectionExtensions.SetValue(node, "Missing", 1));
        StringAssert.Contains(missingFinal.Message, "Property or Field 'Missing' does not exist in object type");

        Assert.ThrowsExactly<ArgumentException>(() => ReflectionExtensions.SetValue(node, "Missing.Name", 1));
        Assert.ThrowsExactly<ArgumentException>(() => ReflectionExtensions.SetValue(node, "Child.Missing", 1));
        Assert.ThrowsExactly<ArgumentException>(() => ReflectionExtensions.SetValue(node, "Child.Numbers[1]", 5));
        Assert.ThrowsExactly<ArgumentException>(() => ReflectionExtensions.SetValue(node, "Items[0]", new ReflectionTestNode()));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => ReflectionExtensions.SetValue(node, "Items.[5].Name", "x"));
    }
}
