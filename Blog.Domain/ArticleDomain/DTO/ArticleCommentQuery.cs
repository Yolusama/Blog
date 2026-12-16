using Blog.Shared;

namespace Blog.Domain.ArticleDomain.DTO;

public class ArticleCommentQuery : BasePageQuery
{
    public string ArticleId { get; set; }
    public long? RootCommentId { get; set; }
    public int UserId { get; set; }
}