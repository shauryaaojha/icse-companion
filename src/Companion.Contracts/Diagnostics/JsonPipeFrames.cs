using System.Buffers.Binary;
using System.Text.Json;

namespace Companion.Contracts.Diagnostics;

public static class JsonPipeFrames
{
    private const int MaximumFrameSize = 1024 * 1024;

    public static async Task WriteAsync<T>(Stream stream, T message, CancellationToken cancellationToken)
    {
        byte[] data = JsonSerializer.SerializeToUtf8Bytes(message, FixtureProtocol.Json);
        ValidateSize(data.Length);

        byte[] prefix = new byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(prefix, data.Length);
        await stream.WriteAsync(prefix, cancellationToken);
        await stream.WriteAsync(data, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    public static async Task<T> ReadAsync<T>(Stream stream, CancellationToken cancellationToken)
    {
        byte[] prefix = new byte[sizeof(int)];
        await stream.ReadExactlyAsync(prefix, cancellationToken);

        int size = BinaryPrimitives.ReadInt32LittleEndian(prefix);
        ValidateSize(size);

        byte[] data = new byte[size];
        await stream.ReadExactlyAsync(data, cancellationToken);
        return JsonSerializer.Deserialize<T>(data, FixtureProtocol.Json)
            ?? throw new InvalidDataException("A JSON object is required.");
    }

    private static void ValidateSize(int size)
    {
        if (size is <= 0 or > MaximumFrameSize)
            throw new InvalidDataException("Invalid pipe frame size.");
    }
}
