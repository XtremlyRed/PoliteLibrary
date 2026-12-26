namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for numeric type and numeric collection detection helpers in <see cref="MathExtensions"/>.
/// </summary>
[TestClass]
public sealed class MathExtensionsNumberTypeTests
{
    [TestMethod]
    public void IsNumberType_SupportedTypes_ReturnTrue()
    {
        Type[] numericTypes =
        [
            typeof(sbyte), typeof(byte), typeof(short), typeof(ushort), typeof(int), typeof(uint),
            typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal),
        ];

        foreach (Type type in numericTypes)
        {
            Assert.IsTrue(type.IsNumberType(), $"Expected '{type}' to be recognized as a numeric type.");
        }
    }

    [TestMethod]
    public void IsNumberType_UnsupportedTypes_ReturnFalse()
    {
        Type[] nonNumericTypes =
        [
            typeof(string), typeof(bool), typeof(char), typeof(object), typeof(DateTime), typeof(Enum),
            typeof(int?), typeof(decimal?), typeof(List<int>), typeof(ICollection<int>), typeof(int[]), typeof(nint),
        ];

        foreach (Type type in nonNumericTypes)
        {
            Assert.IsFalse(type.IsNumberType(), $"Expected '{type}' not to be recognized as a numeric type.");
        }
    }

    [TestMethod]
    public void IsNumberCollection_SupportedNumericCollections_ReturnTrue()
    {
        Assert.IsTrue(new List<sbyte>().IsNumberCollection());
        Assert.IsTrue(new List<byte>().IsNumberCollection());
        Assert.IsTrue(new List<short>().IsNumberCollection());
        Assert.IsTrue(new List<ushort>().IsNumberCollection());
        Assert.IsTrue(new List<int>().IsNumberCollection());
        Assert.IsTrue(new List<uint>().IsNumberCollection());
        Assert.IsTrue(new List<long>().IsNumberCollection());
        Assert.IsTrue(new List<ulong>().IsNumberCollection());
        Assert.IsTrue(new List<float>().IsNumberCollection());
        Assert.IsTrue(new List<double>().IsNumberCollection());
        Assert.IsTrue(new List<decimal>().IsNumberCollection());
        Assert.IsTrue(new[] { 1, 2, 3 }.IsNumberCollection());
        Assert.IsTrue(new HashSet<double> { 1.5 }.IsNumberCollection());
        Assert.IsTrue(new System.Collections.ObjectModel.ReadOnlyCollection<int>(new List<int> { 1 }).IsNumberCollection());
    }

    [TestMethod]
    public void IsNumberCollection_UnsupportedValues_ReturnFalse()
    {
        Assert.IsFalse(new List<string>().IsNumberCollection());
        Assert.IsFalse(new List<bool>().IsNumberCollection());
        Assert.IsFalse(new List<int?>().IsNumberCollection());
        Assert.IsFalse("abc".IsNumberCollection());
        Assert.IsFalse(42.IsNumberCollection());
        Assert.IsFalse(EnumerateIntegers().IsNumberCollection());
        Assert.IsFalse(new object().IsNumberCollection());
    }

    private static IEnumerable<int> EnumerateIntegers()
    {
        yield return 1;
        yield return 2;
    }

    [TestMethod]
    public void IsNumberCollectionType_ExactSupportedCollectionInterfaces_ReturnTrue()
    {
        Type[] collectionTypes =
        [
            typeof(ICollection<sbyte>), typeof(ICollection<byte>), typeof(ICollection<short>),
            typeof(ICollection<ushort>), typeof(ICollection<int>), typeof(ICollection<uint>),
            typeof(ICollection<long>), typeof(ICollection<ulong>), typeof(ICollection<float>),
            typeof(ICollection<double>), typeof(ICollection<decimal>),
        ];

        foreach (Type type in collectionTypes)
        {
            Assert.IsTrue(type.IsNumberCollectionType(), $"Expected '{type}' to be recognized as a numeric collection type.");
        }
    }

    [TestMethod]
    public void IsNumberCollectionType_NonExactOrUnsupportedTypes_ReturnFalse()
    {
        Type[] nonMatchingTypes =
        [
            typeof(List<int>), typeof(int[]), typeof(IReadOnlyCollection<int>), typeof(IEnumerable<int>),
            typeof(ICollection<string>), typeof(ICollection<bool>), typeof(ICollection<int?>),
            typeof(int), typeof(object), typeof(ICollection<>),
        ];

        foreach (Type type in nonMatchingTypes)
        {
            Assert.IsFalse(type.IsNumberCollectionType(), $"Expected '{type}' not to be recognized as a numeric collection type.");
        }
    }
}
