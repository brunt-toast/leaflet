using System.Net.Http.Json;
using System.Text;
using Core.Dto;
using LibClient.Algorithms;
using LibClient.Configuration;
using LibClient.Extensions.System;
using LibClient.Types;
using Microsoft.Extensions.Options;

namespace LibClient.Services;

internal class MessageService : IMessageService
{
    private readonly HttpClient _httpClient;
    private readonly IOptionsMonitor<AppConfiguration> _configuration;

    public MessageService(HttpClient httpClient, IOptionsMonitor<AppConfiguration> configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task SendAsync(string message, string channel, Identity identity)
    {
        byte[] channelBytes = Encoding.UTF32.GetBytes(channel);
        byte[] channelHash = System.Security.Cryptography.SHA3_512.HashData(channelBytes);
        byte[] signature = MLDsa87.Sign(identity.PrivateKey, Encoding.UTF32.GetBytes(message));

        MessagePayload payload = new()
        {
            SenderDisplayName = identity.DisplayName,
            Message = message,
            Signature = signature,
            PublicKey = identity.PublicKey
        };

        byte[] encryptedPayload = Aes256GcmWithHkdfSha512.Encrypt(channelBytes, payload.ToBytes());

        MessageDto dto = new MessageDto
        {
            Id = Guid.CreateVersion7(payload.CreatedDateTime),
            Data = encryptedPayload,
            Channel = channelHash
        };

        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(GetMessagesUri(string.Empty), dto);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IEnumerable<MessagePayload>> ReceiveAsync(string channel, int skip, int take)
    {
        byte[] channelBytes = Encoding.UTF32.GetBytes(channel);
        byte[] channelHash = System.Security.Cryptography.SHA3_512.HashData(channelBytes);
        string query = $"?b64Channel={Uri.EscapeDataString(Convert.ToBase64String(channelHash))}&skip={skip}&take={take}";

        IEnumerable<MessageDto> dtos = await _httpClient.GetFromJsonAsync<IEnumerable<MessageDto>>(GetMessagesUri(query)) ?? [];

        return dtos.Select(x =>
        {
            var ret = MessagePayload.FromBytes(Aes256GcmWithHkdfSha512.Decrypt(channelBytes, x.Data));
            ret?.CreatedDateTime = x.Id.ToDateTimeOffset();
            return ret;
        })
        .Where(x => x is not null)
        .Cast<MessagePayload>();
    }

    private Uri GetMessagesUri(string query)
    {
        Server server = _configuration.CurrentValue.Servers[0];
        return new Uri(new Uri(server.Uri), $"api/messages{query}");
    }
}

public interface IMessageService
{
    Task SendAsync(string message, string channel, Identity identity);
    Task<IEnumerable<MessagePayload>> ReceiveAsync(string channel, int skip, int take);
}
