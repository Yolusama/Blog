using Blog.MQ.Functional;
using Blog.MQ.Functional.Utils;
using Blog.MQ.Model;
using Blog.MQ.Model.DTO;
using Blog.MQ.Model.Entity;
using Blog.MQ.Services.Interfaces;

namespace Blog.MQ.Services;

public class NotificationService(IFreeSql orm,
    IConfiguration configuration,
    IApiService apiService,
    ILogger<NotificationService> logger) : INotificationService
{
    private const string NotificationUrl = "/api/Notification/NotifyNewNotification";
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
            var result = await apiService.Post($"{NotificationUrl}/{notification.ReceiverId}", notification.ReceiverId);
            if(!result.Success)
                throw new Exception(result.Message);
        }
        catch (Exception e)
        {
            logger.LogError(e.ToString());
            throw;
        }
    }
}