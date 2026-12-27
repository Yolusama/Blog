namespace Blog.Domain.MessageDomain.DTO;

public struct CheckUserActionMessageDTO
{
    public int UserId { get; set; }
    public int NotificationDetailType { get; set; }
    public int NotificationType { get; set; }
}