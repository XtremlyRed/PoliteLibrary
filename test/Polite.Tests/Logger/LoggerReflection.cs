using System.Reflection;
using System.Runtime.ExceptionServices;

namespace Polite.Tests.Logger;

/// <summary>
/// Exposes the internal logger implementation types to tests without requiring <c>InternalsVisibleTo</c>.
/// </summary>
internal static class LoggerReflection
{
    public static readonly Assembly Assembly = typeof(ILogger).Assembly;

    public static readonly Type LoggerType = Assembly.GetType("Polite.Logger.Internals.Logger", throwOnError: true)!;

    public static readonly Type LoggerHelperType = Assembly.GetType("Polite.Logger.Internals.LoggerHelper", throwOnError: true)!;

    public static readonly Type LoggerItemType = Assembly.GetType("Polite.Logger.Internals.LoggerItem", throwOnError: true)!;

    public static readonly Type LoggerWriterType = Assembly.GetType("Polite.Logger.Internals.LoggerWriter", throwOnError: true)!;

    public static readonly Type TargetFileLoggerWriterType = Assembly.GetType("Polite.Logger.Internals.TargetFileLoggerWriter", throwOnError: true)!;

    public static readonly Type ThreadInfoType = LoggerItemType.GetNestedType("ThreadInfo", BindingFlags.Public | BindingFlags.NonPublic) ?? throw new MissingMemberException(LoggerItemType.FullName, "ThreadInfo");

    public static object CreateLoggerItem()
    {
        return Activator.CreateInstance(LoggerItemType, nonPublic: true) ?? throw new MissingMethodException(LoggerItemType.FullName, ".ctor");
    }

    public static object CreateWriter(string directoryName, Func<string>? fileNameGenerator)
    {
        ConstructorInfo constructor =
            LoggerWriterType.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, binder: null, types: [typeof(string), typeof(Func<string>)], modifiers: null)
            ?? throw new MissingMethodException(LoggerWriterType.FullName, ".ctor(string, Func<string>)");

        return Invoke(constructor, null, [directoryName, fileNameGenerator])!;
    }

    public static ILogger CreateLogger(string hostName, object writer)
    {
        ConstructorInfo constructor =
            LoggerType.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, binder: null, types: [typeof(string), LoggerWriterType], modifiers: null)
            ?? throw new MissingMethodException(LoggerType.FullName, ".ctor(string, LoggerWriter)");

        return (ILogger)Invoke(constructor, null, [hostName, writer])!;
    }

    public static FieldInfo GetField(Type type, string name, bool isStatic = false)
    {
        BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Public | (isStatic ? BindingFlags.Static : BindingFlags.Instance);

        return type.GetField(name, flags) ?? throw new MissingFieldException(type.FullName, name);
    }

    public static object? GetFieldValue(object? instance, Type type, string name, bool isStatic = false)
    {
        return GetField(type, name, isStatic).GetValue(isStatic ? null : instance);
    }

    public static void SetFieldValue(object? instance, Type type, string name, object? value, bool isStatic = false)
    {
        GetField(type, name, isStatic).SetValue(isStatic ? null : instance, value);
    }

    public static object? InvokeMethod(object? instance, Type type, string name, object?[]? arguments = null)
    {
        MethodInfo method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) ?? throw new MissingMethodException(type.FullName, name);

        return Invoke(method, instance, arguments);
    }

    public static object? InvokeStaticMethod(Type type, string name, object?[]? arguments = null)
    {
        MethodInfo method = type.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) ?? throw new MissingMethodException(type.FullName, name);

        return Invoke(method, null, arguments);
    }

    public static object? Invoke(MethodBase method, object? instance, object?[]? arguments)
    {
        try
        {
            return method is ConstructorInfo constructor ? constructor.Invoke(arguments) : ((MethodInfo)method).Invoke(instance, arguments);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }
}
