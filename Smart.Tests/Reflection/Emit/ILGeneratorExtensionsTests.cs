namespace Smart.Reflection.Emit;

using System.Reflection.Emit;

public sealed class ILGeneratorExtensionsTests
{
    [Fact]
    public void EmitStackDefaultValueLoadsDefault()
    {
        Assert.Null(Create<Func<string?>>(typeof(string), [], static il => il.EmitStackDefaultValue(typeof(string)))());
        Assert.Equal(0, Create<Func<int>>(typeof(int), [], static il => il.EmitStackDefaultValue(typeof(int)))());
        Assert.Equal(Guid.Empty, Create<Func<Guid>>(typeof(Guid), [], static il => il.EmitStackDefaultValue(typeof(Guid)))());
    }

    [Fact]
    public void EmitNullableHasValueLoadsHasValue()
    {
        var hasValue = Create<Func<int?, bool>>(typeof(bool), [typeof(int?)], static il =>
        {
            il.Emit(OpCodes.Ldarg_0);
            il.EmitNullableHasValue(typeof(int));
        });

        Assert.True(hasValue(1));
        Assert.False(hasValue(null));
    }

    [Fact]
    public void EmitNullableGetValueLoadsValue()
    {
        var getValue = Create<Func<int?, int>>(typeof(int), [typeof(int?)], static il =>
        {
            il.Emit(OpCodes.Ldarg_0);
            il.EmitNullableGetValue(typeof(int));
        });

        Assert.Equal(1, getValue(1));
        Assert.Throws<InvalidOperationException>(() => getValue(null));
    }

    private static T Create<T>(Type returnType, Type[] parameterTypes, Action<ILGenerator> emit)
        where T : Delegate
    {
        var method = new DynamicMethod(string.Empty, returnType, parameterTypes, true);
        var il = method.GetILGenerator();
        emit(il);
        il.Emit(OpCodes.Ret);
        return method.CreateDelegate<T>();
    }
}
