using System.Buffers.Binary;
using System.Text;

namespace Syncfusion.AI.Providers;

/// <summary>
/// Reads AWS event-stream frames from byte pieces. A frame may be split across pieces. Both
/// checksums are verified.
/// </summary>
internal sealed class EventStreamParser
{
    private const int MaxFrameBytes = 24 * 1024 * 1024;
    private const int PreludeBytes = 12;
    private const int TrailerBytes = 4;
    private byte[] _buffer = [];

    /// <summary>
    /// The bytes of a frame that never completed.
    /// </summary>
    public int Pending => _buffer.Length;

    /// <exception cref="InvalidDataException">
    /// A checksum or a length is wrong; the caller maps it to <c>provider.stream_malformed</c>.
    /// </exception>
    public List<EventStreamFrame> Push(ReadOnlySpan<byte> chunk)
    {
        var joined = new byte[_buffer.Length + chunk.Length];
        _buffer.CopyTo(joined, 0);
        chunk.CopyTo(joined.AsSpan(_buffer.Length));
        _buffer = joined;
        var frames = new List<EventStreamFrame>();
        while (_buffer.Length >= PreludeBytes)
        {
            var total = (int)BinaryPrimitives.ReadUInt32BigEndian(_buffer.AsSpan(0, 4));
            var headersLength = (int)BinaryPrimitives.ReadUInt32BigEndian(_buffer.AsSpan(4, 4));
            if (Crc32.Compute(_buffer.AsSpan(0, 8)) != BinaryPrimitives.ReadUInt32BigEndian(_buffer.AsSpan(8, 4)))
                throw new InvalidDataException("the prelude checksum of an event-stream frame is wrong");
            if (total is < 0 or > MaxFrameBytes || total < PreludeBytes + TrailerBytes + headersLength)
                throw new InvalidDataException($"an event-stream frame has the impossible length {total}");
            if (_buffer.Length < total) break;
            if (Crc32.Compute(_buffer.AsSpan(0, total - TrailerBytes)) != BinaryPrimitives.ReadUInt32BigEndian(_buffer.AsSpan(total - TrailerBytes, 4)))
                throw new InvalidDataException("the checksum of an event-stream frame is wrong");
            frames.Add(new EventStreamFrame(
                ReadHeaders(_buffer, PreludeBytes, PreludeBytes + headersLength),
                _buffer[(PreludeBytes + headersLength)..(total - TrailerBytes)]));
            _buffer = _buffer[total..];
        }
        return frames;
    }

    private static Dictionary<string, string> ReadHeaders(byte[] bytes, int start, int end)
    {
        var headers = new Dictionary<string, string>(StringComparer.Ordinal);
        var at = start;
        while (at < end)
        {
            int nameLength = bytes[at];
            var name = Encoding.UTF8.GetString(bytes, at + 1, nameLength);
            at += 1 + nameLength;
            var type = bytes[at];
            at += 1;
            at = ReadHeaderValue(bytes, at, type, name, headers);
            if (at > end) throw new InvalidDataException("an event-stream header runs past the end of its frame");
        }
        return headers;
    }

    private static int ReadHeaderValue(byte[] bytes, int at, byte type, string name, Dictionary<string, string> headers)
    {
        switch (type)
        {
            case 0:
            case 1:
                headers[name] = type == 0 ? "true" : "false";
                return at;
            case 2: return at + 1;
            case 3: return at + 2;
            case 4: return at + 4;
            case 5:
            case 8: return at + 8;
            case 6:
            case 7:
                var length = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(at, 2));
                if (type == 7) headers[name] = Encoding.UTF8.GetString(bytes, at + 2, length);
                return at + 2 + length;
            case 9: return at + 16;
            default: throw new InvalidDataException($"an event-stream header has the unknown type {type}");
        }
    }
}
