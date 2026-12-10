using Blog.Shared.Functional;

namespace Blog.Shared;

public class MQMessageModel
{
    public DateTime ProduceTime { get; set; }
    public string RemoteIPAddr { get; set; }
    public object Body { get; set; }
    public Dictionary<string,object> Query { get; set; }
}

public class MQMessageModel<T> : MQMessageModel
{
    public DateTime ProduceTime { get; set; }
    public string RemoteIPAddr { get; set; }
    public new T Body
    {
        get => _body;
        set
        {
            if(typeof(T).IsBaseType()) 
                throw new InvalidCastException("请使用结构体或类！");
            _body = value;
        }
    }

    private T _body;
}