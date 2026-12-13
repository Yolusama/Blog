using Blog.Application.Attributes;
using Blog.Domain.ArticleDomain.DTO;
using Blog.Domain.ArticleDomain.Entity;
using Blog.Domain.ArticleDomain.ValueObjects;
using Blog.Domain.MessageDomain.Entity;
using Blog.Shared;
using Blog.Shared.Enums;

namespace Blog.Application.Services.Interfaces.ArticleDomain;

[ServiceInjection]
public interface IArticleService
{
    public Task<ArticleSaveVO> SaveArticle(ArticleSaveModel article);
    public Task<BasePageQueryResult<UserArticleVO>> GetUserArticles(UserArticleQuery query);
    public Task<BasePageQueryResult<ArticleSearchVO>> SearchArticles(ArticleQuery query);
    public Task<BasePageQueryResult<RecentArticleVO>> GetRecentArticles(BasePageQuery query,int userId);
    public Task<ArticleSaveModel> GetArticleContent(string articleId);
    public Task<ArticleDetailVO> GetArticleDetail(string articleId,int userId);
    public Task<ArticleRankingVO> GetArticleRanking();
    public Task RecoverArticle(string articleId);
    public Task RemoveArticle(string articleId,bool trueDelete = false);
    public Task ViewArticle(string articleId,int userId);
    public Task LikeOrDislikeArticle(string articleId,int userId,LikeOrDislikeEnum type,bool toCancel,MQMessageModel<UserActionMessage> model);
    public Task<string> PublishArticle(string articleId,MQMessageModel model);
    public Task CollectArticle(string articleId,int userId,bool toCollect,MQMessageModel<UserActionMessage> model);
}