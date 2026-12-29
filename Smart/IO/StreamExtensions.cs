namespace Smart.IO;

public static class StreamExtensions
{
    private const int CopyBufferSize = 81920;

    public static byte[] ReadAllBytes(this Stream stream)
    {
        if (stream is MemoryStream memoryStream)
        {
            return ReadRemaining(memoryStream);
        }

        if (TryGetSeekableLength(stream, out var length))
        {
            var buffer = new byte[length];
            stream.ReadExactly(buffer);
            return buffer;
        }

        using var ms = new MemoryStream();
        stream.CopyTo(ms, CopyBufferSize);
        return ms.ToArray();
    }

    public static byte[] ReadAllBytes(this Stream stream, int bufferSize)
    {
        if (stream is MemoryStream memoryStream)
        {
            return ReadRemaining(memoryStream);
        }

        if (TryGetSeekableLength(stream, out var length))
        {
            var buffer = new byte[length];
            stream.ReadExactly(buffer);
            return buffer;
        }

        using var ms = new MemoryStream();
        stream.CopyTo(ms, bufferSize);
        return ms.ToArray();
    }

    public static async ValueTask<byte[]> ReadAllBytesAsync(this Stream stream)
    {
        if (stream is MemoryStream memoryStream)
        {
            return ReadRemaining(memoryStream);
        }

        if (TryGetSeekableLength(stream, out var length))
        {
            var buffer = new byte[length];
            await stream.ReadExactlyAsync(buffer).ConfigureAwait(false);
            return buffer;
        }

#pragma warning disable CA2007
        await using var ms = new MemoryStream();
#pragma warning restore CA2007
        await stream.CopyToAsync(ms, CopyBufferSize).ConfigureAwait(false);
        return ms.ToArray();
    }

    public static async ValueTask<byte[]> ReadAllBytesAsync(this Stream stream, CancellationToken cancel)
    {
        if (stream is MemoryStream memoryStream)
        {
            return ReadRemaining(memoryStream);
        }

        if (TryGetSeekableLength(stream, out var length))
        {
            var buffer = new byte[length];
            await stream.ReadExactlyAsync(buffer, cancel).ConfigureAwait(false);
            return buffer;
        }

#pragma warning disable CA2007
        await using var ms = new MemoryStream();
#pragma warning restore CA2007
        await stream.CopyToAsync(ms, CopyBufferSize, cancel).ConfigureAwait(false);
        return ms.ToArray();
    }

    private static byte[] ReadRemaining(MemoryStream stream)
    {
        var length = (int)stream.Length;
        var position = (int)stream.Position;
        if (position >= length)
        {
            return [];
        }

        stream.Position = length;

        if (position == 0)
        {
            return stream.ToArray();
        }

        if (stream.TryGetBuffer(out var segment))
        {
            return segment.AsSpan(position, length - position).ToArray();
        }

        var buffer = new byte[length - position];
        stream.Position = position;
        stream.ReadExactly(buffer);
        return buffer;
    }

    public static byte[] ReadBytes(this Stream stream, int size)
    {
        var buffer = new byte[size];
        var offset = 0;
        while (offset < size)
        {
            var read = stream.Read(buffer, offset, size - offset);
            if (read == 0)
            {
                return buffer[..offset];
            }

            offset += read;
        }

        return buffer;
    }

    public static async ValueTask<byte[]> ReadBytesAsync(this Stream stream, int size)
    {
        var buffer = new byte[size];
        var offset = 0;
        while (offset < size)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset, size - offset)).ConfigureAwait(false);
            if (read == 0)
            {
                return buffer[..offset];
            }

            offset += read;
        }

        return buffer;
    }

    public static async ValueTask<byte[]> ReadBytesAsync(this Stream stream, int size, CancellationToken cancel)
    {
        var buffer = new byte[size];
        var offset = 0;
        while (offset < size)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset, size - offset), cancel).ConfigureAwait(false);
            if (read == 0)
            {
                return buffer[..offset];
            }

            offset += read;
        }

        return buffer;
    }

    private static bool TryGetSeekableLength(Stream stream, out int length)
    {
        if (stream.CanSeek)
        {
            var total = stream.Length;
            var remaining = total - stream.Position;
            if ((total > 0) && (remaining >= 0) && (remaining <= Array.MaxLength))
            {
                length = (int)remaining;
                return true;
            }
        }

        length = 0;
        return false;
    }
}
