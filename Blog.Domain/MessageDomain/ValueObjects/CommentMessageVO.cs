using Blog.Domain.MessageDomain.Entity;

namespace Blog.Domain.MessageDomain.ValueObjects;

public class CommentMessageVO : CommentMessage
{
    public string ArticleTitle { get; set; }
    public string ArticleId { get; set; }
}