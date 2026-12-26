using System.Reflection;
using System.Runtime.ExceptionServices;

namespace Polite.Tests.Configuration;

/// <summary>
/// Creates the internal modern <c>JSONConfiguration</c> implementation directly so the shared behavioral tests
/// can run against it without going through <see cref="ConfigurationFactory"/> caching.
/// </summary>
internal static class ModernConfigurationAccessor
{
    private static readonly Type ConfigurationType = typeof(IConfiguration).Assembly.GetType("Polite.Configure.JSONConfiguration", throwOnError: true)!;

    private static readonly ConstructorInfo Constructor =
        ConfigurationType.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, binder: null, types: [typeof(FileInfo), typeof(bool)], modifiers: null)
        ?? throw new MissingMethodException(ConfigurationType.FullName, ".ctor(FileInfo, bool)");

    public static IConfiguration Create(FileInfo? configPath, bool autoMonitor = false)
    {
        try
        {
            return (IConfiguration)Constructor.Invoke([configPath, autoMonitor]);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }
}
