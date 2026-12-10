namespace LibClientTests.Fakes;

internal sealed class GeneratedStream : Stream
{
    private const int PatternLength = 65521;

    private static readonly byte[] s_pattern = CreatePattern();

    private readonly long _length;
    private long _position;

    public GeneratedStream(long length)
    {
        _length = length;
    }

    public override bool CanRead => true;
    public override bool CanSeek => true;
    public override bool CanWrite => false;
    public override long Length => _length;

    public override long Position
    {
        get => _position;
        set => _position = value;
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        return Read(buffer.AsSpan(offset, count));
    }

    public override int Read(Span<byte> buffer)
    {
        int count = (int)Math.Min(buffer.Length, Math.Max(0, _length - _position));
        Span<byte> remaining = buffer[..count];

        while (!remaining.IsEmpty)
        {
            int patternOffset = (int)(_position % PatternLength);
            int chunk = Math.Min(remaining.Length, PatternLength - patternOffset);
            s_pattern.AsSpan(patternOffset, chunk).CopyTo(remaining);
            remaining = remaining[chunk..];
            _position += chunk;
        }

        return count;
    }

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        return ValueTask.FromResult(Read(buffer.Span));
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        return Task.FromResult(Read(buffer, offset, count));
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        _position = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => _position + offset,
            SeekOrigin.End => _length + offset,
            _ => throw new ArgumentOutOfRangeException(nameof(origin))
        };

        return _position;
    }

    public override void Flush()
    {
    }

    public override void SetLength(long value)
    {
        throw new NotSupportedException();
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        throw new NotSupportedException();
    }

    private static byte[] CreatePattern()
    {
        byte[] pattern = new byte[PatternLength];
        new Random(0).NextBytes(pattern);
        return pattern;
    }
}
