using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using Core.Dto;
using LibClient.Configuration;
using Microsoft.Extensions.Options;

namespace LibClient.Services;

internal sealed class NotificationService : INotificationService, IDisposable
{
    private static readonly JsonSerializerOptions s_jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IOptionsMonitor<AppConfiguration> _configuration;
    private readonly HttpClient _httpClient = new();
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _subscriptions = new();

    public event EventHandler<MessageDto>? MessageReceived;

    public ICollection<string> Subscriptions => _subscriptions.Keys.ToArray();

    public NotificationService(IOptionsMonitor<AppConfiguration> configuration)
    {
        _configuration = configuration;
    }

    public void Subscribe(byte[] channelId)
    {
        string key = Convert.ToBase64String(channelId);

        var source = new CancellationTokenSource();
        var cancellationToken = source.Token;
        if (!_subscriptions.TryAdd(key, source))
        {
            source.Dispose();
            return;
        }

        _ = Task.Run(() => ListenAsync(key, cancellationToken), cancellationToken);
    }

    public void Unsubscribe(byte[] channelId)
    {
        string key = Convert.ToBase64String(channelId);

        if (!_subscriptions.TryRemove(key, out var cts))
        {
            return;
        }

        cts.Cancel();
        cts.Dispose();
    }

    private async Task ListenAsync(string channelId, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                string baseUri = _configuration.CurrentValue.Servers[0].Uri.TrimEnd('/');
                string uri = $"{baseUri}/api/notifications/subscribe?channelId={Uri.EscapeDataString(channelId)}";

                using var request = new HttpRequestMessage(HttpMethod.Get, uri);
                using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

                response.EnsureSuccessStatusCode();

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var reader = new StreamReader(stream);

                var message = new StringBuilder();

                while (!cancellationToken.IsCancellationRequested)
                {
                    string? line = await reader.ReadLineAsync(cancellationToken);

                    if (line == null)
                    {
                        break;
                    }

                    if (line.Length == 0)
                    {
                        if (message.Length > 0)
                        {
                            var dto = JsonSerializer.Deserialize<MessageDto>(message.ToString(), s_jsonOptions);

                            if (dto != null)
                            {
                                MessageReceived?.Invoke(this, dto);
                            }

                            message.Clear();
                        }

                        continue;
                    }

                    if (!line.StartsWith("data:"))
                    {
                        continue;
                    }

                    if (message.Length > 0)
                    {
                        message.Append('\n');
                    }

                    message.Append(line[5..].TrimStart());
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    public void Dispose()
    {
        foreach (var subscription in _subscriptions.Values)
        {
            subscription.Cancel();
            subscription.Dispose();
        }

        _subscriptions.Clear();
        _httpClient.Dispose();
    }
}

public interface INotificationService
{
    event EventHandler<MessageDto>? MessageReceived;

    ICollection<string> Subscriptions { get; }

    void Subscribe(byte[] channelId);
    void Unsubscribe(byte[] channelId);
}
