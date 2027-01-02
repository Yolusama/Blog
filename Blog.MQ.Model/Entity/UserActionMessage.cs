using FreeSql.DataAnnotations;

namespace Blog.MQ.Model.Entity;

public class UserActionMessage
{
    [Column(IsPrimary = true)]
    public long Id { get; set; }
    /// <summary>
    /// 消息传递时间
    /// </summary>
    public DateTime CreateTime { get; set; } 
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
    public string ActionDesc { get;set; }
    /// <summary>
    /// 当前类型具有其他信息块的关联Id：Comment,MessageTrans
    /// </summary>
    public long? UniqueTypeMessageId{ get; set; }
    /// <summary>
    /// 源Id，指向源对象的Id，用于追踪消息来源
    /// </summary>
    public string SourceId { get; set; }
    /// <summary>
    /// 更新时间
    /// </summary>
    public DateTime UpdateTime { get; set; }

}