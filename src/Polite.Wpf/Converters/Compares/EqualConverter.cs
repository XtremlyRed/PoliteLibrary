namespace Polite.Wpf;

/// <summary>
/// Provides a value converter that compares values for equality using <see cref="CompareMode.Equal"/>.
/// </summary>
public class EqualConverter : CompareConverter
{
    /// <summary>
    /// Initializes a new instance of the EqualConverter class with a comparison mode set to Equal.
    /// </summary>
    public EqualConverter()
        : base(CompareMode.Equal) { }
}
