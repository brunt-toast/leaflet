using System.Diagnostics.CodeAnalysis;
using Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
internal sealed class BlobsController : ControllerBase
{
    private const int HashSize = 64;

    private readonly IBlobStorageService _blobStorageService;

    public BlobsController(IBlobStorageService blobStorageService)
    {
        _blobStorageService = blobStorageService;
    }

    [HttpPost]
    [DisableRequestSizeLimit]
    public async Task<ActionResult> Post(string hash)
    {
        if (!TryGetKey(hash, out string? key))
        {
            return BadRequest();
        }

        await _blobStorageService.UploadAsync(key, Request.Body);
        return Created();
    }

    [HttpGet]
    public async Task<ActionResult> Get(string hash)
    {
        if (!TryGetKey(hash, out string? key))
        {
            return BadRequest();
        }

        Stream? stream = await _blobStorageService.DownloadAsync(key);
        return stream is null ? NotFound() : File(stream, "application/octet-stream");
    }

    private static bool TryGetKey(string hash, [NotNullWhen(true)] out string? key)
    {
        byte[] bytes = new byte[HashSize];

        if (!Convert.TryFromBase64String(hash, bytes, out int written) || written != HashSize)
        {
            key = null;
            return false;
        }

        key = Convert.ToHexStringLower(bytes);
        return true;
    }
}
