using Core.Dto;

namespace LibClient.Messages;

public class MessageReceivedMessage
{
    public required MessageDto Dto { get; init; }
}
