using Blog.Domain.MessageDomain.Entity;

namespace Blog.Domain.MessageDomain.ValueObjects;

public class ChatMessageVO : ChatMessage
{
    public new DateTime? CreateTime { get; set; }
    public string SenderName { get; set; }
    public string SenderAvatar { get; set; }
}