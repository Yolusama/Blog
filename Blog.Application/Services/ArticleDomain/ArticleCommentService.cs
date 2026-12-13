using System.Net;
using Blog.Application.Attributes;
using Blog.Application.Services.Interfaces.ArticleDomain;
using Blog.Application.Services.Interfaces.CommonDomain;
using Blog.Application.Services.Interfaces.MessageDomain;
using Blog.Domain.ArticleDomain.DTO;
using Blog.Domain.ArticleDomain.Entity;
using Blog.Domain.MessageDomain.DTO;
using Blog.Domain.MessageDomain.Entity;
using Blog.Domain.UserDomain.Entity;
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
    IRepository<User,int> userRepository,
    IRepository<Article,string> articleRepository,
    IMessageService messageService,
    ILogger<ArticleCommentService> logger,
    IWebSocketService webSocketService) : IArticleCommentService
{
    public async Task<long> WriteComment(ArticleCommentDTO commentDto)
    {
        var comment = commentDto.ShallowCopy(new ArticleComment(commentDto.ArticleId));
        if(commentDto.RootId != Constants.EOF)
            comment.SetRootId(commentDto.RootId);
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
        await webSocketService.SendMessage(article.AuthorId,message,MessageTransferType.Comment);
        await webSocketService.NotifyNewNotification(article.AuthorId);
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
}