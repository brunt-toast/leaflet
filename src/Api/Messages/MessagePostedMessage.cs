using Core.Dto;

namespace Api.Messages;

public class MessagePostedMessage
{
    public required MessageDto Dto { get; init; }
}
