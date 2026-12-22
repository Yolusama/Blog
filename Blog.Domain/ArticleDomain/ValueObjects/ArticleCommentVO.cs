namespace Blog.Domain.ArticleDomain.ValueObjects;

public class ArticleCommentVO : ArticleCommentBaseVO
{
    /// <summary>
    /// 子评论（根评论才有，最多取前3条），始终非null，保证前端结构一致
    /// </summary>
    public List<ArticleCommentBaseVO> SubComments { get; set; } = [];
}
