using System.Collections;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Diagnostics;

namespace System.Linq;

/// <summary>
/// Provides extension methods for querying, transforming, iterating, and wrapping collections, including emptiness
/// checks, conditional filtering, indexed lookup, pagination, and read-only projections.
/// </summary>
public static partial class EnumerableExtensions
{
#if !NET10_0_OR_GREATER
    private static readonly Random shuffleRandom = new();

    /// <summary>
    /// Correlates the elements of two sequences with a left outer join using the default equality comparer.
    /// </summary>
    /// <typeparam name="TOuter">The element type of the first sequence.</typeparam>
    /// <typeparam name="TInner">The element type of the second sequence.</typeparam>
    /// <typeparam name="TKey">The type of the keys used to correlate elements.</typeparam>
    /// <typeparam name="TResult">The type of the produced results.</typeparam>
    /// <param name="outer">The sequence whose elements are always included in the result.</param>
    /// <param name="inner">The sequence whose matching elements are joined to each outer element.</param>
    /// <param name="outerKeySelector">Extracts the join key from each outer element.</param>
    /// <param name="innerKeySelector">Extracts the join key from each inner element.</param>
    /// <param name="resultSelector">Builds a result from an outer element and its matching inner element, or the default inner value when no match exists.</param>
    /// <returns>A deferred sequence of joined results.</returns>
    /// <exception cref="ArgumentNullException">Thrown when a required argument is <see langword="null"/>.</exception>
    public static IEnumerable<TResult> LeftJoin<TOuter, TInner, TKey, TResult>(this IEnumerable<TOuter> outer, IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector, Func<TInner, TKey> innerKeySelector, Func<TOuter, TInner?, TResult> resultSelector)
        => LeftJoin(outer, inner, outerKeySelector, innerKeySelector, resultSelector, null);

    /// <summary>
    /// Correlates the elements of two sequences with a left outer join using the supplied key comparer.
    /// </summary>
    /// <typeparam name="TOuter">The element type of the first sequence.</typeparam>
    /// <typeparam name="TInner">The element type of the second sequence.</typeparam>
    /// <typeparam name="TKey">The type of the keys used to correlate elements.</typeparam>
    /// <typeparam name="TResult">The type of the produced results.</typeparam>
    /// <param name="outer">The sequence whose elements are always included in the result.</param>
    /// <param name="inner">The sequence whose matching elements are joined to each outer element.</param>
    /// <param name="outerKeySelector">Extracts the join key from each outer element.</param>
    /// <param name="innerKeySelector">Extracts the join key from each inner element.</param>
    /// <param name="resultSelector">Builds a result from an outer element and its matching inner element, or the default inner value when no match exists.</param>
    /// <param name="comparer">The comparer used to match keys, or <see langword="null"/> to use the default equality comparer.</param>
    /// <returns>A deferred sequence of joined results.</returns>
    /// <exception cref="ArgumentNullException">Thrown when a required argument is <see langword="null"/>.</exception>
    public static IEnumerable<TResult> LeftJoin<TOuter, TInner, TKey, TResult>(this IEnumerable<TOuter> outer, IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector, Func<TInner, TKey> innerKeySelector, Func<TOuter, TInner?, TResult> resultSelector, IEqualityComparer<TKey>? comparer)
    {
        _ = outer ?? throw new ArgumentNullException(nameof(outer));
        _ = inner ?? throw new ArgumentNullException(nameof(inner));
        _ = outerKeySelector ?? throw new ArgumentNullException(nameof(outerKeySelector));
        _ = innerKeySelector ?? throw new ArgumentNullException(nameof(innerKeySelector));
        _ = resultSelector ?? throw new ArgumentNullException(nameof(resultSelector));

        return outer.GroupJoin(inner, outerKeySelector, innerKeySelector, (item, matches) => (item, matches), comparer)
            .SelectMany(group => group.matches.DefaultIfEmpty(), (group, match) => resultSelector(group.item, match));
    }

    /// <summary>
    /// Correlates the elements of two sequences with a right outer join using the default equality comparer.
    /// </summary>
    /// <typeparam name="TOuter">The element type of the first sequence.</typeparam>
    /// <typeparam name="TInner">The element type of the second sequence.</typeparam>
    /// <typeparam name="TKey">The type of the keys used to correlate elements.</typeparam>
    /// <typeparam name="TResult">The type of the produced results.</typeparam>
    /// <param name="outer">The sequence whose matching elements are joined to each inner element.</param>
    /// <param name="inner">The sequence whose elements are always included in the result.</param>
    /// <param name="outerKeySelector">Extracts the join key from each outer element.</param>
    /// <param name="innerKeySelector">Extracts the join key from each inner element.</param>
    /// <param name="resultSelector">Builds a result from a matching outer element, or the default outer value when no match exists, and an inner element.</param>
    /// <returns>A deferred sequence of joined results.</returns>
    /// <exception cref="ArgumentNullException">Thrown when a required argument is <see langword="null"/>.</exception>
    public static IEnumerable<TResult> RightJoin<TOuter, TInner, TKey, TResult>(this IEnumerable<TOuter> outer, IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector, Func<TInner, TKey> innerKeySelector, Func<TOuter?, TInner, TResult> resultSelector)
        => RightJoin(outer, inner, outerKeySelector, innerKeySelector, resultSelector, null);

    /// <summary>
    /// Correlates the elements of two sequences with a right outer join using the supplied key comparer.
    /// </summary>
    /// <typeparam name="TOuter">The element type of the first sequence.</typeparam>
    /// <typeparam name="TInner">The element type of the second sequence.</typeparam>
    /// <typeparam name="TKey">The type of the keys used to correlate elements.</typeparam>
    /// <typeparam name="TResult">The type of the produced results.</typeparam>
    /// <param name="outer">The sequence whose matching elements are joined to each inner element.</param>
    /// <param name="inner">The sequence whose elements are always included in the result.</param>
    /// <param name="outerKeySelector">Extracts the join key from each outer element.</param>
    /// <param name="innerKeySelector">Extracts the join key from each inner element.</param>
    /// <param name="resultSelector">Builds a result from a matching outer element, or the default outer value when no match exists, and an inner element.</param>
    /// <param name="comparer">The comparer used to match keys, or <see langword="null"/> to use the default equality comparer.</param>
    /// <returns>A deferred sequence of joined results.</returns>
    /// <exception cref="ArgumentNullException">Thrown when a required argument is <see langword="null"/>.</exception>
    public static IEnumerable<TResult> RightJoin<TOuter, TInner, TKey, TResult>(this IEnumerable<TOuter> outer, IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector, Func<TInner, TKey> innerKeySelector, Func<TOuter?, TInner, TResult> resultSelector, IEqualityComparer<TKey>? comparer)
    {
        _ = outer ?? throw new ArgumentNullException(nameof(outer));
        _ = inner ?? throw new ArgumentNullException(nameof(inner));
        _ = outerKeySelector ?? throw new ArgumentNullException(nameof(outerKeySelector));
        _ = innerKeySelector ?? throw new ArgumentNullException(nameof(innerKeySelector));
        _ = resultSelector ?? throw new ArgumentNullException(nameof(resultSelector));

        return inner.GroupJoin(outer, innerKeySelector, outerKeySelector, (item, matches) => (item, matches), comparer)
            .SelectMany(group => group.matches.DefaultIfEmpty(), (group, match) => resultSelector(match, group.item));
    }

    /// <summary>
    /// Returns the elements of <paramref name="source"/> in randomized order.
    /// </summary>
    /// <typeparam name="TSource">The element type of the sequence.</typeparam>
    /// <param name="source">The sequence whose elements are shuffled.</param>
    /// <returns>A deferred sequence that produces a newly shuffled order each time it is enumerated.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/> is <see langword="null"/>.</exception>
    /// <remarks>The random number generator is not suitable for cryptographic use.</remarks>
    public static IEnumerable<TSource> Shuffle<TSource>(this IEnumerable<TSource> source)
    {
        _ = source ?? throw new ArgumentNullException(nameof(source));
        return ShuffleIterator(source);
    }

    private static IEnumerable<TSource> ShuffleIterator<TSource>(IEnumerable<TSource> source)
    {
        TSource[] items = source.ToArray();
        lock (shuffleRandom)
        {
            for (int i = items.Length - 1; i > 0; i--)
            {
                int index = shuffleRandom.Next(i + 1);
                (items[i], items[index]) = (items[index], items[i]);
            }
        }

        foreach (TSource item in items)
        {
            yield return item;
        }
    }

    /// <summary>
    /// Enumerates the elements of <paramref name="source"/> in reverse order without modifying the array.
    /// </summary>
    /// <typeparam name="TSource">The element type of the array.</typeparam>
    /// <param name="source">The array to enumerate in reverse.</param>
    /// <returns>A deferred sequence that yields the array elements from last to first.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/> is <see langword="null"/>.</exception>
    public static IEnumerable<TSource> Reverse<TSource>(this TSource[] source)
    {
        _ = source ?? throw new ArgumentNullException(nameof(source));
        return Enumerable.Reverse((IEnumerable<TSource>)source);
    }
#endif

    /// <summary>
    /// Determines whether <paramref name="source"/> is <see langword="null"/> or yields no elements.
    /// </summary>
    /// <param name="source">The collection to test.</param>
    /// <returns><see langword="true"/> when <paramref name="source"/> is <see langword="null"/> or empty; otherwise <see langword="false"/>.</returns>
    public static bool IsNullOrEmpty(this IEnumerable? source)
    {
        if (source is null)
        {
            return true;
        }

        if (source is Array array)
        {
            return array.Length == 0;
        }
        else if (source is ICollection collection2)
        {
            return collection2.Count == 0;
        }

        foreach (object? _ in source)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Determines whether <paramref name="source"/> is not <see langword="null"/> and yields at least one element.
    /// </summary>
    /// <param name="source">The collection to test.</param>
    /// <returns><see langword="true"/> when <paramref name="source"/> is non-null and contains an element; otherwise <see langword="false"/>.</returns>
    public static bool IsNotNullOrEmpty(this IEnumerable? source)
    {
        if (source is null)
        {
            return false;
        }

        if (source is ICollection collection2)
        {
            return collection2.Count != 0;
        }
        foreach (object? _ in source)
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Determines whether <paramref name="source"/> is <see langword="null"/> or contains no elements.
    /// </summary>
    /// <typeparam name="TSource">The element type of the collection.</typeparam>
    /// <param name="source">The typed collection to test.</param>
    /// <returns><see langword="true"/> when <paramref name="source"/> is <see langword="null"/> or empty; otherwise <see langword="false"/>.</returns>
    public static bool IsNullOrEmpty<TSource>(this IEnumerable<TSource>? source)
    {
        return source is null
            || (
                source is IList<TSource> array ? array.Count == 0
                : source is IReadOnlyCollection<TSource> @readonly ? @readonly.Count == 0
                : source is ICollection<TSource> collection ? collection.Count == 0
                : source is ICollection collection2 ? collection2.Count == 0
                : source.Any() == false
            );
    }

    /// <summary>
    /// Determines whether <paramref name="source"/> is not <see langword="null"/> and contains at least one element.
    /// </summary>
    /// <typeparam name="TSource">The element type of the collection.</typeparam>
    /// <param name="source">The typed collection to test.</param>
    /// <returns><see langword="true"/> when <paramref name="source"/> is non-null and contains an element; otherwise <see langword="false"/>.</returns>
    public static bool IsNotNullOrEmpty<TSource>(this IEnumerable<TSource>? source)
    {
        return source is not null
            && (
                source is IList<TSource> array ? array.Count != 0
                : source is IReadOnlyCollection<TSource> @readonly ? @readonly.Count != 0
                : source is ICollection<TSource> collection ? collection.Count != 0
                : source is ICollection collection2 ? collection2.Count != 0
                : source.Any()
            );
    }

    /// <summary>
    /// Applies <paramref name="filter"/> to <paramref name="source"/> only when <paramref name="condition"/> is <see langword="true"/>.
    /// </summary>
    /// <typeparam name="Target">The element type of the source sequence.</typeparam>
    /// <param name="source">The sequence to filter.</param>
    /// <param name="condition">Controls whether filtering is performed.</param>
    /// <param name="filter">The predicate used to select elements when <paramref name="condition"/> is <see langword="true"/>.</param>
    /// <returns><paramref name="source"/> filtered by <paramref name="filter"/> when <paramref name="condition"/> is <see langword="true"/>; otherwise <paramref name="source"/> unchanged.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/> or <paramref name="filter"/> is <see langword="null"/>.</exception>
    public static IEnumerable<Target> WhereIf<Target>(this IEnumerable<Target> source, bool condition, Func<Target, bool> filter)
    {
        _ = source ?? throw new ArgumentNullException(nameof(source));
        _ = filter ?? throw new ArgumentNullException(nameof(filter));

        return condition ? source.Where(filter) : source;
    }

    /// <summary>
    /// Finds the zero-based index of the first element in <paramref name="source"/> that satisfies <paramref name="filter"/>.
    /// </summary>
    /// <typeparam name="TSource">The element type of the source sequence.</typeparam>
    /// <param name="source">The sequence to search.</param>
    /// <param name="filter">The predicate applied to each element.</param>
    /// <returns>The zero-based index of the first matching element, or <c>-1</c> when no element matches.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/> or <paramref name="filter"/> is <see langword="null"/>.</exception>
    public static int IndexOf<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> filter)
    {
        _ = source ?? throw new ArgumentNullException(nameof(source));
        _ = filter ?? throw new ArgumentNullException(nameof(filter));

        if (source is IList<TSource> array)
        {
            for (int i = 0; i < array.Count; i++)
            {
                if (filter(array[i]))
                {
                    return i;
                }
            }
        }
        else if (source is IReadOnlyList<TSource> @readonly)
        {
            for (int i = 0; i < @readonly.Count; i++)
            {
                if (filter(@readonly[i]))
                {
                    return i;
                }
            }
        }
        else
        {
            int index = 0;

            foreach (TSource? item in source)
            {
                if (filter(item))
                {
                    return index;
                }

                index++;
            }
        }

        return -1;
    }

    /// <summary>
    /// Tries to find the zero-based index of the first element in <paramref name="source"/> that satisfies <paramref name="filter"/>.
    /// </summary>
    /// <typeparam name="TSource">The element type of the source sequence.</typeparam>
    /// <param name="source">The sequence to search.</param>
    /// <param name="filter">The predicate applied to each element.</param>
    /// <param name="index">Receives the zero-based index of the first matching element, or <c>-1</c> when no element matches.</param>
    /// <returns><see langword="true"/> when a matching element is found; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/> or <paramref name="filter"/> is <see langword="null"/>.</exception>
    public static bool TryIndexOf<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> filter, out int index)
    {
        _ = source ?? throw new ArgumentNullException(nameof(source));
        _ = filter ?? throw new ArgumentNullException(nameof(filter));

        if (source is IList<TSource> array)
        {
            for (int i = 0; i < array.Count; i++)
            {
                if (filter(array[i]))
                {
                    index = i;
                    return true;
                }
            }
        }
        else if (source is IReadOnlyList<TSource> @readonly)
        {
            for (int i = 0; i < @readonly.Count; i++)
            {
                if (filter(@readonly[i]))
                {
                    index = i;
                    return true;
                }
            }
        }
        else
        {
            int forIndex = 0;
            index = -1;

            foreach (TSource? item in source)
            {
                if (filter(item))
                {
                    index = forIndex;
                    return true;
                }

                forIndex++;
            }
        }

        index = -1;
        return false;
    }

    /// <summary>
    /// Enumerates the zero-based indices of all elements in <paramref name="source"/> that satisfy <paramref name="filter"/>.
    /// </summary>
    /// <typeparam name="TSource">The element type of the source sequence.</typeparam>
    /// <param name="source">The sequence to search.</param>
    /// <param name="filter">The predicate applied to each element.</param>
    /// <returns>A deferred sequence of zero-based indices for the matching elements.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/> or <paramref name="filter"/> is <see langword="null"/>.</exception>
    public static IEnumerable<int> IndexOfMany<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> filter)
    {
        _ = source ?? throw new ArgumentNullException(nameof(source));
        _ = filter ?? throw new ArgumentNullException(nameof(filter));

        if (source is IList<TSource> array)
        {
            for (int i = 0; i < array.Count; i++)
            {
                if (filter(array[i]))
                {
                    yield return i;
                }
            }
        }
        else if (source is IReadOnlyList<TSource> @readonly)
        {
            for (int i = 0; i < @readonly.Count; i++)
            {
                if (filter(@readonly[i]))
                {
                    yield return i;
                }
            }
        }
        else
        {
            int index = 0;

            foreach (TSource? item in source)
            {
                if (filter(item))
                {
                    yield return index;
                }

                index++;
            }
        }
    }

    /// <summary>
    /// Returns a deferred page of elements from <paramref name="source"/>.
    /// </summary>
    /// <typeparam name="Target">The element type of the sequence.</typeparam>
    /// <param name="source">The sequence to page through.</param>
    /// <param name="pageIndex">The one-based page number to return.</param>
    /// <param name="pageSize">The maximum number of elements to include on the page.</param>
    /// <returns>A deferred sequence containing up to <paramref name="pageSize"/> elements from the requested page.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/> is <see langword="null"/>.</exception>
    /// <remarks><paramref name="pageIndex"/> and <paramref name="pageSize"/> are not validated before the sequence is enumerated.</remarks>
    public static IEnumerable<Target> Paginate<Target>(this IEnumerable<Target> source, int pageIndex, int pageSize)
    {
        _ = source ?? throw new ArgumentNullException(nameof(source));

        return source.Skip((pageIndex - 1) * pageSize).Take(pageSize);
    }

    /// <summary>
    /// Invokes <paramref name="action"/> for every element in <paramref name="source"/>.
    /// </summary>
    /// <typeparam name="Target">The element type of the sequence.</typeparam>
    /// <param name="source">The sequence to enumerate.</param>
    /// <param name="action">The delegate invoked with each element.</param>
    /// <remarks>List-like sources are traversed by index; other sources use their enumerator. The method does nothing when <paramref name="source"/> or <paramref name="action"/> is <see langword="null"/>.</remarks>
    [DebuggerNonUserCode]
    public static void ForEach<Target>(this IEnumerable<Target> source, Action<Target> action)
    {
        if (source is null || action is null)
        {
            return;
        }

        if (source is IList<Target> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                action(list[i]);
            }
        }
        else if (source is IReadOnlyList<Target> @readonly)
        {
            for (int i = 0; i < @readonly.Count; i++)
            {
                action(@readonly[i]);
            }
        }
        else
        {
            foreach (Target item in source)
            {
                action(item);
            }
        }
    }

    /// <summary>
    /// Invokes <paramref name="action"/> for every element in <paramref name="source"/> together with an index.
    /// </summary>
    /// <typeparam name="Target">The element type of the sequence.</typeparam>
    /// <param name="source">The sequence to enumerate.</param>
    /// <param name="action">The delegate invoked with each element and its index.</param>
    /// <remarks>List-like sources pass zero-based indices. For other sources the counter is incremented before invocation, so the supplied index starts at one. The method does nothing when <paramref name="source"/> or <paramref name="action"/> is <see langword="null"/>.</remarks>
    [DebuggerNonUserCode]
    public static void ForEach<Target>(this IEnumerable<Target> source, Action<Target, int> action)
    {
        if (source is null || action is null)
        {
            return;
        }

        if (source is IList<Target> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                action(list[i], i);
            }
        }
        else if (source is IReadOnlyList<Target> @readonly)
        {
            for (int i = 0; i < @readonly.Count; i++)
            {
                action(@readonly[i], i);
            }
        }
        else
        {
            int index = 0;
            foreach (Target item in source)
            {
                action(item, ++index);
            }
        }
    }

    /// <summary>
    /// Asynchronously invokes <paramref name="action"/> for every element in <paramref name="source"/>, awaiting each invocation in sequence.
    /// </summary>
    /// <typeparam name="Target">The element type of the sequence.</typeparam>
    /// <param name="source">The sequence to enumerate.</param>
    /// <param name="action">The asynchronous delegate invoked with each element.</param>
    /// <returns>A task that completes after every element has been processed.</returns>
    /// <remarks>The method completes without processing when <paramref name="source"/> or <paramref name="action"/> is <see langword="null"/>.</remarks>
    [DebuggerNonUserCode]
    public static async Task ForEachAsync<Target>(this IEnumerable<Target> source, Func<Target, Task> action)
    {
        if (source is null || action is null)
        {
            return;
        }

        if (source is IList<Target> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                await action(list[i]);
            }
        }
        else if (source is IReadOnlyList<Target> @readonly)
        {
            for (int i = 0; i < @readonly.Count; i++)
            {
                await action(@readonly[i]);
            }
        }
        else
        {
            foreach (Target item in source)
            {
                await action(item);
            }
        }
    }

    /// <summary>
    /// Asynchronously invokes <paramref name="action"/> for every element in <paramref name="source"/> together with an index, awaiting each invocation in sequence.
    /// </summary>
    /// <typeparam name="Target">The element type of the sequence.</typeparam>
    /// <param name="source">The sequence to enumerate.</param>
    /// <param name="action">The asynchronous delegate invoked with each element and its index.</param>
    /// <returns>A task that completes after every element has been processed.</returns>
    /// <remarks>List-like sources pass zero-based indices. For other sources the counter is incremented before invocation, so the supplied index starts at one. The method completes without processing when <paramref name="source"/> or <paramref name="action"/> is <see langword="null"/>.</remarks>
    [DebuggerNonUserCode]
    public static async Task ForEachAsync<Target>(this IEnumerable<Target> source, Func<Target, int, Task> action)
    {
        if (source is null || action is null)
        {
            return;
        }

        if (source is IList<Target> array)
        {
            for (int i = 0; i < array.Count; i++)
            {
                await action(array[i], i);
            }
        }
        else if (source is IReadOnlyList<Target> @readonly)
        {
            for (int i = 0; i < @readonly.Count; i++)
            {
                await action(@readonly[i], i);
            }
        }
        else
        {
            int index = 0;
            foreach (Target item in source)
            {
                await action(item, ++index);
            }
        }
    }

    /// <summary>
    /// Invokes <paramref name="action"/> for every element in the non-generic sequence <paramref name="source"/>.
    /// </summary>
    /// <param name="source">The sequence to enumerate.</param>
    /// <param name="action">The delegate invoked with each element.</param>
    /// <remarks>List sources are traversed by index; other sources use their enumerator. The method does nothing when <paramref name="source"/> or <paramref name="action"/> is <see langword="null"/>.</remarks>
    public static void ForEach(this IEnumerable source, Action<object?> action)
    {
        if (source is null || action is null)
        {
            return;
        }

        if (source is IList list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                action(list[i]);
            }
        }
        else
        {
            foreach (object? item in source)
            {
                action(item);
            }
        }
    }

    /// <summary>
    /// Invokes <paramref name="action"/> for every element in the non-generic sequence <paramref name="source"/> together with its zero-based index.
    /// </summary>
    /// <param name="source">The sequence to enumerate.</param>
    /// <param name="action">The delegate invoked with each element and its zero-based index.</param>
    /// <remarks>The method does nothing when <paramref name="source"/> or <paramref name="action"/> is <see langword="null"/>.</remarks>
    public static void ForEach(this IEnumerable source, Action<object?, int> action)
    {
        if (source is null || action is null)
        {
            return;
        }

        if (source is IList list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                action(list[i], i);
            }

            return;
        }

        int index = 0;
        foreach (object? item in source)
        {
            action(item, index++);
        }
    }

    /// <summary>
    /// Asynchronously invokes <paramref name="action"/> for every element in the non-generic sequence <paramref name="source"/>, awaiting each invocation in sequence.
    /// </summary>
    /// <param name="source">The sequence to enumerate.</param>
    /// <param name="action">The asynchronous delegate invoked with each element.</param>
    /// <returns>A task that completes after every element has been processed.</returns>
    /// <remarks>The method completes without processing when <paramref name="source"/> or <paramref name="action"/> is <see langword="null"/>.</remarks>
    public static async Task ForEachAsync(this IEnumerable source, Func<object?, Task> action)
    {
        if (source is null || action is null)
        {
            return;
        }

        if (source is IList list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                await action(list[i]);
            }
        }
        else
        {
            foreach (object? item in source)
            {
                await action(item);
            }
        }
    }

    /// <summary>
    /// Asynchronously invokes <paramref name="action"/> for every element in the non-generic sequence <paramref name="source"/> together with its zero-based index, awaiting each invocation in sequence.
    /// </summary>
    /// <param name="source">The sequence to enumerate.</param>
    /// <param name="action">The asynchronous delegate invoked with each element and its zero-based index.</param>
    /// <returns>A task that completes after every element has been processed.</returns>
    /// <remarks>The method completes without processing when <paramref name="source"/> or <paramref name="action"/> is <see langword="null"/>.</remarks>
    public static async Task ForEachAsync(this IEnumerable source, Func<object?, int, Task> action)
    {
        if (source is null || action is null)
        {
            return;
        }

        if (source is IList list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                await action(list[i], i);
            }

            return;
        }
        int index = 0;
        foreach (object? item in source)
        {
            await action(item, index++);
        }
    }

    /// <summary>
    /// Concatenates the string representations of the elements in <paramref name="source"/> using the specified separator.
    /// </summary>
    /// <typeparam name="T">The element type of the sequence.</typeparam>
    /// <param name="source">The sequence whose elements are joined.</param>
    /// <param name="intervalSymbol">The separator inserted between elements; defaults to a comma.</param>
    /// <returns>A single string containing all element representations separated by <paramref name="intervalSymbol"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/> or <paramref name="intervalSymbol"/> is <see langword="null"/>.</exception>
    public static string Join<T>(this IEnumerable<T> source, string intervalSymbol = ",")
    {
        _ = source ?? throw new ArgumentNullException(nameof(source));
        _ = intervalSymbol ?? throw new ArgumentNullException(nameof(intervalSymbol));

        return string.Join(intervalSymbol, source);
    }

    /// <summary>
    /// Projects each element of <paramref name="source"/> to a string and concatenates the results using the specified separator.
    /// </summary>
    /// <typeparam name="T">The element type of the sequence.</typeparam>
    /// <param name="source">The sequence whose elements are joined.</param>
    /// <param name="selector">Transforms each element into its string representation.</param>
    /// <param name="intervalSymbol">The separator inserted between projected elements; defaults to a comma.</param>
    /// <returns>A single string containing the projected elements separated by <paramref name="intervalSymbol"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/>, <paramref name="selector"/>, or <paramref name="intervalSymbol"/> is <see langword="null"/>.</exception>
    public static string Join<T>(this IEnumerable<T> source, Func<T, string> selector, string intervalSymbol = ",")
    {
        _ = source ?? throw new ArgumentNullException(nameof(source));
        _ = selector ?? throw new ArgumentNullException(nameof(selector));
        _ = intervalSymbol ?? throw new ArgumentNullException(nameof(intervalSymbol));

        return string.Join(intervalSymbol, source.Select(selector));
    }

    /// <summary>
    /// Wraps or copies <paramref name="source"/> as a <see cref="ReadOnlyCollection{T}"/>.
    /// </summary>
    /// <remarks>An existing <see cref="ReadOnlyCollection{T}"/> is returned unchanged. An <see cref="IList{T}"/> is wrapped
    /// without copying, so later changes to the underlying list remain visible. Other sequences are materialized into a new list.</remarks>
    /// <typeparam name="T">The element type of the sequence.</typeparam>
    /// <param name="source">The sequence to expose as a read-only collection.</param>
    /// <returns>A read-only collection containing the elements of <paramref name="source"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/> is <see langword="null"/>.</exception>
    public static ReadOnlyCollection<T> ToReadOnlyCollection<T>(this IEnumerable<T> source)
    {
        _ = source ?? throw new ArgumentNullException(nameof(source));
        if (source is ReadOnlyCollection<T> readOnlyCollection)
        {
            return readOnlyCollection;
        }
        if (source is IList<T> list)
        {
            return new ReadOnlyCollection<T>(list);
        }
        return new ReadOnlyCollection<T>(source.ToList());
    }

    /// <summary>
    /// Projects <paramref name="source"/> into a read-only dictionary using the supplied key and element selectors.
    /// </summary>
    /// <remarks>The projection is materialized immediately. Duplicate keys cause <see cref="ArgumentException"/>
    /// to be thrown by the underlying dictionary construction, and the returned wrapper rejects modifications.</remarks>
    /// <typeparam name="TSource">The element type of the source sequence.</typeparam>
    /// <typeparam name="TKey">The non-null key type.</typeparam>
    /// <typeparam name="TElement">The value type.</typeparam>
    /// <param name="source">The sequence used to build the dictionary.</param>
    /// <param name="keySelector">Extracts a unique key from each element.</param>
    /// <param name="elementSelector">Maps each element to its dictionary value.</param>
    /// <returns>A read-only dictionary populated from the projected key-value pairs.</returns>
    public static ReadOnlyDictionary<TKey, TElement> ToReadOnlyDictionary<TSource, TKey, TElement>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector)
        where TKey : notnull
    {
        var dict = source.ToDictionary(keySelector, elementSelector);

        return new ReadOnlyDictionary<TKey, TElement>(dict);
    }

#if !NETCOREAPP3_1_OR_GREATER

    /// <summary>
    /// Partitions <paramref name="targets"/> into consecutive chunks of at most <paramref name="segmentSize"/> elements.
    /// </summary>
    /// <typeparam name="TSource">The element type of the source sequence.</typeparam>
    /// <param name="targets">The sequence to partition.</param>
    /// <param name="segmentSize">The maximum number of elements in each chunk.</param>
    /// <returns>A deferred sequence of chunks, each yielding up to <paramref name="segmentSize"/> elements.</returns>
    /// <remarks>Returns an empty sequence when <paramref name="targets"/> is <see langword="null"/> or <paramref name="segmentSize"/> is less than one.</remarks>
    public static IEnumerable<IEnumerable<TSource>> Chunk<TSource>(this IEnumerable<TSource> targets, int segmentSize)
    {
        if (targets is null || segmentSize < 1)
        {
            yield break;
        }

        using var enumer = targets.GetEnumerator();

        while (enumer.MoveNext())
        {
            yield return InnerChunk<TSource>(enumer, segmentSize);
        }

        static IEnumerable<T> InnerChunk<T>(IEnumerator<T> enumerator, int sengmetSize)
        {
            int index = 0;

            do
            {
                yield return enumerator.Current;

                if (++index >= sengmetSize)
                {
                    yield break;
                }

            } while (enumerator.MoveNext());
        }
    }

    /// <summary>
    /// Returns the element of <paramref name="source"/> whose projected key is greatest according to the specified comparer.
    /// </summary>
    /// <typeparam name="TSource">The element type of the source sequence.</typeparam>
    /// <typeparam name="TKey">The type of the projected comparison key.</typeparam>
    /// <param name="source">The sequence to search.</param>
    /// <param name="keySelector">Extracts the comparison key from each element.</param>
    /// <param name="comparer">The key comparer to use, or <see langword="null"/> for <see cref="Comparer{T}.Default"/>.</param>
    /// <returns>The element with the greatest key.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/> or <paramref name="keySelector"/> is <see langword="null"/>, or when <paramref name="source"/> contains no elements.</exception>
    /// <remarks>For reference-type keys, null keys are ignored while searching for the maximum; if every key is null, the first element is returned.</remarks>
    public static TSource? MaxBy<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IComparer<TKey>? comparer = null)
    {
        _ = source ?? throw new ArgumentNullException(nameof(source));
        _ = keySelector ?? throw new ArgumentNullException(nameof(keySelector));

        comparer ??= Comparer<TKey>.Default;

        using IEnumerator<TSource> e = source.GetEnumerator();

        if (e.MoveNext() == false)
        {
            throw new ArgumentNullException("source contains no elements");
        }

        TSource value = e.Current;
        TKey key = keySelector(value);

        if (default(TKey) is null)
        {
            if (key is null)
            {
                TSource firstValue = value;

                do
                {
                    if (e.MoveNext() == false)
                    {
                        return firstValue;
                    }

                    value = e.Current;
                    key = keySelector(value);
                } while (key is null);
            }

            while (e.MoveNext())
            {
                TSource nextValue = e.Current;
                TKey nextKey = keySelector(nextValue);
                if (nextKey is not null && comparer.Compare(nextKey, key) > 0)
                {
                    key = nextKey;
                    value = nextValue;
                }
            }
        }
        else
        {
            if (comparer == Comparer<TKey>.Default)
            {
                while (e.MoveNext())
                {
                    TSource nextValue = e.Current;
                    TKey nextKey = keySelector(nextValue);
                    if (Comparer<TKey>.Default.Compare(nextKey, key) > 0)
                    {
                        key = nextKey;
                        value = nextValue;
                    }
                }
            }
            else
            {
                while (e.MoveNext())
                {
                    TSource nextValue = e.Current;
                    TKey nextKey = keySelector(nextValue);
                    if (comparer.Compare(nextKey, key) > 0)
                    {
                        key = nextKey;
                        value = nextValue;
                    }
                }
            }
        }

        return value;
    }

    /// <summary>
    /// Returns the element of <paramref name="source"/> whose projected key is smallest according to the specified comparer.
    /// </summary>
    /// <typeparam name="TSource">The element type of the source sequence.</typeparam>
    /// <typeparam name="TKey">The type of the projected comparison key.</typeparam>
    /// <param name="source">The sequence to search.</param>
    /// <param name="keySelector">Extracts the comparison key from each element.</param>
    /// <param name="comparer">The key comparer to use, or <see langword="null"/> for <see cref="Comparer{T}.Default"/>.</param>
    /// <returns>The element with the smallest key.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/> or <paramref name="keySelector"/> is <see langword="null"/>, or when <paramref name="source"/> contains no elements.</exception>
    /// <remarks>For reference-type keys, null keys are ignored while searching for the minimum; if every key is null, the first element is returned.</remarks>
    public static TSource? MinBy<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IComparer<TKey>? comparer = null)
    {
        _ = source ?? throw new ArgumentNullException(nameof(source));
        _ = keySelector ?? throw new ArgumentNullException(nameof(keySelector));

        comparer ??= Comparer<TKey>.Default;

        using IEnumerator<TSource> e = source.GetEnumerator();

        if (e.MoveNext() == false)
        {
            throw new ArgumentNullException("source contains no elements");
        }

        TSource value = e.Current;
        TKey key = keySelector(value);

        if (default(TKey) is null)
        {
            if (key is null)
            {
                TSource firstValue = value;

                do
                {
                    if (!e.MoveNext())
                    {
                        return firstValue;
                    }

                    value = e.Current;
                    key = keySelector(value);
                } while (key is null);
            }

            while (e.MoveNext())
            {
                TSource nextValue = e.Current;
                TKey nextKey = keySelector(nextValue);
                if (nextKey is not null && comparer.Compare(nextKey, key) < 0)
                {
                    key = nextKey;
                    value = nextValue;
                }
            }
        }
        else
        {
            if (comparer == Comparer<TKey>.Default)
            {
                while (e.MoveNext())
                {
                    TSource nextValue = e.Current;
                    TKey nextKey = keySelector(nextValue);
                    if (Comparer<TKey>.Default.Compare(nextKey, key) < 0)
                    {
                        key = nextKey;
                        value = nextValue;
                    }
                }
            }
            else
            {
                while (e.MoveNext())
                {
                    TSource nextValue = e.Current;
                    TKey nextKey = keySelector(nextValue);
                    if (comparer.Compare(nextKey, key) < 0)
                    {
                        key = nextKey;
                        value = nextValue;
                    }
                }
            }
        }

        return value;
    }
#endif

    /// <summary>
    /// Removes all elements from a producer-consumer collection by repeatedly calling <see cref="IProducerConsumerCollection{T}.TryTake"/>.
    /// </summary>
    /// <typeparam name="T">The element type of the collection.</typeparam>
    /// <param name="source">The collection to drain; no action is taken when it is <see langword="null"/> or already empty.</param>
    public static void Clear<T>(this IProducerConsumerCollection<T> source)
    {
        if (source is null || source.Count == 0)
        {
            return;
        }

        while (source.TryTake(out _)) { }
    }

    /// <summary>
    /// Appends the supplied array elements to <paramref name="sources"/>.
    /// </summary>
    /// <typeparam name="Target">The element type of the collection.</typeparam>
    /// <param name="sources">The collection that receives the elements.</param>
    /// <param name="targets">The elements to append.</param>
    /// <remarks>The method returns without modifying the collection when <paramref name="sources"/> is <see langword="null"/>, <paramref name="targets"/> is <see langword="null"/>, or <paramref name="targets"/> is empty.</remarks>
    public static void AddRange<Target>(this Collection<Target> sources, params Target[] targets)
    {
        if (sources is null || targets is null || targets.Length == 0)
        {
            return;
        }

        for (int i = 0; i < targets.Length; i++)
        {
            sources.Add(targets[i]);
        }
    }

    /// <summary>
    /// Appends every element from <paramref name="targets"/> to <paramref name="sources"/>.
    /// </summary>
    /// <typeparam name="Target">The element type of the collections.</typeparam>
    /// <param name="sources">The collection that receives the elements.</param>
    /// <param name="targets">The sequence whose elements are appended.</param>
    /// <remarks>The method returns without modifying the collection when <paramref name="sources"/> or <paramref name="targets"/> is <see langword="null"/>.</remarks>
    public static void AddRange<Target>(this Collection<Target> sources, IEnumerable<Target> targets)
    {
        if (sources is null || targets is null)
        {
            return;
        }

        foreach (var item in targets)
        {
            sources.Add(item);
        }
    }

    /// <summary>
    /// Exposes <paramref name="source"/> as an <see cref="IReadOnlyList{T}"/>.
    /// </summary>
    /// <typeparam name="T">The element type of the sequence.</typeparam>
    /// <param name="source">The sequence to expose as a read-only list.</param>
    /// <returns>A read-only list over <paramref name="source"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/> is <see langword="null"/>.</exception>
    /// <remarks>An <see cref="IList{T}"/> is wrapped without copying; other sequences are copied into a new array first.</remarks>
    public static IReadOnlyList<T> ToReadOnlyList<T>(this IEnumerable<T> source)
    {
        _ = source ?? throw new ArgumentNullException(nameof(source));

        if (source is IList<T> list2)
        {
            return new ReadOnlyCollection<T>(list2);
        }

        return new ReadOnlyCollection<T>(source.ToArray());
    }

    /// <summary>
    /// Exposes a sequence of key-value pairs as an <see cref="IReadOnlyDictionary{TKey, TValue}"/>.
    /// </summary>
    /// <typeparam name="TKey">The non-null key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="dict">The dictionary or sequence of key-value pairs to expose.</param>
    /// <returns>A read-only dictionary containing the pairs from <paramref name="dict"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="dict"/> is <see langword="null"/>.</exception>
    /// <remarks>An existing read-only dictionary is returned unchanged, an <see cref="IDictionary{TKey, TValue}"/> is wrapped directly,
    /// and any other sequence is materialized into a new dictionary.</remarks>
    public static IReadOnlyDictionary<TKey, TValue> ToReadOnlayDictionary<TKey, TValue>(this IEnumerable<KeyValuePair<TKey, TValue>> dict)
        where TKey : notnull
    {
        _ = dict ?? throw new ArgumentNullException(nameof(dict));

        if (dict is IReadOnlyDictionary<TKey, TValue> read)
        {
            return read;
        }

        if (dict is IDictionary<TKey, TValue> dics)
        {
            return new ReadOnlyDictionary<TKey, TValue>(dics);
        }

        return new ReadOnlyDictionary<TKey, TValue>(dict.ToDictionary(x => x.Key, x => x.Value));
    }

    /// <summary>
    /// Returns the element at a zero-based or end-relative index in <paramref name="sources"/>.
    /// </summary>
    /// <typeparam name="TSource">The element type of the list.</typeparam>
    /// <param name="sources">The list to index.</param>
    /// <param name="index">A zero-based index, or a negative offset counted backward from the end of the list.</param>
    /// <returns>The element at the resolved position.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="sources"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="index"/> resolves to a position outside the list.</exception>
    /// <remarks>A value of <c>-1</c> refers to the last element, <c>-2</c> to the second-to-last element, and so on.</remarks>
    public static TSource At<TSource>(this IList<TSource> sources, int index)
    {
        _ = sources ?? throw new ArgumentNullException(nameof(sources));

        if (index >= 0)
        {
            _ = index >= sources.Count ? throw new ArgumentOutOfRangeException(nameof(index)) : 0;

            return sources[index];
        }

        var newIndex = index + sources.Count;

        _ = (newIndex) < 0 ? throw new ArgumentOutOfRangeException(nameof(index)) : 0;

        return sources[newIndex];
    }

    /// <summary>
    /// Returns the element at a zero-based or end-relative index in the read-only list <paramref name="sources"/>.
    /// </summary>
    /// <typeparam name="TSource">The element type of the list.</typeparam>
    /// <param name="sources">The read-only list to index.</param>
    /// <param name="index">A zero-based index, or a negative offset counted backward from the end of the list.</param>
    /// <returns>The element at the resolved position.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="sources"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="index"/> resolves to a position outside the list.</exception>
    /// <remarks>A value of <c>-1</c> refers to the last element, <c>-2</c> to the second-to-last element, and so on.</remarks>
    public static TSource At<TSource>(this IReadOnlyList<TSource> sources, int index)
    {
        _ = sources ?? throw new ArgumentNullException(nameof(sources));

        if (index >= 0)
        {
            _ = index >= sources.Count ? throw new ArgumentOutOfRangeException(nameof(index)) : 0;

            return sources[index];
        }

        var newIndex = index + sources.Count;

        _ = (newIndex) < 0 ? throw new ArgumentOutOfRangeException(nameof(index)) : 0;

        return sources[newIndex];
    }

    /// <summary>
    /// Returns the element at a zero-based or end-relative index in <paramref name="sources"/>.
    /// </summary>
    /// <typeparam name="TSource">The element type of the array.</typeparam>
    /// <param name="sources">The array to index.</param>
    /// <param name="index">A zero-based index, or a negative offset counted backward from the end of the array.</param>
    /// <returns>The element at the resolved position.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="sources"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="index"/> resolves to a position outside the array.</exception>
    /// <remarks>A value of <c>-1</c> refers to the last element, <c>-2</c> to the second-to-last element, and so on.</remarks>
    public static TSource At<TSource>(this TSource[] sources, int index)
    {
        _ = sources ?? throw new ArgumentNullException(nameof(sources));

        if (index >= 0)
        {
            _ = index >= sources.Length ? throw new ArgumentOutOfRangeException(nameof(index)) : 0;

            return sources[index];
        }

        var newIndex = index + sources.Length;

        _ = (newIndex) < 0 ? throw new ArgumentOutOfRangeException(nameof(index)) : 0;

        return sources[newIndex];
    }
}
