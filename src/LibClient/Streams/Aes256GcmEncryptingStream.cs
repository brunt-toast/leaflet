using System.Security.Cryptography;
using LibClient.Algorithms;

namespace LibClient.Streams;

internal sealed class Aes256GcmEncryptingStream : ChunkedReadStream
{
    private readonly AesGcm _aes;
    private readonly byte[] _salt;
    private readonly Stream _source;
    private readonly bool _leaveOpen;
    private readonly byte[] _plaintext = new byte[Aes256GcmStreamWithHkdfSha512.ChunkSize];
    private readonly byte[] _output = new byte[Aes256GcmStreamWithHkdfSha512.ChunkSize + Aes256GcmStreamWithHkdfSha512.TagSize];
    private int _outputLength;
    private ulong _counter;
    private bool _isSaltWritten;

    public Aes256GcmEncryptingStream(AesGcm aes, byte[] salt, Stream source, bool leaveOpen)
    {
        _aes = aes;
        _salt = salt;
        _source = source;
        _leaveOpen = leaveOpen;
    }

    protected override ReadOnlySpan<byte> CurrentChunk => _output.AsSpan(0, _outputLength);

    protected override bool FillChunk()
    {
        if (TryWriteSalt())
        {
            return false;
        }

        int read = _source.ReadAtLeast(_plaintext, _plaintext.Length, false);
        return EncryptChunk(read);
    }

    protected override async ValueTask<bool> FillChunkAsync(CancellationToken ct)
    {
        if (TryWriteSalt())
        {
            return false;
        }

        int read = await _source.ReadAtLeastAsync(_plaintext, _plaintext.Length, false, ct);
        return EncryptChunk(read);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _aes.Dispose();
            CryptographicOperations.ZeroMemory(_plaintext);

            if (!_leaveOpen)
            {
                _source.Dispose();
            }
        }

        base.Dispose(disposing);
    }

    private bool TryWriteSalt()
    {
        if (_isSaltWritten)
        {
            return false;
        }

        _salt.CopyTo(_output, 0);
        _outputLength = _salt.Length;
        _isSaltWritten = true;
        return true;
    }

    private bool EncryptChunk(int length)
    {
        bool isLastChunk = length < _plaintext.Length;

        Span<byte> nonce = stackalloc byte[Aes256GcmStreamWithHkdfSha512.NonceSize];
        Aes256GcmStreamWithHkdfSha512.WriteNonce(nonce, _counter++, isLastChunk);

        _aes.Encrypt(
            nonce,
            _plaintext.AsSpan(0, length),
            _output.AsSpan(0, length),
            _output.AsSpan(length, Aes256GcmStreamWithHkdfSha512.TagSize),
            _salt);

        _outputLength = length + Aes256GcmStreamWithHkdfSha512.TagSize;
        return isLastChunk;
    }
}
