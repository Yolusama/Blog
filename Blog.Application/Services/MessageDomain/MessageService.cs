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
    IRepository<CommentMessage,long> commentMessageRepository,
    RabbitMQConfig config,
    IMQProducer mqProducer,
    INotificationService notificationService) 
    : IMessageService
{
    public async Task<BasePageQueryResult<UserActionMessage>> GetUserActionMessages(UserActionMessageQuery query,MQMessageModel<CheckUserActionMessageDTO> messageModel)
    {
        var dbQuery = userActionMessageRepository.NoTracking
            .Where(m => m.NotificationDetailType == query.NotificationDetailType && 
                        m.ReceiverId == query.UserId)
            .Count(out var total)
            .Page(query.Page,query.PageSize);
        
        var data = await dbQuery.ToListAsync();
        await mqProducer.Produce(MQActions.MessageQueue, config.ClientProvideName,
            MQActions.MessageCheckUserActionMessage, messageModel);
        return data.ToPagedResult(query.Page, query.PageSize, total);
    }

    public async Task CreateUserActionMessage(MQMessageModel<UserActionMessage> messageModel, UserActionMessageDTO dto,string? sourceId=null)
    {
        var message = await userActionMessageRepository.NoTracking.FirstOrDefaultAsync(m => 
            m.ReceiverId == dto.ReceiverId && 
            m.SenderId == dto.SenderId && 
            m.NotificationDetailType == dto.NotificationDetailType.IntValue());
        var exists = message != null;
        if(!exists || dto.NotificationType == NotificationType.Comment)
        {
            message = dto.ShallowCopy<UserActionMessageDTO,UserActionMessage>();
            message.Content = dto.Content ?? string.Empty;
            message.NotificationDetailType = dto.NotificationDetailType.IntValue();
           
            message.SetActionDesc(dto.ActionDesc ?? string.Empty);
        }
        else
        {
            message!.Content = dto.Content ?? string.Empty;
            message.SetActionDesc(dto.ActionDesc ?? string.Empty);
        }
        messageModel.Body = message;
        if (!exists || dto.NotificationType == NotificationType.Comment)
        {
            var notificationDto = new NotificationDTO();
            notificationDto.Content = message.ActionDesc;
            notificationDto.SenderId = message.SenderId;
            notificationDto.ReceiverId = message.ReceiverId;
            notificationDto.Type = dto.NotificationType.IntValue();
            await mqProducer.Produce(MQActions.MessageQueue, config.ClientProvideName,
                MQActions.MessageCreateUserActionMessage, messageModel);
            var notificationModel = messageModel.ShallowCopy(new MQMessageModel<NotificationDTO>());
            notificationModel.ProduceTime = DateTime.Now;
            notificationModel.Body = notificationDto;
            notificationDto.SourceId = sourceId;
            await notificationService.MakeNotification(notificationModel);
        }
    }

    public async Task<BasePageQueryResult<CommentMessage>> GetCommentMessages(UserActionMessageQuery query, MQMessageModel<CheckUserActionMessageDTO> messageModel)
    {
        var commentMessages = await commentMessageRepository.NoTracking.Where(cm => cm.ReceiverId == query.UserId)
            .Count(out var total)
            .OrderByDescending(cm => cm.CreateTime)
            .Page(query.Page, query.PageSize)
            .ToListAsync();
        
        await mqProducer.Produce(MQActions.MessageQueue, config.ClientProvideName,
            MQActions.MessageCheckUserActionMessage, messageModel);
        return commentMessages.ToPagedResult(query.Page, query.PageSize, total);
    }

    public async Task MakeAllMessageRead(int userId)
    {
        await userActionMessageRepository.DbSet.Where(m => m.ReceiverId == userId)
            .ExecuteUpdateAsync(setter=>setter.SetProperty(um=>um.IsRead,true));
        await commentMessageRepository.DbSet.Where(m => m.ReceiverId == userId)
            .ExecuteUpdateAsync(setter=>setter.SetProperty(um=>um.IsRead,true));
    }
}