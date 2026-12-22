using System.Text.Json.Serialization;

namespace Blog.Domain.ArticleDomain.ValueObjects;

public class ArticleCommentBaseVO
{
    public string ArticleId { get; set; }
    public long CommentId { get; set; }
    public long? CommentToId {get; set;}
    public string? CommentToUserName { get; set;}
    public int CommentToUserId { get; set; }
    public string CommentContent { get; set; }
    public string CommentUserName { get; set; }
    public string CommentUserAvatar { get; set; }
    public int CommentUserId { get; set; }
    public int LikeCount {get; set;}
    public int DislikeCount {get; set;}
    public int CommentResponseCount { get; set; }
    public bool Liked {get; set;}
    public bool Disliked { get; set; }
    public long CommentRootId {get; set;}
    public DateTime? CommentTime {get; set;}
    public bool IsAuthor { get; set; }
}