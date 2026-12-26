using System.Reflection;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for <see cref="ReflectionExtensions.InvokeMethod{Target}"/> and
/// <see cref="ReflectionExtensions.InvokeMethodAsync{Target}"/>.
/// </summary>
[TestClass]
public sealed class ReflectionExtensionsInvocationTests
{
    [TestMethod]
    public void InvokeMethod_InvokesOverloadsStaticAndPrivateMethods()
    {
        ReflectionInvocationTarget target = new();

        Assert.AreEqual("parameterless", ReflectionExtensions.InvokeMethod(target, "Describe"));
        Assert.AreEqual("string:abc", ReflectionExtensions.InvokeMethod(target, "Describe", "abc"));
        Assert.AreEqual("int:42", ReflectionExtensions.InvokeMethod(target, "Describe", 42));
        Assert.AreEqual(5, ReflectionExtensions.InvokeMethod(target, "Add", 2, 3));
        Assert.AreEqual("echo", ReflectionExtensions.InvokeMethod(target, "Echo", "echo"));
        Assert.AreEqual("static:value", ReflectionExtensions.InvokeMethod(target, "StaticEcho", "value"));
        Assert.AreEqual("private", ReflectionExtensions.InvokeMethod(target, "PrivateDescribe"));
        Assert.AreEqual(1, target.Counter);
    }

    [TestMethod]
    public void InvokeMethod_NullTargetOrMissingMethod_ReturnsNull()
    {
        ReflectionInvocationTarget target = new();

        Assert.IsNull(ReflectionExtensions.InvokeMethod<ReflectionInvocationTarget>(null!, "Describe"));
        Assert.IsNull(ReflectionExtensions.InvokeMethod(target, "Missing"));
        Assert.IsNull(ReflectionExtensions.InvokeMethod(target, "Describe", 1.5));
    }

    [TestMethod]
    public void InvokeMethod_WalksBaseTypesUntilObject()
    {
        ReflectionInvocationDerived derived = new();

        Assert.AreEqual("base", ReflectionExtensions.InvokeMethod(derived, "BaseOnly"));
        Assert.AreEqual("derived", ReflectionExtensions.InvokeMethod(derived, "DerivedOnly"));
        Assert.AreEqual("base-private", ReflectionExtensions.InvokeMethod(derived, "PrivateBase"));
        Assert.AreEqual(1, derived.BasePrivateCalls);
        Assert.IsNull(ReflectionExtensions.InvokeMethod(derived, "Missing"));
    }

    [TestMethod]
    public void InvokeMethod_WhenMethodThrows_WrapsInTargetInvocationException()
    {
        ReflectionInvocationTarget target = new();

        TargetInvocationException exception = Assert.ThrowsExactly<TargetInvocationException>(() => ReflectionExtensions.InvokeMethod(target, "Throw"));

        Assert.IsInstanceOfType<InvalidOperationException>(exception.InnerException);
        Assert.AreEqual("invocation failed", exception.InnerException!.Message);
    }

    [TestMethod]
    public async Task InvokeMethodAsync_AwaitsTasksAndInvokesSynchronousMethods()
    {
        ReflectionInvocationTarget target = new();

        Task waitTask = ReflectionExtensions.InvokeMethodAsync(target, "WaitForGateAsync");
        Assert.IsFalse(waitTask.IsCompleted);

        target.Gate.SetResult();
        await waitTask.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsTrue(target.GateCompleted);

        await ReflectionExtensions.InvokeMethodAsync(target, "CompleteAsync").WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(1, target.Counter);

        await ReflectionExtensions.InvokeMethodAsync(target, "AddAsync", 2, 3).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(1, target.Counter);

        await ReflectionExtensions.InvokeMethodAsync(target, "SyncIncrement").WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(2, target.Counter);

        await ReflectionExtensions.InvokeMethodAsync(target, "PrivateDescribe").WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(3, target.Counter);

        Assert.AreEqual("echo", await Task.Run(() => ReflectionExtensions.InvokeMethod(target, "Echo", "echo")));
    }

    [TestMethod]
    public async Task InvokeMethodAsync_NullTargetMissingMethodOrPrivateBaseMethod_CompletesWithoutInvoking()
    {
        await ReflectionExtensions.InvokeMethodAsync<ReflectionInvocationTarget>(null!, "Describe");

        ReflectionInvocationTarget target = new();
        await ReflectionExtensions.InvokeMethodAsync(target, "Missing");

        ReflectionInvocationDerived derived = new();
        await ReflectionExtensions.InvokeMethodAsync(derived, "PrivateBase");
        Assert.AreEqual(0, derived.BasePrivateCalls);

        await ReflectionExtensions.InvokeMethodAsync(derived, "BaseOnly");
        await ReflectionExtensions.InvokeMethodAsync(derived, "DerivedOnly");
    }

    [TestMethod]
    public async Task InvokeMethodAsync_PropagatesAsyncAndSynchronousFailures()
    {
        ReflectionInvocationTarget target = new();

        InvalidOperationException asyncException = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            async () => await ReflectionExtensions.InvokeMethodAsync(target, "FailAsync"));
        Assert.AreEqual("async failed", asyncException.Message);

        TargetInvocationException syncException = await Assert.ThrowsExactlyAsync<TargetInvocationException>(
            async () => await ReflectionExtensions.InvokeMethodAsync(target, "Throw"));
        Assert.IsInstanceOfType<InvalidOperationException>(syncException.InnerException);
        Assert.AreEqual("invocation failed", syncException.InnerException!.Message);
    }
}
