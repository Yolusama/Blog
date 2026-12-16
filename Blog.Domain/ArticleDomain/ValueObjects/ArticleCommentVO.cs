namespace Blog.Domain.ArticleDomain.ValueObjects;

public class ArticleCommentVO : ArticleCommentBaseVO
{
    public List<ArticleCommentBaseVO> SubComments { get; set; }
}



