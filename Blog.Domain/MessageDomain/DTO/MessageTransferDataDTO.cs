using Blog.Shared.Enums;

namespace Blog.Domain.MessageDomain.DTO;

public class MessageTransferDataDTO<T>
{
    public MessageTransferType Type { get; set; }
    public T Body { get; set; }
}