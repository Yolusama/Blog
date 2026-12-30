using Blog.Shared;

namespace Blog.Domain.MessageDomain.DTO;

public class UserActionMessageQuery : BasePageQuery
{
    public int UserId { get; set; }
    public int NotificationType { get; set; }
}