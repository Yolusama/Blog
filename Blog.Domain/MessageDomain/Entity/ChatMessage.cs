using Blog.Shared;
using Blog.Shared.Functional;

namespace Blog.Domain.MessageDomain.Entity;

/// <summary>
/// 聊天消息
/// </summary>
public class ChatMessage : AggregateRoot<long>
{
    public ChatMessage()
    {
        Id = RandomGenerator.SnowflakeId();
    }
    /// <summary>
    /// 发送者Id
    /// </summary>
    public int SenderId { get; set; }
    /// <summary>
    /// 接收者Id
    /// </summary>
    public int ReceiverId { get; set; }
    /// <summary>
    /// 消息内容
    /// </summary>
    public string Content { get; set; }
    /// <summary>
    /// 是否已读
    /// </summary>
    public bool IsRead { get; set; }
    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreateTime { get; set; }
    /// <summary>
    /// 消息类型
    /// </summary>
    public int Type { get; set; }
    /// <summary>
    /// 文件名
    /// </summary>
    public string? FileName { get; set; }
    /// <summary>
    /// 文件大小
    /// </summary>
    public long? FileSize { get; set; }
    /// <summary>
    /// 是否由自己发起
    /// </summary>
    public bool IsSelf { get; set; }
    /// <summary>
    /// 头部消息Id
    /// </summary>
    public string HeadMessageId { get; set; }
}