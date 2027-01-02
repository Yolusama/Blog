using Blog.MQ.Core;
using Blog.MQ.Core.Attributes;
using Blog.MQ.Model.DTO;
using Blog.MQ.Model.Entity;
using Blog.MQ.Services.Interfaces;

namespace Blog.MQ.Controllers;

[MQController]
public class MessageController(IMessageService messageService) : MQControllerBase
{
    [MQAction]
    public void CreateUserActionMessage(UserActionMessage message)
    {
        messageService.CreateUserActionMessage(message);
    }

    [MQAction]
    public async Task CreateCommentMessage(CommentMessage message)
    {
        await messageService.CreateCommentMessage(message);
    }
    
    [MQAction]
    public async Task SendChatMessage(ChatMessageMQModel messageModel)
    {
        await messageService.SendChatMessage(messageModel);
    }
}