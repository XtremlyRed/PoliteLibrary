using System.Collections;
using System.Globalization;

namespace Polite.Wpf;

/// <summary>
/// Converts an <see cref="IEnumerable"/> binding value into the number of elements it contains.
/// </summary>
/// <remarks>
/// <para>
/// This converter is intended for bindings that need to display or compare a collection size. It returns an
/// <see cref="int"/> boxed as <see cref="object"/> and can be used directly as a XAML markup extension or assigned to
/// a binding converter.
/// </para>
/// <para>
/// A <see langword="null"/> input produces <c>0</c>. Collections implementing <see cref="ICollection"/> return their
/// <see cref="ICollection.Count"/> directly without enumeration; other sequences are enumerated once and counted.
/// Non-null values that do not implement <see cref="IEnumerable"/> are rejected by the base input conversion with an
/// <see cref="ArgumentException"/>.
/// </para>
/// </remarks>
public class CollectionCountConverter : ValueConverterBase<IEnumerable, object>
{
    /// <summary>
    /// Computes the element count of the supplied sequence.
    /// </summary>
    /// <param name="items">
    /// The sequence to count. When the original binding value is <see langword="null"/>, this parameter is
    /// <see langword="null"/> and the method returns <c>0</c>.
    /// </param>
    /// <param name="targetType">
    /// The type of the binding target property. It is not used because the result is always an <see cref="int"/>.
    /// </param>
    /// <param name="parameter">The optional converter parameter. It is not used by this converter.</param>
    /// <param name="culture">
    /// The culture associated with the binding. It is not used because counting does not depend on culture.
    /// </param>
    /// <returns>
    /// The number of elements in <paramref name="items"/>, or <c>0</c> when <paramref name="items"/> is
    /// <see langword="null"/>.
    /// </returns>
    protected override object? Convert(IEnumerable items, Type targetType, object? parameter, CultureInfo culture)
    {
        if (items is null)
        {
            return 0;
        }

        if (items is ICollection list)
        {
            return list.Count;
        }

        int count = 0;

        foreach (object? item in items!)
        {
            count++;
        }

        return count;
    }
}
