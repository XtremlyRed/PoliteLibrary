namespace Polite.Wpf;

/// <summary>
/// Provides a XAML markup extension that exposes a <see cref="char"/> value through
/// <see cref="DataExtension{T}.Value"/>.
/// </summary>
/// <remarks>
/// Use this extension to supply a character value in XAML, for example <c>{wpf:CharExtension Value=A}</c>. The content
/// property is <see cref="DataExtension{T}.Value"/>, so the character can also be specified as the extension's direct
/// content.
/// </remarks>
[ContentProperty(nameof(Value))]
public class CharExtension : DataExtension<char>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CharExtension"/> class with the default <see cref="char"/> value.
    /// </summary>
    public CharExtension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="CharExtension"/> class with the specified character value.
    /// </summary>
    /// <param name="value">The character assigned to <see cref="DataExtension{T}.Value"/>.</param>
    public CharExtension(char value)
        : base(value) { }
}

/// <summary>
/// Provides a XAML markup extension that exposes a <see cref="decimal"/> value through
/// <see cref="DataExtension{T}.Value"/>.
/// </summary>
/// <remarks>
/// Use this extension to supply a decimal value in XAML, for example <c>{wpf:DecimalExtension Value=12.34}</c>. The
/// value is stored unchanged and returned by <see cref="DataExtension{T}.ProvideValue(IServiceProvider)"/>.
/// </remarks>
public class DecimalExtension : DataExtension<decimal>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DecimalExtension"/> class with the default <see cref="decimal"/>
    /// value.
    /// </summary>
    public DecimalExtension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="DecimalExtension"/> class with the specified decimal value.
    /// </summary>
    /// <param name="value">The decimal value assigned to <see cref="DataExtension{T}.Value"/>.</param>
    public DecimalExtension(decimal value)
        : base(value) { }
}

/// <summary>
/// Provides a XAML markup extension that exposes a <see cref="bool"/> value through
/// <see cref="DataExtension{T}.Value"/>.
/// </summary>
/// <remarks>
/// Use this extension to supply a boolean value in XAML, for example <c>{wpf:BooleanExtension Value=True}</c>. The
/// value is stored unchanged and returned by <see cref="DataExtension{T}.ProvideValue(IServiceProvider)"/>.
/// </remarks>
public class BooleanExtension : DataExtension<bool>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BooleanExtension"/> class with the default <see cref="bool"/>
    /// value.
    /// </summary>
    public BooleanExtension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="BooleanExtension"/> class with the specified boolean value.
    /// </summary>
    /// <param name="value">The boolean value assigned to <see cref="DataExtension{T}.Value"/>.</param>
    public BooleanExtension(bool value)
        : base(value) { }
}

/// <summary>
/// Provides a XAML markup extension that exposes a <see cref="string"/> value through
/// <see cref="DataExtension{T}.Value"/>.
/// </summary>
/// <remarks>
/// Use this extension to supply a string value in XAML, for example <c>{wpf:StringExtension Value=Hello}</c>. A
/// <see langword="null"/> value is allowed and is returned unchanged.
/// </remarks>
public class StringExtension : DataExtension<string>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StringExtension"/> class with a <see langword="null"/> value.
    /// </summary>
    public StringExtension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="StringExtension"/> class with the specified string value.
    /// </summary>
    /// <param name="value">
    /// The string assigned to <see cref="DataExtension{T}.Value"/>; may be <see langword="null"/>.
    /// </param>
    public StringExtension(string? value)
        : base(value) { }
}

/// <summary>
/// Provides a XAML markup extension that exposes an <see cref="sbyte"/> value through
/// <see cref="DataExtension{T}.Value"/>.
/// </summary>
/// <remarks>
/// Use this extension to supply a signed byte value in XAML, for example <c>{wpf:SByteExtension Value=-42}</c>. The
/// value is stored unchanged and returned by <see cref="DataExtension{T}.ProvideValue(IServiceProvider)"/>.
/// </remarks>
public class SByteExtension : DataExtension<sbyte>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SByteExtension"/> class with the default <see cref="sbyte"/> value.
    /// </summary>
    public SByteExtension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="SByteExtension"/> class with the specified signed byte value.
    /// </summary>
    /// <param name="value">The signed byte value assigned to <see cref="DataExtension{T}.Value"/>.</param>
    public SByteExtension(sbyte value)
        : base(value) { }
}

/// <summary>
/// Provides a XAML markup extension that exposes a <see cref="byte"/> value through
/// <see cref="DataExtension{T}.Value"/>.
/// </summary>
/// <remarks>
/// Use this extension to supply a byte value in XAML, for example <c>{wpf:ByteExtension Value=200}</c>. The value is
/// stored unchanged and returned by <see cref="DataExtension{T}.ProvideValue(IServiceProvider)"/>.
/// </remarks>
public class ByteExtension : DataExtension<byte>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ByteExtension"/> class with the default <see cref="byte"/> value.
    /// </summary>
    public ByteExtension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="ByteExtension"/> class with the specified byte value.
    /// </summary>
    /// <param name="value">The byte value assigned to <see cref="DataExtension{T}.Value"/>.</param>
    public ByteExtension(byte value)
        : base(value) { }
}

/// <summary>
/// Provides a XAML markup extension that exposes a <see cref="double"/> value through
/// <see cref="DataExtension{T}.Value"/>.
/// </summary>
/// <remarks>
/// Use this extension to supply a double-precision floating-point value in XAML, for example
/// <c>{wpf:DoubleExtension Value=1.5}</c>. The value is stored unchanged and returned by
/// <see cref="DataExtension{T}.ProvideValue(IServiceProvider)"/>.
/// </remarks>
public class DoubleExtension : DataExtension<double>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DoubleExtension"/> class with the default <see cref="double"/> value.
    /// </summary>
    public DoubleExtension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="DoubleExtension"/> class with the specified double value.
    /// </summary>
    /// <param name="value">The double value assigned to <see cref="DataExtension{T}.Value"/>.</param>
    public DoubleExtension(double value)
        : base(value) { }
}

/// <summary>
/// Provides a XAML markup extension that exposes a single-precision floating-point value through
/// <see cref="DataExtension{T}.Value"/>.
/// </summary>
/// <remarks>
/// Use this extension to supply a <see cref="float"/> value in XAML, for example <c>{wpf:SingleExtension Value=1.5}</c>.
/// The value is stored unchanged and returned by <see cref="DataExtension{T}.ProvideValue(IServiceProvider)"/>.
/// </remarks>
public class SingleExtension : DataExtension<float>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SingleExtension"/> class with the default <see cref="float"/> value.
    /// </summary>
    public SingleExtension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="SingleExtension"/> class with the specified floating-point value.
    /// </summary>
    /// <param name="value">The floating-point value assigned to <see cref="DataExtension{T}.Value"/>.</param>
    public SingleExtension(float value)
        : base(value) { }
}

/// <summary>
/// Provides a XAML markup extension that exposes an unsigned 64-bit integer value through
/// <see cref="DataExtension{T}.Value"/>.
/// </summary>
/// <remarks>
/// Use this extension to supply a <see cref="ulong"/> value in XAML, for example
/// <c>{wpf:UInt64Extension Value=18446744073709551615}</c>. The value is stored unchanged and returned by
/// <see cref="DataExtension{T}.ProvideValue(IServiceProvider)"/>.
/// </remarks>
public class UInt64Extension : DataExtension<ulong>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UInt64Extension"/> class with the default <see cref="ulong"/> value.
    /// </summary>
    public UInt64Extension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="UInt64Extension"/> class with the specified unsigned long value.
    /// </summary>
    /// <param name="value">The unsigned long value assigned to <see cref="DataExtension{T}.Value"/>.</param>
    public UInt64Extension(ulong value)
        : base(value) { }
}

/// <summary>
/// Provides a XAML markup extension that exposes a 64-bit signed integer value through
/// <see cref="DataExtension{T}.Value"/>.
/// </summary>
/// <remarks>
/// Use this extension to supply a <see cref="long"/> value in XAML, for example <c>{wpf:Int64Extension Value=42}</c>.
/// The value is stored unchanged and returned by <see cref="DataExtension{T}.ProvideValue(IServiceProvider)"/>.
/// </remarks>
public class Int64Extension : DataExtension<long>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Int64Extension"/> class with the default <see cref="long"/> value.
    /// </summary>
    public Int64Extension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="Int64Extension"/> class with the specified long value.
    /// </summary>
    /// <param name="value">The long value assigned to <see cref="DataExtension{T}.Value"/>.</param>
    public Int64Extension(long value)
        : base(value) { }
}

/// <summary>
/// Provides a XAML markup extension that exposes an unsigned 16-bit integer value through
/// <see cref="DataExtension{T}.Value"/>.
/// </summary>
/// <remarks>
/// Use this extension to supply a <see cref="ushort"/> value in XAML, for example <c>{wpf:UInt16Extension Value=42}</c>.
/// The value is stored unchanged and returned by <see cref="DataExtension{T}.ProvideValue(IServiceProvider)"/>.
/// </remarks>
public class UInt16Extension : DataExtension<ushort>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UInt16Extension"/> class with the default <see cref="ushort"/> value.
    /// </summary>
    public UInt16Extension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="UInt16Extension"/> class with the specified unsigned short value.
    /// </summary>
    /// <param name="value">The unsigned short value assigned to <see cref="DataExtension{T}.Value"/>.</param>
    public UInt16Extension(ushort value)
        : base(value) { }
}

/// <summary>
/// Provides a XAML markup extension that exposes a 16-bit signed integer value through
/// <see cref="DataExtension{T}.Value"/>.
/// </summary>
/// <remarks>
/// Use this extension to supply a <see cref="short"/> value in XAML, for example <c>{wpf:Int16Extension Value=42}</c>.
/// The value is stored unchanged and returned by <see cref="DataExtension{T}.ProvideValue(IServiceProvider)"/>.
/// </remarks>
public class Int16Extension : DataExtension<short>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Int16Extension"/> class with the default <see cref="short"/> value.
    /// </summary>
    public Int16Extension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="Int16Extension"/> class with the specified short value.
    /// </summary>
    /// <param name="value">The short value assigned to <see cref="DataExtension{T}.Value"/>.</param>
    public Int16Extension(short value)
        : base(value) { }
}

/// <summary>
/// Provides a XAML markup extension that exposes an unsigned 32-bit integer value through
/// <see cref="DataExtension{T}.Value"/>.
/// </summary>
/// <remarks>
/// Use this extension to supply a <see cref="uint"/> value in XAML, for example <c>{wpf:UInt32Extension Value=42}</c>.
/// The value is stored unchanged and returned by <see cref="DataExtension{T}.ProvideValue(IServiceProvider)"/>.
/// </remarks>
public class UInt32Extension : DataExtension<uint>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UInt32Extension"/> class with the default <see cref="uint"/> value.
    /// </summary>
    public UInt32Extension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="UInt32Extension"/> class with the specified unsigned integer value.
    /// </summary>
    /// <param name="value">The unsigned integer value assigned to <see cref="DataExtension{T}.Value"/>.</param>
    public UInt32Extension(uint value)
        : base(value) { }
}

/// <summary>
/// Provides a XAML markup extension that exposes a 32-bit signed integer value through
/// <see cref="DataExtension{T}.Value"/>.
/// </summary>
/// <remarks>
/// Use this extension to supply an <see cref="int"/> value in XAML, for example <c>{wpf:Int32Extension Value=42}</c>.
/// The value is stored unchanged and returned by <see cref="DataExtension{T}.ProvideValue(IServiceProvider)"/>.
/// </remarks>
public class Int32Extension : DataExtension<int>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Int32Extension"/> class with the default <see cref="int"/> value.
    /// </summary>
    public Int32Extension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="Int32Extension"/> class with the specified integer value.
    /// </summary>
    /// <param name="value">The integer value assigned to <see cref="DataExtension{T}.Value"/>.</param>
    public Int32Extension(int value)
        : base(value) { }
}

/// <summary>
/// Serves as the base class for XAML markup extensions that wrap a single value of type
/// <typeparamref name="T"/>.
/// </summary>
/// <typeparam name="T">The type of the wrapped value.</typeparam>
/// <remarks>
/// <para>
/// <see cref="Value"/> is both the default property and the content property of the extension, so a value can be
/// supplied either by attribute (<c>Value=...</c>) or as the extension's direct content.
/// </para>
/// <para>
/// <see cref="ProvideValue(IServiceProvider)"/> returns the wrapped value itself rather than the extension
/// instance, allowing the extension to be used wherever a <typeparamref name="T"/> is expected in XAML.
/// </para>
/// </remarks>
[DefaultProperty(nameof(Value))]
[ContentProperty(nameof(Value))]
public abstract partial class DataExtension<T> : MarkupExtension
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DataExtension{T}"/> class with the default value of
    /// <typeparamref name="T"/>.
    /// </summary>
    public DataExtension() { }

    /// <summary>
    /// Gets or sets the value supplied by this markup extension.
    /// </summary>
    /// <value>
    /// The wrapped value. The default is <see langword="default"/> for <typeparamref name="T"/> (or
    /// <see langword="null"/> when <typeparamref name="T"/> is a reference type).
    /// </value>
    public T? Value { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="DataExtension{T}"/> class with the specified value.
    /// </summary>
    /// <param name="value">
    /// The value assigned to <see cref="Value"/>; may be <see langword="null"/> when <typeparamref name="T"/> allows it.
    /// </param>
    protected DataExtension(T? value)
    {
        Value = value;
    }

    #region hide base function

    /// <summary>
    /// Inherited implementation that is hidden from IntelliSense and the object browser.
    /// </summary>
    /// <param name="obj">The object to compare with the current instance.</param>
    /// <returns>The result of <see cref="object.Equals(object?)"/> for the current instance.</returns>
    /// <remarks>
    /// Marked with <see cref="EditorBrowsableAttribute"/> to keep reference-type members from cluttering the XAML
    /// authoring experience.
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public override bool Equals(object? obj)
    {
        return base.Equals(obj);
    }

    /// <summary>
    /// Inherited hash-code implementation that is hidden from IntelliSense and the object browser.
    /// </summary>
    /// <returns>The hash code supplied by <see cref="object.GetHashCode()"/>.</returns>
    /// <remarks>
    /// Marked with <see cref="EditorBrowsableAttribute"/> to keep reference-type members from cluttering the XAML
    /// authoring experience.
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    /// <summary>
    /// Inherited string conversion that is hidden from IntelliSense and the object browser.
    /// </summary>
    /// <returns>The type name supplied by <see cref="object.ToString()"/>.</returns>
    /// <remarks>
    /// Marked with <see cref="EditorBrowsableAttribute"/> to keep reference-type members from cluttering the XAML
    /// authoring experience.
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public override string? ToString()
    {
        return base.ToString();
    }

    #endregion


    /// <summary>
    /// Returns the wrapped value for use by the XAML parser.
    /// </summary>
    /// <param name="serviceProvider">
    /// The service provider supplied by the XAML parser; it is not used by this implementation.
    /// </param>
    /// <returns>The current value of <see cref="Value"/>.</returns>
    /// <remarks>
    /// The value is returned as-is, even when it is <see langword="null"/>; the null-forgiving operator is used because
    /// the return type is non-nullable.
    /// </remarks>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return Value!;
    }
}
