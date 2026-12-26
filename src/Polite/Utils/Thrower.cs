using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Polite;

/// <summary>
/// Provides guard-clause helpers that validate arguments and throw argument exceptions with caller context.
/// </summary>
/// <remarks>
/// Each helper captures the caller-provided argument expression, file path, and line number where available so that the
/// thrown exception identifies the offending argument and its source location. On frameworks that support
/// <see cref="CallerArgumentExpressionAttribute"/>, the argument name is captured automatically; older frameworks rely on
/// the caller or a fallback name.
/// </remarks>
public static class Thrower
{
    /// <summary>
    /// Stores the format template used by <see cref="IsNull{T}"/> for null reference arguments.
    /// </summary>
    /// <remarks>
    /// Placeholder <c>{0}</c> receives the argument name, <c>{1}</c> receives the caller file name, and <c>{2}</c>
    /// receives the caller line number.
    /// </remarks>
    const string nullMessage = "{0}:{1} is null in file {1} at line {2}.";

    /// <summary>
    /// Stores the format template used by <see cref="IsNullOrWhiteSpace"/> for null or whitespace strings.
    /// </summary>
    /// <remarks>
    /// Placeholder <c>{0}</c> receives the argument name, <c>{1}</c> receives the caller file name, and <c>{2}</c>
    /// receives the caller line number.
    /// </remarks>
    const string NullOrWhiteSpaceMessage = "{0} is null or empty in file {1} at line {2}.";

    /// <summary>
    /// Stores the format template used by <see cref="IsNullOrEmpty"/> for null or empty strings.
    /// </summary>
    /// <remarks>
    /// Placeholder <c>{0}</c> receives the argument name, <c>{1}</c> receives the caller file name, and <c>{2}</c>
    /// receives the caller line number.
    /// </remarks>
    const string nullOeEmptyMessage = "{0} is null or empty in file {1} at line {2}.";

    /// <summary>
    /// Throws an <see cref="ArgumentException"/> when the supplied string is <see langword="null"/> or empty.
    /// </summary>
    /// <param name="string">The string to validate.</param>
    /// <param name="argumentName">
    /// The name of the validated argument, captured automatically from the argument expression on supported frameworks.
    /// </param>
    /// <param name="caller">The caller member name, used as a fallback argument name on older frameworks.</param>
    /// <param name="callerFileName">The source file containing the call, included in the exception message.</param>
    /// <param name="callerLineNumner">The source line containing the call, included in the exception message.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="string"/> is <see langword="null"/> or empty.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void IsNullOrEmpty(string? @string,
#if !NETSTANDARD2_0
        [CallerArgumentExpression(nameof(@string))]
#endif
        string? argumentName = null, [CallerMemberName] string? caller = null, [CallerFilePath] string? callerFileName = null, [CallerLineNumber] int? callerLineNumner = null)
    {
        if (string.IsNullOrEmpty(@string))
        {
            throw new ArgumentException(string.Format(nullOeEmptyMessage,
#if !NETSTANDARD2_0
                    argumentName
#else
                    string.IsNullOrWhiteSpace(argumentName) ? caller : argumentName
#endif
                    , callerFileName, callerLineNumner));
        }
    }

    /// <summary>
    /// Throws an <see cref="ArgumentException"/> when the supplied string is <see langword="null"/>, empty, or contains
    /// only white-space characters.
    /// </summary>
    /// <param name="string">The string to validate.</param>
    /// <param name="argumentName">
    /// The name of the validated argument, captured automatically from the argument expression on supported frameworks.
    /// </param>
    /// <param name="caller">The caller member name, used as a fallback argument name on older frameworks.</param>
    /// <param name="callerFileName">The source file containing the call, included in the exception message.</param>
    /// <param name="callerLineNumner">The source line containing the call, included in the exception message.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="string"/> is <see langword="null"/>, empty, or white-space only.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void IsNullOrWhiteSpace(string? @string,
#if !NETSTANDARD2_0
        [CallerArgumentExpression(nameof(@string))]
#endif
        string? argumentName = null, [CallerMemberName] string? caller = null, [CallerFilePath] string? callerFileName = null, [CallerLineNumber] int? callerLineNumner = null)
    {
        if (string.IsNullOrWhiteSpace(@string))
        {
            throw new ArgumentException(string.Format(NullOrWhiteSpaceMessage,
#if !NETSTANDARD2_0
                    argumentName
#else
                    string.IsNullOrWhiteSpace(argumentName) ? caller : argumentName
#endif
                    , callerFileName, callerLineNumner));
        }
    }

    /// <summary>
    /// Throws an <see cref="ArgumentNullException"/> when the supplied reference is <see langword="null"/>.
    /// </summary>
    /// <typeparam name="T">The reference type of the argument being validated.</typeparam>
    /// <param name="object">The reference to validate.</param>
    /// <param name="argumentName">
    /// The name of the validated argument, captured automatically from the argument expression on supported frameworks.
    /// </param>
    /// <param name="callerFileName">The source file containing the call, included in the exception message.</param>
    /// <param name="callerLineNumner">The source line containing the call, included in the exception message.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="object"/> is <see langword="null"/>.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void IsNull<T>(T? @object,
#if !NETSTANDARD2_0
        [CallerArgumentExpression(nameof(@object))]
#endif
        string? argumentName = null, [CallerFilePath] string? callerFileName = null, [CallerLineNumber] int? callerLineNumner = null)
        where T : class
    {
        if (@object is null)
        {
            throw new ArgumentNullException(string.Format(nullMessage,
#if !NETSTANDARD2_0
                    argumentName
#else
                    string.IsNullOrWhiteSpace(argumentName) ? "object" : argumentName
#endif
                    , callerFileName, callerLineNumner));
        }
    }
}
