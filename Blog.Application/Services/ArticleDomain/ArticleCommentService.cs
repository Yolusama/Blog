using System.Net;
using Blog.Application.Attributes;
using Blog.Application.Services.Interfaces.ArticleDomain;
using Blog.Application.Services.Interfaces.CommonDomain;
using Blog.Application.Services.Interfaces.MessageDomain;
using Blog.Application.Services.UserDomain.Configuration;
using Blog.Domain.ArticleDomain.DTO;
using Blog.Domain.ArticleDomain.Entity;
using Blog.Domain.ArticleDomain.ValueObjects;
using Blog.Domain.MessageDomain.DTO;
using Blog.Domain.MessageDomain.Entity;
using Blog.Domain.UserDomain.Entity;
using Blog.Infrastructure.Expansions;
using Blog.Infrastructure.Interfaces;
using Blog.Shared;
using Blog.Shared.Enums;
using Blog.Shared.Exceptions;
using Blog.Shared.Functional;
using Microsoft.EntityFrameworkCore;

namespace Blog.Application.Services.ArticleDomain;

[ServiceInjection]
public class ArticleCommentService(IRepository<ArticleComment,long> articleCommentRepository,
    IRepository<ArticleCommentOptions,long> articleCommentOptionsRepository,
    IRepository<CommentMessage,long> commentMessageRepository,
    IRepository<User,int> userRepository,
    IRepository<Article,string> articleRepository,
    IMessageService messageService,
    IMQProducer mqProducer,
    RabbitMQConfig mqConfig,
    ILogger<ArticleCommentService> logger,
    IWebSocketService webSocketService) : IArticleCommentService
{
    public async Task<long> WriteComment(ArticleCommentDTO commentDto,MQMessageModel<UserActionMessage> messageModel)
    {
        var comment = commentDto.ShallowCopy(new ArticleComment(commentDto.ArticleId));
        if(commentDto.RootId != ArticleComment.ArticleCommentRootId)
            comment.SetRootId(commentDto.RootId);
        comment.PostTime = DateTime.Now;
        await articleCommentRepository.InsertIdentityAsync(comment);
        var article = await articleRepository.NoTracking.FirstOrDefaultAsync(a => a.Id == commentDto.ArticleId);
        if(article == null)
            throw new ServiceException("文章内容不存在", HttpStatusCode.NotFound.IntValue());
        var user =await userRepository.NoTracking.FirstOrDefaultAsync(u => u.Id == comment.UserId);
        if(user == null)
            throw new ServiceException("用户不存在", HttpStatusCode.NotFound.IntValue());
        var message = new CommentMessage();
        message.IsRead = false;
        message.CommentId = comment.Id;
        message.SenderId = comment.UserId;
        message.SenderName = user.Nickname;
        message.SenderAvatar = user.Avatar;
        message.ReceiverId = article.AuthorId;
        message.Content = comment.Content;
        message.ReferenceContent = commentDto.CommentContent;
        var commentMessageModel = messageModel.ShallowCopy(new MQMessageModel<CommentMessage>(), (src, dest) =>
        {
            dest.Body = message;
            dest.ProduceTime = DateTime.Now;
        });
        await mqProducer.Produce(MQActions.MessageQueue, mqConfig.ClientProvideName,
            MQActions.MessageCreateCommentMessage, commentMessageModel);
        var typeDetail = comment.CommentToId.HasValue ? NotificationTypeDetail.CommentResponse : NotificationTypeDetail.ArticleComment;
        var actionDesc = typeDetail switch
        {
            NotificationTypeDetail.CommentResponse => $"{user.Nickname}回复了你的评论",
            NotificationTypeDetail.ArticleComment => $"{user.Nickname}评论你的文章：{article.Title}",
            _ => string.Empty
        };
        await messageService.CreateUserActionMessage(messageModel,new UserActionMessageDTO
        {
            NotificationDetailType =  typeDetail,
            SenderId = comment.UserId,
            ReceiverId = article.AuthorId,
            Content = comment.Content,
            ActionDesc = actionDesc
        },comment.ArticleId);
        await commentMessageRepository.AddAsync(message);
        return comment.Id;
    }

    public async Task LikeOrDislikeComment(long commentId, LikeOrDislikeEnum type,MQMessageModel<UserActionMessage> model)
    {
        var comment = await articleCommentRepository.NoTracking.FirstOrDefaultAsync(a => a.Id == commentId);
        if (comment == null)
            throw new ServiceException("评论不存在", HttpStatusCode.NotFound.IntValue());
        var commentOptions = await articleCommentOptionsRepository
            .All
            .FirstOrDefaultAsync(c => 
                c.CommentId == commentId && c.UserId == comment.UserId);
        var isNewItem = false;
        if (commentOptions == null)
        {
            commentOptions = new ArticleCommentOptions(commentId, comment.UserId);
            isNewItem = true;
        }
        if (type == LikeOrDislikeEnum.Like)
        {
            commentOptions.Liked = true;
            commentOptions.Disliked = false;
            comment.Like();
        }

        if (type == LikeOrDislikeEnum.Dislike)
        {
            commentOptions.Liked = false;
            commentOptions.Disliked = true;
            comment.Dislike();
        }
        commentOptions.UpdateTime = DateTime.Now;
        
        articleCommentRepository.DbSet.Attach(comment);
        if(!isNewItem)
            articleCommentOptionsRepository.Update(commentOptions);
        else 
            await articleCommentOptionsRepository.AddAsync(commentOptions);
        var articleAuthorId = await articleRepository.NoTracking
            .Where(a=>a.Id == comment.ArticleId)
            .Select(a=>a.AuthorId)
            .FirstOrDefaultAsync();
        if(articleAuthorId == 0)
            throw new ServiceException("文章不存在", HttpStatusCode.NotFound.IntValue());
        await messageService.CreateUserActionMessage(model,new UserActionMessageDTO
        {
            NotificationDetailType = type == LikeOrDislikeEnum.Like ? NotificationTypeDetail.CommentLike 
                : NotificationTypeDetail.CommentDislike,
            SenderId = comment.UserId,
            ReceiverId = articleAuthorId,
            Content = comment.Content
        });
    }

    public async Task<BasePageQueryResult<ArticleCommentBaseVO>> GetArticleComments(ArticleCommentQuery query)
    {
        var articleCommentOptionsQuery = articleCommentOptionsRepository.NoTracking.Join(userRepository.NoTracking
            .Where(u => u.Status == UserStatus.Normal.IntValue() && u.Id == query.UserId),
            ac => ac.UserId, u => u.Id, (ac, u) => ac);
        var subCommentQuery = articleCommentRepository.NoTracking
            .Where(c => c.RootId == ArticleComment.ArticleCommentRootId)
            .GroupBy(c => c.RootId)
            .Select(g => new
            {
                CommentId = g.Key,
                CommentResponseCount = g.Count()
            });
        var commentToUserQuery = articleCommentRepository.NoTracking
            .GroupJoin(articleCommentRepository.NoTracking, ct => ct.CommentToId,
                c => c.Id, (c, cts) => new
                {
                    Comment = c, ToComments = cts
                })
            .SelectMany(e => e.ToComments.DefaultIfEmpty(), (e, ct) => ct)
            .Join(userRepository.NoTracking.Where(u => u.Status == UserStatus.Normal.IntValue()),
                ct => ct.UserId, u => u.Id, (ct, u) => new
                {
                    CommentId = ct.Id,
                    CommentToUserId = u.Id,
                    CommentUserName = u.Nickname
                });
        var dbQuery = articleCommentRepository.NoTracking.Where(c => c.ArticleId == query.ArticleId)
            .Join(userRepository.NoTracking.Where(u => u.Status == UserStatus.Normal.IntValue()), c => c.UserId,
                u => u.Id, (c, u) => new { Comment = c, User = u })
            .GroupJoin(articleCommentOptionsQuery, e => e.Comment.Id, ac => ac.CommentId, (e, ac) => new
            {
                e.Comment, e.User, ArticleCommentOptionses = ac
            })
            .SelectMany(e => e.ArticleCommentOptionses.DefaultIfEmpty(), (e, ac) => new
            {
                e.Comment, e.User, AricleCommentOptions = ac
            })
            .GroupJoin(subCommentQuery, e => e.Comment.Id, sc => sc.CommentId, (e, sc) => new
            {
                e.Comment, e.User, e.AricleCommentOptions, SubComments = sc
            })
            .SelectMany(e => e.SubComments.DefaultIfEmpty(), (e, sc) => new
            {
                e.Comment, e.User, e.AricleCommentOptions, SubCommentOptions = sc
            })
            .GroupJoin(commentToUserQuery,e=>e.Comment.CommentToId,ct=>ct.CommentId, (e, cts) =>new
            {
                e.Comment,e.User,e.AricleCommentOptions,e.SubCommentOptions,ToComments = cts
            })
            .SelectMany(e=>e.ToComments.DefaultIfEmpty(), (e, ct) =>new
            {
                e.Comment,e.User,e.AricleCommentOptions,e.SubCommentOptions,CommentTo = ct
            })
            .Select(e => new ArticleCommentBaseVO
            {
                 ArticleId = e.Comment.ArticleId,
                 CommentRootId = e.Comment.RootId,
                 CommentId = e.Comment.Id,
                 CommentToId = e.Comment.CommentToId,
                 CommentContent = e.Comment.Content,
                 CommentTime = e.Comment.PostTime,
                 CommentUserId = e.User.Id,
                 CommentUserName = e.User.Nickname,
                 CommentUserAvatar = e.User.Avatar,
                 CommentToUserId =(int?) e.CommentTo.CommentToUserId ?? 0,
                 CommentToUserName = e.CommentTo.CommentUserName,
                 LikeCount = e.Comment.LikeCount,
                 DislikeCount = e.Comment.DislikeCount,
                 Liked = (bool?)e.AricleCommentOptions.Liked ?? false,
                 Disliked = (bool?)e.AricleCommentOptions.Disliked ?? false,
                 CommentResponseCount =(int?) e.SubCommentOptions.CommentResponseCount ?? 0
            });

        List<ArticleCommentBaseVO> res = [];
        long total;
        if (query.RootCommentId == null)
        {
            var data = await dbQuery
                .Count(out total)
                .OrderByDescending(a => a.LikeCount)
                .ThenByDescending(a => a.CommentTime)
                .Page(query.Page, query.PageSize)
                .Where(c => c.CommentRootId == ArticleComment.ArticleCommentRootId)
                .ToListAsync();
            var commentRootIds = data.Select(e => e.CommentId).ToList();
            var subComments = await dbQuery
                .Where(sc => commentRootIds.Contains(sc.CommentRootId))
                .ToListAsync();
            data.ForEach(e =>
            {
                var comment = e.ShallowCopy<ArticleCommentBaseVO,ArticleCommentVO>();
                comment.SubComments = subComments
                    .Where(s => s.CommentRootId == e.CommentId)
                    .OrderByDescending(s=>s.LikeCount)
                    .ThenByDescending(s=>s.CommentTime)
                    .Take(3)
                    .ToList();
                res.Add(comment);
            });
        }
        else
        {
            var data =await dbQuery
                .Count(out total)
                .Page(query.Page,query.PageSize)
                .Where(c => c.CommentRootId == query.RootCommentId.Value)
                .ToListAsync();
            res.AddRange(data);
        }
        
        return res.ToPagedResult(query.Page, query.PageSize, total);
    }
    
    
}