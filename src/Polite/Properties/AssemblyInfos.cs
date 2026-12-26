// Makes reflection binding flags such as Public and Static available without a type qualifier.
global using static System.Reflection.BindingFlags;
// TaskEx aliases Task on .NET Standard 2.0 targets, which do not ship ValueTask.
#if NETSTANDARD2_0
global using TaskEx = System.Threading.Tasks.Task;
global using TaskExIDisposable = System.Threading.Tasks.Task<System.IDisposable>;
global using TaskExBoolean = System.Threading.Tasks.Task<System.Boolean>;
// On modern targets the aliases map to allocation-free ValueTask shapes.
#else
global using TaskEx = System.Threading.Tasks.ValueTask;
global using TaskExIDisposable = System.Threading.Tasks.ValueTask<System.IDisposable>;
global using TaskExBoolean = System.Threading.Tasks.ValueTask<bool>;
#endif

namespace System.Runtime.CompilerServices
{
    /// <summary>
    /// Compiler marker type that enables <c>init</c>-only setters when targeting frameworks whose runtime does not provide this type.
    /// </summary>
    /// <remarks>The C# compiler emits a reference to this type for every <c>init</c> accessor, so the type must exist in the compilation for netstandard2.0 and .NET Framework targets.</remarks>
    internal class IsExternalInit { }
}
