namespace Smart.Collections.Generic;

using System.Runtime.InteropServices;

public sealed class BitwiseComparerTests
{
    [Fact]
    public void EqualsComparesBytes()
    {
        Assert.True(BitwiseComparer<Data>.Instance.Equals(new Data { X = 1, Y = 2 }, new Data { X = 1, Y = 2 }));
        Assert.False(BitwiseComparer<Data>.Instance.Equals(new Data { X = 1, Y = 2 }, new Data { X = 1, Y = 3 }));
        Assert.False(BitwiseComparer<double>.Instance.Equals(0d, -0d));
        Assert.True(BitwiseComparer<double>.Instance.Equals(Double.NaN, Double.NaN));
    }

    [Fact]
    public void EqualsComparesPadding()
    {
        Span<byte> bytes = stackalloc byte[Marshal.SizeOf<PaddedData>() * 2];
        bytes.Clear();
        var values = MemoryMarshal.Cast<byte, PaddedData>(bytes);
        Assert.True(BitwiseComparer<PaddedData>.EqualsStatic(values[0], values[1]));

        bytes[1] = 1;
        Assert.False(BitwiseComparer<PaddedData>.EqualsStatic(values[0], values[1]));
    }

    [Fact]
    public void GetHashCodeIsUsableAsDictionaryKey()
    {
        var dictionary = new Dictionary<Data, int>(BitwiseComparer<Data>.Instance)
        {
            { new Data { X = 1, Y = 2 }, 12 },
            { new Data { X = 2, Y = 1 }, 21 }
        };

        Assert.Equal(12, dictionary[new Data { X = 1, Y = 2 }]);
        Assert.Equal(21, dictionary[new Data { X = 2, Y = 1 }]);
        Assert.False(dictionary.ContainsKey(new Data { X = 1, Y = 1 }));
    }

    //--------------------------------------------------------------------------------
    // Data
    //--------------------------------------------------------------------------------

    private struct Data
    {
        public int X { get; set; }

        public int Y { get; set; }
    }

    private struct PaddedData
    {
        public byte X { get; set; }

        public int Y { get; set; }
    }
}
