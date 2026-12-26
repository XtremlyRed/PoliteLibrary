using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Windows;

namespace Polite.Wpf;

/// <summary>
/// Provides the shared implementation for converters that map enum values to display text derived from a custom
/// attribute or from the enum field name.
/// </summary>
/// <typeparam name="TAttribute">
/// The attribute type inspected on each enum field to obtain a display value. The attribute must derive from
/// <see cref="Attribute"/>.
/// </typeparam>
/// <remarks>
/// <para>
/// The converter builds a per-enum-type lookup table from the static fields of the enum. For each field it reads the
/// first <typeparamref name="TAttribute"/> instance and asks <see cref="DisplaySelector"/> for the display text. If the
/// attribute is missing or the selector returns <see langword="null"/>, the enum field name is used instead.
/// </para>
/// <para>
/// Lookup tables are cached in <see cref="EnumConverterHelper.enumValueMaps"/> and shared by all converter instances.
/// The cache key combines the enum type name and the attribute type name.
/// </para>
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public abstract class EnumConverter<TAttribute> : ValueConverterBase<object, object>
    where TAttribute : Attribute
{
    /// <summary>
    /// Gets the selector that extracts display text from the attribute found on an enum field.
    /// </summary>
    /// <value>
    /// A delegate that receives the attribute instance, or <see langword="null"/> when the field does not declare the
    /// attribute, and returns the display text or <see langword="null"/> to fall back to the field name.
    /// </value>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    protected abstract Func<TAttribute?, string?> DisplaySelector { get; }

    /// <summary>
    /// Converts an enum value to the display text configured for its field.
    /// </summary>
    /// <param name="value">The enum value produced by the binding source.</param>
    /// <param name="targetType">
    /// The type of the binding target property. It is not used because the converter returns a display string or
    /// <see cref="DependencyProperty.UnsetValue"/>.
    /// </param>
    /// <param name="parameter">An optional converter parameter. It is not used by this converter.</param>
    /// <param name="culture">
    /// The culture associated with the binding. It is not used when resolving cached display text.
    /// </param>
    /// <returns>
    /// The display text associated with the enum value, or <see cref="DependencyProperty.UnsetValue"/> when the value
    /// does not match a known enum field.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <paramref name="value"/> is <see langword="null"/> or is not an enum value.
    /// </exception>
    protected override object? Convert(object value, Type targetType, object? parameter, CultureInfo culture)
    {
        Type? valueType = value?.GetType();

        if (value is null || valueType is null || valueType.IsEnum == false)
        {
            throw new InvalidOperationException($"invalid data type, must be : {typeof(Enum)}");
        }

        int valueHashCode = value.GetHashCode();
        string cacheKey = valueType.FullName + "|" + typeof(TAttribute).FullName;

        if (EnumConverterHelper.enumValueMaps.TryGetValue(cacheKey, out Dictionary<int, string>? enumMaps) == false)
        {
            Dictionary<int, string> map = [];

            FieldInfo[] fields = valueType.GetFields();

            for (int i = 0, length = fields.Length; i < length; i++)
            {
                if (fields[i].IsStatic == false)
                {
                    continue;
                }

                int enumValueHashCode = fields[i].GetValue(null)!.GetHashCode();

                TAttribute? attribute = fields[i].GetCustomAttribute<TAttribute>();

                map[enumValueHashCode] = (DisplaySelector?.Invoke(attribute)) ?? fields[i].Name;
            }

            enumMaps = EnumConverterHelper.enumValueMaps.GetOrAdd(cacheKey, map);
        }

        return enumMaps.TryGetValue(valueHashCode, out string? display) ? display : DependencyProperty.UnsetValue;
    }

    /// <summary>
    /// Accepts the raw binding value without type validation so that enum values can be inspected by
    /// <see cref="Convert"/>.
    /// </summary>
    /// <param name="value">The raw value supplied by the binding source.</param>
    /// <returns>The original <paramref name="value"/> unchanged.</returns>
    protected override object InputConvert(object? value)
    {
        return value!;
    }
}

/// <summary>
/// Provides the shared cache used by enum display converters to avoid rebuilding reflection metadata for every
/// conversion.
/// </summary>
internal static class EnumConverterHelper
{
    /// <summary>
    /// Stores display-text lookup tables keyed by the combination of enum type name and attribute type name.
    /// </summary>
    /// <remarks>
    /// Each value is a dictionary that maps an enum field's hash code to its resolved display text. Entries are added
    /// lazily by <see cref="EnumConverter{TAttribute}"/> and reused by subsequent conversions.
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    internal static ConcurrentDictionary<string, Dictionary<int, string>> enumValueMaps = new();
}
