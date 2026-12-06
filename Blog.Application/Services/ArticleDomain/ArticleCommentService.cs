using System.Net;
using Blog.Application.Attributes;
using Blog.Application.Services.Interfaces.ArticleDomain;
using Blog.Domain.ArticleDomain.DTO;
using Blog.Domain.ArticleDomain.Entity;
using Blog.Domain.MessageDomain.Entity;
using Blog.Domain.UserDomain.Entity;
using Blog.Infrastructure.Interfaces;
using Blog.Infrastructure.WebSocket;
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
    ILogger<ArticleCommentService> logger,
    ProjectHub hub) : IArticleCommentService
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
        await hub.SendMessage(article.AuthorId,message,MessageTransferType.Comment);
        return comment.Id;
    }

    public async Task LikeOrDislikeComment(long commentId, LikeOrDislikeEnum type)
    {
        var comment = await articleCommentRepository.NoTracking.Join(
                userRepository.NoTracking.Where(u => u.Status == (int)UserStatus.Normal),
                c => c.UserId, u => u.Id, (c, u) => new { Comment = c, User = u })
            .Where(x => x.Comment.Id == commentId)
            .Select(x => x.Comment)
            .FirstOrDefaultAsync();
        if (comment == null)
            throw new ServiceException("评论不存在", (int)HttpStatusCode.NotFound);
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
    }
}