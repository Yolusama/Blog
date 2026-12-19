using Blog.MQ.Functional;
using Blog.MQ.Functional.Utils;
using Blog.MQ.Model;
using Blog.MQ.Model.DTO;
using Blog.MQ.Model.Entity;
using Blog.MQ.Model.Enum;
using Blog.MQ.Services.Interfaces;

namespace Blog.MQ.Services;

public class NotificationService(IFreeSql orm,
    IConfiguration configuration,
    IApiService apiService,
    ILogger<NotificationService> logger) : INotificationService
{
    private const string NotificationUrl = "/api/Notification/NotifyNewNotification";
    private const string NotificationUserActionUrl = "/api/Notification/NotifyUserActionNotification";
    public async Task Make(NotificationDTO notificationDto)
    {
        var notification = notificationDto.ShallowCopy(new Notification());
        notification.CreateTime = DateTime.Now;
        notification.IsRead = false;
        notification.Id = RandomGenerator.SnowflakeId();
        using var worker = orm.CreateUnitOfWork();
        try
        {
            await worker.Orm.Insert(notification).ExecuteAffrowsAsync();
            worker.Commit();
            await Notify(notification.ReceiverId);
        }
        catch (Exception e)
        {
            logger.LogError(e.ToString());
            throw;
        }
    }

    public async Task Notify(int receiverId)
    {
        var result = await apiService.Post($"{NotificationUrl}/{receiverId}", receiverId);
        if(!result.Success)
            throw new Exception(result.Message);
    }

    public async Task Notify(int receiverId, NotificationType type, long messageId)
    {
        var result = await apiService.Post($"{NotificationUserActionUrl}/{receiverId}?" +
                                           $"type=${type.IntValue()}&messageId={messageId}", receiverId);
        if(!result.Success)
            throw new Exception(result.Message);
    }
}