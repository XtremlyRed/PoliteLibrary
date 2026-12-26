using System.Windows.Media.Animation;

namespace Polite.Wpf;

/// <summary>
/// Provides extension methods for creating WPF easing functions from the <see cref="EasingFunction"/> enumeration.
/// </summary>
/// <remarks>
/// The <see cref="WithEasing(EasingFunction, EasingMode)"/> method maps each <see cref="EasingFunction"/> value to
/// the corresponding built-in <see cref="IEasingFunction"/> implementation in
/// <see cref="System.Windows.Media.Animation"/> and applies the requested <see cref="EasingMode"/> in a single call.
/// </remarks>
public static class EasingFunctionExtensions
{
    /// <summary>
    /// Creates a WPF easing function instance that corresponds to the specified easing function kind and mode.
    /// </summary>
    /// <param name="easingFunction">The kind of easing function to create.</param>
    /// <param name="easingMode">The easing mode to apply to the created easing function.</param>
    /// <returns>
    /// A new <see cref="IEasingFunction"/> instance configured with <paramref name="easingMode"/>, or
    /// <see langword="null"/> when <paramref name="easingFunction"/> has no mapping (including
    /// <see cref="EasingFunction.Linear"/> and any undefined value).
    /// </returns>
    /// <remarks>
    /// The returned instance is newly allocated on each call. Callers that require linear motion can use
    /// <see langword="null"/> as the easing function in WPF animations, since linear interpolation is the default
    /// behavior when no easing function is supplied.
    /// </remarks>
    public static IEasingFunction? WithEasing(this EasingFunction easingFunction, EasingMode easingMode)
    {
        return easingFunction switch
        {
            EasingFunction.Back => new BackEase() { EasingMode = easingMode },
            EasingFunction.Bounce => new BounceEase() { EasingMode = easingMode },
            EasingFunction.Circle => new CircleEase() { EasingMode = easingMode },
            EasingFunction.Cubic => new CubicEase() { EasingMode = easingMode },
            EasingFunction.Elastic => new ElasticEase() { EasingMode = easingMode },
            EasingFunction.Exponential => new ExponentialEase() { EasingMode = easingMode },
            EasingFunction.Power => new PowerEase() { EasingMode = easingMode },
            EasingFunction.Quadratic => new QuadraticEase() { EasingMode = easingMode },
            EasingFunction.Quartic => new QuarticEase() { EasingMode = easingMode },
            EasingFunction.Quintic => new QuinticEase() { EasingMode = easingMode },
            EasingFunction.Sine => new SineEase() { EasingMode = easingMode },
            _ => null!,
        };
    }
}

/// <summary>
/// Specifies the kind of easing function to create for an animation.
/// </summary>
/// <remarks>
/// Easing functions control how an animated value progresses over time, enabling effects such as acceleration,
/// deceleration, overshoot, or bouncing. Each value (except <see cref="Linear"/>) maps to a concrete WPF
/// <see cref="IEasingFunction"/> implementation through
/// <see cref="EasingFunctionExtensions.WithEasing(EasingFunction, EasingMode)"/>.
/// </remarks>
public enum EasingFunction
{
    /// <summary>
    /// Represents linear interpolation with no easing. This value is not mapped by
    /// <see cref="EasingFunctionExtensions.WithEasing(EasingFunction, EasingMode)"/>, which returns
    /// <see langword="null"/> for it.
    /// </summary>
    Linear,

    /// <summary>
    /// Represents an easing function that retracts the motion slightly before it begins, creating an anticipation
    /// effect. Maps to <see cref="BackEase"/>.
    /// </summary>
    Back,

    /// <summary>
    /// Represents an easing function that produces a bouncing effect at the end of the animation. Maps to
    /// <see cref="BounceEase"/>.
    /// </summary>
    Bounce,

    /// <summary>
    /// Represents a circular easing function that accelerates or decelerates using a circular curve. Maps to
    /// <see cref="CircleEase"/>.
    /// </summary>
    Circle,

    /// <summary>
    /// Represents a cubic easing function that accelerates or decelerates using a cubic curve. Maps to
    /// <see cref="CubicEase"/>.
    /// </summary>
    Cubic,

    /// <summary>
    /// Represents an elastic easing function that simulates spring-like motion with oscillation. Maps to
    /// <see cref="ElasticEase"/>.
    /// </summary>
    Elastic,

    /// <summary>
    /// Represents an exponential easing function that accelerates or decelerates using an exponential curve. Maps to
    /// <see cref="ExponentialEase"/>.
    /// </summary>
    Exponential,

    /// <summary>
    /// Represents a power-based easing function that accelerates or decelerates using a polynomial curve. Maps to
    /// <see cref="PowerEase"/>.
    /// </summary>
    Power,

    /// <summary>
    /// Represents a quadratic easing function that accelerates or decelerates using a quadratic curve. Maps to
    /// <see cref="QuadraticEase"/>.
    /// </summary>
    Quadratic,

    /// <summary>
    /// Represents a quartic easing function that accelerates or decelerates using a quartic curve. Maps to
    /// <see cref="QuarticEase"/>.
    /// </summary>
    Quartic,

    /// <summary>
    /// Represents a quintic easing function that accelerates or decelerates using a quintic curve. Maps to
    /// <see cref="QuinticEase"/>.
    /// </summary>
    Quintic,

    /// <summary>
    /// Represents a sinusoidal easing function that accelerates or decelerates using a sine curve. Maps to
    /// <see cref="SineEase"/>.
    /// </summary>
    Sine,
}
