namespace Smart.Reflection;

using System.Globalization;

public sealed class PrimitiveConvertTests
{
    private static readonly Type[] Types =
    [
        typeof(byte), typeof(sbyte), typeof(char), typeof(short), typeof(ushort), typeof(int), typeof(uint),
        typeof(long), typeof(ulong), typeof(IntPtr), typeof(UIntPtr), typeof(float), typeof(double), typeof(decimal)
    ];

    [Fact]
    public void GetMethodReturnsConversionForEachPair()
    {
        foreach (var source in Types)
        {
            foreach (var destination in Types.Where(x => x != source))
            {
                var method = PrimitiveConvert.GetMethod(source, destination);

                Assert.NotNull(method);
                Assert.Equal(CreateValue(destination), method.Invoke(null, [CreateValue(source)]));
            }
        }
    }

    [Fact]
    public void GetMethodReturnsNullForUnknownPair()
    {
        Assert.Null(PrimitiveConvert.GetMethod(typeof(int), typeof(int)));
        Assert.Null(PrimitiveConvert.GetMethod(typeof(int), typeof(string)));
    }

    [Fact]
    public void ConversionDoesNotCheckOverflow()
    {
        Assert.Equal(-56, PrimitiveConvert.ByteToSByte(200));
    }

    private static object CreateValue(Type type)
    {
        if (type == typeof(IntPtr))
        {
            return (IntPtr)65;
        }

        return type == typeof(UIntPtr) ? (UIntPtr)65 : Convert.ChangeType(65, type, CultureInfo.InvariantCulture);
    }
}
