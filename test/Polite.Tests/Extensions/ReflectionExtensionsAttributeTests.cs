using System.Reflection;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for attribute metadata helpers in <see cref="ReflectionExtensions"/>.
/// </summary>
[TestClass]
public sealed class ReflectionExtensionsAttributeTests
{
    [TestMethod]
    public void GetEnumAttribute_ReturnsMatchingAttributeOrNull()
    {
        ReflectionEnumMarkerAttribute first = ReflectionExtensions.GetEnumAttribute<ReflectionEnumMarkerAttribute>(ReflectionSampleEnum.First);
        ReflectionEnumMarkerAttribute second = ReflectionExtensions.GetEnumAttribute<ReflectionEnumMarkerAttribute>(ReflectionSampleEnum.Second);
        ReflectionMarkerAttribute marker = ReflectionExtensions.GetEnumAttribute<ReflectionMarkerAttribute>(ReflectionSampleEnum.First);

        Assert.AreEqual("first", first.Label);
        Assert.AreEqual("second", second.Label);
        Assert.AreEqual("enum-first", marker.Label);

        Assert.IsNull(ReflectionExtensions.GetEnumAttribute<ReflectionEnumMarkerAttribute>(ReflectionSampleEnum.Third));
        Assert.IsNull(ReflectionExtensions.GetEnumAttribute<ReflectionOtherAttribute>(ReflectionSampleEnum.First));

        Assert.AreEqual("a", ReflectionExtensions.GetEnumAttribute<ReflectionEnumMarkerAttribute>(ReflectionFlagsEnum.A).Label);
        Assert.AreEqual("b", ReflectionExtensions.GetEnumAttribute<ReflectionEnumMarkerAttribute>(ReflectionFlagsEnum.B).Label);
        Assert.IsNull(ReflectionExtensions.GetEnumAttribute<ReflectionEnumMarkerAttribute>(ReflectionFlagsEnum.None));
        Assert.IsNull(ReflectionExtensions.GetEnumAttribute<ReflectionEnumMarkerAttribute>(ReflectionFlagsEnum.AB));
    }

    [TestMethod]
    public void GetEnumAttribute_InvalidArgumentsOrUndefinedValues_ThrowExpectedExceptions()
    {
        ArgumentNullException nullValue = Assert.ThrowsExactly<ArgumentNullException>(
            () => ReflectionExtensions.GetEnumAttribute<ReflectionEnumMarkerAttribute>(null!));
        Assert.AreEqual("enumValue", nullValue.ParamName);

        Assert.ThrowsExactly<KeyNotFoundException>(
            () => ReflectionExtensions.GetEnumAttribute<ReflectionEnumMarkerAttribute>((ReflectionSampleEnum)99));
        Assert.ThrowsExactly<KeyNotFoundException>(
            () => ReflectionExtensions.GetEnumAttribute<ReflectionEnumMarkerAttribute>((ReflectionFlagsEnum)8));
    }

    [TestMethod]
    public void GetEnumAttributes_ReturnsAllMembersIncludingNullAttributes()
    {
        IDictionary<ReflectionSampleEnum, ReflectionEnumMarkerAttribute> attributes =
            ReflectionExtensions.GetEnumAttributes<ReflectionSampleEnum, ReflectionEnumMarkerAttribute>();

        Assert.AreEqual(3, attributes.Count);
        Assert.AreEqual("first", attributes[ReflectionSampleEnum.First].Label);
        Assert.AreEqual("second", attributes[ReflectionSampleEnum.Second].Label);
        Assert.IsNull(attributes[ReflectionSampleEnum.Third]);

        IDictionary<ReflectionFlagsEnum, ReflectionEnumMarkerAttribute> flagAttributes =
            ReflectionExtensions.GetEnumAttributes<ReflectionFlagsEnum, ReflectionEnumMarkerAttribute>();

        Assert.AreEqual(4, flagAttributes.Count);
        Assert.IsNull(flagAttributes[ReflectionFlagsEnum.None]);
        Assert.AreEqual("a", flagAttributes[ReflectionFlagsEnum.A].Label);
        Assert.AreEqual("b", flagAttributes[ReflectionFlagsEnum.B].Label);
        Assert.IsNull(flagAttributes[ReflectionFlagsEnum.AB]);
    }

    [TestMethod]
    public void GetEnumAttributes_WithSelector_ProjectsEachAttribute()
    {
        IDictionary<ReflectionSampleEnum, string> labels =
            ReflectionExtensions.GetEnumAttributes<ReflectionSampleEnum, ReflectionEnumMarkerAttribute, string>(
                attribute => attribute?.Label ?? "none");

        Assert.AreEqual(3, labels.Count);
        Assert.AreEqual("first", labels[ReflectionSampleEnum.First]);
        Assert.AreEqual("second", labels[ReflectionSampleEnum.Second]);
        Assert.AreEqual("none", labels[ReflectionSampleEnum.Third]);

        IDictionary<ReflectionFlagsEnum, bool> marked =
            ReflectionExtensions.GetEnumAttributes<ReflectionFlagsEnum, ReflectionEnumMarkerAttribute, bool>(
                attribute => attribute is not null);

        Assert.AreEqual(4, marked.Count);
        Assert.IsFalse(marked[ReflectionFlagsEnum.None]);
        Assert.IsTrue(marked[ReflectionFlagsEnum.A]);
        Assert.IsTrue(marked[ReflectionFlagsEnum.B]);
        Assert.IsFalse(marked[ReflectionFlagsEnum.AB]);

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => ReflectionExtensions.GetEnumAttributes<ReflectionSampleEnum, ReflectionEnumMarkerAttribute, string>(null!));
        Assert.AreEqual("selector", exception.ParamName);
    }

    [TestMethod]
    public void GetPropertyAttributes_MapsPropertiesAndOptionallyRemovesNulls()
    {
        IDictionary<PropertyInfo, ReflectionMarkerAttribute> all =
            ReflectionExtensions.GetPropertyAttributes<ReflectionAttributeTarget, ReflectionMarkerAttribute>();

        Assert.AreEqual(2, all.Count);
        PropertyInfo nameProperty = all.Keys.Single(property => property.Name == nameof(ReflectionAttributeTarget.Name));
        PropertyInfo countProperty = all.Keys.Single(property => property.Name == nameof(ReflectionAttributeTarget.Count));

        Assert.AreEqual("name", all[nameProperty].Label);
        Assert.IsNull(all[countProperty]);

        IDictionary<PropertyInfo, ReflectionMarkerAttribute> markedOnly =
            ReflectionExtensions.GetPropertyAttributes<ReflectionAttributeTarget, ReflectionMarkerAttribute>(removeNull: true);

        Assert.AreEqual(1, markedOnly.Count);
        Assert.IsTrue(markedOnly.ContainsKey(nameProperty));
        Assert.AreEqual("name", markedOnly[nameProperty].Label);

        IDictionary<PropertyInfo, ReflectionOtherAttribute> unrelated =
            ReflectionExtensions.GetPropertyAttributes<ReflectionAttributeTarget, ReflectionOtherAttribute>();

        Assert.AreEqual(2, unrelated.Count);
        Assert.IsNull(unrelated[unrelated.Keys.Single(property => property.Name == nameof(ReflectionAttributeTarget.Name))]);
        Assert.IsNull(unrelated[unrelated.Keys.Single(property => property.Name == nameof(ReflectionAttributeTarget.Count))]);

        Assert.AreEqual(0, ReflectionExtensions.GetPropertyAttributes<ReflectionAttributeTarget, ReflectionOtherAttribute>(removeNull: true).Count);
    }

    [TestMethod]
    public void GetFieldAttributes_MapsPublicInstanceFieldsIncludingNullAttributes()
    {
        IDictionary<FieldInfo, ReflectionMarkerAttribute> fields =
            ReflectionExtensions.GetFieldAttributes<ReflectionAttributeTarget, ReflectionMarkerAttribute>();

        Assert.AreEqual(2, fields.Count);
        FieldInfo markedField = fields.Keys.Single(field => field.Name == nameof(ReflectionAttributeTarget.Field));
        FieldInfo unmarkedField = fields.Keys.Single(field => field.Name == nameof(ReflectionAttributeTarget.UnmarkedField));

        Assert.AreEqual("field", fields[markedField].Label);
        Assert.IsNull(fields[unmarkedField]);

        IDictionary<FieldInfo, ReflectionOtherAttribute> unrelated =
            ReflectionExtensions.GetFieldAttributes<ReflectionAttributeTarget, ReflectionOtherAttribute>();

        Assert.AreEqual(2, unrelated.Count);
        Assert.IsNull(unrelated[unrelated.Keys.Single(field => field.Name == nameof(ReflectionAttributeTarget.Field))]);
        Assert.IsNull(unrelated[unrelated.Keys.Single(field => field.Name == nameof(ReflectionAttributeTarget.UnmarkedField))]);
    }
}
