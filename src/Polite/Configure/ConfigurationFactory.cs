using System.Collections.Concurrent;
using System.Diagnostics;
using Polite.Configure;

namespace Polite;

/// <summary>
/// Provides a shared cache and creation entry point for JSON-backed <see cref="IConfiguration"/> instances.
/// </summary>
/// <remarks>
/// Each instance is keyed by the fully qualified path of its JSON file. Repeated requests for the same path
/// reuse the cached object unless a replacement is explicitly requested or the cached object has already
/// been disposed. Disposed instances are discarded before a new instance is stored in the cache.
/// </remarks>
public static class ConfigurationFactory
{
    /// <summary>
    /// Holds all live configuration instances, indexed by the normalized full path of their JSON files.
    /// </summary>
    /// <remarks>
    /// The concurrent dictionary makes cache reads and writes safe when configurations are requested from
    /// multiple threads. Different path spellings that resolve to the same <see cref="FileInfo"/> share a
    /// single cache entry because the fully qualified file name is used as the key.
    /// </remarks>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private static readonly ConcurrentDictionary<string, IConfiguration> configs = new();

    /// <summary>
    /// Returns the cached configuration for a JSON file, creating or replacing it when necessary.
    /// </summary>
    /// <param name="configurationFileName">
    /// The absolute or relative path of the JSON configuration file. It must be a non-null, non-empty value
    /// with the <c>.json</c> extension; the extension comparison ignores letter casing.
    /// </param>
    /// <param name="autoMonitor">
    /// <see langword="true"/> to monitor the file and reload a newly created instance when it changes;
    /// <see langword="false"/> to create an instance that is not notified about external file updates.
    /// </param>
    /// <param name="reload">
    /// <see langword="true"/> to dispose any cached instance and create a fresh replacement;
    /// <see langword="false"/> to reuse a cached instance while it remains valid.
    /// </param>
    /// <returns>
    /// The active <see cref="IConfiguration"/> registered under the fully qualified file name of
    /// <paramref name="configurationFileName"/>.
    /// </returns>
    /// <remarks>
    /// A new <see cref="JSONConfiguration"/> is created when the path is not cached or when the cached instance
    /// has been disposed. When <paramref name="reload"/> is <see langword="true"/>, a live cached instance is
    /// disposed first and then replaced.
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="configurationFileName"/> is null, empty, or whitespace, or when its file
    /// extension is not <c>.json</c>.
    /// </exception>
    public static IConfiguration GetConfiguration(string configurationFileName, bool autoMonitor = false, bool reload = false)
    {
        if (string.IsNullOrWhiteSpace(configurationFileName))
        {
            throw new ArgumentException("The configuration file name cannot be null, empty, or whitespace.", nameof(configurationFileName));
        }

        // This factory supports only the JSON configuration format.
        FileInfo fileInfo = new(configurationFileName);

        if (fileInfo.Extension.Equals(".json", StringComparison.OrdinalIgnoreCase) == false)
        {
            throw new ArgumentException("The configuration file must use the .json file extension.", nameof(configurationFileName));
        }

        // Assume that a new instance is required until a reusable cached instance is found.
        bool needCreateNew = true;

        // Look up the cache by the normalized full path and reuse a live entry when no reload was requested.
        if (configs.TryGetValue(fileInfo.FullName, out IConfiguration? config) && config is not null)
        {
            needCreateNew = false;

            // Replace the cached instance on an explicit reload, a missing entry, or a disposed JSON configuration.
            if (reload || config is null || (config is JSONConfiguration configuration && configuration.status > 0))
            {
                (config as IDisposable)?.Dispose();

                needCreateNew = true;
            }
        }

        if (needCreateNew)
        {
            configs[fileInfo.FullName] = config = new JSONConfiguration(fileInfo, autoMonitor);
        }

        return config!;
    }

    /// <summary>
    /// Adds cache lookup helpers to <see cref="IConfiguration"/> instances created by this factory.
    /// </summary>
    /// <param name="configuration">The configuration instance that receives the extension member.</param>
    extension(IConfiguration configuration)
    {
        /// <summary>
        /// Gets the full path of the JSON file associated with a cached configuration instance.
        /// </summary>
        /// <returns>The normalized full file name used as the cache key for the configuration instance.</returns>
        /// <remarks>
        /// The value is the cache key assigned when the instance was registered by this factory. Instances that
        /// are not managed by this factory cannot resolve a file name and therefore cause an exception.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        /// Thrown when the extension receiver <paramref name="configuration"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="configuration"/> is not present in the factory cache.
        /// </exception>
        public string FileName
        {
            get
            {
                if (configuration is null)
                {
                    throw new ArgumentNullException(nameof(configuration));
                }

                // Scan the cache for the matching object and return the full path stored as its key.
                foreach (KeyValuePair<string, IConfiguration> item in configs)
                {
                    if (item.Value == configuration)
                    {
                        return item.Key;
                    }
                }

                throw new ArgumentException("invalid configuration");
            }
        }
    }
}
