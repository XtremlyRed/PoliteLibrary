using System.ComponentModel;

namespace System;

/// <summary>
/// Provides convenience extension methods for null, empty, and whitespace checks on strings.
/// </summary>
public static class StringExtensions
{
    /// <summary>
    /// Determines whether a string is <see langword="null"/>, empty, or contains only whitespace characters.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><see langword="true"/> when <paramref name="value"/> is <see langword="null"/>, empty, or whitespace-only; otherwise <see langword="false"/>.</returns>
    public static bool IsNullOrWhiteSpace(this string? value)
    {
        return string.IsNullOrWhiteSpace(value);
    }

    /// <summary>
    /// Determines whether a string is non-null and contains at least one non-whitespace character.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><see langword="true"/> when <paramref name="value"/> is not <see langword="null"/> and contains non-whitespace characters; otherwise <see langword="false"/>.</returns>
    public static bool IsNotNullOrWhiteSpace(this string? value)
    {
        return string.IsNullOrWhiteSpace(value) == false;
    }

    /// <summary>
    /// Determines whether a string is <see langword="null"/> or empty.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><see langword="true"/> when <paramref name="value"/> is <see langword="null"/> or has zero length; otherwise <see langword="false"/>.</returns>
    public static bool IsNullOrEmpty(this string? value)
    {
        return string.IsNullOrEmpty(value);
    }

    /// <summary>
    /// Determines whether a string is non-null and has at least one character.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><see langword="true"/> when <paramref name="value"/> is not <see langword="null"/> and is not empty; otherwise <see langword="false"/>.</returns>
    public static bool IsNotNullOrEmpty(this string? value)
    {
        return string.IsNullOrEmpty(value) == false;
    }

#if NET472 || NET451

    /// <summary>
    /// Determines whether a string contains a substring using the specified comparison rules.
    /// </summary>
    /// <typeparam name="T">An unused generic type parameter retained for source compatibility.</typeparam>
    /// <param name="source">The string to search.</param>
    /// <param name="childStr">The substring to search for.</param>
    /// <param name="comparisonType">The culture and case comparison rules to apply.</param>
    /// <returns><see langword="true"/> when <paramref name="source"/> contains <paramref name="childStr"/>; otherwise <see langword="false"/>. Returns <see langword="false"/> when either string is <see langword="null"/>.</returns>
    public static bool Contains<T>(this string source, string childStr, StringComparison comparisonType = StringComparison.CurrentCultureIgnoreCase)
    {
        if (source is null || childStr is null)
        {
            return false;
        }

        return source.IndexOf(childStr, comparisonType) >= 0;
    }

#endif
}
