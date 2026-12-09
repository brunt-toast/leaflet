namespace LibClient.Configuration;

public sealed class Identity
{
    public string DisplayName { get; init; } = string.Empty;
    public byte[] PublicKey { get; init; } = [];
    public byte[] PrivateKey { get; init; } = [];
}
