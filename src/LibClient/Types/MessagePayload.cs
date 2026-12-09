using System.ComponentModel.DataAnnotations;
using System.Text;
using Newtonsoft.Json;

namespace LibClient.Types;

public sealed class MessagePayload
{
    [JsonIgnore] public DateTimeOffset CreatedDateTime { get; set; } = DateTime.Now;
    public string SenderDisplayName { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    [MaxLength(4627)] public byte[] Signature { get; init; } = []; // ML-DSA-87
    [MaxLength(2592)] public byte[] PublicKey { get; init; } = []; // ML-DSA-87

    public byte[] ToBytes()
    {
        return Encoding.UTF32.GetBytes(JsonConvert.SerializeObject(this));
    }

    public static MessagePayload? FromBytes(byte[] bytes)
    {
        return JsonConvert.DeserializeObject<MessagePayload>(Encoding.UTF32.GetString(bytes));
    }
}
