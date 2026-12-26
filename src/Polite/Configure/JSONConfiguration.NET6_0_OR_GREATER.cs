#if NET6_0_OR_GREATER

using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Polite.Configure;

/// <summary>
/// Implements a thread-safe, JSON-file-backed store for typed configuration values using System.Text.Json.
/// </summary>
/// <remarks>
/// A configuration key is a dot-separated path into the JSON document. Scalar values are read and written
/// through type converters with invariant-culture formatting. When automatic monitoring is enabled, external
/// file changes are observed and the in-memory document is reloaded.
/// </remarks>
[DebuggerDisplay("{GetDebuggerDisplay()}")]
internal class JSONConfiguration : IConfiguration, IDisposable
{
    /// <summary>
    /// Holds the shared serializer options that produce indented JSON without escaping non-ASCII characters.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private static readonly JsonSerializerOptions serializerOptions = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>
    /// Coordinates concurrent reads, writes, reloads, and disposal of the JSON document.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly ReaderWriterLockSlim readerWriterLockSlim = new();

    /// <summary>
    /// Watches the backing JSON file when automatic monitoring is enabled.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private FileSystemWatcher? watcher;

    /// <summary>
    /// Indicates the disposal state of the instance; any value greater than zero marks it as disposed.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    internal int status;

    /// <summary>
    /// Holds the JSON document snapshot that is currently exposed to readers.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private JsonObject jsonNode = null!;

    /// <summary>
    /// Stores the full file system path of the JSON configuration file.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private string configureFileName;

    /// <summary>
    /// Creates a configuration instance that reads from and writes to the given JSON file.
    /// </summary>
    /// <param name="configPath">The JSON file that stores and loads the configuration document.</param>
    /// <param name="autoMonitor">
    /// <see langword="true"/> to reload the document automatically when the file changes;
    /// <see langword="false"/> to skip file-system monitoring.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="configPath"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when the existing file does not contain a valid configuration object.</exception>
    internal JSONConfiguration(FileInfo configPath, bool autoMonitor = true)
    {
        _ = configPath ?? throw new ArgumentNullException(nameof(configPath));

        configureFileName = configPath.FullName;

        if (configPath.Directory != null && !configPath.Directory.Exists)
        {
            configPath.Directory.Create();
        }

        if (configPath.Exists)
        {
            string jsonText = File.ReadAllText(configureFileName, System.Text.Encoding.UTF8);

            if (string.IsNullOrWhiteSpace(jsonText) == false)
            {
                jsonNode = JSONNodeHelper.Deserialize(jsonText);
            }
        }

        jsonNode ??= new JsonObject();

        if (!autoMonitor)
        {
            return;
        }

        watcher = new FileSystemWatcher(configPath.DirectoryName!, configPath.Name)
        {
            IncludeSubdirectories = false,
            EnableRaisingEvents = true,
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
        };
        watcher.Changed += Watcher_Changed;
    }

    /// <summary>
    /// Looks up a key in the JSON document and converts the stored scalar to the requested type.
    /// </summary>
    /// <typeparam name="T">The target type of the value conversion.</typeparam>
    /// <param name="key">The dot-separated path of the JSON property to read.</param>
    /// <returns>
    /// The converted value when the key exists and yields a value of <typeparamref name="T"/>; otherwise,
    /// the default value of <typeparamref name="T"/>.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="key"/> is null, empty, or whitespace.</exception>
    /// <exception cref="ObjectDisposedException">Thrown when the instance has already been disposed.</exception>
    public T Read<T>(string key)
    {
        ValidateKey(key);
        DisposedCheck();

        using ReaderWriterLockSlimExtensions.ReaderWriterLockSlimToken _ = readerWriterLockSlim.UseReadLock();
        DisposedCheck();

        return JSONNodeHelper.TryGetNode(jsonNode, key, out JsonNode? keyNode) && JSONNodeHelper.TryGetScalarText(keyNode, out string? text) ? ConvertFromString<T>(text!) : default!;
    }

    /// <summary>
    /// Returns an existing configuration value, or writes and returns a fallback value when the key is absent.
    /// </summary>
    /// <typeparam name="T">The type used for reading and persisting the value.</typeparam>
    /// <param name="key">The dot-separated path of the JSON property to read or create.</param>
    /// <param name="value">The fallback value written to the file when the key is not found.</param>
    /// <returns>
    /// The converted value stored under the key, or <paramref name="value"/> after it has been persisted because
    /// the key was missing.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="key"/> is null, empty, or whitespace.</exception>
    /// <exception cref="ObjectDisposedException">Thrown when the instance has already been disposed.</exception>
    public T Read<T>(string key, T value)
    {
        ValidateKey(key);
        DisposedCheck();

        using ReaderWriterLockSlimExtensions.ReaderWriterLockSlimToken _ = readerWriterLockSlim.UseWriteLock();
        DisposedCheck();

        if (JSONNodeHelper.TryGetNode(jsonNode, key, out JsonNode? keyNode) == false)
        {
            WriteCore(key, value);
            return value;
        }

        return JSONNodeHelper.TryGetScalarText(keyNode, out string? text) ? ConvertFromString<T>(text!) : default!;
    }

    /// <summary>
    /// Stores a typed value under the specified configuration key and saves the updated document.
    /// </summary>
    /// <typeparam name="T">The type of the value to convert and store.</typeparam>
    /// <param name="key">The dot-separated path of the JSON property to update.</param>
    /// <param name="value">The value to write into the JSON document.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="key"/> is null, empty, or whitespace.</exception>
    /// <exception cref="ObjectDisposedException">Thrown when the instance has already been disposed.</exception>
    public void Write<T>(string key, T value)
    {
        ValidateKey(key);
        DisposedCheck();

        using ReaderWriterLockSlimExtensions.ReaderWriterLockSlimToken _ = readerWriterLockSlim.UseWriteLock();
        DisposedCheck();

        WriteCore(key, value);
    }

    /// <summary>Writes a value into the JSON tree and saves the document; the caller must already hold the write lock.</summary>
    /// <typeparam name="T">The type that determines how the value is converted for storage.</typeparam>
    /// <param name="key">The dot-separated JSON property path to update.</param>
    /// <param name="value">The value to store, or <see langword="null"/> to store a JSON null token.</param>
    private void WriteCore<T>(string key, T value)
    {
        string[] keys = JSONNodeHelper.GetKeys(key);
        JsonObject parent = jsonNode;

        for (int i = 0; i < keys.Length - 1; i++)
        {
            if (parent.TryGetPropertyValue(keys[i], out JsonNode? child) == false || child is not JsonObject childObject)
            {
                childObject = new JsonObject();
                parent[keys[i]] = childObject;
            }

            parent = childObject;
        }

        parent[keys[^1]] = CreateValueNode(value);

        string jsonText = jsonNode.ToJsonString(serializerOptions);
        File.WriteAllText(configureFileName, jsonText, System.Text.Encoding.UTF8);
    }

    /// <summary>Creates the JSON node that represents a stored value.</summary>
    /// <typeparam name="T">The declared type of the value being stored.</typeparam>
    /// <param name="value">The value to represent in the JSON document.</param>
    /// <returns>
    /// A JSON string node for string-like types, a primitive JSON node for other values, or
    /// <see langword="null"/> when <paramref name="value"/> is <see langword="null"/>.
    /// </returns>
    /// <exception cref="FormatException">Thrown when a numeric value is NaN or infinite.</exception>
    private static JsonNode? CreateValueNode<T>(T value)
    {
        if (value is null)
        {
            return null;
        }

        if (IsStringLikeType(typeof(T)))
        {
            return JsonValue.Create(Convert.ToString(value, CultureInfo.InvariantCulture));
        }

        TypeConverter converter = TypeDescriptor.GetConverter(typeof(T));
        return JsonNode.Parse(ConvertPrimitiveToString(value, converter));
    }

    /// <summary>Converts a scalar text value into the requested type using the invariant culture.</summary>
    /// <typeparam name="T">The target type of the conversion.</typeparam>
    /// <param name="value">The scalar text read from the JSON document.</param>
    /// <returns>The converted value, or the default value of <typeparamref name="T"/> when conversion does not yield that type.</returns>
    private static T ConvertFromString<T>(string value)
    {
        TypeConverter converter = TypeDescriptor.GetConverter(typeof(T));
        return converter.ConvertFromString(null, CultureInfo.InvariantCulture, value) is T target ? target : default!;
    }

    /// <summary>Checks whether a value type should be serialized as a JSON string rather than a primitive token.</summary>
    /// <param name="type">The declared type, which may be a nullable value type.</param>
    /// <returns><see langword="true"/> for supported string-like types and enum types; otherwise <see langword="false"/>.</returns>
    private static bool IsStringLikeType(Type type)
    {
        Type underlyingType = Nullable.GetUnderlyingType(type) ?? type;
        return underlyingType == typeof(string) || underlyingType == typeof(char) || underlyingType == typeof(DateTime) || underlyingType == typeof(DateTimeOffset) || underlyingType == typeof(TimeSpan) || underlyingType == typeof(Guid) || underlyingType.IsEnum;
    }

    /// <summary>Converts a value that is not serialized as a JSON string into its primitive text representation.</summary>
    /// <typeparam name="T">The declared type of the value being formatted.</typeparam>
    /// <param name="value">The value to format for JSON storage.</param>
    /// <param name="converter">The type converter used when no specialized formatter applies.</param>
    /// <returns>The invariant-culture text representation of the value.</returns>
    private static string ConvertPrimitiveToString<T>(T value, TypeConverter converter)
    {
        Type type = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);

        return Type.GetTypeCode(type) switch
        {
            TypeCode.Boolean => Convert.ToBoolean(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture).ToLowerInvariant(),
            TypeCode.Double => SerializeFiniteNumber(Convert.ToDouble(value, CultureInfo.InvariantCulture), "R"),
            TypeCode.Single => SerializeFiniteNumber(Convert.ToSingle(value, CultureInfo.InvariantCulture), "R"),
            TypeCode.Decimal or TypeCode.Byte or TypeCode.SByte or TypeCode.Int16 or TypeCode.UInt16 or TypeCode.Int32 or TypeCode.UInt32 or TypeCode.Int64 or TypeCode.UInt64 => Convert.ToString(value, CultureInfo.InvariantCulture)!,
            _ => converter.ConvertToString(null, CultureInfo.InvariantCulture, value)!,
        };
    }

    /// <summary>Serializes a finite double-precision value using the specified invariant-culture format.</summary>
    /// <param name="value">The double value to format.</param>
    /// <param name="format">The standard or custom numeric format string.</param>
    /// <returns>The formatted invariant-culture number text.</returns>
    /// <exception cref="FormatException">Thrown when <paramref name="value"/> is NaN or infinite.</exception>
    private static string SerializeFiniteNumber(double value, string format)
    {
        return double.IsNaN(value) || double.IsInfinity(value) ? throw new FormatException("JSON cannot represent NaN or infinity.") : value.ToString(format, CultureInfo.InvariantCulture);
    }

    /// <summary>Serializes a finite single-precision value using the specified invariant-culture format.</summary>
    /// <param name="value">The float value to format.</param>
    /// <param name="format">The standard or custom numeric format string.</param>
    /// <returns>The formatted invariant-culture number text.</returns>
    /// <exception cref="FormatException">Thrown when <paramref name="value"/> is NaN or infinite.</exception>
    private static string SerializeFiniteNumber(float value, string format)
    {
        return float.IsNaN(value) || float.IsInfinity(value) ? throw new FormatException("JSON cannot represent NaN or infinity.") : value.ToString(format, CultureInfo.InvariantCulture);
    }

    /// <summary>Ensures that a configuration key resolves to at least one non-empty path segment.</summary>
    /// <param name="key">The dot-separated key path to validate.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="key"/> contains no path segments.</exception>
    private static void ValidateKey(string key)
    {
        if (JSONNodeHelper.GetKeys(key).Length == 0)
        {
            throw new ArgumentException($"\"{nameof(key)}\" is null or white space or contains no path segments", nameof(key));
        }
    }

    /// <summary>
    /// Replaces the in-memory JSON document with a fresh copy read from the configuration file.
    /// </summary>
    /// <remarks>
    /// The existing snapshot remains in place until the file has been read and parsed without error. The file
    /// watcher also calls this method when a monitored file change is detected.
    /// </remarks>
    /// <exception cref="ObjectDisposedException">Thrown when the instance has already been disposed.</exception>
    public void Reload()
    {
        DisposedCheck();

        using ReaderWriterLockSlimExtensions.ReaderWriterLockSlimToken _ = readerWriterLockSlim.UseWriteLock();
        DisposedCheck();

        string jsonText = File.ReadAllText(configureFileName, System.Text.Encoding.UTF8);
        JsonObject newNode = string.IsNullOrWhiteSpace(jsonText) ? new JsonObject() : JSONNodeHelper.Deserialize(jsonText);

        jsonNode = newNode;
    }

    /// <summary>
    /// Releases the file watcher and lock, then clears the loaded configuration document.
    /// </summary>
    /// <remarks>
    /// The instance is marked as disposed before cleanup begins, allowing concurrent operations to observe the
    /// disposed state. Later calls to configuration members throw <see cref="ObjectDisposedException"/>.
    /// </remarks>
    void IDisposable.Dispose()
    {
        if (Interlocked.Exchange(ref status, 1) != 0)
        {
            return;
        }

        if (Interlocked.Exchange(ref watcher, null) is FileSystemWatcher w)
        {
            w.Changed -= Watcher_Changed;
            w.Dispose();
        }

        using (readerWriterLockSlim.UseWriteLock())
        {
            configureFileName = null!;
            jsonNode = new JsonObject();
        }

        readerWriterLockSlim.Dispose();
    }

    /// <summary>
    /// Responds to a monitored file change by pausing briefly and reloading the JSON document.
    /// </summary>
    /// <param name="sender">The watcher instance that produced the change notification.</param>
    /// <param name="e">Event data describing the changed configuration file.</param>
    /// <remarks>
    /// The brief delay gives the external writer time to finish writing and close the file before it is read.
    /// </remarks>
    private async void Watcher_Changed(object sender, FileSystemEventArgs e)
    {
        await Task.Delay(100);
        if (status > 0)
        {
            return;
        }

        try
        {
            Reload();
        }
        catch (FormatException)
        {
            // Keep the previous valid document when an external write produces temporarily malformed JSON.
        }
        catch (IOException)
        {
            // Keep the previous valid document while the external writer is still closing the file.
        }
        catch (UnauthorizedAccessException)
        {
            // Keep the previous valid document while the file is temporarily locked or inaccessible.
        }
    }

    /// <summary>
    /// Creates the compact diagnostic object shown in the debugger for this configuration.
    /// </summary>
    /// <returns>An anonymous object containing the file name and the current JSON root node.</returns>
    private object GetDebuggerDisplay()
    {
        return new { FileName = Path.GetFileName(configureFileName), Root = jsonNode };
    }

    /// <summary>
    /// Verifies that the instance has not been disposed before a public operation continues.
    /// </summary>
    /// <exception cref="ObjectDisposedException">Thrown when the instance has already been disposed.</exception>
    private void DisposedCheck()
    {
        if (status > 0)
        {
            throw new ObjectDisposedException(GetType().Name);
        }
    }

    /// <summary>Provides key-path navigation plus JSON parsing and scalar access for the internal node model.</summary>
    private static class JSONNodeHelper
    {
        /// <summary>Contains the delimiter characters used when splitting configuration key paths.</summary>
        private static readonly char[] splitChars = ['.'];

        /// <summary>
        /// Breaks a dot-separated key path into its non-empty property name segments.
        /// </summary>
        /// <param name="keyPath">The dot-separated key path to split.</param>
        /// <returns>An array of non-empty path segments, or an empty array for a null or blank path.</returns>
        public static string[] GetKeys(string keyPath)
        {
            return string.IsNullOrWhiteSpace(keyPath) ? [] : keyPath.Split(splitChars, StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>
        /// Walks a dot-separated key path from the root object and reports whether the path resolves to an entry.
        /// </summary>
        /// <param name="root">The root object of the JSON document.</param>
        /// <param name="keyPath">The dot-separated property path to resolve.</param>
        /// <param name="node">
        /// When this method returns <see langword="true"/>, receives the resolved node; the node is
        /// <see langword="null"/> when the path resolves to a JSON null value.
        /// </param>
        /// <returns>
        /// <see langword="true"/> when every path segment exists and intermediate segments are objects;
        /// otherwise <see langword="false"/>.
        /// </returns>
        internal static bool TryGetNode(JsonObject root, string keyPath, out JsonNode? node)
        {
            string[] keys = GetKeys(keyPath);
            JsonNode? current = root;

            for (int i = 0; i < keys.Length; i++)
            {
                if (current is not JsonObject jsonObject || jsonObject.TryGetPropertyValue(keys[i], out JsonNode? child) == false)
                {
                    node = null;
                    return false;
                }

                current = child;
                if (i < keys.Length - 1 && current is not JsonObject)
                {
                    node = null;
                    return false;
                }
            }

            node = current;
            return true;
        }

        /// <summary>
        /// Extracts the scalar text stored in a JSON value node.
        /// </summary>
        /// <param name="node">The node to inspect.</param>
        /// <param name="text">
        /// When this method returns <see langword="true"/>, receives the unescaped string value, the raw text of a
        /// number or Boolean token, or <see langword="null"/> when the value is JSON null.
        /// </param>
        /// <returns>
        /// <see langword="true"/> when the node holds a JSON string, number, or Boolean value; otherwise
        /// <see langword="false"/> for objects, arrays, and JSON null values.
        /// </returns>
        internal static bool TryGetScalarText(JsonNode? node, out string? text)
        {
            text = null;

            if (node is not JsonValue jsonValue)
            {
                return false;
            }

            if (jsonValue.TryGetValue<JsonElement>(out JsonElement element))
            {
                switch (element.ValueKind)
                {
                    case JsonValueKind.String:
                        text = element.GetString();
                        return text is not null;
                    case JsonValueKind.Number:
                    case JsonValueKind.True:
                    case JsonValueKind.False:
                        text = element.GetRawText();
                        return true;
                    default:
                        return false;
                }
            }

            return jsonValue.TryGetValue<string>(out text) && text is not null;
        }

        /// <summary>
        /// Parses a JSON document into its root object and rejects documents that use unsupported arrays.
        /// </summary>
        /// <param name="json">The JSON source text to parse.</param>
        /// <returns>The root object of the parsed JSON document.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="json"/> is null, empty, or whitespace.</exception>
        /// <exception cref="FormatException">Thrown when the text is not valid JSON, when the root is not an object, or when an array is encountered.</exception>
        public static JsonObject Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("json empty");
            }

            JsonNode? root;
            try
            {
                root = JsonNode.Parse(json);
            }
            catch (JsonException ex)
            {
                throw new FormatException("invalid json", ex);
            }

            if (root is not JsonObject jsonObject)
            {
                throw new FormatException("root must be object");
            }

            ValidateNoArrays(jsonObject);
            return jsonObject;

            static void ValidateNoArrays(JsonNode node)
            {
                if (node is JsonArray)
                {
                    throw new FormatException("array is not supported in this model");
                }

                if (node is JsonObject jsonObject)
                {
                    foreach (KeyValuePair<string, JsonNode?> property in jsonObject)
                    {
                        if (property.Value is not null)
                        {
                            ValidateNoArrays(property.Value);
                        }
                    }
                }
            }
        }
    }
}

#endif
