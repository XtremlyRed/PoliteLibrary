using System.Collections;

namespace Polite.Tests.Extensions;

internal static class EnumerableTestData
{
    public static IEnumerable<T> Enumerate<T>(params T[] items)
    {
        foreach (T item in items)
        {
            yield return item;
        }
    }

    public static IEnumerable<object?> EnumerateObjects(params object?[] items)
    {
        foreach (object? item in items)
        {
            yield return item;
        }
    }
}

/// <summary>
/// Exposes a read-only list that deliberately does not implement <see cref="IList{T}"/>.
/// </summary>
internal sealed class ReadOnlyListOnly<T> : IReadOnlyList<T>
{
    private readonly T[] items;

    public ReadOnlyListOnly(params T[] items)
    {
        this.items = items;
    }

    public T this[int index] => items[index];

    public int Count => items.Length;

    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)items).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => items.GetEnumerator();
}

/// <summary>
/// Exposes a mutable dictionary that deliberately does not implement <see cref="IReadOnlyDictionary{TKey, TValue}"/>.
/// </summary>
internal sealed class DictionaryOnly<TKey, TValue> : IDictionary<TKey, TValue>
    where TKey : notnull
{
    private readonly Dictionary<TKey, TValue> inner = new();

    public TValue this[TKey key]
    {
        get => inner[key];
        set => inner[key] = value;
    }

    public ICollection<TKey> Keys => inner.Keys;

    public ICollection<TValue> Values => inner.Values;

    public int Count => inner.Count;

    public bool IsReadOnly => false;

    public void Add(TKey key, TValue value) => inner.Add(key, value);

    public void Add(KeyValuePair<TKey, TValue> item) => ((ICollection<KeyValuePair<TKey, TValue>>)inner).Add(item);

    public void Clear() => inner.Clear();

    public bool Contains(KeyValuePair<TKey, TValue> item) => ((ICollection<KeyValuePair<TKey, TValue>>)inner).Contains(item);

    public bool ContainsKey(TKey key) => inner.ContainsKey(key);

    public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex) => ((ICollection<KeyValuePair<TKey, TValue>>)inner).CopyTo(array, arrayIndex);

    public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator() => inner.GetEnumerator();

    public bool Remove(TKey key) => inner.Remove(key);

    public bool Remove(KeyValuePair<TKey, TValue> item) => ((ICollection<KeyValuePair<TKey, TValue>>)inner).Remove(item);

    public bool TryGetValue(TKey key, out TValue value) => inner.TryGetValue(key, out value!);

    IEnumerator IEnumerable.GetEnumerator() => inner.GetEnumerator();
}
