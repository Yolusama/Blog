using Blog.Application.Attributes;
using Blog.Application.Services.Interfaces.CommonDomain;
using Blog.Application.Services.Interfaces.MessageDomain;
using Blog.Application.Services.UserDomain.Configuration;
using Blog.Domain.CommonDomain.DTO;
using Blog.Domain.MessageDomain.DTO;
using Blog.Domain.MessageDomain.Entity;
using Blog.Domain.UserDomain.Entity;
using Blog.Infrastructure.Expansions;
using Blog.Infrastructure.Interfaces;
using Blog.Infrastructure.WebSocket;
using Blog.Shared;
using Blog.Shared.Enums;
using Blog.Shared.Exceptions;
using Blog.Shared.Functional;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Blog.Application.Services.MessageDomain;

[ServiceInjection]
public class MessageService(IRepository<UserActionMessage,long> userActionMessageRepository,
    IRepository<User,int> userRepository,
    RabbitMQConfig config,
    IMQProducer mqProducer,
    IWebSocketService webSocketService) 
    : IMessageService
{
    public async Task<BasePageQueryResult<UserActionMessage>> GetUserActionMessage(UserActionMessageQuery query,MQMessageModel messageModel)
    {
        var dbQuery = userActionMessageRepository.NoTracking
            .Where(m => m.NotificationDetailType == query.NotificationDetailType && 
                        m.ReceiverId == query.UserId)
            .Count(out var total)
            .Page(query.Page,query.PageSize);
        
        var data = await dbQuery.ToListAsync();
        await mqProducer.Produce(MQActions.MessageQueue, config.ClientProvideName,
            MQActions.MessageCheckUserActionMessage, messageModel);
        await webSocketService.CheckUserActionMessage(query.UserId, query.NotificationDetailType);
        return data.ToPagedResult(query.Page, query.PageSize, total);
    }

    public async Task CreateUserActionMessage(MQMessageModel<UserActionMessage> messageModel, UserActionMessageDTO dto,string? sourceId=null)
    {
        var user = await userRepository.NoTracking.FirstOrDefaultAsync(u => u.Id == dto.SenderId);
        if (user == null)
            throw new ServiceException("User not found");
        if (user.Status != UserStatus.Normal.IntValue())
            throw new ServiceException("User is not normal");
        var message = await userActionMessageRepository.NoTracking.FirstOrDefaultAsync(m => 
            m.ReceiverId == dto.ReceiverId && 
            m.SenderId == dto.SenderId && 
            m.NotificationDetailType == dto.NotificationDetailType.IntValue());
        var exists = message != null;
        if(!exists)
        {
            message = new UserActionMessage
            {
                ReceiverId = dto.ReceiverId,
                SenderId = dto.SenderId,
                NotificationDetailType = dto.NotificationDetailType.IntValue(),
                SenderName = user.Nickname,
                SenderAvatar = user.Avatar,
                Content = dto.Content ?? string.Empty
            };
        if (string.IsNullOrWhiteSpace(dto.ActionDesc))
            message.SetActionDescByType();
        else message.SetActionDesc(dto.ActionDesc);
        }
        else
        {
            message!.Content = dto.Content ?? string.Empty;
            if (string.IsNullOrWhiteSpace(dto.ActionDesc))
                message.SetActionDescByType();
            else 
                message.SetActionDesc(dto.ActionDesc);
        }
        messageModel.Body = message;
        if (!exists)
        {
            var notificationDto = new NotificationDTO();
            notificationDto.Content = message.ActionDesc;
            notificationDto.SenderId = message.SenderId;
            notificationDto.ReceiverId = message.ReceiverId;
            notificationDto.Type = NotificationType.GetLikeOrDislike.IntValue();
            await mqProducer.Produce(MQActions.MessageQueue, config.ClientProvideName,
                MQActions.MessageCreateUserActionMessage, messageModel);
            var notificationModel = messageModel.ShallowCopy(new MQMessageModel<NotificationDTO>());
            notificationModel.ProduceTime = DateTime.Now;
            notificationModel.Body = notificationDto;
            notificationDto.SourceId = sourceId;
            await mqProducer.Produce(MQActions.NotificationQueue, config.ClientProvideName,
                MQActions.NotificationMakeAction, notificationModel);
        }
    }
}