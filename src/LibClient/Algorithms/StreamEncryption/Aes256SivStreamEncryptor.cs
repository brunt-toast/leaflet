using System.Buffers.Binary;
using System.Security.Cryptography;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Macs;
using Org.BouncyCastle.Crypto.Modes;
using Org.BouncyCastle.Crypto.Parameters;

namespace LibClient.Algorithms.StreamEncryption;

public sealed class Aes256SivStreamEncryptor : IStreamEncryptor
{
    public Stream MakeEncryptionStream(byte[] key, Stream stream)
    {
        return new TransformStream(key, stream, true);
    }

    public Stream MakeDecryptionStream(byte[] key, Stream stream)
    {
        return new TransformStream(key, stream, false);
    }

    private sealed class TransformStream : Stream
    {
        private const int ChunkSize = 64 * 1024;
        private const int TagSize = 16;
        private const int HeaderSize = 4;
        private const int RecordOverhead = TagSize * 2 + 1;

        private readonly Stream _source;
        private readonly bool _encrypt;

        private readonly byte[] _macKey;
        private readonly byte[] _encryptionKey;
        private readonly byte[] _previousTag = new byte[TagSize];

        private readonly byte[] _plaintext = new byte[ChunkSize + TagSize + 1];
        private readonly byte[] _ciphertext = new byte[ChunkSize + RecordOverhead + HeaderSize];
        private readonly byte[] _pending;

        private int _pendingOffset;
        private int _pendingLength;

        private bool _finished;
        private bool _shortRecord;
        private bool _disposed;
        private bool _failed;

        public TransformStream(byte[] key, Stream source, bool encrypt)
        {
            if (key.Length is 0)
            {
                throw new ArgumentException("Empty key.", nameof(key));
            }

            if (!source.CanRead)
            {
                throw new ArgumentException("Stream must be readable.", nameof(source));
            }

            _source = source;
            _encrypt = encrypt;
            _pending = encrypt ? _ciphertext : _plaintext;

            byte[] derived = HKDF.DeriveKey(HashAlgorithmName.SHA512, key, 64, salt: null, info: "StreamEncryptor-AES-SIV-v1"u8.ToArray());

            try
            {
                _macKey = derived[..32];
                _encryptionKey = derived[32..];
            }
            finally
            {
                CryptographicOperations.ZeroMemory(derived);
            }
        }

        public override bool CanRead => !_disposed && !_failed;
        public override bool CanWrite => false;
        public override bool CanSeek => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            return Read(buffer.AsSpan(offset, count));
        }

        public override int Read(Span<byte> buffer)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_failed)
            {
                throw new InvalidOperationException("Stream has failed.");
            }

            if (buffer.IsEmpty)
            {
                return 0;
            }

            try
            {
                if (_pendingLength is 0)
                {
                    if (_finished)
                    {
                        return 0;
                    }

                    if (_encrypt)
                    {
                        EncryptRecord();
                    }
                    else
                    {
                        DecryptRecord();
                    }
                }

                int count = Math.Min(buffer.Length, _pendingLength);

                _pending.AsSpan(_pendingOffset, count).CopyTo(buffer);
                CryptographicOperations.ZeroMemory(_pending.AsSpan(_pendingOffset, count));

                _pendingOffset += count;
                _pendingLength -= count;

                return count;
            }
            catch
            {
                _failed = true;

                CryptographicOperations.ZeroMemory(_plaintext);
                CryptographicOperations.ZeroMemory(_ciphertext);

                throw;
            }
        }

        private void EncryptRecord()
        {
            int count = ReadFully(_source, _plaintext, TagSize + 1, ChunkSize);
            bool final = count is 0;
            int plaintextLength = TagSize + 1 + count;

            _previousTag.CopyTo(_plaintext, 0);
            _plaintext[TagSize] = final ? (byte)1 : (byte)0;

            byte[] tag = ComputeSiv(_plaintext, plaintextLength);

            BinaryPrimitives.WriteInt32BigEndian(_ciphertext.AsSpan(0, HeaderSize), TagSize + plaintextLength);

            tag.CopyTo(_ciphertext, HeaderSize);

            Transform(_plaintext, 0, plaintextLength, _ciphertext, HeaderSize + TagSize, tag);

            tag.CopyTo(_previousTag, 0);

            CryptographicOperations.ZeroMemory(_plaintext);

            _pendingOffset = 0;
            _pendingLength = HeaderSize + TagSize + plaintextLength;
            _finished = final;
        }

        private void DecryptRecord()
        {
            if (ReadFully(_source, _ciphertext, 0, HeaderSize) != HeaderSize)
            {
                throw new CryptographicException("Truncated stream.");
            }

            int length = BinaryPrimitives.ReadInt32BigEndian(_ciphertext.AsSpan(0, HeaderSize));

            if (length is < RecordOverhead or > ChunkSize + RecordOverhead)
            {
                throw new CryptographicException("Invalid record length.");
            }

            if (ReadFully(_source, _ciphertext, HeaderSize, length) != length)
            {
                throw new CryptographicException("Truncated record.");
            }

            byte[] tag = _ciphertext.AsSpan(HeaderSize, TagSize).ToArray();
            int plaintextLength = length - TagSize;

            Transform(_ciphertext, HeaderSize + TagSize, plaintextLength, _plaintext, 0, tag);

            byte[] expectedTag = ComputeSiv(_plaintext, plaintextLength);

            if (!CryptographicOperations.FixedTimeEquals(tag, expectedTag))
            {
                throw new CryptographicException("Authentication failed.");
            }

            if (!CryptographicOperations.FixedTimeEquals(_previousTag, _plaintext.AsSpan(0, TagSize)))
            {
                throw new CryptographicException("Invalid record chain.");
            }

            byte flag = _plaintext[TagSize];
            int count = plaintextLength - TagSize - 1;

            if (flag is 1)
            {
                if (count is not 0 || _source.ReadByte() is not -1)
                {
                    throw new CryptographicException("Invalid stream termination.");
                }

                CryptographicOperations.ZeroMemory(_plaintext);

                _finished = true;
                _pendingLength = 0;

                return;
            }

            if (flag is not 0 || count is 0 || _shortRecord)
            {
                throw new CryptographicException("Invalid record.");
            }

            _shortRecord = count is < ChunkSize;

            tag.CopyTo(_previousTag, 0);

            CryptographicOperations.ZeroMemory(_plaintext.AsSpan(0, TagSize + 1));

            _pendingOffset = TagSize + 1;
            _pendingLength = count;
        }

        private byte[] ComputeSiv(byte[] data, int length)
        {
            byte[] d = new byte[TagSize];

            var mac = new CMac(new AesEngine());

            mac.Init(new KeyParameter(_macKey));
            mac.BlockUpdate(d, 0, TagSize);
            mac.DoFinal(d, 0);

            int offset = length - TagSize;

            try
            {
                for (int i = 0; i < TagSize; i++)
                {
                    data[offset + i] ^= d[i];
                }

                mac.BlockUpdate(data, 0, length);

                byte[] result = new byte[TagSize];

                mac.DoFinal(result, 0);

                return result;
            }
            finally
            {
                for (int i = 0; i < TagSize; i++)
                {
                    data[offset + i] ^= d[i];
                }

                CryptographicOperations.ZeroMemory(d);
            }
        }

        private void Transform(byte[] input, int inputOffset, int length, byte[] output, int outputOffset, byte[] tag)
        {
            byte[] iv = (byte[])tag.Clone();

            iv[8] &= 0x7F;
            iv[12] &= 0x7F;

            var cipher = new BufferedBlockCipher(new SicBlockCipher(new AesEngine()));

            cipher.Init(true, new ParametersWithIV(new KeyParameter(_encryptionKey), iv));

            int written = cipher.ProcessBytes(input, inputOffset, length, output, outputOffset);

            written += cipher.DoFinal(output, outputOffset + written);

            if (written != length)
            {
                throw new CryptographicException("Unexpected cipher output length.");
            }
        }

        private static int ReadFully(Stream stream, byte[] buffer, int offset, int count)
        {
            int total = 0;

            while (total < count)
            {
                int read = stream.Read(buffer, offset + total, count - total);

                if (read is 0)
                {
                    break;
                }

                total += read;
            }

            return total;
        }

        public override void Flush()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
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

        protected override void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                _disposed = true;

                if (disposing)
                {
                    CryptographicOperations.ZeroMemory(_macKey);
                    CryptographicOperations.ZeroMemory(_encryptionKey);
                    CryptographicOperations.ZeroMemory(_previousTag);
                    CryptographicOperations.ZeroMemory(_plaintext);
                    CryptographicOperations.ZeroMemory(_ciphertext);
                }
            }

            base.Dispose(disposing);
        }
    }
}
