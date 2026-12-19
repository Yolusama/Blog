using Blog.MQ.Functional;
using Blog.MQ.Model.Entity;
using Blog.MQ.Model.Enum;
using Blog.MQ.Services.Interfaces;

namespace Blog.MQ.Services;

public class MessageService(IFreeSql orm,
    INotificationService notificationService,
    ILogger<MessageService> logger) : IMessageService
{
    public async Task CheckUserActionMessage(int userId, int notificationDetailType)
    {
        await orm.TransactionAsync(async worker =>
        {
            await worker.Orm.Update<UserActionMessage>()
                .Set(m=>m.IsRead,true)
                .Where(m=>m.ReceiverId == userId && m.NotificationDetailType == notificationDetailType)
                .ExecuteAffrowsAsync();
        },e=>logger.LogError(e.ToString()));
    }

    public async Task CreateUserActionMessage(UserActionMessage message)
    {
        var exists =await orm.Select<UserActionMessage>()
            .Where(m => m.Id == message.Id)
            .AnyAsync();
        await orm.TransactionAsync(async (worker) =>
        {
            if(!exists)
            {
               await worker.Orm.Insert<UserActionMessage>().AppendData(message)
                    .ExecuteAffrowsAsync();
            }
            else
            {
              await  worker.Orm.Update<UserActionMessage>()
                    .Set(m => m.Content, message.Content)
                    .Set(m => m.IsRead, false)
                    .Set(m => m.UpdateTime, DateTime.Now)
                    .Where(m => m.Id == message.Id)
                    .ExecuteAffrowsAsync();
            }
        });
        logger.LogInformation("CreateUserActionMessage: {0},action:{1}", message.ToJson(),exists ? "update" : "create");
    }

    public async Task CreateCommentMessage(CommentMessage message)
    {
        using var worker = orm.CreateUnitOfWork();
        try
        {
            await worker.Orm.Insert(message).ExecuteAffrowsAsync();
            worker.Commit();
            await notificationService.Notify(message.ReceiverId, NotificationType.Comment, message.Id);
        }
        catch (Exception e)
        {
            logger.LogError(e.ToString());
            worker.Rollback();
            throw;
        }
    }
}