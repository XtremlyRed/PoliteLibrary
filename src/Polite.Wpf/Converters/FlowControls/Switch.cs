using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;

namespace Polite.Wpf;

/// <summary>
/// Selects an output value by matching a binding value against an ordered collection of <see cref="Case"/> entries,
/// similar to a <see langword="switch"/> statement.
/// </summary>
/// <remarks>
/// <para>
/// The converter iterates through <see cref="Cases"/> and compares the hash code of each case's
/// <see cref="Case.Compare"/> value with the hash code of the binding value. The <see cref="Case.Value"/> of the first
/// matching case is returned. If no case matches, <see cref="DefaultValue"/> is returned.
/// </para>
/// <para>
/// The converter is also a markup extension, so <see cref="Cases"/> can be populated as content in XAML. Because
/// matching is based on hash codes, two different values with the same hash code are treated as equal.
/// </para>
/// </remarks>
[DefaultProperty(nameof(Cases))]
[ContentProperty(nameof(Cases))]
public class Switch : MarkupExtension, IValueConverter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Switch"/> class with an empty case collection.
    /// </summary>
    public Switch()
    {
        Cases = [];
    }

    /// <summary>
    /// Gets the ordered collection of cases evaluated during conversion.
    /// </summary>
    /// <value>
    /// A collection of <see cref="Case"/> instances. The first case whose <see cref="Case.Compare"/> hash code matches
    /// the binding value determines the conversion result.
    /// </value>
    public Collection<Case> Cases { get; }

    /// <summary>
    /// Gets or sets the value returned when no entry in <see cref="Cases"/> matches the binding value.
    /// </summary>
    /// <value>The fallback result object. The default value is <see langword="null"/>.</value>
    public object? DefaultValue { get; set; }

    /// <summary>
    /// Returns the output value of the first matching case, or <see cref="DefaultValue"/> when no case matches.
    /// </summary>
    /// <param name="value">The value produced by the binding source and matched against each case.</param>
    /// <param name="targetType">
    /// The type of the binding target property. It is not used because the configured result object is returned
    /// unchanged.
    /// </param>
    /// <param name="parameter">An optional converter parameter. It is not used by this converter.</param>
    /// <param name="culture">
    /// The culture associated with the binding. It is not used because matching uses hash codes rather than
    /// culture-aware comparison.
    /// </param>
    /// <returns>
    /// The <see cref="Case.Value"/> of the first case whose <see cref="Case.Compare"/> hash code equals the hash code of
    /// <paramref name="value"/>; otherwise, <see cref="DefaultValue"/>.
    /// </returns>
    /// <remarks>
    /// A case with a <see langword="null"/> <see cref="Case.Compare"/> matches a <see langword="null"/> binding value.
    /// </remarks>
    object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        for (int i = 0; i < Cases.Count; i++)
        {
            if (Cases[i].Compare?.GetHashCode() == value?.GetHashCode())
            {
                return Cases[i].Value!;
            }
        }

        return DefaultValue!;
    }

    /// <summary>
    /// Does not support converting a value back to the binding source.
    /// </summary>
    /// <param name="value">The value produced by the binding target.</param>
    /// <param name="targetType">The type of the binding source property.</param>
    /// <param name="parameter">The optional converter parameter.</param>
    /// <param name="culture">The culture associated with the binding.</param>
    /// <returns>This method never returns a value.</returns>
    /// <exception cref="NotImplementedException">
    /// Always thrown because <see cref="Switch"/> supports one-way conversion only.
    /// </exception>
    object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// Returns the current converter instance when the markup extension is evaluated by XAML.
    /// </summary>
    /// <param name="serviceProvider">
    /// The service provider supplied by the XAML parser. It is not used because no external services are required.
    /// </param>
    /// <returns>The current <see cref="Switch"/> instance, which implements <see cref="IValueConverter"/>.</returns>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return this;
    }

    /// <summary>
    /// Represents a collection of <see cref="Case"/> instances that can be accessed by index.
    /// </summary>
    /// <remarks>
    /// This collection provides the standard <see cref="Collection{T}"/> operations for managing cases. It is exposed
    /// as a convenience type for scenarios that prefer a named case collection over
    /// <see cref="Collection{T}"/>.
    /// </remarks>
    public class CaseCollection : Collection<Case> { }
}

/// <summary>
/// Pairs a comparison value with the output value that should be returned when the comparison succeeds.
/// </summary>
/// <remarks>
/// Instances of this class are added to <see cref="Switch.Cases"/>. During conversion, the hash code of
/// <see cref="Compare"/> is compared with the hash code of the binding value, and <see cref="Value"/> is returned for
/// the first matching case.
/// </remarks>
[DebuggerDisplay("{Compare}:{Value}")]
public sealed class Case
{
    /// <summary>
    /// Gets or sets the output value returned when <see cref="Compare"/> matches the binding value.
    /// </summary>
    /// <value>The result object for this case. The default value is <see langword="null"/>.</value>
    public object? Value { get; set; }

    /// <summary>
    /// Gets or sets the value whose hash code is matched against the binding value.
    /// </summary>
    /// <value>The comparison object for this case. The default value is <see langword="null"/>.</value>
    public object? Compare { get; set; }
}
