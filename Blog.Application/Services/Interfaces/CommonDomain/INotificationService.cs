using Blog.Application.Attributes;
using Blog.Domain.CommonDomain.DTO;
using Blog.Shared;
using Blog.Shared.Enums;

namespace Blog.Application.Services.Interfaces.CommonDomain;

[ServiceInjection]
public interface INotificationService
{
    public Task MakeNotification(MQMessageModel<NotificationDTO> messageModel);
    public Task<long> GetNotificationUnredCount(int userId);
    public Task<List<NotificationTabDTO>> GetNotificationTabCount(int userId);
    public Task CheckNotifications(string userId, NotificationType type);
}