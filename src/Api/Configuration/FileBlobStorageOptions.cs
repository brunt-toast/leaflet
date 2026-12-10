namespace Api.Configuration;

internal sealed class FileBlobStorageOptions
{
    public const string ConfigurationSectionName = "FileBlobStorage";

    public string BlobStorageRoot { get; init; } = string.Empty;
}
