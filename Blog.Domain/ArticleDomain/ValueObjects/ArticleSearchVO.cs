namespace Blog.Domain.ArticleDomain.ValueObjects;

public class ArticleSearchVO
{
    public string ArticleId { get; set; }
    public string ArticleTitle { get; set; }
    public string ArticleAbstract { get; set; }
    public string ArticleCover {get;set;}
    public int AuthorId { get; set; }
    public string AuthorName { get; set; }
    public string AuthorAvatar { get; set; }
    public int ViewCount { get; set; }
    public int LikeCount { get; set; }
    public int DislikeCount { get; set; }
    public int CommentCount { get; set; }
    public int CollectCount { get; set; }
    public bool? Collected { get; set; }
    public bool? Liked { get; set; }
    public bool? Disliked { get; set; }
    public DateTime? PublishTime { get; set; }
}