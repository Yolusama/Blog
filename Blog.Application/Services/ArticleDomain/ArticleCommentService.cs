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
    ILogger<ArticleCommentService> logger
   ) : IArticleCommentService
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
        var commentTo = 
            await articleCommentRepository.NoTracking.FirstOrDefaultAsync(c => c.Id == commentDto.CommentToId);
        if (commentTo == null && commentDto.CommentToId.HasValue)
            throw new ServiceException("原评论已被删除");
        var receiveId = commentDto.CommentToId.HasValue ? commentTo!.UserId : article.AuthorId;
        var message = new CommentMessage();
        message.IsRead = false;
        message.CommentId = comment.Id;
        message.SenderId = comment.UserId;
        message.SenderName = user.Nickname;
        message.SenderAvatar = user.Avatar;
        message.ReceiverId = receiveId;
        message.Content = comment.Content;
        message.ReferenceContent = commentDto.ReferenceCommentContent;
        // 只有"作者给自己的文章写根评论"无需发送消息，其余场景（含各种回复）都需要通知
        var isAuthorRootComment = comment.UserId == article.AuthorId
            && comment.RootId == ArticleComment.ArticleCommentRootId;
        if (!isAuthorRootComment)
        {
            var commentMessageModel = messageModel.ShallowCopy(new MQMessageModel<CommentMessage>(), (src, dest) =>
            {
                dest.Body = message;
                dest.ProduceTime = DateTime.Now;
            });
            await mqProducer.Produce(MQActions.MessageQueue, mqConfig.ClientProvideName,
                MQActions.MessageCreateCommentMessage, commentMessageModel);
            var typeDetail = comment.CommentToId.HasValue
                ? NotificationTypeDetail.CommentResponse
                : NotificationTypeDetail.ArticleComment;
            var actionDesc = typeDetail switch
            {
                NotificationTypeDetail.CommentResponse => $"{user.Nickname}回复了你的评论",
                NotificationTypeDetail.ArticleComment => $"{user.Nickname}评论你的文章：{article.Title}",
                _ => string.Empty
            };
            await messageService.CreateUserActionMessage(messageModel, new UserActionMessageDTO
            {
                NotificationDetailType = typeDetail,
                NotificationType = NotificationType.Comment,
                SenderId = comment.UserId,
                ReceiverId = receiveId,
                SenderName = user.Nickname,
                SenderAvatar = user.Avatar,
                Content = comment.Content,
                ActionDesc = actionDesc,
                UniqueTypeMessageId = commentMessageModel.Body.Id
            }, comment.CommentToId?.ToString() ?? article.Id);
        }
        return comment.Id;
    }

    public async Task LikeOrDislikeComment(CommentLikeOrDislikeDTO dto,MQMessageModel<UserActionMessage> model)
    {
        var user = await userRepository.NoTracking.FirstOrDefaultAsync(u =>
            u.Status == UserStatus.Normal.IntValue() && u.Id == dto.UserId);
        if(user == null)
            throw new ServiceException("用户不存在！",HttpStatusCode.NotFound.IntValue());
        var comment = await articleCommentRepository.All.FirstOrDefaultAsync(a => a.Id == dto.CommentId);
        if (comment == null)
            throw new ServiceException("评论不存在", HttpStatusCode.NotFound.IntValue());
        var commentOptions = await articleCommentOptionsRepository
            .All
            .FirstOrDefaultAsync(c => 
                c.CommentId == dto.CommentId && c.UserId == dto.UserId);
        var isNewItem = false;
        if (commentOptions == null)
        {
            commentOptions = new ArticleCommentOptions(dto.CommentId, dto.UserId);
            isNewItem = true;
        }
        if (dto.Type == LikeOrDislikeEnum.Like)
        {
            if (!dto.ToCancel)
            {
                commentOptions.Liked = true;
                commentOptions.Disliked = false;
                comment.Like();
            }
            else
            {
                commentOptions.Liked = false;
                comment.CancelLike();
            }
        }

        if (dto.Type == LikeOrDislikeEnum.Dislike)
        {
            if (!dto.ToCancel)
            {
                commentOptions.Liked = false;
                commentOptions.Disliked = true;
                comment.Dislike();
            }
            else
            {
                commentOptions.Disliked = false;
                comment.CancelDislike();
            }
        }
        
        if(!isNewItem)
            commentOptions.UpdateTime = DateTime.Now;
        else 
            await articleCommentOptionsRepository.AddAsync(commentOptions);
        var articleAuthorId = await articleRepository.NoTracking
            .Where(a=>a.Id == comment.ArticleId)
            .Select(a=>a.AuthorId)
            .FirstOrDefaultAsync();
        if(articleAuthorId == 0)
            throw new ServiceException("文章不存在", HttpStatusCode.NotFound.IntValue());
        
        if(dto.UserId != comment.UserId)
        {
            var actionDesc = dto.Type == LikeOrDislikeEnum.Like
                ? $"{user.Nickname}点赞了你的评论:{comment.Content}"
                : $"{user.Nickname}不喜欢你的评论";
            await messageService.CreateUserActionMessage(model, new UserActionMessageDTO
            {
                NotificationDetailType = dto.Type == LikeOrDislikeEnum.Like
                    ? NotificationTypeDetail.CommentLike
                    : NotificationTypeDetail.CommentDislike,
                NotificationType = NotificationType.GetLikeOrDislike,
                SenderId = user.Id,
                SenderAvatar = user.Avatar,
                SenderName = user.Nickname,
                ReceiverId = comment.UserId,
                Content = comment.Content,
                ActionDesc = actionDesc
            }, comment.Id.ToString());
        }
    }

    public async Task<BasePageQueryResult<ArticleCommentVO>> GetArticleComments(ArticleCommentQuery query)
    {
        var articleCommentOptionsQuery = articleCommentOptionsRepository.NoTracking.Join(userRepository.NoTracking
            .Where(u => u.Status == UserStatus.Normal.IntValue() && u.Id == query.UserId),
            ac => ac.UserId, u => u.Id, (ac, u) => ac);
        var subCommentQuery = articleCommentRepository.NoTracking
            .Where(c => c.RootId != ArticleComment.ArticleCommentRootId)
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
            .Join(articleRepository.NoTracking,e=>e.Comment.ArticleId,a=>a.Id, (e, a) =>new
            {
                e.Comment,e.User,e.AricleCommentOptions,e.SubCommentOptions,CommentTo = e.CommentTo,Article = a
            })
            .Select(e => new ArticleCommentVO
            {
                 ArticleId = e.Comment.ArticleId,
                 CommentRootId = e.Comment.RootId,
                 CommentId = e.Comment.Id,
                 IsAuthor = e.Comment.UserId == e.Article.AuthorId,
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

        List<ArticleCommentVO> res = [];
        long total;
        if (query.RootCommentId == null)
        {
            var data = await dbQuery
                .Where(c => c.CommentRootId == ArticleComment.ArticleCommentRootId)
                .Count(out total)
                .OrderByDescending(a => a.LikeCount)
                .ThenByDescending(a => a.CommentTime)
                .Page(query.Page, query.PageSize)
                .ToListAsync();
            var commentRootIds = data.Select(e => e.CommentId).ToList();
            var subComments = await dbQuery
                .Where(sc => commentRootIds.Contains(sc.CommentRootId))
                .ToListAsync();
            var subCommentLookup = subComments
                .GroupBy(s => s.CommentRootId)
                .ToDictionary(g => g.Key, g => g
                    .OrderByDescending(s => s.LikeCount)
                    .ThenByDescending(s => s.CommentTime)
                    .Take(3)
                    .Cast<ArticleCommentBaseVO>()
                    .ToList());
            foreach (var comment in data)
                comment.SubComments = subCommentLookup.GetValueOrDefault(comment.CommentId) ?? [];
            res.AddRange(data);
        }
        else
        {
            var data = await dbQuery
                .Where(c => c.CommentRootId == query.RootCommentId.Value)
                .Count(out total)
                .Page(query.Page, query.PageSize)
                .ToListAsync();
            res.AddRange(data);
        }
        
        return res.ToPagedResult(query.Page, query.PageSize, total);
    }

    public async Task RemoveComment(long commentId)
    {
        var comment = await articleCommentRepository.All.FirstOrDefaultAsync(c=>c.Id == commentId);
        if(comment == null)
            throw new ServiceException("评论已不存在！",HttpStatusCode.NotFound.IntValue());
        if (comment.RootId == ArticleComment.ArticleCommentRootId)
        {
            var subComments = await articleCommentRepository.All.Where(c => c.RootId == comment.Id).ToListAsync();
            if(subComments.Count > 0)
                articleCommentRepository.DeleteRange(subComments.ToArray());
        }
        articleCommentRepository.Delete(comment);
    }

    public async Task<long> GetRootCommentId(long commentId)
    {
        var comment = await articleCommentRepository.NoTracking.SingleOrDefaultAsync(c => c.Id == commentId);
        if(comment == null)
            throw new ServiceException("评论已不存在！",HttpStatusCode.NotFound.IntValue());
        return comment.RootId == ArticleComment.ArticleCommentRootId ? comment.Id : comment.RootId;
    }
}