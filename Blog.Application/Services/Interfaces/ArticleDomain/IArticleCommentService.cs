using Blog.Application.Attributes;
using Blog.Domain.ArticleDomain.DTO;
using Blog.Domain.ArticleDomain.ValueObjects;
using Blog.Domain.MessageDomain.Entity;
using Blog.Shared;
using Blog.Shared.Enums;

namespace Blog.Application.Services.Interfaces.ArticleDomain;

[ServiceInjection]
public interface IArticleCommentService
{
    public Task<long> WriteComment(ArticleCommentDTO commentDto,MQMessageModel<UserActionMessage> messageModel);
    public Task LikeOrDislikeComment(long commentId,LikeOrDislikeEnum type,MQMessageModel<UserActionMessage> model);
    public Task<BasePageQueryResult<ArticleCommentVO>> GetArticleComments(ArticleCommentQuery query);
    public Task RemoveComment(long commentId);
    public Task<long> GetRootCommentId(long commentId);
}