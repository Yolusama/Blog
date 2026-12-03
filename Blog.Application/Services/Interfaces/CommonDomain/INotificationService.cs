using Blog.Application.Attributes;
using Blog.Domain.CommonDomain.DTO;
using Blog.Shared;

namespace Blog.Application.Services.Interfaces.CommonDomain;

[ServiceInjection]
public interface INotificationService
{
    public Task MakeNotification(MQMessageModel<NotificationDTO> messageModel);
    public Task<long> GetNotificationUnredCount(int userId);
}