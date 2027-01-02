using Blog.Domain.MessageDomain.Entity;

namespace Blog.Domain.MessageDomain.ValueObjects;

public class UserActionMessageVO : UserActionMessage
{
    public new DateTime? CreateTime { get; set; }
    public string SenderName { get; set; }
    public string SenderAvatar { get; set; }
}

