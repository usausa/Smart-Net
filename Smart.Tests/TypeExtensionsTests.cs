namespace Smart;

using Smart.ComponentModel;
using Smart.Reflection;

public sealed class TypeExtensionsTests
{
    private readonly struct WithConstructor
    {
        public WithConstructor()
        {
            X = 1;
        }

        public int X { get; }
    }

    private interface ICounter
    {
        int Count { get; }

        void Increment();
    }

    private struct Counter : ICounter
    {
        public int Count { get; private set; }

        public void Increment() => Count++;
    }

    [Fact]
    public void GetDefaultValueReturnsNullForReferenceType()
    {
        Assert.Null(typeof(string).GetDefaultValue());
    }

    [Fact]
    public void GetDefaultValueReturnsZeroForInt()
    {
        Assert.Equal(0, Assert.IsType<int>(typeof(int).GetDefaultValue()));
    }

    [Fact]
    public void GetDefaultValueReturnsNullForNullable()
    {
        Assert.Null(typeof(int?).GetDefaultValue());
        Assert.Null(typeof(WithConstructor?).GetDefaultValue());
    }

    [Fact]
    public void GetDefaultValueReturnsDefaultForStruct()
    {
        Assert.Equal(Guid.Empty, Assert.IsType<Guid>(typeof(Guid).GetDefaultValue()));
    }

    [Fact]
    public void GetDefaultValueDoesNotRunParameterlessConstructorOfStruct()
    {
        Assert.Equal(0, Assert.IsType<WithConstructor>(typeof(WithConstructor).GetDefaultValue()).X);
        Assert.IsType<ThrowingStruct>(typeof(ThrowingStruct).GetDefaultValue());
    }

    [Theory]
    [InlineData(typeof(int))]
    [InlineData(typeof(decimal))]
    [InlineData(typeof(Guid))]
    [InlineData(typeof(DateTime))]
    [InlineData(typeof(DayOfWeek))]
    [InlineData(typeof(WithConstructor))]
    public void GetDefaultValueReturnsSameInstanceForImmutableType(Type type)
    {
        var value = type.GetDefaultValue();

        Assert.IsType(type, value);
        Assert.Same(value, type.GetDefaultValue());
    }

    [Fact]
    public void GetDefaultValueIsNotAffectedByChangeOfMutableStruct()
    {
        Assert.IsAssignableFrom<ICounter>(typeof(Counter).GetDefaultValue()).Increment();

        Assert.Equal(0, Assert.IsAssignableFrom<ICounter>(typeof(Counter).GetDefaultValue()).Count);
    }

    [Fact]
    public void IsValueHolderTypeFindsImplementedInterface()
    {
        Assert.True(typeof(IValueHolder<int>).IsValueHolderType());
        Assert.True(typeof(NotificationValue<string>).IsValueHolderType());
        Assert.True(typeof(ExplicitValueHolder).IsValueHolderType());
        Assert.False(typeof(int).IsValueHolderType());
    }

    [Fact]
    public void GetValueHolderTypeReturnsImplementedInterface()
    {
        Assert.Equal(typeof(IValueHolder<int>), typeof(IValueHolder<int>).GetValueHolderType());
        Assert.Equal(typeof(IValueHolder<string>), typeof(NotificationValue<string>).GetValueHolderType());
        Assert.Equal(typeof(IValueHolder<int>), typeof(ExplicitValueHolder).GetValueHolderType());
        Assert.Null(typeof(int).GetValueHolderType());
        Assert.Equal(typeof(IValueHolder<int>), typeof(ValueHolderData).GetProperty(nameof(ValueHolderData.ClassIntValue))!.GetValueHolderType());
        Assert.Null(typeof(ValueHolderData).GetProperty(nameof(ValueHolderData.IntValue))!.GetValueHolderType());
    }

    [Fact]
    public void GetValueHolderPropertyReturnsValueOfInterface()
    {
        var pi = typeof(ExplicitValueHolder).GetValueHolderProperty()!;
        Assert.Equal(typeof(IValueHolder<int>), pi.DeclaringType);
        Assert.Equal(typeof(int), pi.PropertyType);
        Assert.True(pi.CanRead);
        Assert.True(pi.CanWrite);
        Assert.Equal(typeof(string), typeof(NotificationValue<string>).GetValueHolderProperty()!.PropertyType);
        Assert.Equal(typeof(MyStruct), typeof(IValueHolder<MyStruct>).GetValueHolderProperty()!.PropertyType);
        Assert.Null(typeof(int).GetValueHolderProperty());
        Assert.Equal(typeof(int), typeof(ValueHolderData).GetProperty(nameof(ValueHolderData.ClassIntValue))!.PropertyType.GetValueHolderProperty()!.PropertyType);
        Assert.Null(typeof(ValueHolderData).GetProperty(nameof(ValueHolderData.IntValue))!.PropertyType.GetValueHolderProperty());
    }
}
