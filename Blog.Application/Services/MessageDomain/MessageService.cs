using System.Linq.Expressions;
using Blog.Application.Attributes;
using Blog.Application.Services.Interfaces.CommonDomain;
using Blog.Application.Services.Interfaces.MessageDomain;
using Blog.Application.Services.UserDomain.Configuration;
using Blog.Domain.ArticleDomain.Entity;
using Blog.Domain.CommonDomain.DTO;
using Blog.Domain.MessageDomain.DTO;
using Blog.Domain.MessageDomain.Entity;
using Blog.Domain.MessageDomain.ValueObjects;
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
    IRepository<ArticleComment,long> articleCommentRepository,
    IRepository<Article,string> articleRepository,
    RabbitMQConfig config,
    IMQProducer mqProducer,
    INotificationService notificationService) 
    : IMessageService
{
    public async Task<BasePageQueryResult<UserActionMessage>> GetUserActionMessages(UserActionMessageQuery query)
    {
        var dbQuery = userActionMessageRepository.NoTracking
            .Where(m => m.ReceiverId == query.UserId)
            .Where(BuildNotificationTypeExpression((NotificationType)query.NotificationType))
            .OrderByDescending(m => m.CreateTime)
            .Count(out var total)
            .Page(query.Page,query.PageSize);
        
        var data = await dbQuery.ToListAsync();
        return data.ToPagedResult(query.Page, query.PageSize, total);
    }

    /// <summary>
    /// 按通知大类枚举推导出对应详细类型集合的过滤表达式，
    /// 同时可用于查询（Where）与批量更新（ExecuteUpdate）
    /// </summary>
    private static Expression<Func<UserActionMessage, bool>> BuildNotificationTypeExpression(NotificationType type)
    {
        var like = NotificationTypeDetail.Like.IntValue();
        var dislike = NotificationTypeDetail.Dislike.IntValue();
        var commentLike = NotificationTypeDetail.CommentLike.IntValue();
        var commentDislike = NotificationTypeDetail.CommentDislike.IntValue();
        var collect = NotificationTypeDetail.Collect.IntValue();
        var unCollect = NotificationTypeDetail.UnCollect.IntValue();
        var system = NotificationTypeDetail.System.IntValue();
        var follow = NotificationTypeDetail.Follow.IntValue();
        var unFollow = NotificationTypeDetail.UnFollow.IntValue();
        var unfollow = NotificationTypeDetail.Unfollow.IntValue();
        var at = NotificationTypeDetail.At.IntValue();

        // Comment 与 MessageTrans 有各自独立的消息表，此表无对应记录
        return type switch
        {
            NotificationType.GetLikeOrDislike => m =>
                m.NotificationDetailType == like ||
                m.NotificationDetailType == dislike ||
                m.NotificationDetailType == commentLike ||
                m.NotificationDetailType == commentDislike,
            NotificationType.ArticleCollected => m =>
                m.NotificationDetailType == collect ||
                m.NotificationDetailType == unCollect,
            NotificationType.System => m => m.NotificationDetailType == system,
            NotificationType.GetFollowedOrNot => m =>
                m.NotificationDetailType == follow ||
                m.NotificationDetailType == unFollow ||
                m.NotificationDetailType == unfollow,
            NotificationType.At => m => m.NotificationDetailType == at,
            _ => m => false
        };
    }
    
    public async Task CreateUserActionMessage(MQMessageModel<UserActionMessage> messageModel, UserActionMessageDTO dto,string? sourceId=null)
    {
        var message = await userActionMessageRepository.NoTracking.FirstOrDefaultAsync(m => 
            m.ReceiverId == dto.ReceiverId && 
            m.SenderId == dto.SenderId);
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

    public async Task<BasePageQueryResult<CommentMessageVO>> GetCommentMessages(UserActionMessageQuery query)
    {
        var commentMessages = await commentMessageRepository.NoTracking.Where(cm => cm.ReceiverId == query.UserId)
            .Join(articleCommentRepository.NoTracking,cm=>cm.CommentId,c=>c.Id,(cm,c)=>new
            {
                CommentMessage = cm,Comment = c
            })
            .Join(articleRepository.NoTracking,e=>e.Comment.ArticleId,a=>a.Id,(e,a)=>new
            {
                e.CommentMessage,e.Comment,Article = a
            })
            .Select(e=>new 
            {
                ArticleId = e.Article.Id,
                ArticleTitle = e.Article.Title,
                e.CommentMessage
            })
            .Count(out var total)
            .OrderByDescending(e=>e.CommentMessage.CreateTime)
            .Page(query.Page, query.PageSize)
            .ToListAsync();
        
        return commentMessages
            .Select(e =>
            {
                var commentMessageVO = e.CommentMessage.ShallowCopy(new CommentMessageVO());
                commentMessageVO.ArticleId = e.ArticleId;
                commentMessageVO.ArticleTitle = e.ArticleTitle;
                return commentMessageVO;
            })
            .ToPagedResult(query.Page, query.PageSize, total);
    }

    public async Task MakeAllMessageRead(int userId,NotificationType? type)
    {
       await userActionMessageRepository.DbSet
            .Where(m => m.ReceiverId == userId)
            .WhereIf(type.HasValue,BuildNotificationTypeExpression(type.Value))
            .ExecuteUpdateAsync(setter=>setter.SetProperty(um=>um.IsRead,true));
        if(type == NotificationType.Comment)
        {
            await commentMessageRepository.DbSet.Where(m => m.ReceiverId == userId)
                .ExecuteUpdateAsync(setter => setter.SetProperty(um => um.IsRead, true));
        }
    }

    public async Task MakeMessageRead(long messageId, NotificationType type)
    {
        if (type == NotificationType.Comment)
        {
            var query = commentMessageRepository.NoTracking.Join(userActionMessageRepository.NoTracking, cm => cm.Id,
                    um => um.UniqueTypeMessageId, (cm, um) => new { CommentMessage = cm, UserActionMessage = um })
                .Where(m => m.CommentMessage.Id == messageId);
            var item = await query.FirstOrDefaultAsync();
            if (item == null)
                throw new ServiceException("消息源丢失!");
            item.CommentMessage.IsRead = true;
            item.UserActionMessage.IsRead = true;
            commentMessageRepository.Update(item.CommentMessage);
            userActionMessageRepository.Update(item.UserActionMessage);
        }
        else
        {
            var message = await userActionMessageRepository.All.FirstOrDefaultAsync(m => m.Id == messageId);
            if (message == null)
                throw new ServiceException("消息源丢失!");
            message.IsRead = true;
        }
    }
    
}