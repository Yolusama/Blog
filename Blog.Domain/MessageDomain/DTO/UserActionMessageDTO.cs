using Blog.Shared.Enums;

namespace Blog.Domain.MessageDomain.DTO;

public class UserActionMessageDTO
{
    public int ReceiverId { get; set; }
    public int SenderId { get; set; }
    public string? SenderName { get; set; }
    public string? SenderAvatar { get; set; }
    public string? Content { get; set; }
    public string? ActionDesc { get; set; }
    public long? UniqueTypeMessageId{ get; set; }
    public NotificationType NotificationType { get; set; }
    public NotificationTypeDetail NotificationDetailType { get; set; }
}