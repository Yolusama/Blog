using Blog.Shared.Enums;

namespace Blog.Domain.ArticleDomain.DTO;

public class CommentLikeOrDislikeDTO
{
    public int UserId { get; set; }
    public long CommentId { get; set; }
    public LikeOrDislikeEnum Type { get; set; }
    public bool ToCancel { get; set; }
}