using Blog.Application.Attributes;
using Blog.Application.Services.Interfaces.MessageDomain;
using Blog.Domain.MessageDomain.DTO;
using Blog.Domain.MessageDomain.Entity;
using Blog.Shared;
using Blog.Shared.Enums;
using Blog.Shared.Functional;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Blog.Controllers;

[ApplicationService]
public class MessageController(IMessageService messageService) : ProjectControllerBase
{
    [HttpGet]
    [Authorize]
    [NoWrappedResult]
    public async Task<ActionResult> GetUserActionMessages([FromQuery] UserActionMessageQuery query)
    {
        var mqModel = GetMQMsgModel(new CheckUserActionMessageDTO
        {
            UserId = query.UserId,
            NotificationDetailType = query.NotificationDetailType,
            NotificationType = query.NotificationType
        });
        if(query.NotificationType != NotificationType.Comment.IntValue())
        {
            return Ok(ResponseResult.OK(await messageService.GetUserActionMessages(query,mqModel)));
        }
        else
        {
            return Ok(ResponseResult.OK(await messageService.GetCommentMessages(query,mqModel)));
        }
    }

    [UnitOfWork]
    [HttpPut("{userId}")]
    [Authorize]
    public async Task MakeAllMessageRead([FromRoute] int userId)
    {
        await messageService.MakeAllMessageRead(userId);
    }
}