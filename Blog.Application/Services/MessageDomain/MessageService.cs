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
using Blog.Shared;
using Blog.Shared.Enums;
using Blog.Shared.Exceptions;
using Blog.Shared.Functional;
using Microsoft.EntityFrameworkCore;

namespace Blog.Application.Services.MessageDomain;

[ServiceInjection]
public class MessageService(IRepository<UserActionMessage,long> userActionMessageRepository,
    IRepository<User,int> userRepository,
    IRepository<CommentMessage,long> commentMessageRepository,
    IRepository<ArticleComment,long> articleCommentRepository,
    IRepository<Article,string> articleRepository,
    IRepository<HeadMessage,string> headMessageRepository,
    IRepository<ChatMessage,long> chatMessageRepository,
    RabbitMQConfig config,
    IMQProducer mqProducer,
    INotificationService notificationService) 
    : IMessageService
{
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
    
    public async Task CreateUserActionMessage(MQMessageModel<UserActionMessage> messageModel, UserActionMessageDTO dto)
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
            message.SourceId = dto.SourceId;
           
            message.SetActionDesc(dto.ActionDesc ?? string.Empty);
        }
        else
        {
            message!.Content = dto.Content ?? string.Empty;
            message.SourceId = dto.SourceId;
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
            notificationDto.SourceId = dto.SourceId;
            await mqProducer.Produce(MQActions.MessageQueue, config.ClientProvideName,
                MQActions.MessageCreateUserActionMessage, messageModel);
            var notificationModel = messageModel.ShallowCopy(new MQMessageModel<NotificationDTO>());
            notificationModel.ProduceTime = DateTime.Now;
            notificationModel.Body = notificationDto;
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
            .Join(userRepository.NoTracking.Where(u=>u.Status == UserStatus.Normal.IntValue()),e=>e.CommentMessage.SenderId,u=>u.Id,(e,u)=>new
            {
                e.CommentMessage, e.Article, Sender = u
            })
            .Select(e=>new 
            {
                ArticleId = e.Article.Id,
                ArticleTitle = e.Article.Title,
                e.CommentMessage,
                SenderName = e.Sender.Nickname,
                SenderAvatar = e.Sender.Avatar
            })
            .Count(out var total)
            .OrderByDescending(e=>e.CommentMessage.CreateTime)
            .Page(query.Page, query.PageSize)
            .ToListAsync();
        
        return commentMessages
            .Select(e =>
            {
                var commentMessageVO = e.CommentMessage.ShallowCopy(new CommentMessageVO());
                commentMessageVO.CreateTime = e.CommentMessage.CreateTime;
                commentMessageVO.ArticleId = e.ArticleId;
                commentMessageVO.ArticleTitle = e.ArticleTitle;
                commentMessageVO.SenderName = e.SenderName;
                commentMessageVO.SenderAvatar = e.SenderAvatar;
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

    public async Task<string> GetCommentSourceId(long messageId)
    {
        var message = await userActionMessageRepository.NoTracking.FirstOrDefaultAsync(m => m.Id == messageId);
        if(message == null || string.IsNullOrEmpty(message.SourceId))
            throw new ServiceException("消息源丢失!"); 
        var commentId = int.Parse(message.SourceId);
       var sourceId = await articleCommentRepository.NoTracking
           .Where(a => a.Id == commentId)
           .Select(a => a.ArticleId)
           .SingleAsync();
       return sourceId;
    }

    public async Task<BasePageQueryResult<HeadMessageVO>> GetHeadMessages(HeadMessageQuery query)
    {
        var headMessages = await headMessageRepository.NoTracking
            .Where(hm => hm.ReceiverId == query.UserId)
            .Join(userRepository.NoTracking.Where(u => u.Status == UserStatus.Normal.IntValue()),
                hm => hm.SenderId, u => u.Id, (hm, u) => new
                {
                    HeadMessage = hm,
                    SenderName = u.Nickname,
                    SenderAvatar = u.Avatar
                })
            .WhereIf(!string.IsNullOrEmpty(query.Search), e => e.HeadMessage.Content.Contains(query.Search)
            ||e.SenderName.Contains(query.Search))
            .Count(out var total)
            .OrderByDescending(e => e.HeadMessage.LastUpdateTime)
            .Page(query.Page, query.PageSize)
            .ToListAsync();

        return headMessages
            .Select(e =>
            {
                var headMessageVO = e.HeadMessage.ShallowCopy(new HeadMessageVO());
                headMessageVO.CreateTime = e.HeadMessage.CreateTime;
                headMessageVO.SenderName = e.SenderName;
                headMessageVO.SenderAvatar = e.SenderAvatar;
                return headMessageVO;
            })
            .ToPagedResult(query.Page, query.PageSize, total);
    }

    public async Task<BasePageQueryResult<UserActionMessageVO>> GetUserActionMessages(UserActionMessageQuery query)
    {
        var data = await userActionMessageRepository.NoTracking
            .Where(m => m.ReceiverId == query.UserId)
            .Where(BuildNotificationTypeExpression((NotificationType)query.NotificationType))
            .Join(userRepository.NoTracking.Where(e=>e.Status == UserStatus.Normal.IntValue()), m => m.SenderId, u => u.Id, (m, u) => new
            {
                Message = m,
                SenderName = u.Nickname,
                SenderAvatar = u.Avatar
            })
            .OrderByDescending(e => e.Message.CreateTime)
            .Count(out var total)
            .Page(query.Page,query.PageSize)
            .ToListAsync();
        
        return data
            .Select(e =>
            {
                var messageVO = e.Message.ShallowCopy(new UserActionMessageVO());
                messageVO.CreateTime = e.Message.CreateTime;
                messageVO.SenderName = e.SenderName;
                messageVO.SenderAvatar = e.SenderAvatar;
                return messageVO;
            })
            .ToPagedResult(query.Page, query.PageSize, total);
    }

    public async Task<BasePageQueryResult<ChatMessageVO>> GetChatMessages(ChatMessageQuery query)
    {
        var chatMessages = await chatMessageRepository.NoTracking
            .Join(userRepository.NoTracking.Where(u => u.Status == UserStatus.Normal.IntValue()),
                cm => cm.SenderId, u => u.Id, (cm, u) => new
                {
                    Message = cm,
                    SenderName = u.Nickname,
                    SenderAvatar = u.Avatar
                })
            .WhereIf(!string.IsNullOrEmpty(query.Search), e => e.Message.Content.Contains(query.Search) 
                                                               || e.SenderName.Contains(query.Search))
            .Where(e => e.Message.HeadMessageId == query.HeadMessageId)
            .Count(out var total)
            .OrderByDescending(e => e.Message.CreateTime)
            .Page(query.Page, query.PageSize)
            .ToListAsync();

        return chatMessages
            .Select(e =>
            {
                var chatMessageVO = e.Message.ShallowCopy(new ChatMessageVO());
                chatMessageVO.CreateTime = e.Message.CreateTime;
                chatMessageVO.SenderName = e.SenderName;
                chatMessageVO.SenderAvatar = e.SenderAvatar;
                return chatMessageVO;
            })
            .ToPagedResult(query.Page, query.PageSize, total);
    }

    public async Task SendMessage(ChatMessageDTO dto,MQMessageModel<UserActionMessage> messageModel)
    {
        var headMessage = await headMessageRepository.NoTracking.FirstOrDefaultAsync(hm =>
            hm.SenderId == dto.UserId && hm.ReceiverId == dto.ReceiverId);
        var isNewHeadMessage = false;
        if (headMessage == null)
        {
            headMessage = new HeadMessage
            {
                SenderId = dto.UserId,
                ReceiverId = dto.ReceiverId,
                Content = dto.Content,
                LastUpdateTime = DateTime.Now
            };
            await headMessageRepository.AddAsync(headMessage);
        }
        else
        {
            headMessage.Content = dto.Content;
            headMessage.LastUpdateTime = DateTime.Now;
            headMessageRepository.Update(headMessage);
        }

        var chatMessage = new ChatMessage
        {
            SenderId = dto.UserId,
            ReceiverId = dto.ReceiverId,
            Content = dto.Content,
            Type = dto.MessageType.IntValue(),
            IsSelf = true,
            HeadMessageId = headMessage.Id
        };
        await chatMessageRepository.AddAsync(chatMessage);
        
        await CreateUserActionMessage(messageModel, new UserActionMessageDTO
        {
            NotificationDetailType = NotificationTypeDetail.Messaging,
            NotificationType = NotificationType.MessageTrans,
            SenderId = dto.UserId,
            ReceiverId = dto.ReceiverId,
            Content = dto.Content,
            SourceId = headMessage.Id,
            ActionDesc = "发送了消息"
        });
        var chatMessageModel = messageModel.ShallowCopy(new MQMessageModel<ChatMessageMQModel>());
        chatMessageModel.Body = new ChatMessageMQModel
        {
            HeadMessage = headMessage,
            ChatMessage = chatMessage
        };
        await mqProducer.Produce(MQActions.MessageQueue, config.ClientProvideName,
            MQActions.SendChatMessage, chatMessageModel);
    }
}