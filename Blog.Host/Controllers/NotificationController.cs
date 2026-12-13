using Blog.Application.Attributes;
using Blog.Application.Services.Interfaces.CommonDomain;
using Blog.Domain.CommonDomain.DTO;
using Blog.Shared.Enums;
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

    [UnitOfWork, Authorize, HttpPatch("{userId}")]
    public async Task CheckNotifications([FromRoute]int userId,NotificationType? type)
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
}