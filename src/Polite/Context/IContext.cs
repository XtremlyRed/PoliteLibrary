using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;

namespace Polite;

/// <summary>
/// Defines type-safe storage and retrieval of values, either by type or by string key.
/// </summary>
/// <remarks>
/// Implementations expose generic methods for storing and retrieving values by type or by key, including
/// non-throwing attempts to retrieve a value. Type parameters are constrained to non-nullable types. Callers
/// must supply non-null keys and values wherever the method signatures require it.
/// </remarks>
public interface IContext
{
    /// <summary>
    /// Gets the stored value associated with type <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The non-nullable type used to identify and return the value.</typeparam>
    /// <returns>The stored value of type <typeparamref name="T"/>.</returns>
    T GetValue<T>()
        where T : notnull;

    /// <summary>
    /// Stores <paramref name="value"/> under its own type.
    /// </summary>
    /// <typeparam name="T">The non-nullable type used as the storage key.</typeparam>
    /// <param name="value">The non-null value to store.</param>
    void SetValue<T>(T value)
        where T : notnull;

    /// <summary>
    /// Attempts to retrieve the value stored under type <typeparamref name="T"/> without throwing when it is absent.
    /// </summary>
    /// <typeparam name="T">The type used to look up the value.</typeparam>
    /// <param name="value">Receives the stored value when found; otherwise the default value of <typeparamref name="T"/>.</param>
    /// <returns><see langword="true"/> when a matching value was found; otherwise <see langword="false"/>.</returns>
    bool TryGetValue<T>(out T value);

    /// <summary>
    /// Gets the value associated with <paramref name="key"/> as type <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The non-nullable type used to identify and return the value.</typeparam>
    /// <param name="key">The non-null key whose associated value is retrieved.</param>
    /// <returns>The value associated with <paramref name="key"/> of type <typeparamref name="T"/>.</returns>
    T GetValue<T>(string key)
        where T : notnull;

    /// <summary>
    /// Stores <paramref name="value"/> under <paramref name="key"/>.
    /// </summary>
    /// <typeparam name="T">The non-nullable type of the stored value.</typeparam>
    /// <param name="key">The non-null key to associate with the value.</param>
    /// <param name="value">The non-null value to store under <paramref name="key"/>.</param>
    void SetValue<T>(string key, T value)
        where T : notnull;

    /// <summary>
    /// Attempts to retrieve the value stored under <paramref name="key"/> without throwing when the key is missing.
    /// </summary>
    /// <typeparam name="T">The type used to identify the stored value.</typeparam>
    /// <param name="key">The non-null key whose value is retrieved.</param>
    /// <param name="value">Receives the value stored under <paramref name="key"/> when found; otherwise the default value of <typeparamref name="T"/>.
    /// This parameter is passed uninitialized.</param>
    /// <returns><see langword="true"/> when the key was found and the value was retrieved; otherwise <see langword="false"/>.</returns>
    bool TryGetValue<T>(string key, out T value);
}

/// <summary>
/// Provides the default context for accessing contextual data and services during an operation.
/// </summary>
/// <remarks>
/// Use this class to access data, configuration, or services shared across the current operation or request.
/// It derives from <see cref="ContextBase"/> and implements <see cref="IContext"/> to offer a consistent
/// context abstraction for components.
/// </remarks>
public class Context : ContextBase, IContext { }

/// <summary>
/// Supplies the core implementation for contexts that store and retrieve values by type or by string key, and
/// serves as a base class for custom context implementations.
/// </summary>
/// <remarks>
/// Do not use this abstract class directly. It defines the core mechanisms for associating values with types or
/// string keys and supports both read and write operations. Derived types should add proper disposal behavior
/// when they own resources. Value storage and retrieval are thread-safe. User code should interact with derived
/// context types instead of accessing members of this class directly.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public abstract class ContextBase : IContext
{
    /// <summary>
    /// Stores values keyed by their runtime type. Hidden from the debugger.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly ConcurrentDictionary<Type, object> typeCaches = new();

    /// <summary>
    /// Stores values keyed by string key. Hidden from the debugger.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly ConcurrentDictionary<string, object> keyCaches = new();

    /// <summary>
    /// Gets the value stored under type <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The non-nullable reference or value type used to look up the value.</typeparam>
    /// <returns>The stored value of type <typeparamref name="T"/>.</returns>
    /// <exception cref="ObjectDisposedException">Thrown when the context has been disposed.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no value of type <typeparamref name="T"/> is stored in the context.</exception>
    public virtual T GetValue<T>()
        where T : notnull
    {
        _ = typeCaches ?? throw new ObjectDisposedException(nameof(typeCaches));

        return typeCaches.TryGetValue(typeof(T), out object? cacheValue) && cacheValue is T target ? target : throw new InvalidOperationException($"no valid data matched from context by:{typeof(T).FullName}");
    }

    /// <summary>
    /// Gets the value stored under <paramref name="key"/> as type <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The non-nullable type of the value to retrieve.</typeparam>
    /// <param name="key">The key whose value is retrieved. It cannot be null, empty, or whitespace.</param>
    /// <returns>The value associated with <paramref name="key"/> as type <typeparamref name="T"/>.</returns>
    /// <exception cref="ObjectDisposedException">Thrown when the context has been disposed.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="key"/> is null, empty, or whitespace.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no value of type <typeparamref name="T"/> is stored under <paramref name="key"/>.</exception>
    public virtual T GetValue<T>(string key)
        where T : notnull
    {
        _ = keyCaches ?? throw new ObjectDisposedException(nameof(typeCaches));

        return string.IsNullOrWhiteSpace(key) ? throw new ArgumentException("toke is null or empty")
            : keyCaches.TryGetValue(key, out object? cacheValue) && cacheValue is T target ? target
            : throw new InvalidOperationException($"no valid data matched from context by:{key}");
    }

    /// <summary>
    /// Stores <paramref name="value"/> under type <typeparamref name="T"/>, replacing any existing value.
    /// </summary>
    /// <typeparam name="T">The non-nullable type used as the storage key.</typeparam>
    /// <param name="value">The non-null value to store.</param>
    /// <exception cref="ObjectDisposedException">Thrown when the underlying storage has been disposed.</exception>
    public void SetValue<T>(T value)
        where T : notnull
    {
        _ = typeCaches ?? throw new ObjectDisposedException(nameof(typeCaches));

        Type dataType = typeof(T);

        typeCaches[dataType] = value;
    }

    /// <summary>
    /// Stores <paramref name="value"/> under <paramref name="key"/>, replacing any existing value for that key.
    /// </summary>
    /// <typeparam name="T">The non-nullable type of the stored value.</typeparam>
    /// <param name="key">The key associated with the value. It cannot be null, empty, or whitespace.</param>
    /// <param name="value">The value to store under <paramref name="key"/>.</param>
    /// <exception cref="ObjectDisposedException">Thrown when the underlying storage has been disposed.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="key"/> is null, empty, or whitespace.</exception>
    public void SetValue<T>(string key, T value)
        where T : notnull
    {
        _ = keyCaches ?? throw new ObjectDisposedException(nameof(typeCaches));

        _ = string.IsNullOrWhiteSpace(key) ? throw new ArgumentException("key is null or empty") : 1;

        keyCaches[key] = value;
    }

    /// <summary>
    /// Attempts to get the value stored under type <typeparamref name="T"/> without throwing when it is absent.
    /// </summary>
    /// <typeparam name="T">The type used to look up the stored value.</typeparam>
    /// <param name="value">Receives the stored value when found; otherwise the default value of <typeparamref name="T"/>.</param>
    /// <returns><see langword="true"/> when a value of type <typeparamref name="T"/> was found; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ObjectDisposedException">Thrown when the underlying storage has been disposed.</exception>
    public virtual bool TryGetValue<T>(out T value)
    {
        _ = typeCaches ?? throw new ObjectDisposedException(nameof(typeCaches));

        if (typeCaches.TryGetValue(typeof(T), out object? cacheValue) && cacheValue is T target)
        {
            value = target;
            return true;
        }

        value = default!;
        return false;
    }

    /// <summary>
    /// Attempts to get the value stored under <paramref name="key"/> as type <typeparamref name="T"/> without throwing when the key is missing.
    /// </summary>
    /// <remarks>
    /// When <paramref name="key"/> exists but its value is not of type <typeparamref name="T"/>, the method returns
    /// <see langword="false"/> and sets <paramref name="value"/> to the default value of <typeparamref name="T"/>.
    /// </remarks>
    /// <typeparam name="T">The type used to identify the stored value.</typeparam>
    /// <param name="key">The key whose value is retrieved. It cannot be null, empty, or whitespace.</param>
    /// <param name="value">Receives the value stored under <paramref name="key"/> when found and compatible with
    /// <typeparamref name="T"/>; otherwise the default value of <typeparamref name="T"/>.</param>
    /// <returns><see langword="true"/> when an entry exists for <paramref name="key"/> and its value is of type
    /// <typeparamref name="T"/>; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ObjectDisposedException">Thrown when the underlying storage has been disposed.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="key"/> is null, empty, or whitespace.</exception>
    public virtual bool TryGetValue<T>(string key, out T value)
    {
        _ = keyCaches ?? throw new ObjectDisposedException(nameof(typeCaches));

        _ = string.IsNullOrWhiteSpace(key) ? throw new ArgumentException("key is null or empty") : 1;

        if (keyCaches.TryGetValue(key, out object? cacheValue) && cacheValue is T target)
        {
            value = target;
            return true;
        }

        value = default!;
        return false;
    }

    #region override object

    /// <summary>
    /// Determines whether <paramref name="obj"/> is equal to the current instance.
    /// </summary>
    /// <param name="obj">The object to compare with the current instance.</param>
    /// <returns><see langword="true"/> when <paramref name="obj"/> is equal to the current instance; otherwise <see langword="false"/>.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public override bool Equals(object? obj)
    {
        return base.Equals(obj);
    }

    /// <summary>
    /// Computes the default hash code for the current instance.
    /// </summary>
    /// <returns>A hash code for the current instance.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    /// <summary>
    /// Gets a string representation of the current instance.
    /// </summary>
    /// <returns>A string that represents the current instance.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public override string? ToString()
    {
        return base.ToString();
    }

    #endregion
}
