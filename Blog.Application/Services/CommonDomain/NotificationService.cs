using Blog.Application.Services.Interfaces.CommonDomain;
using Blog.Application.Services.UserDomain.Configuration;
using Blog.Domain.CommonDomain;
using Blog.Domain.CommonDomain.DTO;
using Blog.Infrastructure.Interfaces;
using Blog.Shared;
using Microsoft.EntityFrameworkCore;

namespace Blog.Application.Services.CommonDomain;

public class NotificationService(
    IRepository<Notification, long> notificationRepository,
    IMQProducer mqProducer,
    RabbitMQConfig config) : INotificationService
{
    public async Task MakeNotification(MQMessageModel<NotificationDTO> messageModel)
    {
        await mqProducer.Produce(MQActions.NotificationQueue, config.ClientProvideName,
            MQActions.NotificationMakeAction, messageModel);
    }

    public async Task<long> GetNotificationUnredCount(int userId)
    {
        return await notificationRepository.NoTracking
            .Where(n => n.ReceiverId == userId && !n.IsRead)
            .LongCountAsync();
    }
}