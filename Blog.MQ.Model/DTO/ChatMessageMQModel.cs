using Blog.MQ.Model.Entity;

namespace Blog.MQ.Model.DTO;

public class ChatMessageMQModel
{
    public HeadMessage HeadMessage { get; set; }
    public ChatMessage ChatMessage { get; set; }
}