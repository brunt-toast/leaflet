namespace Core.Dto;

public class MessageDto
{
    public Guid Id { get; init; } = Guid.Empty;
    public byte[] Data { get; init; } = [];
    public byte[] Channel { get; init; } = [];
}
