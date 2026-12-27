using Blog.Shared;

namespace Blog.Domain.MessageDomain.DTO;

public class UserActionMessageQuery : BasePageQuery
{
    public int NotificationDetailType { get; set; }
    public int UserId { get; set; }
    public int NotificationType { get; set; }
}