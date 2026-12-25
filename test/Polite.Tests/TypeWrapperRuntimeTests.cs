namespace Polite.Tests;

// Partial wrapper whose wrapped type exposes a public parameterless constructor.
// Because the wrapped type can be default-constructed, the generator emits both
// a parameterless constructor and a constructor that accepts a wrapped instance.
[TypeWrapper(typeof(RuntimeWrapped))]
internal partial class RuntimeWrappedView { }

// Partial wrapper whose wrapped type only exposes a constructor with parameters.
// No parameterless constructor is generated in this case; only the constructor
// that accepts a wrapped instance exists.
[TypeWrapper(typeof(RuntimeNoDefaultWrapped))]
internal partial class RuntimeNoDefaultView { }

// Wrapped class used to exercise the full forwarding surface generated at runtime:
// constructors, instance/static properties, instance/static methods, fluent
// (self-returning) instance methods, and factory methods returning the wrapped type.
internal class RuntimeWrapped
{
    // Public parameterless constructor: enables the generator to also emit a
    // parameterless constructor on the wrapper.
    public RuntimeWrapped() { }

    // Parameterized constructor: mirrored by the generated wrapper constructor
    // that takes a wrapped instance.
    public RuntimeWrapped(int value)
    {
        Value = value;
    }

    // Read/write instance property: the wrapper forwards both getter and setter
    // to the wrapped instance.
    public int Value { get; set; }

    // Static property: the wrapper exposes a static property that reads/writes
    // this shared state on the wrapped type itself.
    public static int StaticValue { get; set; }

    // Instance method that mutates the wrapped state; verifies parameter forwarding.
    public void Add(int amount)
    {
        Value += amount;
    }

    // Fluent instance method returning the wrapped type. The generated wrapper
    // method must return the current wrapper instance (not re-wrap "this").
    public RuntimeWrapped Increment()
    {
        Value++;
        return this;
    }

    // Static factory method returning the wrapped type. The generated static
    // wrapper method must wrap the returned instance in a new wrapper.
    public static RuntimeWrapped Create(int value)
    {
        return new(value);
    }
}

// Wrapped class with no public parameterless constructor, used to verify that
// the generator only emits the constructor accepting a wrapped instance.
internal class RuntimeNoDefaultWrapped
{
    public RuntimeNoDefaultWrapped(int value)
    {
        Value = value;
    }

    // Read-only instance property: only the getter is forwarded by the wrapper.
    public int Value { get; }
}

/// <summary>
/// Runtime behavior tests for the <see cref="TypeWrapperAttribute"/> source generator.
/// These tests compile generated wrappers and verify that constructors are emitted
/// correctly and that property/method forwarding behaves as expected at runtime.
/// </summary>
[TestClass]
public sealed class TypeWrapperRuntimeTests
{
    /// <summary>
    /// Verifies that the generator emits the expected constructors and that all
    /// forwarded members (properties, methods, static members, self-returning and
    /// factory methods) behave correctly when invoked through the wrapper.
    /// </summary>
    [TestMethod]
    public void GeneratesConstructorsAndForwardsMembersAtRuntime()
    {
        // Create a wrapped instance with an initial value of 3 and wrap it.
        RuntimeWrapped wrapped = new(3);
        RuntimeWrappedView view = new(wrapped);
        // The wrapper's getter must forward to the wrapped instance.
        Assert.AreEqual(3, view.Value);

        // Setting the wrapper property must update the wrapped instance.
        view.Value = 4;
        Assert.AreEqual(4, wrapped.Value);

        // Instance method calls must forward arguments and mutate the wrapped state.
        view.Add(6);
        Assert.AreEqual(10, wrapped.Value);

        // A fluent method returning the wrapped type must return the same wrapper
        // instance rather than creating a new wrapper around the wrapped instance.
        RuntimeWrappedView same = view.Increment();
        Assert.AreSame(view, same);
        Assert.AreEqual(11, wrapped.Value);

        // A static factory returning the wrapped type must wrap the returned
        // instance, so the wrapper exposes the newly created value.
        RuntimeWrappedView created = RuntimeWrappedView.Create(7);
        Assert.AreEqual(7, created.Value);
        // The generated parameterless constructor must create a fresh wrapped
        // instance, whose Value defaults to 0.
        Assert.AreEqual(0, new RuntimeWrappedView().Value);

        // Static properties are forwarded directly to the wrapped type and are
        // shared between the wrapped type and the wrapper.
        RuntimeWrapped.StaticValue = 9;
        Assert.AreEqual(9, RuntimeWrappedView.StaticValue);
        // Reset static state so the test does not leak into other tests.
        RuntimeWrapped.StaticValue = 0;
        // Passing null to the wrapping constructor must be rejected.
        Assert.ThrowsExactly<ArgumentNullException>(() => new RuntimeWrappedView(null!));
    }

    /// <summary>
    /// Verifies that when the wrapped type has no public parameterless constructor,
    /// the generator omits the wrapper's parameterless constructor while still
    /// emitting the constructor that accepts a wrapped instance.
    /// </summary>
    [TestMethod]
    public void OmitsParameterlessConstructorWhenWrappedTypeHasNoPublicParameterlessConstructor()
    {
        // The wrapping constructor still works and forwards member access.
        RuntimeNoDefaultView view = new(new RuntimeNoDefaultWrapped(5));
        Assert.AreEqual(5, view.Value);
        // No parameterless constructor should be generated for the wrapper.
        Assert.IsNull(typeof(RuntimeNoDefaultView).GetConstructor(Type.EmptyTypes));
        // The constructor accepting the wrapped instance must be present.
        Assert.IsNotNull(typeof(RuntimeNoDefaultView).GetConstructor([typeof(RuntimeNoDefaultWrapped)]));
    }
}
