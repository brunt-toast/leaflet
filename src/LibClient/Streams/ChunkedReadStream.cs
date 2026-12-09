namespace LibClient.Streams;

internal abstract class ChunkedReadStream : Stream
{
    private int _position;
    private int _length;
    private bool _isFinished;

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    protected abstract ReadOnlySpan<byte> CurrentChunk { get; }

    protected abstract bool FillChunk();
    protected abstract ValueTask<bool> FillChunkAsync(CancellationToken ct);

    public override int Read(Span<byte> buffer)
    {
        if (_position == _length)
        {
            if (_isFinished)
            {
                return 0;
            }

            _isFinished = FillChunk();
            _position = 0;
            _length = CurrentChunk.Length;
        }

        return CopyFromChunk(buffer);
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        if (_position == _length)
        {
            if (_isFinished)
            {
                return 0;
            }

            _isFinished = await FillChunkAsync(cancellationToken);
            _position = 0;
            _length = CurrentChunk.Length;
        }

        return CopyFromChunk(buffer.Span);
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        return Read(buffer.AsSpan(offset, count));
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        return ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        throw new NotSupportedException();
    }

    public override void SetLength(long value)
    {
        throw new NotSupportedException();
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        throw new NotSupportedException();
    }

    private int CopyFromChunk(Span<byte> buffer)
    {
        int count = Math.Min(buffer.Length, _length - _position);
        CurrentChunk.Slice(_position, count).CopyTo(buffer);
        _position += count;
        return count;
    }
}
