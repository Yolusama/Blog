using Blog.Shared;
using Blog.Shared.Functional;

namespace Blog.Domain.MessageDomain.Entity;

/// <summary>
/// 头部消息
/// </summary>
public class HeadMessage : AggregateRoot<string>
{
    public HeadMessage()
    {
        Id = RandomGenerator.Guid();
    }
    /// <summary>
    /// 发送方Id
    /// </summary>
    public int SenderId { get; set; }
    /// <summary>
    /// 接收方Id
    /// </summary>
    public int ReceiverId { get; set; }
    /// <summary>
    /// 内容
    /// </summary>
    public string Content { get; set; }
    /// <summary>
    /// 是否已读
    /// </summary>
    public bool IsRead { get; set; }
    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreateTime { get;private set; } = DateTime.Now;
    /// <summary>
    /// 更新时间
    /// </summary>
    public DateTime LastUpdateTime { get; set; }
}