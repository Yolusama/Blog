using Blog.Shared;

namespace Blog.Infrastructure.Interfaces;

public interface IMQProducer
{
    public Task Produce(string queue, string exchange, string routeKey, MQMessageModel messageModel);
}