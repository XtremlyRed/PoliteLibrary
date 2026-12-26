namespace Polite.Tests.Extensions;

internal sealed class ReflectionTestNode
{
    public string Name { get; set; } = string.Empty;

    public int Value { get; set; }

    public string Field = string.Empty;

    public ReflectionTestNode? Child { get; set; }

    public List<ReflectionTestNode> Items { get; set; } = [];

    public List<int> Numbers { get; set; } = [];

    public IEnumerable<int> Sequence => Enumerable.Range(1, 3);

    private string Secret { get; set; } = "hidden";

    private int hiddenField = 7;

    public int ReadHiddenField() => hiddenField;
}

internal sealed class ReflectionInvocationTarget
{
    public string Describe() => "parameterless";

    public string Describe(string value) => $"string:{value}";

    public string Describe(int value) => $"int:{value}";

    public int Add(int left, int right) => left + right;

    public string? Echo(string? value) => value;

    public static string StaticEcho(string value) => $"static:{value}";

    private string PrivateDescribe()
    {
        Counter++;
        return "private";
    }

    public string Throw() => throw new InvalidOperationException("invocation failed");

    public int Counter { get; private set; }

    public TaskCompletionSource Gate { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public bool GateCompleted { get; private set; }

    public async Task WaitForGateAsync()
    {
        await Gate.Task;
        GateCompleted = true;
    }

    public async Task FailAsync()
    {
        await Task.Yield();
        throw new InvalidOperationException("async failed");
    }

    public Task CompleteAsync()
    {
        Counter++;
        return Task.CompletedTask;
    }

    public Task<int> AddAsync(int left, int right) => Task.FromResult(left + right);

    public int SyncIncrement()
    {
        Counter++;
        return Counter;
    }
}

internal class ReflectionInvocationBase
{
    public int BasePrivateCalls { get; private set; }

    public string BaseOnly() => "base";

    private string PrivateBase()
    {
        BasePrivateCalls++;
        return "base-private";
    }
}

internal sealed class ReflectionInvocationDerived : ReflectionInvocationBase
{
    public string DerivedOnly() => "derived";
}

internal sealed class ReflectionPropertyTarget
{
    public string Name { get; set; } = "initial";

    public string Field = "field";

    public int Count { get; set; }

    private string PrivateName { get; set; } = "private";

    public string ReadPrivateName() => PrivateName;
}

internal sealed class ReflectionAttributeTarget
{
    [ReflectionMarker("name")]
    public string Name { get; set; } = string.Empty;

    public int Count { get; set; }

    [ReflectionMarker("field")]
    public string Field = string.Empty;

    public int UnmarkedField = 0;
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Enum)]
internal sealed class ReflectionMarkerAttribute : Attribute
{
    public ReflectionMarkerAttribute(string label)
    {
        Label = label;
    }

    public string Label { get; }
}

[AttributeUsage(AttributeTargets.Property)]
internal sealed class ReflectionOtherAttribute : Attribute
{
}

[AttributeUsage(AttributeTargets.Enum | AttributeTargets.Field)]
internal sealed class ReflectionEnumMarkerAttribute : Attribute
{
    public ReflectionEnumMarkerAttribute(string label)
    {
        Label = label;
    }

    public string Label { get; }
}

internal enum ReflectionSampleEnum
{
    [ReflectionEnumMarker("first")]
    [ReflectionMarker("enum-first")]
    First,

    [ReflectionEnumMarker("second")]
    Second,

    Third,
}

[Flags]
internal enum ReflectionFlagsEnum
{
    None = 0,

    [ReflectionEnumMarker("a")]
    A = 1,

    [ReflectionEnumMarker("b")]
    B = 2,

    AB = A | B,
}
