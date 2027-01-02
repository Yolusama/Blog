using Blog.Domain.MessageDomain.Entity;

namespace Blog.Domain.MessageDomain.ValueObjects;

public class CommentMessageVO : CommentMessage
{
    public new DateTime? CreateTime { get; set; }
    public string ArticleTitle { get; set; }
    public string ArticleId { get; set; }
    public string SenderName { get; set; }
    public string SenderAvatar { get; set; }
}