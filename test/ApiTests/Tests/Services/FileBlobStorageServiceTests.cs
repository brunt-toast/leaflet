using System.Security.Cryptography;
using Api.Configuration;
using Api.Services;
using ApiTests.DataSources.Services.FileBlobStorageServiceTests;
using ApiTests.Fakes;

namespace ApiTests.Tests.Services;

[TestClass]
public sealed class FileBlobStorageServiceTests
{
    private const string Key = "abc123";

    private string _root = null!;
    private FileBlobStorageService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _root = Path.Combine(Path.GetTempPath(), $"{nameof(FileBlobStorageServiceTests)}-{Guid.NewGuid():N}");
        _service = new FileBlobStorageService(new StaticOptionsMonitor<FileBlobStorageOptions>(new FileBlobStorageOptions { BlobStorageRoot = _root }));
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [TestMethod]
    public async Task UploadAsync_ShouldWriteBlobFile()
    {
        byte[] content = RandomNumberGenerator.GetBytes(1000);
        using MemoryStream stream = new(content);

        await _service.UploadAsync(Key, stream);

        CollectionAssert.AreEqual(content, await File.ReadAllBytesAsync(Path.Combine(_root, $"{Key}.blob")));
    }

    [TestMethod]
    public async Task UploadAsync_ShouldKeepExistingBlob()
    {
        byte[] original = [1, 2, 3];
        using MemoryStream first = new(original);
        using MemoryStream second = new([4, 5, 6]);
        await _service.UploadAsync(Key, first);

        await _service.UploadAsync(Key, second);

        CollectionAssert.AreEqual(original, await File.ReadAllBytesAsync(Path.Combine(_root, $"{Key}.blob")));
    }

    [TestMethod]
    public async Task UploadAsync_ShouldStoreExactlyOneBlob_WhenSameKeyIsUploadedConcurrently()
    {
        byte[] firstContent = RandomNumberGenerator.GetBytes(1000);
        byte[] secondContent = RandomNumberGenerator.GetBytes(1000);
        TaskCompletionSource gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        await using GatedStream first = new(firstContent, gate.Task);
        await using GatedStream second = new(secondContent, gate.Task);

        Task firstUpload = _service.UploadAsync(Key, first);
        Task secondUpload = _service.UploadAsync(Key, second);
        await Task.WhenAll(first.Started, second.Started);
        gate.SetResult();
        await Task.WhenAll(firstUpload, secondUpload);

        byte[] stored = await File.ReadAllBytesAsync(Path.Combine(_root, $"{Key}.blob"));
        Assert.IsTrue(stored.SequenceEqual(firstContent) || stored.SequenceEqual(secondContent));
        Assert.HasCount(1, Directory.GetFiles(_root));
    }

    [TestMethod]
    public async Task UploadAsync_ShouldLeaveNoFiles_WhenStreamFails()
    {
        await Assert.ThrowsExactlyAsync<IOException>(() => _service.UploadAsync(Key, new FailingStream()));

        Assert.IsEmpty(Directory.GetFiles(_root));
    }

    [TestMethod]
    [InvalidKeyDataSource]
    public async Task UploadAsync_ShouldThrow_WhenKeyIsInvalid(string key)
    {
        using MemoryStream stream = new([1]);

        await Assert.ThrowsExactlyAsync<ArgumentException>(() => _service.UploadAsync(key, stream));
    }

    [TestMethod]
    [InvalidKeyDataSource]
    public async Task DownloadAsync_ShouldThrow_WhenKeyIsInvalid(string key)
    {
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => _service.DownloadAsync(key));
    }

    [TestMethod]
    public async Task DownloadAsync_ShouldReturnNull_WhenRootDoesNotExist()
    {
        Stream? result = await _service.DownloadAsync(Key);

        Assert.IsNull(result);
    }

    [TestMethod]
    public async Task DownloadAsync_ShouldReturnNull_WhenBlobDoesNotExist()
    {
        Directory.CreateDirectory(_root);

        Stream? result = await _service.DownloadAsync(Key);

        Assert.IsNull(result);
    }

    [TestMethod]
    public async Task DownloadAsync_ShouldReturnStoredContent()
    {
        byte[] content = RandomNumberGenerator.GetBytes(1000);
        using MemoryStream stream = new(content);
        await _service.UploadAsync(Key, stream);

        await using Stream? result = await _service.DownloadAsync(Key);

        Assert.IsNotNull(result);
        using MemoryStream read = new();
        await result.CopyToAsync(read);
        CollectionAssert.AreEqual(content, read.ToArray());
    }
}
