using System.Runtime.CompilerServices;

namespace Polite.Tests;

[TestClass]
public sealed class WeakTests
{
    [TestMethod]
    public void ConstructorStoresTargetThatCanBeRetrieved()
    {
        var instance = new SampleObject("alive");
        var weak = new Weak<SampleObject>(instance);

        Assert.IsTrue(weak.TryGetTarget(out SampleObject? target));
        Assert.AreSame(instance, target);
        Assert.AreSame(instance, weak.Target);
        GC.KeepAlive(instance);
    }

    [TestMethod]
    public void TryGetTargetReturnsFalseAndNullWhenTargetWasNullAtConstruction()
    {
        var weak = new Weak<SampleObject>(null!);

        Assert.IsFalse(weak.TryGetTarget(out SampleObject? target));
        Assert.IsNull(target);
        Assert.IsNull(weak.Target);
    }

    [TestMethod]
    public void TargetSetterReplacesReferencedObject()
    {
        var first = new SampleObject("first");
        var second = new SampleObject("second");
        var weak = new Weak<SampleObject>(first);

        weak.Target = second;

        Assert.IsTrue(weak.TryGetTarget(out SampleObject? target));
        Assert.AreSame(second, target);
        Assert.AreSame(second, weak.Target);
        GC.KeepAlive(first);
        GC.KeepAlive(second);
    }

    [TestMethod]
    public void TargetSetterWithNullClearsTarget()
    {
        var instance = new SampleObject("alive");
        var weak = new Weak<SampleObject>(instance);

        weak.Target = null;

        Assert.IsFalse(weak.TryGetTarget(out SampleObject? target));
        Assert.IsNull(target);
        Assert.IsNull(weak.Target);
        GC.KeepAlive(instance);
    }

    [TestMethod]
    public void CopySharesUnderlyingWeakReference()
    {
        var first = new SampleObject("first");
        var second = new SampleObject("second");
        var original = new Weak<SampleObject>(first);

        Weak<SampleObject> copy = original;
        copy.Target = second;

        Assert.AreSame(second, original.Target);
        Assert.IsTrue(original.TryGetTarget(out SampleObject? target));
        Assert.AreSame(second, target);
        GC.KeepAlive(first);
        GC.KeepAlive(second);
    }

    [TestMethod]
    public void TryGetTargetOfBaseTypeReturnsSameInstance()
    {
        var instance = new DerivedSampleObject("derived");
        var weak = new Weak<DerivedSampleObject>(instance);

        Assert.IsTrue(weak.TryGetTarget(out SampleBase? target));
        Assert.AreSame(instance, target);
        GC.KeepAlive(instance);
    }

    [TestMethod]
    public void TryGetTargetOfInterfaceTypeReturnsSameInstance()
    {
        var instance = new DerivedSampleObject("derived");
        var weak = new Weak<DerivedSampleObject>(instance);

        Assert.IsTrue(weak.TryGetTarget(out ISampleMarker? target));
        Assert.AreSame(instance, target);
        GC.KeepAlive(instance);
    }

    [TestMethod]
    public void TryGetTargetOfSameTypeReturnsSameInstance()
    {
        var instance = new DerivedSampleObject("derived");
        var weak = new Weak<DerivedSampleObject>(instance);

        Assert.IsTrue(weak.TryGetTarget(out DerivedSampleObject? target));
        Assert.AreSame(instance, target);
        GC.KeepAlive(instance);
    }

    [TestMethod]
    public void TryGetTargetOfIncompatibleTypeReturnsFalseAndDefault()
    {
        var instance = new SampleObject("alive");
        var weak = new Weak<SampleObject>(instance);

        Assert.IsFalse(weak.TryGetTarget(out DerivedSampleObject? target));
        Assert.IsNull(target);
        GC.KeepAlive(instance);
    }

    [TestMethod]
    public void TryGetTargetOfUnrelatedTypeReturnsFalseAndDefault()
    {
        var instance = new SampleObject("alive");
        var weak = new Weak<object>(instance);

        Assert.IsFalse(weak.TryGetTarget(out UnrelatedSampleObject? target));
        Assert.IsNull(target);
        GC.KeepAlive(instance);
    }

    [TestMethod]
    public void TryGetTargetOfValueTypeUnboxesBoxedValue()
    {
        object instance = 42;
        var weak = new Weak<object>(instance);

        Assert.IsTrue(weak.TryGetTarget(out int target));
        Assert.AreEqual(42, target);
        GC.KeepAlive(instance);
    }

    [TestMethod]
    public void TryGetTargetOfValueTypeReturnsDefaultWhenBoxedValueIsDifferentType()
    {
        object instance = "not an integer";
        var weak = new Weak<object>(instance);

        Assert.IsFalse(weak.TryGetTarget(out int target));
        Assert.AreEqual(0, target);
        GC.KeepAlive(instance);
    }

    [TestMethod]
    public void TargetBecomesUnavailableAfterGarbageCollection()
    {
        Weak<SampleObject> weak = CreateCollectableWeak(out WeakReference<SampleObject> nativeReference);

        ForceGarbageCollection(nativeReference);

        Assert.IsFalse(nativeReference.TryGetTarget(out _));
        Assert.IsFalse(weak.TryGetTarget(out SampleObject? target));
        Assert.IsNull(target);
        Assert.IsFalse(weak.TryGetTarget(out SampleBase? baseTarget));
        Assert.IsNull(baseTarget);
        Assert.IsFalse(weak.TryGetTarget(out ISampleMarker? interfaceTarget));
        Assert.IsNull(interfaceTarget);
        Assert.IsNull(weak.Target);
    }

    [TestMethod]
    public void TargetCanBeSetAfterPreviousTargetWasCollected()
    {
        Weak<SampleObject> weak = CreateCollectableWeak(out WeakReference<SampleObject> nativeReference);

        ForceGarbageCollection(nativeReference);

        var replacement = new SampleObject("replacement");
        weak.Target = replacement;

        Assert.IsTrue(weak.TryGetTarget(out SampleObject? target));
        Assert.AreSame(replacement, target);
        Assert.AreSame(replacement, weak.Target);
        GC.KeepAlive(replacement);
    }

    [TestMethod]
    public void TargetCanBeSetToNullAfterPreviousTargetWasCollected()
    {
        Weak<SampleObject> weak = CreateCollectableWeak(out WeakReference<SampleObject> nativeReference);

        ForceGarbageCollection(nativeReference);

        weak.Target = null;

        Assert.IsFalse(weak.TryGetTarget(out SampleObject? target));
        Assert.IsNull(target);
        Assert.IsNull(weak.Target);
    }

    [TestMethod]
    public void DefaultInstanceThrowsWhenTryGetTargetIsCalled()
    {
        Weak<SampleObject> weak = default;

        Assert.ThrowsExactly<NullReferenceException>(() => weak.TryGetTarget(out _));
    }

    [TestMethod]
    public void DefaultInstanceReturnsFalseWhenGenericTryGetTargetIsCalled()
    {
        Weak<SampleObject> weak = default;

        Assert.IsFalse(weak.TryGetTarget(out object? target));
        Assert.IsNull(target);
    }

    [TestMethod]
    public void DefaultInstanceReturnsNullWhenTargetIsRead()
    {
        Weak<SampleObject> weak = default;

        Assert.IsNull(weak.Target);
    }

    [TestMethod]
    public void DefaultInstanceIgnoresTargetWrite()
    {
        Weak<SampleObject> weak = default;

        weak.Target = new SampleObject("value");

        Assert.IsNull(weak.Target);
        Assert.IsFalse(weak.TryGetTarget(out object? target));
        Assert.IsNull(target);
    }

    [TestMethod]
    public void ImplicitConversionFromTargetCreatesWeakReference()
    {
        var instance = new SampleObject("alive");

        Weak<SampleObject> weak = instance;

        Assert.IsTrue(weak.TryGetTarget(out SampleObject? target));
        Assert.AreSame(instance, target);
        Assert.AreSame(instance, weak.Target);
        GC.KeepAlive(instance);
    }

    [TestMethod]
    public void ImplicitConversionFromNullTargetCreatesEmptyWeakReference()
    {
        Weak<SampleObject> weak = (SampleObject)null!;

        Assert.IsFalse(weak.TryGetTarget(out SampleObject? target));
        Assert.IsNull(target);
        Assert.IsNull(weak.Target);
    }

    [TestMethod]
    public void ImplicitConversionToTargetResolvesAliveTarget()
    {
        var instance = new SampleObject("alive");
        Weak<SampleObject> weak = instance;

        SampleObject? resolved = weak;

        Assert.AreSame(instance, resolved);
        GC.KeepAlive(instance);
    }

    [TestMethod]
    public void ImplicitConversionToTargetReturnsNullAfterCollection()
    {
        Weak<SampleObject> weak = CreateCollectableWeak(out WeakReference<SampleObject> nativeReference);

        ForceGarbageCollection(nativeReference);

        SampleObject? resolved = weak;

        Assert.IsNull(resolved);
    }

    [TestMethod]
    public void ImplicitConversionToTargetReturnsNullForDefaultInstance()
    {
        Weak<SampleObject> weak = default;

        SampleObject? resolved = weak;

        Assert.IsNull(resolved);
    }

    [TestMethod]
    public void ImplicitConversionToTargetReturnsNullForNullTarget()
    {
        Weak<SampleObject> weak = (SampleObject)null!;

        SampleObject? resolved = weak;

        Assert.IsNull(resolved);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Weak<SampleObject> CreateCollectableWeak(out WeakReference<SampleObject> nativeReference)
    {
        var instance = new SampleObject("collectable");
        nativeReference = new WeakReference<SampleObject>(instance);
        return new Weak<SampleObject>(instance);
    }

    private static void ForceGarbageCollection(WeakReference<SampleObject> reference)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            if (!reference.TryGetTarget(out SampleObject? target))
            {
                return;
            }

            // Clear the strong reference captured by the out parameter before the next collection attempt.
            target = null;
        }
    }

    private class SampleObject(string name)
    {
        public string Name { get; } = name;

        public override string ToString() => Name;
    }

    private sealed class UnrelatedSampleObject
    {
    }

    private interface ISampleMarker
    {
    }

    private abstract class SampleBase
    {
    }

    private sealed class DerivedSampleObject(string name) : SampleBase, ISampleMarker
    {
        public string Name { get; } = name;

        public override string ToString() => Name;
    }
}
