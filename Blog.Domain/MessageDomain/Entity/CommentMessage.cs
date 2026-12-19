using Blog.Shared;
using Blog.Shared.Functional;

namespace Blog.Domain.MessageDomain.Entity;

/// <summary>
/// 评论消息
/// </summary>
public class CommentMessage : AggregateRoot<long>
{
    public CommentMessage()
    {
        Id = RandomGenerator.SnowflakeId();
    }
    /// <summary>
    /// 内容
    /// </summary>
    public string Content { get; set; }
    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime? CreateTime { get;private set; } = DateTime.Now;
    /// <summary>
    /// 被回复评论Id
    /// </summary>
    public long CommentId { get; set; }
    /// <summary>
    /// 发生者Id
    /// </summary>
    public int SenderId { get; set; }   
    /// <summary>
    /// 发生者名称
    /// </summary>
    public string SenderName { get; set; }
    /// <summary>
    /// 发送者头像
    /// </summary>
    public string SenderAvatar { get; set; }
    /// <summary>
    /// 接收者Id
    /// </summary>
    public int ReceiverId { get; set; }
    /// <summary>
    /// 是否已读
    /// </summary>
    public bool IsRead { get; set; }
    /// <summary>
    /// 评论为文章评论时引用的地方的评论内容
    /// </summary>
    public string? ReferenceContent { get; set; }
}