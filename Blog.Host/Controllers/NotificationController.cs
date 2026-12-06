using Blog.Application.Attributes;
using Blog.Application.Services.Interfaces.CommonDomain;
using Blog.Domain.CommonDomain.DTO;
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
}