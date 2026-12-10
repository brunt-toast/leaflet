using System.Security.Cryptography;
using Api.Configuration;
using Api.Controllers;
using Api.Services;
using ApiTests.DataSources.Controllers.BlobsControllerTests;
using ApiTests.Fakes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ApiTests.Tests.Controllers;

[TestClass]
public sealed class BlobsControllerTests
{
    private string _root = null!;
    private BlobsController _controller = null!;

    [TestInitialize]
    public void Initialize()
    {
        _root = Path.Combine(Path.GetTempPath(), $"{nameof(BlobsControllerTests)}-{Guid.NewGuid():N}");
        FileBlobStorageService storage = new(new StaticOptionsMonitor<FileBlobStorageOptions>(new FileBlobStorageOptions { BlobStorageRoot = _root }));
        _controller = new BlobsController(storage)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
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
    public async Task Post_ShouldReturnCreated_WhenBlobIsNew()
    {
        ActionResult result = await PostAsync(RandomNumberGenerator.GetBytes(64), [1, 2, 3]);

        Assert.IsInstanceOfType<CreatedResult>(result);
    }

    [TestMethod]
    public async Task Post_ShouldReturnCreated_WhenBlobAlreadyExists()
    {
        byte[] hash = RandomNumberGenerator.GetBytes(64);
        await PostAsync(hash, [1, 2, 3]);

        ActionResult result = await PostAsync(hash, [1, 2, 3]);

        Assert.IsInstanceOfType<CreatedResult>(result);
    }

    [TestMethod]
    public async Task Post_ShouldStoreBodyUnderHexKey()
    {
        byte[] hash = RandomNumberGenerator.GetBytes(64);
        byte[] content = RandomNumberGenerator.GetBytes(1000);

        await PostAsync(hash, content);

        CollectionAssert.AreEqual(content, await File.ReadAllBytesAsync(Path.Combine(_root, $"{Convert.ToHexStringLower(hash)}.blob")));
    }

    [TestMethod]
    [InvalidHashDataSource]
    public async Task Post_ShouldReturnBadRequest_WhenHashIsInvalid(string hash)
    {
        _controller.Request.Body = new MemoryStream([1]);

        ActionResult result = await _controller.Post(hash);

        Assert.IsInstanceOfType<BadRequestResult>(result);
    }

    [TestMethod]
    [InvalidHashDataSource]
    public async Task Get_ShouldReturnBadRequest_WhenHashIsInvalid(string hash)
    {
        ActionResult result = await _controller.Get(hash);

        Assert.IsInstanceOfType<BadRequestResult>(result);
    }

    [TestMethod]
    public async Task Get_ShouldReturnNotFound_WhenBlobDoesNotExist()
    {
        ActionResult result = await _controller.Get(Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)));

        Assert.IsInstanceOfType<NotFoundResult>(result);
    }

    [TestMethod]
    public async Task Get_ShouldReturnStoredContent()
    {
        byte[] hash = RandomNumberGenerator.GetBytes(64);
        byte[] content = RandomNumberGenerator.GetBytes(1000);
        await PostAsync(hash, content);

        ActionResult result = await _controller.Get(Convert.ToBase64String(hash));

        FileStreamResult file = Assert.IsInstanceOfType<FileStreamResult>(result);
        await using Stream stream = file.FileStream;
        using MemoryStream read = new();
        await stream.CopyToAsync(read);
        CollectionAssert.AreEqual(content, read.ToArray());
    }

    private async Task<ActionResult> PostAsync(byte[] hash, byte[] content)
    {
        _controller.Request.Body = new MemoryStream(content);
        return await _controller.Post(Convert.ToBase64String(hash));
    }
}
