using Blog.Application.Attributes;
using Blog.Application.Services.Interfaces.MessageDomain;
using Blog.Domain.MessageDomain.DTO;
using Blog.Domain.MessageDomain.Entity;
using Blog.Shared;
using Microsoft.AspNetCore.Mvc;

namespace Blog.Controllers;

[ApplicationService]
public class MessageController(IMessageService messageService) : ProjectControllerBase
{
    [HttpGet]
    public async Task<BasePageQueryResult<UserActionMessage>> GetUserActionMessage([FromQuery] UserActionMessageQuery query)
    {
        return await messageService.GetUserActionMessage(query,GetMQMsgModel(new CheckUserActionMessageDTO
        {
            UserId = query.UserId,
            NotificationDetailType = query.NotificationDetailType
        }));
    }
}