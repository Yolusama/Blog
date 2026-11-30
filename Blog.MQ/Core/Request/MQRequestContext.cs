namespace Blog.MQ.Core.Request;

public class MQRequestContext
{
    public string Exchange { get; set; } 
    public string Route { get; set; } 
    public string QueueName { get; set; }
    public string RemoteIPAddr { get; set; }
    public DateTime ExecuteTime { get; set; }
    public string ActionDesc { get; set; }
    public string Action { get; set; }
    public string Body { get; set; }
}