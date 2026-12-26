using Blog.Application.Attributes;
using Blog.Application.Services.Interfaces.CommonDomain;
using Blog.Application.Services.UserDomain.Configuration;
using Blog.Domain.CommonDomain.DTO;
using Blog.Shared;
using Blog.Shared.Enums;
using Blog.Shared.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Blog.Controllers;

[ApplicationService]
public class NotificationController(INotificationService notificationService) : ProjectControllerBase
{
    [Authorize]
    [HttpGet("{userId}")]
    public async Task<long> GetUnreadNotificationCount([FromRoute]int userId)
    {
        return await notificationService.GetNotificationUnredCount(userId);
    }

    [Authorize]
    [HttpGet("{userId}")]
    public async Task<List<NotificationTabDTO>> GetNotificationTabCount([FromRoute]int userId)
    {
        return await notificationService.GetNotificationTabCount(userId);
    }

    [UnitOfWork]
    [Authorize]
    [HttpPatch("{userId}")]
    public async Task CheckNotifications([FromRoute]int userId,[FromQuery]NotificationType? type = null)
    {
        if (!type.HasValue)
        {
            var values = Enum.GetValues<NotificationType>();
            foreach (var value in values)
                await notificationService.CheckNotifications(userId,value);
        }
        else
            await notificationService.CheckNotifications(userId, type.Value);
    }

    /// <summary>
    /// 内部回调接口：MQ 消费端将通知落库后调用，触发向指定用户推送新通知提醒
    /// </summary>
    /// <param name="userId">接收推送的用户Id</param>
    [NoAuditLog]
    [HttpPost("{userId}")]
    [Authorize]
    public async Task NotifyNewNotification([FromRoute]int userId)
    {
        await notificationService.NotifyNewNotification(userId);
    }
    
    /// <summary>
    /// 内部回调接口：MQ 消费端将通知落库后调用，触发向指定用户推送新通知提醒
    /// </summary>
    /// <param name="userId">接收推送的用户Id</param>
    /// <param name="type">用户操作消息类型</param>
    /// <param name="messageId">消息Id</param>
    [NoAuditLog]
    [HttpPost("{userId}")]
    [Authorize]
    public async Task NotifyUserActionNotification([FromRoute]int userId,[FromQuery]NotificationType type,[FromQuery]long messageId)
    {
        await notificationService.NotifyUserActionNotification(userId,type,messageId);
    }
}