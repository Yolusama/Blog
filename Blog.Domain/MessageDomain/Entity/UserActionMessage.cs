using Blog.Shared;
using Blog.Shared.Enums;
using Blog.Shared.Functional;

namespace Blog.Domain.MessageDomain.Entity;

/// <summary>
/// 用户行为消息
/// </summary>
public class UserActionMessage : AggregateRoot<long>
{
    public UserActionMessage()
    {
        Id = RandomGenerator.SnowflakeId();
    }

    /// <summary>
    /// 消息传递时间
    /// </summary>
    public DateTime CreateTime { get; private set; } = DateTime.Now;
    /// <summary>
    /// 消息通知详细类型
    /// </summary>
    public int NotificationDetailType { get; set; }
    /// <summary>
    /// 内容
    /// </summary>
    public string Content { get; set; }
    /// <summary>
    /// 发送者Id
    /// </summary>
    public int SenderId { get; set; }
    /// <summary>
    /// 发送者名称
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
    /// 通知内容描述
    /// </summary>
    public string ActionDesc { get;private set; }
    /// <summary>
    /// 更新时间
    /// </summary>
    public DateTime UpdateTime { get; set; }
    /// <summary>
    /// 当前类型具有其他信息块：Comment,MessageTrans
    /// </summary>
    public long? UniqueTypeMessageId { get; set; }

    public void SetActionDesc(string actionDesc)
    {
        ActionDesc = actionDesc;
    }
}