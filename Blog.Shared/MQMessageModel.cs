namespace Blog.Shared;

public class MQMessageModel<T>
{
    public DateTime ProduceTime { get; set; }
    public string RemoteIPAddr { get; set; }
    public T Data { get; set; }
}