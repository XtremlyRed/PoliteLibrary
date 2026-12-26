using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Collections.ObjectModel;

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

internal class RuntimeCollections
{
    public Collection<RuntimeAddress> CollectionItems { get; set; } = new();
    public ObservableCollection<RuntimeAddress> ObservableItems { get; set; } = new();
    public ReadOnlyCollection<RuntimeAddress> ReadOnlyItems { get; set; } = new(new List<RuntimeAddress>());
    public ReadOnlyObservableCollection<RuntimeAddress> ReadOnlyObservableItems { get; set; } = new(new ObservableCollection<RuntimeAddress>());
    public Queue<RuntimeAddress> QueueItems { get; set; } = new();
    public Stack<RuntimeAddress> StackItems { get; set; } = new();
    public LinkedList<RuntimeAddress> LinkedListItems { get; set; } = new();
    public ConcurrentBag<RuntimeAddress> BagItems { get; set; } = new();
    public ImmutableArray<RuntimeAddress> ImmutableArrayItems { get; set; } = ImmutableArray<RuntimeAddress>.Empty;
    public ImmutableList<RuntimeAddress> ImmutableListItems { get; set; } = ImmutableList<RuntimeAddress>.Empty;
    public ImmutableHashSet<RuntimeAddress> ImmutableHashSetItems { get; set; } = ImmutableHashSet<RuntimeAddress>.Empty;
    public Dictionary<string, RuntimeAddress> Map { get; set; } = new();
    public ReadOnlyDictionary<string, RuntimeAddress> ReadOnlyMap { get; set; } = new(new Dictionary<string, RuntimeAddress>());
    public ImmutableDictionary<string, RuntimeAddress> ImmutableMap { get; set; } = ImmutableDictionary<string, RuntimeAddress>.Empty;
}

[TypeMapped(typeof(RuntimeCollections))]
internal partial class RuntimeCollectionsModel { }

internal class RuntimeNote
{
    public string Text { get; set; } = "";
}

internal class RuntimeNotebook
{
    public RuntimeNote Note { get; set; } = new();
    public List<RuntimeNote> Notes { get; set; } = new();
    public Dictionary<string, RuntimeNote> NoteMap { get; set; } = new();
}

[TypeMapped(typeof(RuntimeNotebook))]
internal partial class RuntimeNotebookModel { }

internal class RuntimeReadOnlyCollections
{
    public List<RuntimeAddress> Items { get; } = new() { new RuntimeAddress { City = "Seattle", Zip = "98101" } };
    public HashSet<RuntimeAddress> Set { get; } = new() { new RuntimeAddress { City = "Portland", Zip = "97201" } };
    public ObservableCollection<RuntimeAddress> Observable { get; } = new() { new RuntimeAddress { City = "Boston", Zip = "02101" } };
    public Queue<RuntimeAddress> QueueItems { get; } = new(new[] { new RuntimeAddress { City = "Austin", Zip = "73301" } });
    public Dictionary<string, RuntimeAddress> Map { get; } = new() { ["home"] = new RuntimeAddress { City = "Denver", Zip = "80201" } };
    public List<RuntimeAddress>? NullableItems { get; }
    public ReadOnlyCollection<RuntimeAddress> ReadOnlyItems { get; } = new(new List<RuntimeAddress> { new RuntimeAddress { City = "Dallas", Zip = "75201" } });
    public IReadOnlyList<RuntimeAddress> ReadOnlyInterface { get; } = new List<RuntimeAddress> { new RuntimeAddress { City = "Chicago", Zip = "60601" } };
}

[TypeMapped(typeof(RuntimeReadOnlyCollections))]
internal partial class RuntimeReadOnlyCollectionsModel { }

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

    [TestMethod]
    public void MapsAdditionalCollectionAndDictionaryTypesRoundTrip()
    {
        RuntimeCollections source = new()
        {
            CollectionItems = new Collection<RuntimeAddress> { new RuntimeAddress { City = "Seattle", Zip = "98101" } },
            ObservableItems = new ObservableCollection<RuntimeAddress> { new RuntimeAddress { City = "Portland", Zip = "97201" } },
            ReadOnlyItems = new ReadOnlyCollection<RuntimeAddress>(new List<RuntimeAddress> { new RuntimeAddress { City = "Boston", Zip = "02101" } }),
            ReadOnlyObservableItems = new ReadOnlyObservableCollection<RuntimeAddress>(new ObservableCollection<RuntimeAddress> { new RuntimeAddress { City = "Denver", Zip = "80201" } }),
            QueueItems = new Queue<RuntimeAddress>(new[] { new RuntimeAddress { City = "Austin", Zip = "73301" } }),
            StackItems = new Stack<RuntimeAddress>(new[] { new RuntimeAddress { City = "Dallas", Zip = "75201" } }),
            LinkedListItems = new LinkedList<RuntimeAddress>(new[] { new RuntimeAddress { City = "Chicago", Zip = "60601" } }),
            BagItems = new ConcurrentBag<RuntimeAddress> { new RuntimeAddress { City = "Miami", Zip = "33101" } },
            ImmutableArrayItems = ImmutableArray.Create(new RuntimeAddress { City = "Phoenix", Zip = "85001" }),
            ImmutableListItems = ImmutableList.Create(new RuntimeAddress { City = "Atlanta", Zip = "30301" }),
            ImmutableHashSetItems = ImmutableHashSet.Create(new RuntimeAddress { City = "Houston", Zip = "77001" }),
            Map = new Dictionary<string, RuntimeAddress> { ["home"] = new RuntimeAddress { City = "Seattle", Zip = "98101" } },
            ReadOnlyMap = new ReadOnlyDictionary<string, RuntimeAddress>(new Dictionary<string, RuntimeAddress> { ["work"] = new RuntimeAddress { City = "Portland", Zip = "97201" } }),
            ImmutableMap = ImmutableDictionary<string, RuntimeAddress>.Empty.Add("other", new RuntimeAddress { City = "Boston", Zip = "02101" }),
        };

        RuntimeCollectionsModel model = new(source);

        Assert.AreEqual("Seattle", model.CollectionItems.Single().City);
        Assert.AreEqual("Portland", model.ObservableItems.Single().City);
        Assert.AreEqual("Boston", model.ReadOnlyItems.Single().City);
        Assert.AreEqual("Denver", model.ReadOnlyObservableItems.Single().City);
        Assert.AreEqual("Austin", model.QueueItems.Single().City);
        Assert.AreEqual("Dallas", model.StackItems.Single().City);
        Assert.AreEqual("Chicago", model.LinkedListItems.Single().City);
        Assert.AreEqual("Miami", model.BagItems.Single().City);
        Assert.AreEqual("Phoenix", model.ImmutableArrayItems.Single().City);
        Assert.AreEqual("Atlanta", model.ImmutableListItems.Single().City);
        Assert.AreEqual("Houston", model.ImmutableHashSetItems.Single().City);
        Assert.AreEqual("Seattle", model.Map["home"].City);
        Assert.AreEqual("Portland", model.ReadOnlyMap["work"].City);
        Assert.AreEqual("Boston", model.ImmutableMap["other"].City);
        Assert.AreNotSame<object>(source.Map["home"], model.Map["home"]);
        Assert.AreNotSame<object>(source.ReadOnlyItems[0], model.ReadOnlyItems[0]);

        model.Map["home"].City = "Changed";
        model.ReadOnlyItems[0].City = "Changed Boston";
        model.ImmutableArrayItems = ImmutableArray.Create(new RuntimeAddressModel(new RuntimeAddress { City = "New York", Zip = "10001" }));
        model.QueueItems = new Queue<RuntimeAddressModel>(new[] { new RuntimeAddressModel(new RuntimeAddress { City = "Orlando", Zip = "32801" }) });
        model.ReadOnlyMap = new ReadOnlyDictionary<string, RuntimeAddressModel>(new Dictionary<string, RuntimeAddressModel> { ["new"] = new RuntimeAddressModel(new RuntimeAddress { City = "Tampa", Zip = "33601" }) });
        model.ImmutableMap = ImmutableDictionary<string, RuntimeAddressModel>.Empty.Add("newer", new RuntimeAddressModel(new RuntimeAddress { City = "Naples", Zip = "34101" }));

        RuntimeCollections result = model.ToRuntimeCollections();

        Assert.AreSame(source, result);
        Assert.AreEqual("Changed", source.Map["home"].City);
        Assert.AreEqual("Changed Boston", source.ReadOnlyItems.Single().City);
        Assert.AreEqual("New York", source.ImmutableArrayItems.Single().City);
        Assert.AreEqual("Orlando", source.QueueItems.Single().City);
        Assert.AreEqual("Tampa", source.ReadOnlyMap["new"].City);
        Assert.AreEqual("Naples", source.ImmutableMap["newer"].City);
        Assert.AreEqual("Portland", source.ObservableItems.Single().City);
    }

    [TestMethod]
    public void KeepsUnmappedPropertyTypesAndCopiesReferences()
    {
        RuntimeNote note = new() { Text = "hello" };
        RuntimeNote listed = new() { Text = "list" };
        RuntimeNote mapped = new() { Text = "map" };
        RuntimeNotebook source = new()
        {
            Note = note,
            Notes = [listed],
            NoteMap = new Dictionary<string, RuntimeNote> { ["key"] = mapped },
        };

        RuntimeNotebookModel model = new(source);

        Assert.AreSame(note, model.Note);
        Assert.AreEqual(1, model.Notes.Count);
        Assert.AreSame(listed, model.Notes[0]);
        Assert.AreNotSame<object>(source.Notes, model.Notes);
        Assert.AreSame(mapped, model.NoteMap["key"]);
        Assert.AreNotSame<object>(source.NoteMap, model.NoteMap);

        RuntimeNote replacement = new() { Text = "replaced" };
        model.Note = replacement;
        model.Notes.Add(new RuntimeNote { Text = "extra" });
        model.NoteMap["second"] = new RuntimeNote { Text = "second" };
        RuntimeNotebook result = model.ToRuntimeNotebook();

        Assert.AreSame(source, result);
        Assert.AreSame(replacement, source.Note);
        Assert.AreEqual(2, source.Notes.Count);
        Assert.AreEqual("extra", source.Notes[1].Text);
        Assert.AreEqual("second", source.NoteMap["second"].Text);
    }

    [TestMethod]
    public void UpdatesReadOnlyCollectionPropertiesInPlace()
    {
        RuntimeReadOnlyCollections source = new();
        List<RuntimeAddress> originalItems = source.Items;
        RuntimeReadOnlyCollectionsModel model = new(source);

        Assert.AreNotSame<object>(originalItems, model.Items);
        Assert.AreNotSame<object>(source.ReadOnlyItems, model.ReadOnlyItems);
        Assert.AreEqual("Seattle", model.Items.Single().City);
        Assert.AreEqual("Portland", model.Set.Single().City);
        Assert.AreEqual("Boston", model.Observable.Single().City);
        Assert.AreEqual("Austin", model.QueueItems.Single().City);
        Assert.AreEqual("Denver", model.Map["home"].City);
        Assert.IsNull(model.NullableItems);
        Assert.AreEqual("Dallas", model.ReadOnlyItems.Single().City);
        Assert.AreEqual("Chicago", model.ReadOnlyInterface.Single().City);

        model.Items.Clear();
        model.Items.Add(new RuntimeAddressModel(new RuntimeAddress { City = "Miami", Zip = "33101" }));
        model.Set.Add(new RuntimeAddressModel(new RuntimeAddress { City = "Phoenix", Zip = "85001" }));
        model.Observable.Add(new RuntimeAddressModel(new RuntimeAddress { City = "Houston", Zip = "77001" }));
        model.QueueItems.Enqueue(new RuntimeAddressModel(new RuntimeAddress { City = "Atlanta", Zip = "30301" }));
        model.Map["work"] = new RuntimeAddressModel(new RuntimeAddress { City = "Tampa", Zip = "33601" });
        model.ReadOnlyItems[0].City = "Changed Dallas";
        model.ReadOnlyInterface[0].City = "Changed Chicago";

        RuntimeReadOnlyCollections result = model.ToRuntimeReadOnlyCollections();

        Assert.AreSame(source, result);
        Assert.AreSame(originalItems, source.Items);
        Assert.AreEqual(1, source.Items.Count);
        Assert.AreEqual("Miami", source.Items.Single().City);
        Assert.AreEqual(2, source.Set.Count);
        Assert.IsTrue(source.Set.Any(address => address.City == "Phoenix"));
        Assert.AreEqual(2, source.Observable.Count);
        Assert.IsTrue(source.Observable.Any(address => address.City == "Houston"));
        Assert.AreEqual(2, source.QueueItems.Count);
        Assert.IsTrue(source.QueueItems.Any(address => address.City == "Atlanta"));
        Assert.AreEqual(2, source.Map.Count);
        Assert.AreEqual("Tampa", source.Map["work"].City);
        Assert.AreEqual("Denver", source.Map["home"].City);
        Assert.AreEqual("Dallas", source.ReadOnlyItems.Single().City);
        Assert.AreEqual("Chicago", source.ReadOnlyInterface.Single().City);
    }
}
