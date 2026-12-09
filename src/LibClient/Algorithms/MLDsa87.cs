using System.Security.Cryptography;

namespace LibClient.Algorithms;

internal static class MLDsa87
{
    private const int PublicKeySize = 2592;
    private const int SignatureSize = 4627;

    private static readonly MLDsaAlgorithm Algorithm = MLDsaAlgorithm.MLDsa87;

    public static (byte[] PublicKey, byte[] PrivateKey) GenerateKeyPair()
    {
        using var key = MLDsa.GenerateKey(Algorithm);
        return (key.ExportMLDsaPublicKey(), key.ExportMLDsaPrivateKey());
    }

    public static byte[] Sign(byte[] privateKey, byte[] message, byte[]? context = null)
    {
        using var key = MLDsa.ImportMLDsaPrivateKey(Algorithm, privateKey);
        return key.SignData(message, context);
    }

    public static bool Verify(byte[] publicKey, byte[] message, byte[] signature, byte[]? context = null)
    {
        if (publicKey.Length != PublicKeySize || signature.Length != SignatureSize)
        {
            return false;
        }

        using var key = MLDsa.ImportMLDsaPublicKey(
            Algorithm,
            publicKey);

        return key.VerifyData(
            message,
            signature,
            context);
    }
}
