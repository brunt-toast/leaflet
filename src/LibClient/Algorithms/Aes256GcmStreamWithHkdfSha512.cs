using System.Buffers.Binary;
using System.Security.Cryptography;
using LibClient.Streams;

namespace LibClient.Algorithms;

internal static class Aes256GcmStreamWithHkdfSha512
{
    public const int SaltSize = 32;
    public const int TagSize = 16;
    public const int ChunkSize = 64 * 1024;
    public const int NonceSize = 12;

    private const int KeySize = 32;

    public static Stream CreateEncryptingStream(ReadOnlySpan<byte> key, Stream plaintext, bool leaveOpen)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        return new Aes256GcmEncryptingStream(CreateAesGcm(key, salt), salt, plaintext, leaveOpen);
    }

    public static async Task<Stream> CreateDecryptingStreamAsync(byte[] key, Stream ciphertext, bool leaveOpen, CancellationToken ct = default)
    {
        byte[] salt = new byte[SaltSize];
        await ciphertext.ReadExactlyAsync(salt, ct);
        return new Aes256GcmDecryptingStream(CreateAesGcm(key, salt), salt, ciphertext, leaveOpen);
    }

    public static void WriteNonce(Span<byte> nonce, ulong counter, bool isLastChunk)
    {
        nonce.Clear();
        BinaryPrimitives.WriteUInt64BigEndian(nonce.Slice(3, 8), counter);
        nonce[NonceSize - 1] = isLastChunk ? (byte)1 : (byte)0;
    }

    private static AesGcm CreateAesGcm(ReadOnlySpan<byte> key, ReadOnlySpan<byte> salt)
    {
        if (key.Length < KeySize)
        {
            throw new ArgumentException("Key must contain at least 32 bytes.", nameof(key));
        }

        Span<byte> derivedKey = stackalloc byte[KeySize];

        try
        {
            HKDF.DeriveKey(HashAlgorithmName.SHA512, key, derivedKey, salt, "AES-256-GCM-STREAM/HKDF-SHA-512/v1"u8);
            return new AesGcm(derivedKey, TagSize);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(derivedKey);
        }
    }
}
