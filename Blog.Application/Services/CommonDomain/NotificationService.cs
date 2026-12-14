using Blog.Application.Attributes;
using Blog.Application.Services.Interfaces.CommonDomain;
using Blog.Application.Services.UserDomain.Configuration;
using Blog.Domain.CommonDomain;
using Blog.Domain.CommonDomain.DTO;
using Blog.Infrastructure.Interfaces;
using Blog.Shared;
using Blog.Shared.Enums;
using Blog.Shared.Functional;
using Microsoft.EntityFrameworkCore;

namespace Blog.Application.Services.CommonDomain;

[ServiceInjection]
public class NotificationService(
    IRepository<Notification, long> notificationRepository,
    IMQProducer mqProducer,
    RabbitMQConfig config,
    IWebSocketService webSocketService) : INotificationService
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

    public async Task<List<NotificationTabDTO>> GetNotificationTabCount(int userId)
    {
        return await notificationRepository.NoTracking
            .Where(n => n.ReceiverId == userId && !n.IsRead)
            .GroupBy(n => n.Type)
            .Select(g => new NotificationTabDTO
            {
                Count = g.LongCount(),
                NotificationType = g.Key
            })
            .ToListAsync();
    }

    public async Task CheckNotifications(int userId, NotificationType type)
    {
       await notificationRepository.DbSet.Where(n => n.ReceiverId == userId && n.Type == type.IntValue())
            .Where(n => !n.IsRead)
            .ExecuteUpdateAsync(setter=>setter.SetProperty(n => n.IsRead, true));
    }

    public Task NotifyNewNotification(int userId)
    {
        return webSocketService.NotifyNewNotification(userId);
    }
}