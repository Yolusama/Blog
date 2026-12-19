using Blog.Shared.Enums;

namespace Blog.Domain.MessageDomain.DTO;

public class MessageTransferDataDTO<T>
{
    public T Body { get; set; }
}