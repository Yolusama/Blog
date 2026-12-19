using Blog.MQ.Model.DTO;
using Blog.MQ.Model.Enum;

namespace Blog.MQ.Services.Interfaces;

public interface INotificationService
{
    public Task Make(NotificationDTO notificationDto);
    public Task Notify(int receiverId);
    public Task Notify(int receiverId,NotificationType type,long messageId);
}