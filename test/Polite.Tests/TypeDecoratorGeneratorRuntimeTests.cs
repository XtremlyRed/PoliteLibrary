using System.Text;

namespace Polite.Tests;

[TestClass]
public sealed class TypeDecoratorGeneratorRuntimeTests
{
    [TestMethod]
    public void ClassAndInterfaceForwardMethodsToTheSuppliedInstance()
    {
        MethodSource source = new();
        DirectMethodSourceView wrapper = new(source);
        IMethodSourceView viaInterface = new MethodSourceView(source);
        wrapper.Increment(2);
        viaInterface.Increment(3);
        Assert.AreEqual(5, source.Count);
        Assert.AreEqual(9, wrapper.Add(4));
        Assert.AreEqual(10, viaInterface.Add(5));
        Assert.AreEqual("abc", viaInterface.Echo("abc"));
        int value = 2;
        viaInterface.Change(ref value, out int doubled, in source.CountField);
        Assert.AreEqual(7, value);
        Assert.AreEqual(14, doubled);
        Assert.AreEqual(12, wrapper.Inherited(12));
        Assert.AreEqual("static", viaInterface.StaticMethod());
        Assert.AreEqual(6, viaInterface.Sum(1, 2, 3));
        Assert.AreEqual("base", viaInterface.Overload(1));
        Assert.AreEqual("derived", viaInterface.Overload("x"));
        Assert.AreEqual("derived", viaInterface.GenericOverride("x"));
        ref int reference = ref viaInterface.GetCount();
        reference = 42;
        Assert.AreEqual(42, source.Count);
        ref readonly int readonlyReference = ref wrapper.GetCountReadonly();
        Assert.AreEqual(42, readonlyReference);
        Assert.ThrowsExactly<ArgumentNullException>(() => new DirectMethodSourceView(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new MethodSourceView(null!));
        Assert.ThrowsExactly<NullReferenceException>(() => new AlternateMethodView().Add(1));
        Assert.AreEqual(43, new MethodSourceView(source).AddOne());
    }

    [TestMethod]
    public void ClassAndInterfaceForwardPropertiesToTheSource()
    {
        TypeDecoratorPropertySource source = new() { Name = "initial", InitOnly = 4, Hidden = "derived" };
        DirectPropertyView direct = new(source);
        IPropertyView viaInterface = new PropertyView(source);

        Assert.AreEqual("initial", direct.Name);
        Assert.AreEqual(12, viaInterface.ReadOnly);
        Assert.AreEqual("derived", direct.Hidden);
        direct.Name = "class";
        viaInterface.Name = "interface";
        Assert.AreEqual("interface", source.Name);
        direct.WriteOnly = 17;
        viaInterface.WriteOnly = 23;
        Assert.AreEqual(23, source.WriteOnlyValue);
        direct[1] = "indexed";
        Assert.AreEqual("indexed", viaInterface[1]);
        Assert.AreEqual(4, viaInterface.InitOnly);
        viaInterface.StaticValue = 29;
        Assert.AreEqual(29, TypeDecoratorPropertySource.StaticValue);
        Assert.AreEqual("derived", viaInterface.Hidden);
        viaInterface.Hidden = "updated";
        Assert.AreEqual("updated", source.Hidden);
        Assert.AreEqual(0, ((TypeDecoratorPropertyBase)source).Hidden);
        Assert.IsNull(typeof(DirectPropertyView).GetProperty(nameof(TypeDecoratorPropertySource.ReadOnly))!.SetMethod);
        Assert.IsNull(typeof(DirectPropertyView).GetProperty(nameof(TypeDecoratorPropertySource.WriteOnly))!.GetMethod);
        Assert.IsNull(typeof(DirectPropertyView).GetProperty(nameof(TypeDecoratorPropertySource.InitOnly))!.SetMethod);
        Assert.IsNull(typeof(DirectPropertyView).GetProperty(nameof(TypeDecoratorPropertySource.InitOnlyWrite)));
        Assert.IsFalse(typeof(DirectPropertyView).GetProperty(nameof(TypeDecoratorPropertySource.StaticValue))!.GetMethod!.IsStatic);
    }

    [TestMethod]
    public void DisabledMethodForwardingStillForwardsPropertiesAndConvertsBack()
    {
        FunctionDecoratorSource source = new() { Value = 1 };
        NoMethodClass direct = new(source);
        INoMethodInterface contract = new NoMethodInterface(source);
        direct.Value = 2;
        Assert.AreEqual(2, contract.Value);
        contract.Value = 3;
        Assert.AreEqual(3, source.Value);
        Assert.AreSame(source, direct.ToNoMethodClass());
        foreach (Type type in new[] { typeof(NoMethodClass), typeof(INoMethodInterface), typeof(NoMethodInterface) })
        {
            Assert.IsNull(type.GetMethod(nameof(FunctionDecoratorSource.Read)));
            Assert.IsNull(type.GetMethod(nameof(FunctionDecoratorSource.StaticMethod)));
        }
    }

    [TestMethod]
    public void ConvertBackReturnsTheRetainedSource()
    {
        TypeDecoratorPropertySource source = new() { Name = "initial" };
        DirectPropertyView decorator = new(source);
        decorator.Name = "changed";
        Assert.AreSame(source, decorator.ToDirectPropertyView());
        Assert.AreEqual("changed", decorator.ToDirectPropertyView().Name);
        Assert.IsNull(typeof(PropertyView).GetMethod("ToIPropertyView"));
        Assert.IsNull(typeof(PropertyView).GetMethod("ToPropertyView"));
        Assert.IsNull(typeof(DirectMethodSourceView).GetMethod("ToDirectMethodSourceView"));
        Assert.IsNull(new AlternateMethodView().ToAlternateMethodView());
    }

    [TestMethod]
    public void StringBuilderInterfaceForwardsSafeOverloads()
    {
        StringBuilder source = new();
        IMyStringBuilder wrapper = new MyStringBuilder(source);
        Assert.AreSame(wrapper, wrapper.Append("hello"));
        wrapper.Append('!').Insert(0, "Say ");
        Assert.AreEqual("Say hello!", source.ToString());
        Assert.AreEqual("Say hello!", wrapper.ToString());
        Assert.AreEqual("Say hello!", ((object)wrapper).ToString());
        Assert.AreEqual("hello", wrapper.ToString(4, 5));
    }

    [TestMethod]
    public void InstanceSourceReturnsAlwaysReturnCurrentWrapper()
    {
        FluentSource source = new(1);
        DirectFluentView direct = new(source);
        IFluentView contract = new FluentView(source);
        Assert.AreSame(direct, direct.Self());
        Assert.AreSame(contract, contract.Self());
        Assert.AreSame(direct, direct.Other());
        Assert.AreSame(contract, contract.Other());
        Assert.AreSame(direct, direct.Missing());
        Assert.AreSame(contract, contract.Missing());
        Assert.AreSame(contract, contract.Echo(source));
        Assert.AreSame(contract, contract.Echo(new FluentSource(8)));
        Assert.AreEqual(6, source.CallCount);
        Assert.AreEqual(1, contract.Value());
        Assert.AreEqual(3, contract.Create(3).Value());
        Assert.IsNull(contract.CreateMissing());
    }
}

public class FluentSource(int value)
{
    public int CallCount;

    public FluentSource Self()
    {
        return this;
    }

    public FluentSource Other()
    {
        CallCount++;
        return new(value + 1);
    }

    public static FluentSource Create(int value)
    {
        return new(value);
    }

    public static FluentSource? CreateMissing()
    {
        return null;
    }

    public FluentSource? Missing()
    {
        CallCount++;
        return null;
    }

    public FluentSource Echo(FluentSource __typeDecoratorResult)
    {
        CallCount++;
        return __typeDecoratorResult;
    }

    public int Value()
    {
        return value;
    }
}

[TypeDecorator(typeof(FluentSource))]
public partial class DirectFluentView { }

[TypeDecorator(typeof(FluentSource))]
public partial interface IFluentView { }

public class MethodBase
{
    public int Inherited(int value)
    {
        return value;
    }

    public string Overload(int value)
    {
        return "base";
    }

    public virtual string GenericOverride<T>(T value)
    {
        return "base";
    }
}

public class MethodSource : MethodBase
{
    public int Count;
    public int CountField = 5;

    /// <summary>将指定值累加到当前计数。</summary>
    /// <param name="value">要累加的值；默认值为 1。</param>
    public void Increment(int value = 1)
    {
        Count += value;
    }

    /// <summary>计算当前计数与指定值的和，不修改当前计数。</summary>
    /// <param name="value">要与当前计数相加的值。</param>
    /// <returns>当前计数与 <paramref name="value"/> 的和。</returns>
    public int Add(int value)
    {
        return Count + value;
    }

    /// <summary>原样返回传入的引用类型值。</summary>
    /// <typeparam name="T">传入值的引用类型。</typeparam>
    /// <param name="value">要返回的值。</param>
    /// <returns>与 <paramref name="value"/> 相同的值。</returns>
    public T Echo<T>(T value)
        where T : class
    {
        return value;
    }

    /// <summary>将增量加到输入值，并输出更新后输入值的两倍。</summary>
    /// <param name="value">要更新的值；方法返回后包含加上增量的结果。</param>
    /// <param name="doubled">更新后的 <paramref name="value"/> 的两倍。</param>
    /// <param name="increment">要加到 <paramref name="value"/> 的只读增量。</param>
    public void Change(ref int value, out int doubled, in int increment)
    {
        value += increment;
        doubled = value * 2;
    }

    /// <summary>返回用于验证静态方法转发的固定字符串。</summary>
    /// <returns>字符串 <c>static</c>。</returns>
    public static string StaticMethod()
    {
        return "static";
    }

    /// <summary>计算所有传入整数的和。</summary>
    /// <param name="values">要相加的整数集合；可以传入零个或多个值。</param>
    /// <returns>所有值的和；没有输入值时返回零。</returns>
    public int Sum(params int[] values)
    {
        return values.Sum();
    }

    /// <summary>接收字符串参数，并返回用于区分此重载的固定值。</summary>
    /// <param name="value">用于选择字符串重载的参数。</param>
    /// <returns>字符串 <c>derived</c>。</returns>
    public string Overload(string value)
    {
        return "derived";
    }

    /// <summary>重写基类的泛型方法，返回用于区分派生实现的固定值。</summary>
    /// <typeparam name="U">传入值的类型。</typeparam>
    /// <param name="value">传入的泛型值。</param>
    /// <returns>字符串 <c>derived</c>。</returns>
    public override string GenericOverride<U>(U value)
    {
        return "derived";
    }

    /// <summary>获取当前计数的可写引用。</summary>
    /// <returns>指向 <see cref="Count"/> 的引用；通过该引用赋值会修改当前计数。</returns>
    public ref int GetCount()
    {
        return ref Count;
    }

    /// <summary>获取当前计数的只读引用。</summary>
    /// <returns>指向 <see cref="Count"/> 的只读引用。</returns>
    public ref readonly int GetCountReadonly()
    {
        return ref Count;
    }

    public MethodSource Ret()
    {
        return this;
    }
}

[TypeDecorator(typeof(MethodSource))]
public partial class DirectMethodSourceView { }

[TypeDecorator(typeof(MethodSource))]
public partial interface IMethodSourceView { }

public partial class MethodSourceView
{
    public int AddOne()
    {
        return Add(1);
    }
}

[TypeDecorator(typeof(MethodSource), canConvertBack: true)]
public partial class AlternateMethodView
{
    public AlternateMethodView() { }
}

[TypeDecorator(typeof(StringBuilder))]
public partial interface IMyStringBuilder { }

public class TypeDecoratorPropertyBase
{
    public int Hidden { get; set; }
}

public class TypeDecoratorPropertySource : TypeDecoratorPropertyBase
{
    private readonly string?[] indexed = new string?[3];
    private int writeOnlyValue;

    public string? Name { get; set; }
    public int ReadOnly => 12;
    public int WriteOnly { set => writeOnlyValue = value; }
    public int WriteOnlyValue => writeOnlyValue;
    public int InitOnly { get; init; }
    public int InitOnlyWrite { init { } }
    public static int StaticValue { get; set; }
    public new string Hidden { get; set; } = "derived";

    public string? this[int index]
    {
        get => indexed[index];
        set => indexed[index] = value;
    }
}

[TypeDecorator(typeof(TypeDecoratorPropertySource), canConvertBack: true)]
public partial class DirectPropertyView { }

[TypeDecorator(typeof(TypeDecoratorPropertySource), canConvertBack: true)]
public partial interface IPropertyView { }

public class FunctionDecoratorSource
{
    public int Value { get; set; }
    public int Read() => Value;
    public static void StaticMethod() { }
}

[TypeDecorator(typeof(FunctionDecoratorSource), functionDecorator: false, canConvertBack: true)]
public partial class NoMethodClass { }

[TypeDecorator(typeof(FunctionDecoratorSource), functionDecorator: false)]
public partial interface INoMethodInterface { }
