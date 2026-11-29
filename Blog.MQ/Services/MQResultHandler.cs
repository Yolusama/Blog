using Blog.MQ.Core.Request;
using Blog.MQ.Functional;
using Blog.MQ.Model.Entity;

namespace Blog.MQ.Services;

public class MQResultHandler(IFreeSql orm,ILogger<MQResultHandler> logger) : IMQRequestResultHandler
{
    public async Task Handle(MQRequestContext context, int executionTime, Exception? exception)
    {
        var log = new MQActionAuditLog();
        log.Action = context.Route;
        log.Exchange = context.Exchange;
        log.QueueName = context.QueueName;
        log.ProduceTime = context.ExecuteTime;
        log.ConsumeTime = DateTime.Now;
        log.Exception = exception?.ToString();
        log.FinalExecuteTime = executionTime;
        log.RemoteIPAddr = context.RemoteIPAddr;
        log.RetryCount = 0;
        await orm.TransactionAsync(async worker =>
        {
            await worker.Orm.Insert(log).ExecuteAffrowsAsync();
        }, e => logger.LogError(e.ToString()));

    }
}