using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Polite;

/// <summary>
/// Supplies allocation-conscious strongly typed conversions between primitive, nullable, and enum values, together with a global registry for custom converters.
/// </summary>
/// <remarks>
/// Conversions start through <see cref="Typed{TFrom}(TFrom)"/> and never box the source through <see langword="object"/>.
/// Built-in converters are expression trees compiled once per source and target type pair, while converters registered through <see cref="ConvertRegister{TFrom, TTo}(Func{TFrom, TTo})"/> take precedence over the built-in behavior.
/// </remarks>
public static class TypeConverterExtensions
{
    /// <summary>
    /// Stores user-registered converters keyed by the source and target type pair.
    /// </summary>
    /// <remarks>Entries are process-wide and thread-safe; registering the same pair again replaces the previous delegate.</remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private static readonly ConcurrentDictionary<(Type From, Type To), Delegate> typedConverters = new();

    /// <summary>
    /// Wraps a source value in a <see cref="TypedConversion{TFrom}"/> so the target type can be inferred from <c>To</c> instead of from the source.
    /// </summary>
    /// <typeparam name="TFrom">The compile-time type of the source value.</typeparam>
    /// <param name="value">The value that will be converted.</param>
    /// <returns>A readonly conversion wrapper carrying <paramref name="value"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TypedConversion<TFrom> Typed<TFrom>(this TFrom value)
    {
        return new(value);
    }

    /// <summary>
    /// Runs the typed conversion pipeline for a single source and target type pair.
    /// </summary>
    /// <typeparam name="TFrom">The source type.</typeparam>
    /// <typeparam name="TTo">The target type.</typeparam>
    /// <param name="from">The source value to convert.</param>
    /// <param name="culture">The culture passed to formatting and parsing operations; <see langword="null"/> selects <see cref="CultureInfo.CurrentCulture"/>.</param>
    /// <returns>The converted value, or <see langword="default"/> when <paramref name="from"/> is null and <typeparamref name="TTo"/> can represent null.</returns>
    /// <exception cref="InvalidCastException">Thrown when <paramref name="from"/> is null for a non-nullable target, when the cached converter fails with a formatting or argument error, or when no conversion is available.</exception>
    /// <remarks>
    /// A converter registered through <see cref="ConvertRegister{TFrom, TTo}(Func{TFrom, TTo})"/> is invoked directly without culture wrapping or exception translation.
    /// Otherwise the compiled delegate from <see cref="TypedConverterCache{TFrom, TTo}"/> is used, and its <see cref="FormatException"/> or <see cref="ArgumentException"/> failures are wrapped in an <see cref="InvalidCastException"/>.
    /// </remarks>
    private static TTo ConvertTyped<TFrom, TTo>(TFrom from, CultureInfo? culture)
    {
        culture ??= CultureInfo.CurrentCulture;
        if (IsNull(from))
        {
            return CanBeNull<TTo>() ? default! : throw new InvalidCastException($"Cannot convert null to non-nullable type {typeof(TTo)}.");
        }

        if (typedConverters.TryGetValue((typeof(TFrom), typeof(TTo)), out Delegate? registered))
        {
            return ((Func<TFrom, TTo>)registered)(from);
        }

        try
        {
            return TypedConverterCache<TFrom, TTo>.Converter(from, culture);
        }
        catch (FormatException exception)
        {
            throw new InvalidCastException($"Cannot convert {typeof(TFrom)} to {typeof(TTo)} using culture {culture.Name}.", exception);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidCastException($"Cannot convert {typeof(TFrom)} to {typeof(TTo)} using culture {culture.Name}.", exception);
        }

        /// <summary>
        /// Reports whether <typeparamref name="T"/> accepts null values.
        /// </summary>
        /// <typeparam name="T">The type to inspect.</typeparam>
        /// <returns><see langword="true"/> for reference types and <see cref="Nullable{T}"/> value types; <see langword="false"/> for non-nullable value types.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static bool CanBeNull<T>()
        {
            return !typeof(T).IsValueType || Nullable.GetUnderlyingType(typeof(T)) is not null;
        }

        /// <summary>
        /// Detects a null source value for both reference and nullable value type arguments.
        /// </summary>
        /// <typeparam name="T">The compile-time type of the source value.</typeparam>
        /// <param name="value">The value to test.</param>
        /// <returns>
        /// <see langword="true"/> when <typeparamref name="T"/> is a reference type and <paramref name="value"/> is null, or when <typeparamref name="T"/> is <see cref="Nullable{T}"/> with no value; otherwise <see langword="false"/>.
        /// </returns>
        /// <remarks>Non-nullable value types always return <see langword="false"/>.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static bool IsNull<T>(T value)
        {
            return !typeof(T).IsValueType ? value is null : Nullable.GetUnderlyingType(typeof(T)) is not null && EqualityComparer<T>.Default.Equals(value, default!);
        }
    }

    /// <summary>
    /// Registers or replaces a strongly typed converter for the <typeparamref name="TFrom"/> to <typeparamref name="TTo"/> pair.
    /// </summary>
    /// <typeparam name="TFrom">The source type handled by <paramref name="converter"/>.</typeparam>
    /// <typeparam name="TTo">The target type produced by <paramref name="converter"/>.</typeparam>
    /// <param name="converter">The conversion delegate; it receives the source value and returns the target value.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="converter"/> is <see langword="null"/>.</exception>
    /// <remarks>The registration is stored in a process-wide concurrent dictionary and takes precedence over the built-in converter for the same type pair.</remarks>
    public static void ConvertRegister<TFrom, TTo>(Func<TFrom, TTo> converter)
    {
        if (converter is null)
        {
            throw new ArgumentNullException(nameof(converter));
        }
        typedConverters[(typeof(TFrom), typeof(TTo))] = converter;
    }

    /// <summary>
    /// Represents a stack-only source value for fluent typed conversion through <see cref="To{TTo}()"/>.
    /// </summary>
    /// <typeparam name="TFrom">The type of the wrapped source value.</typeparam>
    /// <remarks>
    /// Being a <see langword="ref struct"/>, this wrapper cannot be boxed or stored on the heap, and the source type is fixed while callers only specify the target type on <c>To</c>.
    /// </remarks>
    public readonly ref struct TypedConversion<TFrom>
    {
        /// <summary>
        /// Holds the source value that will be converted when <c>To</c> is called.
        /// </summary>
        private readonly TFrom value;

        /// <summary>
        /// Creates a conversion wrapper around a source value.
        /// </summary>
        /// <param name="value">The source value to convert later.</param>
        /// <remarks>Called by <see cref="Typed{TFrom}(TFrom)"/> rather than directly by callers.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal TypedConversion(TFrom value)
        {
            this.value = value;
        }

        /// <summary>
        /// Converts the wrapped source value to <typeparamref name="TTo"/> using <see cref="CultureInfo.CurrentCulture"/>.
        /// </summary>
        /// <typeparam name="TTo">The target type to produce.</typeparam>
        /// <returns>The converted value.</returns>
        /// <exception cref="InvalidCastException">Thrown when the conversion is unavailable or fails.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TTo To<TTo>()
        {
            return ConvertTyped<TFrom, TTo>(value, CultureInfo.CurrentCulture);
        }

        /// <summary>
        /// Converts the wrapped source value to <typeparamref name="TTo"/> using an explicit culture for parsing and formatting.
        /// </summary>
        /// <typeparam name="TTo">The target type to produce.</typeparam>
        /// <param name="culture">The culture used by numeric and string conversions; <see langword="null"/> falls back to <see cref="CultureInfo.CurrentCulture"/>.</param>
        /// <returns>The converted value.</returns>
        /// <exception cref="InvalidCastException">Thrown when the conversion is unavailable or fails.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TTo To<TTo>(CultureInfo? culture)
        {
            return ConvertTyped<TFrom, TTo>(value, culture);
        }
    }

    /// <summary>
    /// Holds the once-compiled converter delegate for a specific source and target type pair.
    /// </summary>
    /// <typeparam name="TFrom">The source type of the conversion.</typeparam>
    /// <typeparam name="TTo">The target type of the conversion.</typeparam>
    /// <remarks>
    /// Each closed generic type has its own static state, so expression compilation occurs only once per pair for the lifetime of the process.
    /// </remarks>
    private static class TypedConverterCache<TFrom, TTo>
    {
        /// <summary>
        /// Stores the compiled conversion delegate that accepts the source value and the culture to apply.
        /// </summary>
        /// <remarks>Initialized eagerly through <see cref="Create"/> when the closed cache type is first used.</remarks>
        internal static readonly Func<TFrom, CultureInfo, TTo> Converter = Create();

        /// <summary>
        /// Builds an expression tree that implements the built-in conversion for <typeparamref name="TFrom"/> to <typeparamref name="TTo"/> and compiles it into a delegate.
        /// </summary>
        /// <returns>A compiled converter delegate, or a delegate that throws <see cref="InvalidCastException"/> when no built-in conversion exists.</returns>
        /// <remarks>
        /// The following conversions are supported:
        /// <list type="bullet">
        /// <item><description>Identity conversion when source and target types are identical.</description></item>
        /// <item><description>Case-insensitive <see cref="string"/> to enum parsing, including nullable enum targets.</description></item>
        /// <item><description><see cref="string"/> to <see cref="bool"/> through <see cref="bool.Parse(string)"/>, including nullable targets.</description></item>
        /// <item><description><see cref="string"/> to <see cref="char"/> through <see cref="ParseChar(string)"/>, including nullable targets.</description></item>
        /// <item><description>Numeric, enum, and <see cref="bool"/> values to <see cref="string"/>, using the supplied culture for numeric formatting and returning null for empty nullable sources.</description></item>
        /// <item><description><see cref="string"/> to numeric types through a static <c>Parse(string, IFormatProvider)</c> method, including nullable targets.</description></item>
        /// <item><description>Numeric and enum values to numeric or enum targets through checked conversions of the underlying types.</description></item>
        /// <item><description>All other pairs produce a delegate that throws <see cref="InvalidCastException"/> and suggests registering a converter with <see cref="ConvertRegister{TFrom, TTo}(Func{TFrom, TTo})"/>.</description></item>
        /// </list>
        /// Checked numeric conversions can throw <see cref="OverflowException"/> at runtime when the value does not fit the target type.
        /// </remarks>
        private static Func<TFrom, CultureInfo, TTo> Create()
        {
            ParameterExpression source = Expression.Parameter(typeof(TFrom), "source");
            ParameterExpression culture = Expression.Parameter(typeof(CultureInfo), "culture");
            Type sourceType = typeof(TFrom);
            Type targetType = typeof(TTo);
            Type sourceCore = Nullable.GetUnderlyingType(sourceType) ?? sourceType;
            Type targetCore = Nullable.GetUnderlyingType(targetType) ?? targetType;

            if (sourceType == targetType)
            {
                return Expression.Lambda<Func<TFrom, CultureInfo, TTo>>(Expression.Convert(source, targetType), source, culture).Compile();
            }

            if (sourceType == typeof(string) && targetCore.IsEnum)
            {
                MethodInfo parse = typeof(TypedConverterCache<TFrom, TTo>).GetMethod(nameof(ParseEnum), BindingFlags.Static | BindingFlags.NonPublic)!.MakeGenericMethod(targetCore);
                Expression parsed = Expression.Call(parse, source, culture);
                if (Nullable.GetUnderlyingType(targetType) is not null)
                {
                    parsed = Expression.Convert(parsed, targetType);
                }

                return Expression.Lambda<Func<TFrom, CultureInfo, TTo>>(parsed, source, culture).Compile();
            }

            if (sourceType == typeof(string) && targetCore == typeof(bool))
            {
                Expression parsed = Expression.Call(typeof(bool), nameof(bool.Parse), Type.EmptyTypes, source);
                if (Nullable.GetUnderlyingType(targetType) is not null)
                {
                    parsed = Expression.Convert(parsed, targetType);
                }

                return Expression.Lambda<Func<TFrom, CultureInfo, TTo>>(parsed, source, culture).Compile();
            }

            if (sourceType == typeof(string) && targetCore == typeof(char))
            {
                Expression parsed = Expression.Call(typeof(TypedConverterCache<TFrom, TTo>), nameof(ParseChar), Type.EmptyTypes, source);
                if (Nullable.GetUnderlyingType(targetType) is not null)
                {
                    parsed = Expression.Convert(parsed, targetType);
                }

                return Expression.Lambda<Func<TFrom, CultureInfo, TTo>>(parsed, source, culture).Compile();
            }

            if (targetType == typeof(string) && (IsNumeric(sourceCore) || sourceCore.IsEnum || sourceCore == typeof(bool)))
            {
                bool hasValue = Nullable.GetUnderlyingType(sourceType) is not null;
                Expression value = hasValue ? Expression.Property(source, "Value") : source;
                MethodInfo? toString = IsNumeric(sourceCore) ? sourceCore.GetMethod(nameof(ToString), new[] { typeof(IFormatProvider) }) : sourceCore.GetMethod(nameof(ToString), Type.EmptyTypes);
                if (toString is not null)
                {
                    MethodCallExpression formatted = IsNumeric(sourceCore) ? Expression.Call(value, toString, culture) : Expression.Call(value, toString);
                    Expression body = hasValue ? Expression.Condition(Expression.Property(source, "HasValue"), formatted, Expression.Constant(null, typeof(string))) : formatted;
                    return Expression.Lambda<Func<TFrom, CultureInfo, TTo>>(body, source, culture).Compile();
                }
            }

            if (sourceType == typeof(string) && IsNumeric(targetCore))
            {
                MethodInfo? parse = targetCore.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string), typeof(IFormatProvider) }, null);
                if (parse is not null)
                {
                    Expression parsed = Expression.Call(parse, source, culture);
                    if (Nullable.GetUnderlyingType(targetType) is not null)
                    {
                        parsed = Expression.Convert(parsed, targetType);
                    }

                    return Expression.Lambda<Func<TFrom, CultureInfo, TTo>>(parsed, source, culture).Compile();
                }
            }

            if ((IsNumeric(sourceCore) || sourceCore.IsEnum) && (IsNumeric(targetCore) || targetCore.IsEnum))
            {
                Expression value = source;
                if (sourceCore.IsEnum)
                {
                    value = Expression.Convert(value, Nullable.GetUnderlyingType(sourceType) is null ? Enum.GetUnderlyingType(sourceCore) : typeof(Nullable<>).MakeGenericType(Enum.GetUnderlyingType(sourceCore)));
                }

                value = targetCore.IsEnum ? Expression.ConvertChecked(value, Nullable.GetUnderlyingType(targetType) is null ? Enum.GetUnderlyingType(targetCore) : typeof(Nullable<>).MakeGenericType(Enum.GetUnderlyingType(targetCore))) : Expression.ConvertChecked(value, targetType);
                if (targetCore.IsEnum)
                {
                    value = Expression.Convert(value, targetType);
                }

                return Expression.Lambda<Func<TFrom, CultureInfo, TTo>>(value, source, culture).Compile();
            }

            NewExpression exception = Expression.New(typeof(InvalidCastException).GetConstructor(new[] { typeof(string) })!, Expression.Constant($"No strongly typed converter is available from {sourceType} to {targetType}. Register one with ConvertRegister."));
            UnaryExpression throwExpression = Expression.Throw(exception, targetType);
            return Expression.Lambda<Func<TFrom, CultureInfo, TTo>>(throwExpression, source, culture).Compile();
        }

        /// <summary>
        /// Parses an enum value from text while ignoring letter casing.
        /// </summary>
        /// <typeparam name="TEnum">The enum type to parse.</typeparam>
        /// <param name="value">The enum member name or numeric text to parse.</param>
        /// <param name="culture">The culture supplied by the conversion pipeline; enum parsing ignores it.</param>
        /// <returns>The parsed enum value.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is not a valid name or numeric value for <typeparamref name="TEnum"/>.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static TEnum ParseEnum<TEnum>(string value, CultureInfo culture)
            where TEnum : struct, Enum
        {
            return Enum.TryParse(value, ignoreCase: true, out TEnum result) ? result : throw new ArgumentException($"'{value}' is not a valid {typeof(TEnum)} value.", nameof(value));
        }

        /// <summary>
        /// Converts a string that contains exactly one character into that character.
        /// </summary>
        /// <param name="value">The input string to validate and unwrap.</param>
        /// <returns>The single character held by <paramref name="value"/>.</returns>
        /// <exception cref="FormatException">Thrown when <paramref name="value"/> is empty or contains more than one character.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static char ParseChar(string value)
        {
            return value.Length != 1 ? throw new FormatException("A single character is required.") : value[0];
        }

        /// <summary>
        /// Determines whether a type is treated as numeric or character-like for conversion purposes.
        /// </summary>
        /// <param name="type">The type to classify.</param>
        /// <returns>
        /// <see langword="true"/> when <see cref="Type.GetTypeCode(Type)"/> reports <see cref="TypeCode.Byte"/>, <see cref="TypeCode.SByte"/>, <see cref="TypeCode.Int16"/>, <see cref="TypeCode.UInt16"/>, <see cref="TypeCode.Int32"/>, <see cref="TypeCode.UInt32"/>, <see cref="TypeCode.Int64"/>, <see cref="TypeCode.UInt64"/>, <see cref="TypeCode.Single"/>, <see cref="TypeCode.Double"/>, <see cref="TypeCode.Decimal"/>, or <see cref="TypeCode.Char"/>; otherwise <see langword="false"/>.
        /// </returns>
        /// <remarks>Because <see cref="Type.GetTypeCode(Type)"/> reports an enum's underlying type code, enum types are classified as numeric here as well.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsNumeric(Type type)
        {
            return Type.GetTypeCode(type) switch
            {
                TypeCode.Byte or TypeCode.SByte or TypeCode.Int16 or TypeCode.UInt16 or TypeCode.Int32 or TypeCode.UInt32 or TypeCode.Int64 or TypeCode.UInt64 or TypeCode.Single or TypeCode.Double or TypeCode.Decimal or TypeCode.Char => true,
                _ => false,
            };
        }
    }
}
