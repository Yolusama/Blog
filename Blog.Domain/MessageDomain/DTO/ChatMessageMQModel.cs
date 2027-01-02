using Blog.Domain.MessageDomain.Entity;

namespace Blog.Domain.MessageDomain.DTO;

public class ChatMessageMQModel
{
    public HeadMessage HeadMessage { get; set; }
    public ChatMessage ChatMessage { get; set; }
}