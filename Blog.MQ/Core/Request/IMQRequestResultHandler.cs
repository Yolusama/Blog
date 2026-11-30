namespace Blog.MQ.Core.Request;

public interface IMQRequestResultHandler
{
    public Task Handle(MQRequestContext context,int executionTime,string parametersJson,Exception? exception);
}