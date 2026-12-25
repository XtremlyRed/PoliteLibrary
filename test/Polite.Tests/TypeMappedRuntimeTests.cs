namespace Polite.Tests;

internal class RuntimeAddress
{
    public string City { get; set; } = "";
    public string Zip { get; set; } = "";
}

internal class RuntimePerson
{
    public string Name { get; set; } = "";
    public int Age { get; set; }
    public RuntimeAddress Address { get; set; } = new();
    public RuntimeAddress? OptionalAddress { get; set; }
    public List<RuntimeAddress> Addresses { get; set; } = new();
    public RuntimeAddress[] AddressArray { get; set; } = [];
    public HashSet<RuntimeAddress> AddressSet { get; set; } = new();
    public List<int> Scores { get; set; } = new();
    public List<RuntimeAddress>? NullableAddresses { get; set; }
    public string ReadOnlyName { get; } = "readonly";
    public string SetOnlyValue = "";

    public string SetOnly
    {
        set => SetOnlyValue = value;
    }

    public int IgnoredField = 7;

    public string IgnoredMethod() => "ignored";
}

[TypeMapped(typeof(RuntimeAddress))]
internal partial class RuntimeAddressModel { }

[TypeMapped(typeof(RuntimePerson))]
internal partial class RuntimePersonModel { }

[TestClass]
public sealed class TypeMappedRuntimeTests
{
    private static RuntimePerson CreatePerson()
    {
        RuntimeAddress address = new() { City = "Seattle", Zip = "98101" };
        RuntimeAddress optional = new() { City = "Portland", Zip = "97201" };
        RuntimeAddress listAddress = new() { City = "Seattle", Zip = "98101" };
        RuntimeAddress listExtra = new() { City = "Boston", Zip = "02101" };
        RuntimeAddress arrayAddress = new() { City = "Seattle", Zip = "98101" };
        RuntimeAddress arrayExtra = new() { City = "Boston", Zip = "02101" };
        RuntimeAddress setAddress = new() { City = "Seattle", Zip = "98101" };
        RuntimeAddress setExtra = new() { City = "Boston", Zip = "02101" };
        return new RuntimePerson
        {
            Name = "Alice",
            Age = 30,
            Address = address,
            OptionalAddress = optional,
            Addresses = [listAddress, listExtra],
            AddressArray = [arrayAddress, arrayExtra],
            AddressSet = [setAddress, setExtra],
            Scores = [1, 2, 3],
            NullableAddresses = null,
        };
    }

    [TestMethod]
    public void MapsSourceIntoModelAndKeepsPropertiesIndependent()
    {
        RuntimePerson person = CreatePerson();
        RuntimePersonModel model = new(person);

        Assert.AreEqual("Alice", model.Name);
        Assert.AreEqual(30, model.Age);
        Assert.AreEqual("readonly", model.ReadOnlyName);
        Assert.AreEqual("Seattle", model.Address.City);
        Assert.AreEqual("98101", model.Address.Zip);
        Assert.IsNotNull(model.OptionalAddress);
        Assert.AreEqual("Portland", model.OptionalAddress!.City);

        Assert.AreEqual(2, model.Addresses.Count);
        Assert.AreNotSame<object>(person.Addresses, model.Addresses);
        Assert.AreEqual("Seattle", model.Addresses[0].City);
        Assert.AreEqual("Boston", model.Addresses[1].City);
        Assert.AreNotSame<object>(person.Addresses[0], model.Addresses[0]);

        Assert.AreEqual(2, model.AddressArray.Length);
        Assert.AreEqual("Seattle", model.AddressArray[0].City);
        Assert.AreEqual(2, model.AddressSet.Count);
        CollectionAssert.AreEquivalent(new[] { "Seattle", "Boston" }, model.AddressSet.Select(a => a.City).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, model.Scores);
        Assert.IsNull(model.NullableAddresses);

        model.Name = "Changed";
        model.Address.City = "Changed City";
        Assert.AreEqual("Alice", person.Name);
        Assert.AreEqual("Seattle", person.Address.City);
        Assert.AreEqual(7, person.IgnoredField);
        Assert.AreEqual("ignored", person.IgnoredMethod());
        Assert.ThrowsExactly<ArgumentNullException>(() => new RuntimePersonModel(null!));
    }

    [TestMethod]
    public void ToSourceWritesModelValuesBackIntoOriginalInstance()
    {
        RuntimePerson person = CreatePerson();
        RuntimePersonModel model = new(person)
        {
            Name = "Bob",
            Age = 42,
            OptionalAddress = null,
            NullableAddresses = [new RuntimeAddressModel(new RuntimeAddress { City = "Miami", Zip = "33101" })],
        };
        model.Address.City = "Denver";
        model.Address.Zip = "80201";
        model.Addresses[0].City = "Austin";
        model.Addresses.Add(new RuntimeAddressModel(new RuntimeAddress { City = "Chicago", Zip = "60601" }));
        model.AddressArray[1].City = "Dallas";
        model.AddressSet = [new RuntimeAddressModel(new RuntimeAddress { City = "Phoenix", Zip = "85001" })];
        model.Scores = [9, 8];
        model.SetOnly = "set-value";

        RuntimePerson result = model.ToRuntimePerson();

        Assert.AreSame(person, result);
        Assert.AreEqual("Bob", person.Name);
        Assert.AreEqual(42, person.Age);
        Assert.AreEqual("readonly", person.ReadOnlyName);
        Assert.AreEqual("Denver", person.Address.City);
        Assert.AreEqual("80201", person.Address.Zip);
        Assert.IsNull(person.OptionalAddress);
        Assert.AreEqual(3, person.Addresses.Count);
        Assert.AreEqual("Austin", person.Addresses[0].City);
        Assert.AreEqual("Chicago", person.Addresses[2].City);
        Assert.AreNotSame<object>(model.Addresses[0], person.Addresses[0]);
        Assert.AreEqual("Dallas", person.AddressArray[1].City);
        Assert.AreEqual(1, person.AddressSet.Count);
        Assert.AreEqual("Phoenix", person.AddressSet.Single().City);
        CollectionAssert.AreEqual(new[] { 9, 8 }, person.Scores);
        Assert.IsNotNull(person.NullableAddresses);
        Assert.AreEqual("Miami", person.NullableAddresses.Single().City);
        Assert.AreEqual("set-value", person.SetOnlyValue);
    }

    [TestMethod]
    public void MapsNullableValuesRoundTrip()
    {
        RuntimePerson person = CreatePerson();
        RuntimePersonModel model = new(person);
        Assert.IsNotNull(model.OptionalAddress);
        RuntimePerson result = model.ToRuntimePerson();
        Assert.IsNotNull(result.OptionalAddress);
        Assert.AreEqual("Portland", result.OptionalAddress!.City);
    }

    [TestMethod]
    public void MapsNullOptionalObject()
    {
        RuntimePerson person = CreatePerson();
        person.OptionalAddress = null;
        person.NullableAddresses = [new RuntimeAddress { City = "Miami", Zip = "33101" }];
        RuntimePersonModel model = new(person);
        Assert.IsNull(model.OptionalAddress);
        Assert.IsNotNull(model.NullableAddresses);
        Assert.AreEqual("Miami", model.NullableAddresses.Single()!.City);

        person.OptionalAddress = new RuntimeAddress { City = "Portland", Zip = "97201" };
        RuntimePersonModel modelWithOptional = new(person);
        Assert.IsNotNull(modelWithOptional.OptionalAddress);
        RuntimePerson roundTripped = modelWithOptional.ToRuntimePerson();
        Assert.AreEqual("Portland", roundTripped.OptionalAddress?.City);
        Assert.AreEqual("Miami", roundTripped.NullableAddresses?.Single().City);
    }
}
