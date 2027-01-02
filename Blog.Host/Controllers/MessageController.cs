using Blog.Application.Attributes;
using Blog.Application.Services.Interfaces.MessageDomain;
using Blog.Domain.MessageDomain.DTO;
using Blog.Domain.MessageDomain.Entity;
using Blog.Domain.MessageDomain.ValueObjects;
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
        if(query.NotificationType != NotificationType.Comment.IntValue())
        {
            return Ok(ResponseResult.OK(await messageService.GetUserActionMessages(query)));
        }
        else
        {
            return Ok(ResponseResult.OK(await messageService.GetCommentMessages(query)));
        }
    }

    [UnitOfWork]
    [HttpPut("{userId}")]
    [Authorize]
    public async Task MakeAllMessageRead([FromRoute] int userId,[FromQuery]NotificationType? type)
    {
        await messageService.MakeAllMessageRead(userId,type);
    }

    [UnitOfWork]
    [HttpPatch("{messageId}")]
    [Authorize]
    public async Task MakeMessageRead([FromRoute] long messageId,[FromQuery]NotificationType type)
    {
        await messageService.MakeMessageRead(messageId, type);
    }
    
    [HttpGet]
    [Authorize]
    public async Task<BasePageQueryResult<HeadMessageVO>> GetHeadMessages([FromQuery] HeadMessageQuery query)
    {
        return await messageService.GetHeadMessages(query);
    }
    
    [HttpGet]
    [Authorize]
    public async Task<BasePageQueryResult<ChatMessageVO>> GetChatMessages([FromQuery] ChatMessageQuery query)
    {
        return await messageService.GetChatMessages(query);
    }

    [UnitOfWork]
    [HttpPut]
    [Authorize]
    public async Task SendMessage([FromBody] ChatMessageDTO dto)
    {
        await messageService.SendMessage(dto, GetMQMsgModel<UserActionMessage>());
    }
}