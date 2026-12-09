namespace LibClient.Algorithms;

using System;
using System.Security.Cryptography;

public static class Aes256GcmWithHkdfSha512
{
    private const int SaltSize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int KeySize = 32;
    private const int HeaderSize = SaltSize + NonceSize + TagSize;

    public static byte[] Encrypt(ReadOnlySpan<byte> key, ReadOnlySpan<byte> plaintext)
    {
        ValidateKey(key);

        byte[] result = new byte[checked(HeaderSize + plaintext.Length)];

        Span<byte> salt = result.AsSpan(0, SaltSize);
        Span<byte> storedNonce = result.AsSpan(SaltSize, NonceSize);
        Span<byte> tag = result.AsSpan(SaltSize + NonceSize, TagSize);
        Span<byte> ciphertext = result.AsSpan(HeaderSize);

        RandomNumberGenerator.Fill(salt);
        RandomNumberGenerator.Fill(storedNonce);

        Span<byte> derivedKey = stackalloc byte[KeySize];

        try
        {
            DeriveKey(key, salt, derivedKey);

            using var aes = new AesGcm(derivedKey, TagSize);

            aes.Encrypt(storedNonce, plaintext, ciphertext, tag, salt);
            return result;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(derivedKey);
        }
    }

    public static byte[] Decrypt(ReadOnlySpan<byte> key, ReadOnlySpan<byte> encryptedMessage)
    {
        ValidateKey(key);

        if (encryptedMessage.Length < HeaderSize)
        {
            throw new ArgumentException("Invalid encrypted message.", nameof(encryptedMessage));
        }

        ReadOnlySpan<byte> salt = encryptedMessage.Slice(0, SaltSize);
        ReadOnlySpan<byte> nonce = encryptedMessage.Slice(SaltSize, NonceSize);
        ReadOnlySpan<byte> tag = encryptedMessage.Slice(SaltSize + NonceSize, TagSize);
        ReadOnlySpan<byte> ciphertext = encryptedMessage.Slice(HeaderSize);

        byte[] plaintext = new byte[ciphertext.Length];

        Span<byte> derivedKey = stackalloc byte[KeySize];

        try
        {
            DeriveKey(key, salt, derivedKey);

            using var aes = new AesGcm(derivedKey, TagSize);

            aes.Decrypt(
                nonce,
                ciphertext,
                tag,
                plaintext,
                salt);

            return plaintext;
        }
        catch
        {
            CryptographicOperations.ZeroMemory(plaintext);
            throw;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(derivedKey);
        }
    }

    private static void DeriveKey(ReadOnlySpan<byte> key, ReadOnlySpan<byte> salt, Span<byte> derivedKey)
    {
        HKDF.DeriveKey(
            HashAlgorithmName.SHA512,
            key,
            derivedKey,
            salt,
            "AES-256-GCM/HKDF-SHA-512/v1"u8);
    }

    private static void ValidateKey(ReadOnlySpan<byte> key)
    {
        if (key.Length < KeySize)
        {
            throw new ArgumentException("Key must contain at least 32 bytes.", nameof(key));
        }
    }
}
