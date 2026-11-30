using Blog.Shared.Functional;

namespace Blog.Shared;

public class MQMessageModel
{
    public DateTime ProduceTime { get; set; }
    public string RemoteIPAddr { get; set; }
    public object Data { get; set; }
}

public class MQMessageModel<T> : MQMessageModel
{
    public DateTime ProduceTime { get; set; }
    public string RemoteIPAddr { get; set; }
    public new T Data
    {
        get => _data;
        set
        {
            if(typeof(T).IsBaseType()) 
                throw new InvalidCastException("请使用结构体或类！");
            _data = value;
        }
    }

    private T _data;
}