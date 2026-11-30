using FreeSql.DataAnnotations;

namespace Blog.MQ.Model.Entity;


/// <summary>
/// MQAction审计日志
/// </summary>
public class MQActionAuditLog 
{
    /// <summary>
    /// Id自增
    /// </summary>
    [Column(IsIdentity = true, IsPrimary = true)]
    public long Id { get; set; }
    /// <summary>
    /// 队列名
    /// </summary>
    public string QueueName { get; set; }
    /// <summary>
    /// 交换机
    /// </summary>
    public string Exchange { get; set; }
    /// <summary>
    /// 执行的Action
    /// </summary>
    public string Action { get; set; }
    /// <summary>
    /// 执行的Action描述信息
    /// </summary>
    public string ActionDesc { get; set; }
    /// <summary>
    /// 消息队列RouteKey
    /// </summary>
    public string Route { get; set; }
    /// <summary>
    /// 参数,Json形式
    /// </summary>
    public string ParametersJson { get; set; }
    /// <summary>
    /// 执行最终产生的异常
    /// </summary>
    public string? Exception { get; set; }
    /// <summary>
    /// 消息生产发布时间
    /// </summary>
    public DateTime? ProduceTime { get; set; }
    /// <summary>
    /// 最终消费完成的时间
    /// </summary>
    public DateTime? ConsumeTime { get; set; }
    /// <summary>
    /// 手工重试的次数
    /// </summary>
    public int RetryCount { get; set; }
    /// <summary>
    /// 远程执行地址
    /// </summary>
    public string RemoteIPAddr { get; set; }
    /// <summary>
    /// 最终执行耗时：ms
    /// </summary>
    public int FinalExecuteTime { get; set; }
}