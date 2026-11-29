namespace Blog.Domain.ArticleDomain.ValueObjects;

public class RecentArticleVO : UserArticleVO
{
    public bool? Collected { get; set; }
    public bool? Liked { get; set; }
    public bool? Disliked { get; set; }
}