using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Api.Entities;

[Table("Message")]
internal sealed class MessageEntity
{
    [Key] public Guid Id { get; init; } = Guid.CreateVersion7();
    [MinLength(7219)] public byte[] Data { get; init; } = [];
    [MaxLength(64)] public byte[] Channel { get; init; } = [];
}
