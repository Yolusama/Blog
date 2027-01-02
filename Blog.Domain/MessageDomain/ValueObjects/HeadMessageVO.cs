using Blog.Domain.MessageDomain.Entity;

namespace Blog.Domain.MessageDomain.ValueObjects;

public class HeadMessageVO : HeadMessage
{
    public string SenderName { get; set; }
    public string SenderAvatar { get; set; }
    public new DateTime? CreateTime { get; set; }
}