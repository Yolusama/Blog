using Blog.Application.Attributes;
using Blog.Domain.CommonDomain.DTO;
using Blog.Domain.MessageDomain.Entity;
using Blog.Shared;
using Blog.Shared.Enums;

namespace Blog.Application.Services.Interfaces.CommonDomain;

[ServiceInjection]
public interface INotificationService
{
    public Task MakeNotification(MQMessageModel<NotificationDTO> messageModel);
    public Task<long> GetNotificationUnredCount(int userId);
    public Task<List<NotificationTabDTO>> GetNotificationTabCount(int userId);
    public Task CheckNotifications(int userId, NotificationType type);

    /// <summary>
    /// 通知落库完成后，向接收者推送新通知提醒（供消费端回调触发）
    /// </summary>
    public Task NotifyNewNotification(int userId);
    public Task NotifyUserActionNotification(int userId,NotificationType type,long messageId);
}