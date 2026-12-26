#if NETSTANDARD2_0

using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Xml.Serialization;

namespace Polite.Configure;

/// <summary>
/// Implements a thread-safe, JSON-file-backed store for typed configuration values.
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
    private JSONNode jsonNode = null!;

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

        jsonNode ??= new JSONNode(null!);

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

        JSONNode? keyNode = jsonNode.GetKeyNode(key);
        if (keyNode is null || keyNode.Kind is JSONNodeKind.Object or JSONNodeKind.Null || keyNode.Value is null)
        {
            return default!;
        }

        TypeConverter converter = TypeDescriptor.GetConverter(typeof(T));
        return converter.ConvertFromString(null, CultureInfo.InvariantCulture, keyNode.Value) is T target ? target : default!;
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

        JSONNode? keyNode = jsonNode.GetKeyNode(key);
        if (keyNode is null)
        {
            WriteCore(key, value);
            return value;
        }

        if (keyNode.Kind is JSONNodeKind.Object or JSONNodeKind.Null || keyNode.Value is null)
        {
            return default!;
        }

        TypeConverter converter = TypeDescriptor.GetConverter(typeof(T));
        return converter.ConvertFromString(null, CultureInfo.InvariantCulture, keyNode.Value) is T target ? target : default!;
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
        JSONNode keyNode = jsonNode.GetKeyNode(key, true)!;
        keyNode.Children.Clear();

        if (value is null)
        {
            keyNode.Value = null;
            keyNode.Kind = JSONNodeKind.Null;
        }
        else
        {
            TypeConverter converter = TypeDescriptor.GetConverter(typeof(T));
            keyNode.Kind = IsStringLikeType(typeof(T)) ? JSONNodeKind.String : JSONNodeKind.Primitive;
            keyNode.Value = keyNode.Kind == JSONNodeKind.String ? Convert.ToString(value, CultureInfo.InvariantCulture) : ConvertPrimitiveToString(value, converter);
        }

        string jsonText = JSONNodeHelper.Serialize(jsonNode);
        File.WriteAllText(configureFileName, jsonText, System.Text.Encoding.UTF8);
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
    private void ValidateKey(string key)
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
        JSONNode newNode = string.IsNullOrWhiteSpace(jsonText) ? new JSONNode(null!) : JSONNodeHelper.Deserialize(jsonText);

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
            jsonNode = new JSONNode(null!);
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

    /// <summary>Classifies the JSON value stored in a <see cref="JSONNode"/>.</summary>
    private enum JSONNodeKind
    {
        /// <summary>A JSON object whose members are stored as named child nodes.</summary>
        Object,

        /// <summary>A JSON string value.</summary>
        String,

        /// <summary>A JSON numeric or Boolean value kept as raw primitive text.</summary>
        Primitive,

        /// <summary>A JSON null value.</summary>
        Null,
    }

    /// <summary>Represents a named JSON value together with any child members of its object value.</summary>
    /// <param name="node">The property name associated with this node.</param>
    private class JSONNode(string node)
    {
        /// <summary>
        /// Stores child JSON values indexed by their property names.
        /// </summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        public readonly Dictionary<string, JSONNode> Children = [];

        /// <summary>
        /// Holds the JSON property name that identifies this node.
        /// </summary>
        public readonly string NodeName = node;

        /// <summary>
        /// Holds the scalar text value of this node when it represents a string or primitive token.
        /// </summary>
        public string? Value;

        /// <summary>
        /// Indicates which kind of JSON value this node represents.
        /// </summary>
        public JSONNodeKind Kind;

        /// <summary>
        /// Looks up a dot-separated key path beneath this node, optionally creating missing object nodes.
        /// </summary>
        /// <param name="jsonNode">The dot-separated property path to resolve.</param>
        /// <param name="createNew">Whether missing intermediate or leaf nodes should be created.</param>
        /// <returns>The resolved node, or a null-like value when lookup fails and creation is disabled.</returns>
        public JSONNode? GetKeyNode(string jsonNode, bool createNew = false)
        {
            _ = string.IsNullOrWhiteSpace(jsonNode) ? throw new ArgumentException("invalid keys") : 0;
            JSONNode node = JSONNodeHelper.GetNode(this, jsonNode, createNew);
            return node;
        }

        /// <summary>
        /// Compares this node with another object by checking whether both are JSON nodes with equal names.
        /// </summary>
        /// <param name="obj">The candidate object to compare against this node.</param>
        /// <returns><see langword="true"/> when <paramref name="obj"/> is a <see cref="JSONNode"/> with the same name; otherwise <see langword="false"/>.</returns>
        public override bool Equals(object? obj)
        {
            return obj is JSONNode node && NodeName == node.NodeName;
        }

        /// <summary>
        /// Computes a hash code from the name of this node.
        /// </summary>
        /// <returns>A hash code derived from <see cref="NodeName"/>.</returns>
        public override int GetHashCode()
        {
            return NodeName.GetHashCode();
        }

        /// <summary>
        /// Converts a JSON node tree into formatted JSON text.
        /// </summary>
        /// <param name="jsonNode">The root node to convert to JSON text.</param>
        /// <returns>The JSON text representation of <paramref name="jsonNode"/>.</returns>
        internal static string Serialize(JSONNode jsonNode)
        {
            return JSONNodeHelper.Serialize(jsonNode);
        }

        /// <summary>
        /// Parses JSON text into a node tree by delegating to <see cref="JSONNodeHelper"/>.
        /// </summary>
        /// <param name="json">The JSON source text to parse.</param>
        /// <returns>The root node produced from the JSON document.</returns>
        public static JSONNode Deserialize(string json)
        {
            return JSONNodeHelper.Deserialize(json);
        }
    }

    /// <summary>Provides key-path navigation plus JSON serialization and parsing for the internal node model.</summary>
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
        /// Walks a dot-separated key path from a starting node and optionally creates missing nodes.
        /// </summary>
        /// <param name="current">The node at which path traversal begins.</param>
        /// <param name="jsonNodeKey">The dot-separated property path to resolve.</param>
        /// <param name="createNew">Whether missing object nodes should be created along the path.</param>
        /// <returns>The node at the end of the path, or a null-like value when lookup fails and creation is disabled.</returns>
        internal static JSONNode GetNode(JSONNode current, string jsonNodeKey, bool createNew = false)
        {
            string[] keys = GetKeys(jsonNodeKey);
            if (keys.Length == 0)
            {
                return createNew ? current : null!;
            }

            if (createNew == false)
            {
                for (int i = 0; i < keys.Length; i++)
                {
                    if (current.Children.TryGetValue(keys[i], out JSONNode? node) == false)
                    {
                        return null!;
                    }

                    current = node;
                    if (i < keys.Length - 1 && current.Kind is not JSONNodeKind.Object)
                    {
                        return null!;
                    }
                }

                return current;
            }

            for (int i = 0; i < keys.Length; i++)
            {
                if (current.Children.TryGetValue(keys[i], out JSONNode? node) == false)
                {
                    node = new JSONNode(keys[i]) { Kind = JSONNodeKind.Object };
                    current.Children[keys[i]] = node;
                }
                else if (i < keys.Length - 1 && node.Kind is not JSONNodeKind.Object)
                {
                    node.Children.Clear();
                    node.Value = null;
                    node.Kind = JSONNodeKind.Object;
                }

                current = node;
            }

            return current;
        }

        /// <summary>
        /// Converts a node tree into indented JSON text by recursively writing objects and scalar values.
        /// </summary>
        /// <param name="jsonNode">The root node of the tree to serialize.</param>
        /// <returns>The formatted JSON document text.</returns>
        internal static string Serialize(JSONNode jsonNode)
        {
            StringBuilder stringBuilder = new();
            AppendObject(jsonNode, stringBuilder, 0);
            return stringBuilder.ToString();

            static void AppendObject(JSONNode parent, StringBuilder output, int level)
            {
                if (parent.Children.Count == 0)
                {
                    output.Append("{}");
                    return;
                }

                output.Append('{').AppendLine();
                int index = 0;
                foreach (KeyValuePair<string, JSONNode> item in parent.Children)
                {
                    output.Append(' ', (level + 1) * 2);
                    AppendString(output, item.Key);
                    output.Append(": ");
                    AppendValue(item.Value, output, level + 1);
                    if (++index < parent.Children.Count)
                    {
                        output.Append(',');
                    }
                    output.AppendLine();
                }
                output.Append(' ', level * 2);
                output.Append('}');
            }

            static void AppendValue(JSONNode node, StringBuilder output, int level)
            {
                if (node.Kind == JSONNodeKind.Object || node.Children.Count != 0)
                {
                    AppendObject(node, output, level);
                    return;
                }

                switch (node.Kind)
                {
                    case JSONNodeKind.String:
                        AppendString(output, node.Value);
                        break;
                    case JSONNodeKind.Null:
                        output.Append("null");
                        break;
                    default:
                        output.Append(node.Value ?? "null");
                        break;
                }
            }

            static void AppendString(StringBuilder output, string? value)
            {
                output.Append('"');
                foreach (char c in value ?? string.Empty)
                {
                    switch (c)
                    {
                        case '"':
                            output.Append("\\\"");
                            break;
                        case '\\':
                            output.Append("\\\\");
                            break;
                        case '\b':
                            output.Append("\\b");
                            break;
                        case '\f':
                            output.Append("\\f");
                            break;
                        case '\n':
                            output.Append("\\n");
                            break;
                        case '\r':
                            output.Append("\\r");
                            break;
                        case '\t':
                            output.Append("\\t");
                            break;
                        default:
                            if (char.IsControl(c))
                            {
                                output.Append("\\u");
                                output.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                            }
                            else
                            {
                                output.Append(c);
                            }
                            break;
                    }
                }
                output.Append('"');
            }
        }

        /// <summary>
        /// Parses a JSON document into its root node.
        /// </summary>
        /// <param name="json">The JSON source text to parse.</param>
        /// <returns>The root node of the parsed JSON object.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="json"/> is null, empty, or whitespace.</exception>
        public static JSONNode Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("json empty");
            }

            JsonBasicParser parser = new(json);

            return parser.ParseRoot();
        }

        /// <summary>Provides a minimal parser for JSON objects, strings, Boolean values, numbers, and null.</summary>
        /// <param name="src">The JSON source text consumed by the parser.</param>
        private struct JsonBasicParser(string src)
        {
            /// <summary>Stores the complete JSON source text being parsed.</summary>
            private readonly string _src = src;

            /// <summary>Tracks the index of the next source character to read.</summary>
            private int _pos = 0;

            /// <summary>Determines whether unread characters remain in the source text.</summary>
            /// <returns><see langword="true"/> when the current position is before the end of the source; otherwise <see langword="false"/>.</returns>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private readonly bool HasMore()
            {
                return _pos < _src.Length;
            }

            /// <summary>Returns the source character at the current parser position.</summary>
            /// <returns>The current character, or <c>\0</c> when the parser has reached the end of the source.</returns>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private readonly char Current()
            {
                return _pos < _src.Length ? _src[_pos] : '\0';
            }

            /// <summary>Moves the parser position forward by one source character.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private void Advance()
            {
                _pos++;
            }

            /// <summary>Skips over any consecutive whitespace characters at the current position.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private void SkipWhite()
            {
                while (HasMore() && char.IsWhiteSpace(Current()))
                {
                    Advance();
                }
            }

            /// <summary>
            /// Parses the top-level JSON object and verifies that no trailing content remains.
            /// </summary>
            /// <returns>The root node representing the parsed JSON object.</returns>
            public JSONNode ParseRoot()
            {
                SkipWhite();
                if (Current() != '{')
                {
                    throw new FormatException("root must be object");
                }

                Advance();
                JSONNode root = new("root") { Kind = JSONNodeKind.Object };
                ParseObjectMembers(root);
                if (Current() != '}')
                {
                    throw new FormatException("unclosed root object");
                }

                Advance();
                SkipWhite();
                return HasMore() ? throw new FormatException("unexpected content after root object") : root;
            }

            /// <summary>Reads JSON object members into a parent node until the closing brace is encountered.</summary>
            /// <param name="parentNode">The object node that receives each parsed member.</param>
            private void ParseObjectMembers(JSONNode parentNode)
            {
                SkipWhite();
                if (Current() == '}')
                {
                    return;
                }

                while (HasMore())
                {
                    if (Current() != '"')
                    {
                        throw new FormatException("expect key string");
                    }

                    string key = ParseStringLiteral();
                    SkipWhite();
                    if (Current() != ':')
                    {
                        throw new FormatException("expect ':' after key");
                    }

                    Advance();
                    SkipWhite();

                    JSONNode child = new(key) { Kind = JSONNodeKind.Object };
                    ParseValue(child);
                    parentNode.Children[key] = child;

                    SkipWhite();
                    if (Current() == '}')
                    {
                        return;
                    }

                    if (Current() != ',')
                    {
                        throw new FormatException("expect ',' between object members");
                    }

                    Advance();
                    SkipWhite();
                    if (Current() == '}')
                    {
                        throw new FormatException("trailing comma is not allowed");
                    }
                }

                throw new FormatException("unclosed object");
            }

            /// <summary>Parses the next JSON value and assigns its kind and scalar content to a node.</summary>
            /// <param name="node">The node to fill with the parsed value kind and data.</param>
            private void ParseValue(JSONNode node)
            {
                SkipWhite();
                char c = Current();
                if (c == '"')
                {
                    node.Kind = JSONNodeKind.String;
                    node.Value = ParseStringLiteral();
                }
                else if (c == '{')
                {
                    Advance();
                    node.Kind = JSONNodeKind.Object;
                    ParseObjectMembers(node);
                    if (Current() != '}')
                    {
                        throw new FormatException("unclosed object");
                    }
                    Advance();
                }
                else
                {
                    if (c == '[')
                    {
                        throw new FormatException("array is not supported in this model");
                    }

                    if (c == 't' || c == 'f' || c == 'n' || char.IsDigit(c) || c == '-')
                    {
                        string raw = ParsePrimitiveRaw();
                        if (raw == "null")
                        {
                            node.Kind = JSONNodeKind.Null;
                            node.Value = null;
                        }
                        else if (raw is "true" or "false")
                        {
                            node.Kind = JSONNodeKind.Primitive;
                            node.Value = raw;
                        }
                        else if (IsValidJsonNumber(raw))
                        {
                            node.Kind = JSONNodeKind.Primitive;
                            node.Value = raw;
                        }
                        else
                        {
                            throw new FormatException($"invalid primitive '{raw}'");
                        }
                    }
                    else
                    {
                        throw new FormatException($"unexpected char {c} at pos {_pos}");
                    }
                }
            }

            /// <summary>Reads a quoted JSON string literal and resolves its escape sequences.</summary>
            /// <returns>The unescaped text content of the JSON string.</returns>
            private string ParseStringLiteral()
            {
                Advance();
                StringBuilder sb = new();
                while (HasMore())
                {
                    char c = Current();
                    if (c == '"')
                    {
                        Advance();
                        return sb.ToString();
                    }

                    if (c != '\\')
                    {
                        if (char.IsControl(c))
                        {
                            throw new FormatException("unescaped control character in string");
                        }
                        sb.Append(c);
                        Advance();
                        continue;
                    }

                    Advance();
                    if (!HasMore())
                    {
                        throw new FormatException("unclosed string escape");
                    }

                    c = Current();
                    Advance();
                    switch (c)
                    {
                        case '"':
                            sb.Append('"');
                            break;
                        case '\\':
                            sb.Append('\\');
                            break;
                        case '/':
                            sb.Append('/');
                            break;
                        case 'b':
                            sb.Append('\b');
                            break;
                        case 'f':
                            sb.Append('\f');
                            break;
                        case 'n':
                            sb.Append('\n');
                            break;
                        case 'r':
                            sb.Append('\r');
                            break;
                        case 't':
                            sb.Append('\t');
                            break;
                        case 'u':
                            if (_pos + 4 > _src.Length)
                            {
                                throw new FormatException("invalid unicode escape");
                            }
                            if (!int.TryParse(_src.Substring(_pos, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int codePoint))
                            {
                                throw new FormatException("invalid unicode escape");
                            }
                            sb.Append((char)codePoint);
                            _pos += 4;
                            break;
                        default:
                            throw new FormatException($"invalid escape sequence \\{c}");
                    }
                }

                throw new FormatException("unclosed string");
            }

            /// <summary>Collects the characters of a primitive token until whitespace or a JSON delimiter is reached.</summary>
            /// <returns>The raw token text before validation.</returns>
            private string ParsePrimitiveRaw()
            {
                int start = _pos;
                while (HasMore() && !char.IsWhiteSpace(Current()) && Current() != ',' && Current() != '}' && Current() != ']')
                {
                    Advance();
                }

                return _src.Substring(start, _pos - start);
            }

            /// <summary>Validates that a token matches the JSON number grammar accepted by the parser.</summary>
            /// <param name="value">The raw primitive token to validate as a number.</param>
            /// <returns><see langword="true"/> when the token is a well-formed JSON number; otherwise <see langword="false"/>.</returns>
            private static bool IsValidJsonNumber(string value)
            {
                if (value.Length == 0)
                {
                    return false;
                }

                int i = 0;
                if (value[i] == '-')
                {
                    i++;
                    if (i == value.Length)
                    {
                        return false;
                    }
                }

                if (value[i] == '0')
                {
                    i++;
                }
                else if (value[i] is >= '1' and <= '9')
                {
                    while (i < value.Length && char.IsDigit(value[i]))
                    {
                        i++;
                    }
                }
                else
                {
                    return false;
                }

                if (i < value.Length && value[i] == '.')
                {
                    i++;
                    int fractionStart = i;
                    while (i < value.Length && char.IsDigit(value[i]))
                    {
                        i++;
                    }

                    if (i == fractionStart)
                    {
                        return false;
                    }
                }

                if (i < value.Length && (value[i] == 'e' || value[i] == 'E'))
                {
                    i++;
                    if (i < value.Length && (value[i] == '+' || value[i] == '-'))
                    {
                        i++;
                    }

                    int exponentStart = i;
                    while (i < value.Length && char.IsDigit(value[i]))
                    {
                        i++;
                    }

                    if (i == exponentStart)
                    {
                        return false;
                    }
                }

                return i == value.Length;
            }
        }
    }
}


#endif
