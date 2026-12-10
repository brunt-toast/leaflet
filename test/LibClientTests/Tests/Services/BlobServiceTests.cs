using System.Net;
using System.Security.Cryptography;
using LibClient.Algorithms.Hashing;
using LibClient.Algorithms.StreamEncryption;
using LibClient.Configuration;
using LibClient.Services;
using LibClientTests.Fakes;

namespace LibClientTests.Tests.Services;

[TestClass]
public sealed class BlobServiceTests
{
    private readonly BouncyCastleShake256Hasher _hasher = new BouncyCastleShake256Hasher();

    private FakeBlobServerHandler _handler = null!;
    private HttpClient _httpClient = null!;
    private BlobService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _handler = new FakeBlobServerHandler();
        _httpClient = new HttpClient(_handler);
        AppConfiguration configuration = new()
        {
            Servers = [new Server { Uri = "http://localhost/" }]
        };
        _service = new BlobService(_httpClient, new StaticOptionsMonitor<AppConfiguration>(configuration), _hasher, new Aes256SivStreamEncryptor());
    }

    [TestCleanup]
    public void Cleanup()
    {
        _httpClient.Dispose();
    }

    [TestMethod]
    public async Task UploadAsync_ShouldThrow_WhenStreamIsNotSeekable()
    {
        using NonSeekableStream stream = new();

        await Assert.ThrowsExactlyAsync<ArgumentException>(() => _service.UploadAsync(stream));
    }

    [TestMethod]
    public async Task UploadAsync_ShouldReturnContentHash()
    {
        byte[] content = RandomNumberGenerator.GetBytes(1000);
        using MemoryStream stream = new(content);

        byte[] token = await _service.UploadAsync(stream);

        CollectionAssert.AreEqual(await HashAsync(content), token);
    }

    [TestMethod]
    public async Task UploadAsync_ShouldKeyBlobByHashOfToken()
    {
        using MemoryStream stream = new(RandomNumberGenerator.GetBytes(1000));

        byte[] token = await _service.UploadAsync(stream);

        Assert.AreEqual(Convert.ToBase64String(await HashAsync(token)), _handler.Blobs.Keys.Single());
    }

    [TestMethod]
    public async Task UploadAsync_ShouldNotSendPlaintext()
    {
        byte[] content = RandomNumberGenerator.GetBytes(1000);
        using MemoryStream stream = new(content);

        await _service.UploadAsync(stream);

        byte[] sent = _handler.Blobs.Values.Single();
        Assert.AreEqual(-1, sent.AsSpan().IndexOf(content));
    }

    [TestMethod]
    public async Task UploadAsync_ShouldReadFromStart_WhenStreamPositionIsNotZero()
    {
        byte[] content = RandomNumberGenerator.GetBytes(1000);
        using MemoryStream stream = new(content);
        stream.Position = 500;

        byte[] token = await _service.UploadAsync(stream);

        CollectionAssert.AreEqual(await HashAsync(content), token);
        CollectionAssert.AreEqual(content, await DownloadAllAsync(token));
    }

    [TestMethod]
    public async Task UploadAsync_ShouldProduceSameCiphertext_ForSameContent()
    {
        byte[] content = RandomNumberGenerator.GetBytes(1000);
        using MemoryStream first = new(content);
        await _service.UploadAsync(first);
        byte[] firstSent = _handler.Blobs.Values.Single();
        _handler.Blobs.Clear();

        using MemoryStream second = new(content);
        await _service.UploadAsync(second);

        CollectionAssert.AreEqual(firstSent, _handler.Blobs.Values.Single());
    }

    [TestMethod]
    public async Task UploadAsync_ShouldThrow_WhenServerFails()
    {
        _handler.ForcedStatusCode = HttpStatusCode.InternalServerError;
        using MemoryStream stream = new([1, 2, 3]);

        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => _service.UploadAsync(stream));
    }

    [TestMethod]
    public async Task DownloadAsync_ShouldReturnOriginalContent()
    {
        byte[] content = RandomNumberGenerator.GetBytes(200_000);
        using MemoryStream stream = new(content);

        byte[] token = await _service.UploadAsync(stream);

        CollectionAssert.AreEqual(content, await DownloadAllAsync(token));
    }

    [TestMethod]
    public async Task DownloadAsync_ShouldReturnNull_WhenBlobIsNotFound()
    {
        Stream? result = await _service.DownloadAsync(RandomNumberGenerator.GetBytes(64));

        Assert.IsNull(result);
    }

    [TestMethod]
    public async Task DownloadAsync_ShouldThrow_WhenServerFails()
    {
        _handler.ForcedStatusCode = HttpStatusCode.InternalServerError;

        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => _service.DownloadAsync(RandomNumberGenerator.GetBytes(64)));
    }

    [TestMethod]
    public async Task DownloadAsync_ShouldFailToRead_WhenBlobIsTampered()
    {
        using MemoryStream stream = new(RandomNumberGenerator.GetBytes(1000));
        byte[] token = await _service.UploadAsync(stream);
        _handler.Blobs.Values.Single()[30] ^= 1;

        await Assert.ThrowsExactlyAsync<CryptographicException>(() => DownloadAllAsync(token));
    }

    private async Task<byte[]> HashAsync(byte[] data)
    {
        using MemoryStream stream = new(data);
        return await _hasher.HashAsync(stream);
    }

    private async Task<byte[]> DownloadAllAsync(byte[] token)
    {
        await using Stream? download = await _service.DownloadAsync(token);
        Assert.IsNotNull(download);
        using MemoryStream result = new();
        await download.CopyToAsync(result);
        return result.ToArray();
    }
}
