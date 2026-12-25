using System.Windows.Media.Animation;

namespace Polite.Wpf;

/// <summary>
/// Provides extension methods for working with easing functions and their associated modes.
/// </summary>
/// <remarks>This class contains static methods that simplify the creation and manipulation of easing function
/// instances with specific easing modes. It is intended to enhance usability when working with animation easing in
/// applications.</remarks>
public static class EasingFunctionExtensions
{
    /// <summary>
    /// Creates an easing function instance that corresponds to the specified easing function and mode.
    /// </summary>
    /// <remarks>Use this method to obtain a concrete <see cref="IEasingFunction"/> implementation for
    /// animation scenarios based on the provided <paramref name="easingFunction"/> and <paramref name="easingMode"/>
    /// values.</remarks>
    /// <param name="easingFunction">The type of easing function to create.</param>
    /// <param name="easingMode">The easing mode to apply to the created easing function.</param>
    /// <returns>An <see cref="IEasingFunction"/> instance configured with the specified easing function and mode, or <see
    /// langword="null"/> if the easing function is not recognized.</returns>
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
/// Specifies the type of easing function to use for interpolating values in animations.
/// </summary>
/// <remarks>Easing functions control the rate of change of an animation, allowing for effects such as
/// acceleration, deceleration, or bouncing. The selected easing function determines how the animated value progresses
/// over time, enabling more natural or stylized motion compared to linear interpolation. Choose an easing function
/// based on the desired animation effect.</remarks>
public enum EasingFunction
{
    /// <summary>
    ///
    /// </summary>
    Linear,

    /// <summary>
    /// Gets or sets the back navigation command or state for the control.
    /// </summary>
    Back,

    /// <summary>
    /// Represents the bounce animation type.
    /// </summary>
    Bounce,

    /// <summary>
    /// Represents a geometric circle defined by its center point and radius.
    /// </summary>
    /// <remarks>Use this class to perform calculations or operations related to circles, such as computing
    /// area, circumference, or determining point containment. The circle is typically defined in a two-dimensional
    /// coordinate system.</remarks>
    Circle,

    /// <summary>
    /// Specifies a cubic interpolation method or easing function.
    /// </summary>
    /// <remarks>Use this value to indicate that cubic interpolation should be applied, typically resulting in
    /// smoother transitions compared to linear methods. The specific behavior may depend on the context in which this
    /// value is used.</remarks>
    Cubic,

    /// <summary>
    /// Represents an elastic easing function used for animations that simulate a spring-like motion.
    /// </summary>
    /// <remarks>This type is typically used to create animations where the value overshoots and oscillates
    /// before settling, mimicking the behavior of a spring. It is commonly applied in UI transitions to provide a more
    /// natural and dynamic effect.</remarks>
    Elastic,

    /// <summary>
    /// Represents an exponential mathematical function or distribution.
    /// </summary>
    /// <remarks>Use this type to perform calculations or represent values related to exponential growth,
    /// decay, or probability distributions. The specific behavior depends on the context in which the type is
    /// used.</remarks>
    Exponential,

    /// <summary>
    /// Gets or sets the power level or value associated with this instance.
    /// </summary>
    Power,

    /// <summary>
    /// Represents a quadratic equation or function, typically of the form ax² + bx + c.
    /// </summary>
    /// <remarks>Use this class to model, evaluate, or solve quadratic equations. Quadratic equations are
    /// commonly used in mathematics, physics, and engineering to describe parabolic relationships.</remarks>
    Quadratic,

    /// <summary>
    /// Represents a quartic (fourth-degree) polynomial or operation involving quartic equations.
    /// </summary>
    Quartic,

    /// <summary>
    /// Represents a quintic (fifth-degree) polynomial or easing function, typically used for smooth interpolation or
    /// animation curves.
    /// </summary>
    /// <remarks>A quintic function is commonly used in animation and graphics to create smooth transitions
    /// with gradual acceleration and deceleration. This type may provide methods for evaluating the polynomial or
    /// generating easing curves for use in motion or value interpolation.</remarks>
    Quintic,

    /// <summary>
    /// Represents the sine trigonometric function.
    /// </summary>
    Sine,
}
