namespace LibClient.Algorithms.StreamEncryption;

public interface IStreamEncryptor
{
    Stream MakeEncryptionStream(byte[] key, Stream stream);
    Stream MakeDecryptionStream(byte[] key, Stream stream);
}
