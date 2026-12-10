using Api.Configuration;
using Microsoft.Extensions.Options;

namespace Api.Services;

internal sealed class FileBlobStorageService : IBlobStorageService
{
    private const string BlobExtension = ".blob";
    private const string TempExtension = ".tmp";
    private const int BufferSize = 81920;

    private readonly IOptionsMonitor<FileBlobStorageOptions> _options;

    public FileBlobStorageService(IOptionsMonitor<FileBlobStorageOptions> options)
    {
        _options = options;
    }

    public async Task UploadAsync(string key, Stream stream)
    {
        string root = _options.CurrentValue.BlobStorageRoot;
        string path = GetPath(root, key);

        if (File.Exists(path))
        {
            return;
        }

        Directory.CreateDirectory(root);
        string tempPath = Path.Combine(root, $"{Guid.NewGuid():N}{TempExtension}");

        try
        {
            await using (FileStream file = new(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize, useAsync: true))
            {
                await stream.CopyToAsync(file);
            }

            try
            {
                File.Move(tempPath, path, overwrite: false);
            }
            catch (IOException) when (File.Exists(path))
            {
            }
        }
        finally
        {
            File.Delete(tempPath);
        }
    }

    public Task<Stream?> DownloadAsync(string key)
    {
        string path = GetPath(_options.CurrentValue.BlobStorageRoot, key);

        try
        {
            return Task.FromResult<Stream?>(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, BufferSize, useAsync: true));
        }
        catch (FileNotFoundException)
        {
            return Task.FromResult<Stream?>(null);
        }
        catch (DirectoryNotFoundException)
        {
            return Task.FromResult<Stream?>(null);
        }
    }

    private static string GetPath(string root, string key)
    {
        if (key.Length is 0 || key.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new ArgumentException("Invalid key.", nameof(key));
        }

        return Path.Combine(root, key + BlobExtension);
    }
}

internal interface IBlobStorageService
{
    Task UploadAsync(string key, Stream stream);
    Task<Stream?> DownloadAsync(string key);
}
