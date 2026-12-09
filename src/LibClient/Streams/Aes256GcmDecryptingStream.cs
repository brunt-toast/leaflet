using System.Security.Cryptography;
using LibClient.Algorithms;

namespace LibClient.Streams;

internal sealed class Aes256GcmDecryptingStream : ChunkedReadStream
{
    private readonly AesGcm _aes;
    private readonly byte[] _salt;
    private readonly Stream _source;
    private readonly bool _leaveOpen;
    private readonly byte[] _record = new byte[Aes256GcmStreamWithHkdfSha512.ChunkSize + Aes256GcmStreamWithHkdfSha512.TagSize];
    private readonly byte[] _plaintext = new byte[Aes256GcmStreamWithHkdfSha512.ChunkSize];
    private int _plaintextLength;
    private ulong _counter;

    public Aes256GcmDecryptingStream(AesGcm aes, byte[] salt, Stream source, bool leaveOpen)
    {
        _aes = aes;
        _salt = salt;
        _source = source;
        _leaveOpen = leaveOpen;
    }

    protected override ReadOnlySpan<byte> CurrentChunk => _plaintext.AsSpan(0, _plaintextLength);

    protected override bool FillChunk()
    {
        int read = _source.ReadAtLeast(_record, _record.Length, false);
        return DecryptChunk(read);
    }

    protected override async ValueTask<bool> FillChunkAsync(CancellationToken ct)
    {
        int read = await _source.ReadAtLeastAsync(_record, _record.Length, false, ct);
        return DecryptChunk(read);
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

    private bool DecryptChunk(int length)
    {
        if (length < Aes256GcmStreamWithHkdfSha512.TagSize)
        {
            throw new CryptographicException("Encrypted stream is truncated.");
        }

        bool isLastChunk = length < _record.Length;
        int ciphertextLength = length - Aes256GcmStreamWithHkdfSha512.TagSize;

        Span<byte> nonce = stackalloc byte[Aes256GcmStreamWithHkdfSha512.NonceSize];
        Aes256GcmStreamWithHkdfSha512.WriteNonce(nonce, _counter++, isLastChunk);

        _aes.Decrypt(
            nonce,
            _record.AsSpan(0, ciphertextLength),
            _record.AsSpan(ciphertextLength, Aes256GcmStreamWithHkdfSha512.TagSize),
            _plaintext.AsSpan(0, ciphertextLength),
            _salt);

        _plaintextLength = ciphertextLength;
        return isLastChunk;
    }
}
