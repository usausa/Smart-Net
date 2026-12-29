namespace Smart.IO;

public sealed class StreamExtensionsTests
{
    private static readonly byte[] Data = [.. Enumerable.Range(1, 20).Select(static x => (byte)x)];

    [Fact]
    public void ReadAllBytesReadsStreamReportingZeroLength()
    {
        using var stream = new ZeroLengthStream(Data);

        Assert.Equal(Data, stream.ReadAllBytes());
    }

    [Fact]
    public void ReadAllBytesWithBufferSizeReadsStreamReportingZeroLength()
    {
        using var stream = new ZeroLengthStream(Data);

        Assert.Equal(Data, stream.ReadAllBytes(Data.Length));
    }

    [Fact]
    public async Task ReadAllBytesAsyncReadsStreamReportingZeroLength()
    {
        var stream = new ZeroLengthStream(Data);
        await using (stream.ConfigureAwait(true))
        {
            Func<ValueTask<byte[]>> read = stream.ReadAllBytesAsync;

            Assert.Equal(Data, await read().ConfigureAwait(true));
        }
    }

    [Fact]
    public async Task ReadAllBytesAsyncWithCancellationReadsStreamReportingZeroLength()
    {
        var stream = new ZeroLengthStream(Data);
        await using (stream.ConfigureAwait(true))
        {
            Assert.Equal(Data, await stream.ReadAllBytesAsync(TestContext.Current.CancellationToken).ConfigureAwait(true));
        }
    }

    [Theory]
    [InlineData(0, new byte[] { 1, 2, 3 })]
    [InlineData(1, new byte[] { 2, 3 })]
    [InlineData(3, new byte[0])]
    public void ReadAllBytesReadsRemainingOfSeekableStream(int position, byte[] expected)
    {
        using var stream = new BufferedStream(new MemoryStream([1, 2, 3]));
        stream.Position = position;

        Assert.Equal(expected, stream.ReadAllBytes());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReadAllBytesReadsRemainingOfMemoryStream(bool publiclyVisible)
    {
        using var stream = new MemoryStream([1, 2, 3], 0, 3, false, publiclyVisible);

        Assert.Equal([1, 2, 3], stream.ReadAllBytes());
        Assert.Equal([], stream.ReadAllBytes());

        stream.Position = 1;
        Assert.Equal([2, 3], stream.ReadAllBytes());
        Assert.Equal(3, stream.Position);
    }

    [Fact]
    public void ReadBytesReturnsAvailableBytes()
    {
        using var stream = new SingleByteStream([1, 2, 3]);

        Assert.Equal([1, 2], stream.ReadBytes(2));
        Assert.Equal([3], stream.ReadBytes(2));
        Assert.Equal([], stream.ReadBytes(2));
    }

    [Fact]
    public async Task ReadBytesAsyncReturnsAvailableBytes()
    {
        var stream = new SingleByteStream([1, 2, 3, 4, 5]);
        await using (stream.ConfigureAwait(true))
        {
            Func<int, ValueTask<byte[]>> read = stream.ReadBytesAsync;

            var first = await read(2).ConfigureAwait(true);
            var second = await stream.ReadBytesAsync(2, TestContext.Current.CancellationToken).ConfigureAwait(true);
            var third = await read(2).ConfigureAwait(true);
            var last = await stream.ReadBytesAsync(2, TestContext.Current.CancellationToken).ConfigureAwait(true);

            Assert.Equal([1, 2], first);
            Assert.Equal([3, 4], second);
            Assert.Equal([5], third);
            Assert.Equal([], last);
        }
    }

    //--------------------------------------------------------------------------------
    // Data
    //--------------------------------------------------------------------------------

    private sealed class SingleByteStream(byte[] data) : MemoryStream(data)
    {
        public override int Read(byte[] buffer, int offset, int count) =>
            base.Read(buffer, offset, Math.Min(count, 1));

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            base.ReadAsync(buffer[..Math.Min(buffer.Length, 1)], cancellationToken);
    }

    private sealed class ZeroLengthStream(byte[] data) : Stream
    {
        private int position;

        public override bool CanRead => true;

        public override bool CanSeek => true;

        public override bool CanWrite => false;

        public override long Length => 0;

        public override long Position
        {
            get => position;
            set => position = (int)value;
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (position > 0)
            {
                return 0;
            }

            position = Math.Min(count, data.Length);
            data.AsSpan(0, position).CopyTo(buffer.AsSpan(offset));
            return position;
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override void Flush()
        {
        }
    }
}
