using System.Net;
using LibClient.Algorithms.Hashing;
using LibClient.Algorithms.StreamEncryption;
using LibClient.Configuration;
using LibClient.Streams;
using Microsoft.Extensions.Options;

namespace LibClient.Services;

internal class BlobService : IBlobService
{
    private readonly HttpClient _httpClient;
    private readonly IOptionsMonitor<AppConfiguration> _configuration;
    private readonly BouncyCastleShake256Hasher _hasher;
    private readonly IStreamEncryptor _streamEncryptor;

    public BlobService(HttpClient httpClient, IOptionsMonitor<AppConfiguration> configuration, BouncyCastleShake256Hasher hasher, IStreamEncryptor streamEncryptor)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _hasher = hasher;
        _streamEncryptor = streamEncryptor;
    }

    public async Task<byte[]> UploadAsync(Stream stream)
    {
        if (!stream.CanSeek)
        {
            throw new ArgumentException("Stream must be seekable.", nameof(stream));
        }

        stream.Position = 0;
        byte[] contentHash = await _hasher.HashAsync(stream);
        byte[] key = await HashAsync(contentHash);

        stream.Position = 0;
        using StreamContent content = new(_streamEncryptor.MakeEncryptionStream(contentHash, stream));
        using HttpResponseMessage response = await _httpClient.PostAsync(GetBlobsUri(key), content);
        response.EnsureSuccessStatusCode();

        return contentHash;
    }

    public async Task<Stream?> DownloadAsync(byte[] token)
    {
        byte[] key = await HashAsync(token);
        HttpResponseMessage response = await _httpClient.GetAsync(GetBlobsUri(key), HttpCompletionOption.ResponseHeadersRead);

        try
        {
            if (response.StatusCode is HttpStatusCode.NotFound)
            {
                response.Dispose();
                return null;
            }

            response.EnsureSuccessStatusCode();
            Stream body = await response.Content.ReadAsStreamAsync();
            return new HttpResponseOwningStream(_streamEncryptor.MakeDecryptionStream(token, body), response);
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    private async Task<byte[]> HashAsync(byte[] data)
    {
        using MemoryStream stream = new(data, writable: false);
        return await _hasher.HashAsync(stream);
    }

    private Uri GetBlobsUri(byte[] key)
    {
        Server server = _configuration.CurrentValue.Servers[0];
        return new Uri(new Uri(server.Uri), $"api/blobs?hash={Uri.EscapeDataString(Convert.ToBase64String(key))}");
    }
}

public interface IBlobService
{
    Task<byte[]> UploadAsync(Stream stream);
    Task<Stream?> DownloadAsync(byte[] token);
}
