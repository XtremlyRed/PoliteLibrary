using System.Linq.Expressions;
using System.Reflection;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for property value and property-name helpers in <see cref="ReflectionExtensions"/>.
/// </summary>
[TestClass]
public sealed class ReflectionExtensionsPropertyTests
{
    [TestMethod]
    public void GetPropertyValue_ReturnsMatchingValueOrDefault()
    {
        ReflectionPropertyTarget target = new() { Count = 5 };

        Assert.AreEqual("initial", ReflectionExtensions.GetPropertyValue<string>(target, "Name"));
        Assert.AreEqual(5, ReflectionExtensions.GetPropertyValue<int>(target, "Count"));
        Assert.AreEqual("private", ReflectionExtensions.GetPropertyValue<string>(target, "PrivateName"));

        Assert.IsNull(ReflectionExtensions.GetPropertyValue<string>(target, "name"));
        Assert.IsNull(ReflectionExtensions.GetPropertyValue<string>(target, "Missing"));
        Assert.AreEqual(0, ReflectionExtensions.GetPropertyValue<int>(target, "Missing"));
        Assert.IsNull(ReflectionExtensions.GetPropertyValue<string>(target, "Count"));
        Assert.AreEqual(0, ReflectionExtensions.GetPropertyValue<int>(target, "Name"));
        Assert.IsNull(ReflectionExtensions.GetPropertyValue<string>(null!, "Name"));
    }

    [TestMethod]
    public void SetPropertyValue_ByName_AssignsExistingPropertiesOnly()
    {
        ReflectionPropertyTarget target = new() { Count = 1 };

        ReflectionExtensions.SetPropertyValue(target, "Name", "updated");
        Assert.AreEqual("updated", target.Name);

        ReflectionExtensions.SetPropertyValue(target, "Count", 42);
        Assert.AreEqual(42, target.Count);

        ReflectionExtensions.SetPropertyValue(target, "PrivateName", "changed");
        Assert.AreEqual("changed", target.ReadPrivateName());

        ReflectionExtensions.SetPropertyValue(target, "name", "ignored");
        ReflectionExtensions.SetPropertyValue(target, "Missing", "ignored");
        ReflectionExtensions.SetPropertyValue(target, "Field", "ignored");
        ReflectionExtensions.SetPropertyValue(null!, "Name", "ignored");

        Assert.AreEqual("updated", target.Name);
        Assert.AreEqual("field", target.Field);
    }

    [TestMethod]
    public void SetPropertyValue_ByExpression_AssignsSelectedPropertyAndIgnoresInvalidSelectors()
    {
        ReflectionPropertyTarget target = new();

        ReflectionExtensions.SetPropertyValue(target, x => x.Name, "expression");
        Assert.AreEqual("expression", target.Name);

        ReflectionExtensions.SetPropertyValue(target, x => x.Count, 9);
        Assert.AreEqual(9, target.Count);

        ReflectionExtensions.SetPropertyValue(target, x => x.Field, "field-ignored");
        Assert.AreEqual("field", target.Field);

        ReflectionExtensions.SetPropertyValue<ReflectionPropertyTarget, string>(null!, x => x.Name, "ignored");
        ReflectionExtensions.SetPropertyValue(target, (Expression<Func<ReflectionPropertyTarget, string>>)null!, "ignored");

        Assert.AreEqual("expression", target.Name);
    }

    [TestMethod]
    public void GetPropertyName_ExtractsMemberNamesAndHandlesUnsupportedExpressions()
    {
        Assert.AreEqual("Name", ReflectionExtensions.GetPropertyName<ReflectionPropertyTarget, string>(x => x.Name));
        Assert.AreEqual("Field", ReflectionExtensions.GetPropertyName<ReflectionPropertyTarget, string>(x => x.Field));
        Assert.AreEqual("Name", ReflectionExtensions.GetPropertyName<ReflectionPropertyTarget, object>(x => x.Name));
        Assert.AreEqual("Length", ReflectionExtensions.GetPropertyName<ReflectionPropertyTarget, int>(x => x.Name.Length));

        Assert.AreEqual(string.Empty, ReflectionExtensions.GetPropertyName<ReflectionPropertyTarget, int>(x => x.Count + 1));
        Assert.AreEqual(string.Empty, ReflectionExtensions.GetPropertyName<ReflectionPropertyTarget, string>(x => "constant"));
        Assert.AreEqual(string.Empty, ReflectionExtensions.GetPropertyName<ReflectionPropertyTarget, string>(x => x.Name.ToString()));

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => ReflectionExtensions.GetPropertyName<ReflectionPropertyTarget, string>(null!));
        Assert.AreEqual("propertySelector", exception.ParamName);
    }
}
