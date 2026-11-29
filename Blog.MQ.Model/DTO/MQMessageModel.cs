namespace Blog.MQ.Model.DTO;

public class MQMessageModel
{
    public DateTime ProduceTime { get; set; }
    public string RemoteIPAddr{ get; set; }
    public object Data { get; set; }
}