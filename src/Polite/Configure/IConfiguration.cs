namespace Polite;

/// <summary>
/// Contract for reading, writing, and refreshing typed values in a configuration store.
/// </summary>
/// <remarks>
/// A key can be a hierarchical path whose segments are separated by dots. Implementations decide how values
/// are serialized and persisted, and they expose the resulting store through the members of this interface.
/// </remarks>
public interface IConfiguration
{
    /// <summary>
    /// Retrieves the value stored under a key and converts it to the requested type.
    /// </summary>
    /// <typeparam name="T">The type into which the stored value is converted.</typeparam>
    /// <param name="key">The dot-separated key path that identifies the configuration value.</param>
    /// <returns>
    /// The converted value when the key exists and can be represented as <typeparamref name="T"/>;
    /// otherwise, the default value of <typeparamref name="T"/> as defined by the implementation.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="key"/> is null, empty, whitespace, or invalid.</exception>
    /// <exception cref="ObjectDisposedException">Thrown when the configuration instance has already been disposed.</exception>
    public T Read<T>(string key);

    /// <summary>
    /// Converts a typed value to its stored form and assigns it to the specified key.
    /// </summary>
    /// <typeparam name="T">The type of the value being stored.</typeparam>
    /// <param name="key">The dot-separated key path that identifies the destination entry.</param>
    /// <param name="value">The value to convert and persist in the configuration store.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="key"/> is null, empty, whitespace, or invalid.</exception>
    /// <exception cref="ObjectDisposedException">Thrown when the configuration instance has already been disposed.</exception>
    public void Write<T>(string key, T value);

    /// <summary>
    /// Gets a stored value, or persists and returns a fallback value when the key is absent.
    /// </summary>
    /// <typeparam name="T">The type used for both reading and writing the configuration value.</typeparam>
    /// <param name="key">The dot-separated key path that identifies the configuration entry.</param>
    /// <param name="value">The default value that is stored and returned when the key is not present.</param>
    /// <returns>
    /// The converted existing value when the key is found; otherwise, <paramref name="value"/> after that value
    /// has been written under <paramref name="key"/>.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="key"/> is null, empty, whitespace, or invalid.</exception>
    /// <exception cref="ObjectDisposedException">Thrown when the configuration instance has already been disposed.</exception>
    public T Read<T>(string key, T value);

    /// <summary>
    /// Rebuilds the in-memory configuration snapshot from the underlying persistent store.
    /// </summary>
    /// <remarks>
    /// Implementations should keep the previous snapshot active until the backing store has been read and
    /// validated successfully, then swap in the refreshed state.
    /// </remarks>
    /// <exception cref="ObjectDisposedException">Thrown when the configuration instance has already been disposed.</exception>
    public void Reload();
}