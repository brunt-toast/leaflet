using System.Buffers;
using Org.BouncyCastle.Crypto.Digests;

namespace LibClient.Algorithms.Hashing;

public sealed class BouncyCastleShake256Hasher
{
    private const int OutputSize = 64;
    private const int BufferSize = 81920;

    public async Task<byte[]> HashAsync(Stream stream)
    {
        ShakeDigest digest = new(256);
        byte[] buffer = ArrayPool<byte>.Shared.Rent(BufferSize);

        try
        {
            int read;

            while ((read = await stream.ReadAsync(buffer.AsMemory(0, BufferSize))) > 0)
            {
                digest.BlockUpdate(buffer, 0, read);
            }

            byte[] output = new byte[OutputSize];
            digest.OutputFinal(output, 0, OutputSize);
            return output;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
