namespace LibClient.Configuration;

internal class AppConfiguration
{
    public Server[] Servers { get; init; } = [];
    public Identity[] Identities { get; init; } = [];
}
