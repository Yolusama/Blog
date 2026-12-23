using Blog.Application.Attributes;
using Blog.Application.Services.Interfaces.ArticleDomain;
using Blog.Domain.ArticleDomain.DTO;
using Blog.Domain.ArticleDomain.ValueObjects;
using Blog.Domain.MessageDomain.Entity;
using Blog.Shared;
using Blog.Shared.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Blog.Controllers;

[ApplicationService]
public class ArticleController(IArticleService articleService,
    IArticleSourceService articleSourceService,
    IArticleCommentService articleCommentService) : ProjectControllerBase
{
    [HttpGet]
    [Authorize]
    public async Task<BasePageQueryResult<UserArticleVO>> GetUserArticles([FromQuery] UserArticleQuery query)
    {
        return await articleService.GetUserArticles(query);
    }
    
    [HttpGet]
    [Authorize]
    public async Task<BasePageQueryResult<RecentArticleVO>> GetRecentArticles([FromQuery]BasePageQuery query)
    {
        var user = GetCurrentUser();
        return await articleService.GetRecentArticles(query,user.UserId);
    }

    [HttpGet("{articleId}")]
    [Authorize]
    public async Task<ArticleSaveModel> GetArticleContent([FromRoute]string articleId)
    {
        return await articleService.GetArticleContent(articleId);
    }

    [HttpGet("{articleId}")]
    [Authorize]
    public async Task<ArticleDetailVO> GetArticleDetail([FromRoute]string articleId)
    {
        var user = GetCurrentUser();
        return await articleService.GetArticleDetail(articleId, user.UserId);
    }
    
    [HttpPut]
    [Authorize]
    [UnitOfWork]
    public async Task<ArticleSaveVO> SaveArticle([FromBody] ArticleSaveModel model)
    {
        return await articleService.SaveArticle(model);
    }

    [HttpPost]
    [Authorize]
    public async Task<string> HandleUpload(IFormFile file,[FromForm]string articleId)
    {
        return await articleSourceService.HandleUpload(file, articleId);
    }
    
    [HttpGet]
    [Authorize]
    [UnitOfWork]
    public async Task<ArticleRankingVO> GetArticleRanking()
    {
        return await articleService.GetArticleRanking();
    }
    
    [HttpPatch("{articleId}")]
    [UnitOfWork]
    [Authorize]
    public async Task ViewArticle([FromRoute]string articleId)
    {
        var user = GetCurrentUser();
        await articleService.ViewArticle(articleId, user.UserId);
    }
    
    [HttpDelete("{articleId}")]
    [UnitOfWork]
    [Authorize]
    public async Task RemoveArticle([FromRoute]string articleId,[FromQuery]bool trueDelete = false)
    {
        await articleService.RemoveArticle(articleId,trueDelete);
    }
    
    [HttpPut("{articleId}")]
    [UnitOfWork]
    [Authorize]
    public async Task LikeOrDislikeArticle([FromRoute]string articleId,[FromQuery]LikeOrDislikeEnum type,
        [FromQuery]bool toCancel)
    {
        var user = GetCurrentUser();
        await articleService.LikeOrDislikeArticle(articleId, user.UserId, type,toCancel,GetMQMsgModel<UserActionMessage>());
    }
    
    [HttpPost]
    [UnitOfWork]
    [Authorize]
    public async Task<long> WriteComment([FromBody] ArticleCommentDTO commentDto)
    {
        return await articleCommentService.WriteComment(commentDto,GetMQMsgModel<UserActionMessage>());
    }
    
    [HttpPut("{commentId}")]
    [UnitOfWork]
    [Authorize]
    public async Task LikeOrDislikeComment([FromRoute] long commentId,[FromQuery] LikeOrDislikeEnum type)
    {
        await articleCommentService.LikeOrDislikeComment(commentId, type,GetMQMsgModel<UserActionMessage>());
    }
    
    [HttpPut("{articleId}")]
    [UnitOfWork]
    [Authorize]
    public async Task CollectArticle([FromRoute]string articleId,[FromQuery]bool toCollect)
    {
        var user = GetCurrentUser();
        await articleService.CollectArticle(articleId, user.UserId, toCollect,GetMQMsgModel<UserActionMessage>());
    }
    
    [HttpPost("{articleId}")]
    [UnitOfWork]
    [Authorize]
    public async Task<string> PublishArticle([FromRoute]string articleId)
    {
       return await articleService.PublishArticle(articleId,GetMQMsgModel(query:(nameof(articleId),articleId)));
    }

    [HttpPatch("{articleId}")]
    [Authorize]
    [UnitOfWork]
    public async Task RecoverArticle([FromRoute] string articleId)
    {
        await articleService.RecoverArticle(articleId);
    }
    
    [Authorize]
    [HttpPost]
    public async Task<string> UploadCover(IFormFile file,[FromForm]string articleId)
    {
        return await articleSourceService.UploadArticleCover(file, articleId);
    }

    [Authorize]
    [HttpGet]
    public async Task<BasePageQueryResult<ArticleSearchVO>> SearchArticles([FromQuery]ArticleQuery query)
    {
        return await articleService.SearchArticles(query);
    }
    
    [Authorize]
    [HttpGet]
    public async Task<BasePageQueryResult<ArticleCommentVO>> GetArticleComments([FromQuery]ArticleCommentQuery query)
    {
        return await articleCommentService.GetArticleComments(query);
    }

    [Authorize]
    [HttpDelete("{commentId}")]
    [UnitOfWork]
    public async Task RemoveComment([FromRoute] long commentId)
    {
        await articleCommentService.RemoveComment(commentId);
    }

    [Authorize]
    [HttpGet("{commentId}")]
    public async Task<long> GetArticleCommentRootId([FromRoute]long commentId)
    {
        return await articleCommentService.GetRootCommentId(commentId);
    }
}