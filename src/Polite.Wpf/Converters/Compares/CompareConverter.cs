using System.Diagnostics;
using System.Globalization;

namespace Polite.Wpf;

/// <summary>
/// Identifies the relational operation used when comparing a binding value with a reference value.
/// </summary>
/// <remarks>
/// The enumeration is consumed by <see cref="CompareConverter"/> and its derived converters. Each value represents a
/// standard <see cref="IComparable.CompareTo"/> result check.
/// </remarks>
public enum CompareMode
{
    /// <summary>
    /// Checks whether the binding value equals the reference value.
    /// </summary>
    Equal,

    /// <summary>
    /// Checks whether the binding value differs from the reference value.
    /// </summary>
    NotEqual,

    /// <summary>
    /// Checks whether the binding value is greater than the reference value.
    /// </summary>
    GreaterThan,

    /// <summary>
    /// Checks whether the binding value is greater than or equal to the reference value.
    /// </summary>
    GreaterThanOrEqual,

    /// <summary>
    /// Checks whether the binding value is less than the reference value.
    /// </summary>
    LessThan,

    /// <summary>
    /// Checks whether the binding value is less than or equal to the reference value.
    /// </summary>
    LessThanOrEqual,
}

/// <summary>
/// Provides the shared comparison logic for converters that evaluate an <see cref="IComparable"/> binding value against
/// a configurable reference value and return one of two result objects.
/// </summary>
/// <remarks>
/// <para>
/// The converter obtains the relational operation from the <see cref="CompareMode"/> supplied by the derived type. The
/// value to compare against is supplied through the <see cref="Compare"/> property, which is typically set in XAML.
/// </para>
/// <para>
/// When either the binding value or <see cref="Compare"/> is <see langword="null"/>, the comparison does not match and
/// <see cref="TrueFalseConverter{T}.False"/> is returned. When the reference value is set, the result is selected by
/// calling <see cref="IComparable.CompareTo"/> on the binding value.
/// </para>
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public abstract class CompareConverter : TrueFalseConverter<IComparable>
{
    /// <summary>
    /// Stores the comparison operation that derived converter types supply through their constructors.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    private readonly CompareMode compareMode;

    /// <summary>
    /// Initializes a new instance of the <see cref="CompareConverter"/> class with the specified comparison mode.
    /// </summary>
    /// <param name="compareMode">The relational operation performed by this converter.</param>
    protected CompareConverter(CompareMode compareMode)
    {
        this.compareMode = compareMode;
    }

    /// <summary>
    /// Gets or sets the reference value that the binding value is compared against.
    /// </summary>
    /// <value>
    /// An <see cref="IComparable"/> instance supplied by the caller, typically through XAML. The default value is
    /// <see langword="null"/>, which causes every comparison to evaluate to <see langword="false"/>.
    /// </value>
    /// <remarks>
    /// The binding value and this reference value must be comparable with each other. The concrete comparison is
    /// delegated to <see cref="IComparable.CompareTo"/> on the binding value.
    /// </remarks>
    public IComparable? Compare { get; set; }

    /// <summary>
    /// Evaluates the comparison and returns the configured true or false result object.
    /// </summary>
    /// <param name="value">The comparable value supplied by the binding source.</param>
    /// <param name="targetType">
    /// The type of the binding target property. It is not used because the converter returns the configured result
    /// objects unchanged.
    /// </param>
    /// <param name="parameter">An optional converter parameter. It is not used by this converter.</param>
    /// <param name="culture">
    /// The culture associated with the binding. It is not used because comparison relies on
    /// <see cref="IComparable.CompareTo"/>.
    /// </param>
    /// <returns>
    /// <see cref="TrueFalseConverter{T}.True"/> when the comparison succeeds; otherwise,
    /// <see cref="TrueFalseConverter{T}.False"/>.
    /// </returns>
    protected override object? Convert(IComparable value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool condiction = Match(value, Compare, compareMode);

        return condiction ? True : False;
    }

    /// <summary>
    /// Evaluates a relational comparison between two comparable values using the specified comparison mode.
    /// </summary>
    /// <param name="value">The left-hand value, usually the value produced by the binding source.</param>
    /// <param name="comparer">The right-hand reference value to compare against.</param>
    /// <param name="compareMode">The relational operation to perform.</param>
    /// <returns>
    /// <see langword="true"/> when both values are non-null and the requested comparison is satisfied; otherwise,
    /// <see langword="false"/>. If <paramref name="compareMode"/> is <see langword="null"/> or not a defined
    /// <see cref="CompareMode"/> value, the method returns <see langword="true"/> for non-null operands.
    /// </returns>
    /// <remarks>
    /// This method uses <see cref="IComparable.CompareTo"/> on <paramref name="value"/>. If the two values are not
    /// mutually comparable, <see cref="IComparable.CompareTo"/> can throw an <see cref="ArgumentException"/>.
    /// </remarks>
    public static bool Match(IComparable? value, IComparable? comparer, CompareMode? compareMode)
    {
        return value is not null
            && comparer is not null
            && compareMode switch
            {
                CompareMode.Equal => value!.CompareTo(comparer) == 0,
                CompareMode.NotEqual => value!.CompareTo(comparer) != 0,
                CompareMode.GreaterThan => value!.CompareTo(comparer) > 0,
                CompareMode.GreaterThanOrEqual => value!.CompareTo(comparer) >= 0,
                CompareMode.LessThan => value!.CompareTo(comparer) < 0,
                CompareMode.LessThanOrEqual => value!.CompareTo(comparer) <= 0,
                _ => true,
            };
    }
}
