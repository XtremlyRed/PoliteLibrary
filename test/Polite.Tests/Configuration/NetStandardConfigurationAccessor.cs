using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.Loader;

namespace Polite.Tests.Configuration;

/// <summary>
/// Loads the netstandard2.0 build of <c>Polite.dll</c> into an isolated load context and adapts its internal
/// <c>JSONConfiguration</c> to <see cref="IConfiguration"/> so the shared behavioral tests can run against it
/// without referencing internal types at compile time.
/// </summary>
internal static class NetStandardConfigurationAccessor
{
    private static readonly Lazy<NetStandardConfigurationFactory> Factory = new(CreateFactory);

    public static IConfiguration Create(FileInfo? configPath, bool autoMonitor = false)
    {
        return Factory.Value.Create(configPath, autoMonitor);
    }

    private static NetStandardConfigurationFactory CreateFactory()
    {
        string assemblyPath = Path.Combine(
            Path.GetDirectoryName(typeof(NetStandardConfigurationAccessor).Assembly.Location)!,
            "netstandard2.0",
            "Polite.dll");

        if (!File.Exists(assemblyPath))
        {
            throw new FileNotFoundException("The netstandard2.0 build of Polite.dll was not copied next to the test assembly.", assemblyPath);
        }

        AssemblyLoadContext loadContext = new("Polite.NetStandard2_0", isCollectible: false);
        Assembly assembly = loadContext.LoadFromAssemblyPath(assemblyPath);
        Type configurationType = assembly.GetType("Polite.Configure.JSONConfiguration", throwOnError: true)!;

        ConstructorInfo constructor =
            configurationType.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, binder: null, types: [typeof(FileInfo), typeof(bool)], modifiers: null)
            ?? throw new MissingMethodException(configurationType.FullName, ".ctor(FileInfo, bool)");

        MethodInfo[] methods = configurationType.GetMethods(BindingFlags.Instance | BindingFlags.Public);
        MethodInfo read = methods.Single(method => method.Name == "Read" && method.GetParameters().Length == 1);
        MethodInfo readWithFallback = methods.Single(method => method.Name == "Read" && method.GetParameters().Length == 2);
        MethodInfo write = methods.Single(method => method.Name == "Write");
        MethodInfo reload = methods.Single(method => method.Name == "Reload");

        return new NetStandardConfigurationFactory(constructor, read, readWithFallback, write, reload);
    }

    private static object CreateInstance(ConstructorInfo constructor, object?[] arguments)
    {
        try
        {
            return constructor.Invoke(arguments);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    private static object? Invoke(MethodInfo method, object instance, object?[] arguments)
    {
        try
        {
            return method.Invoke(instance, arguments);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    private sealed class NetStandardConfigurationFactory(
        ConstructorInfo constructor,
        MethodInfo read,
        MethodInfo readWithFallback,
        MethodInfo write,
        MethodInfo reload)
    {
        private readonly ConcurrentDictionary<Type, MethodInfo> readMethods = new();
        private readonly ConcurrentDictionary<Type, MethodInfo> readWithFallbackMethods = new();
        private readonly ConcurrentDictionary<Type, MethodInfo> writeMethods = new();

        public IConfiguration Create(FileInfo? configPath, bool autoMonitor)
        {
            object instance = CreateInstance(constructor, [configPath, autoMonitor]);
            return new NetStandardConfigurationAdapter(instance, this);
        }

        public T Read<T>(object instance, string key)
        {
            MethodInfo method = readMethods.GetOrAdd(typeof(T), static (type, definition) => definition.MakeGenericMethod(type), read);
            return (T)Invoke(method, instance, [key])!;
        }

        public T Read<T>(object instance, string key, T value)
        {
            MethodInfo method = readWithFallbackMethods.GetOrAdd(typeof(T), static (type, definition) => definition.MakeGenericMethod(type), readWithFallback);
            return (T)Invoke(method, instance, [key, value])!;
        }

        public void Write<T>(object instance, string key, T value)
        {
            MethodInfo method = writeMethods.GetOrAdd(typeof(T), static (type, definition) => definition.MakeGenericMethod(type), write);
            Invoke(method, instance, [key, value]);
        }

        public void Reload(object instance)
        {
            Invoke(reload, instance, []);
        }
    }

    private sealed class NetStandardConfigurationAdapter(object instance, NetStandardConfigurationFactory factory) : IConfiguration, IDisposable
    {
        public T Read<T>(string key)
        {
            return factory.Read<T>(instance, key);
        }

        public T Read<T>(string key, T value)
        {
            return factory.Read(instance, key, value);
        }

        public void Write<T>(string key, T value)
        {
            factory.Write(instance, key, value);
        }

        public void Reload()
        {
            factory.Reload(instance);
        }

        public void Dispose()
        {
            ((IDisposable)instance).Dispose();
        }
    }
}
