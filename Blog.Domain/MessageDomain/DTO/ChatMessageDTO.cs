using Blog.Shared.Enums;

namespace Blog.Domain.MessageDomain.DTO;

public class ChatMessageDTO
{
    public int UserId { get; set; }
    public int ReceiverId { get; set; }
    public ChatMessageType MessageType { get; set; }
    public string Content { get; set; }
}