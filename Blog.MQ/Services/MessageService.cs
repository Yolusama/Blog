using Blog.MQ.Functional;
using Blog.MQ.Model.DTO;
using Blog.MQ.Model.Entity;
using Blog.MQ.Model.Enum;
using Blog.MQ.Services.Interfaces;

namespace Blog.MQ.Services;

public class MessageService(
    IFreeSql orm,
    INotificationService notificationService,
    ILogger<MessageService> logger) : IMessageService
{
    public async Task CreateUserActionMessage(UserActionMessage message)
    {
        var exists = await orm.Select<UserActionMessage>()
            .Where(m => m.Id == message.Id)
            .AnyAsync();
        await orm.TransactionAsync(async (worker) =>
        {
            if (!exists)
            {
                await worker.Orm.Insert<UserActionMessage>().AppendData(message)
                    .ExecuteAffrowsAsync();
            }
            else
            {
                await worker.Orm.Update<UserActionMessage>()
                    .Set(m => m.Content, message.Content)
                    .Set(m => m.IsRead, false)
                    .Set(m => m.UpdateTime, DateTime.Now)
                    .Set(m => m.SourceId, message.SourceId)
                    .SetIf(message.UniqueTypeMessageId.HasValue,
                        m => m.UniqueTypeMessageId, message.UniqueTypeMessageId)
                    .Where(m => m.Id == message.Id)
                    .ExecuteAffrowsAsync();
            }
        });
        logger.LogInformation("CreateUserActionMessage: {0},action:{1}", message.ToJson(),
            exists ? "update" : "create");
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

    public async Task SendChatMessage(ChatMessageMQModel messageModel)
    {
        var worker = orm.CreateUnitOfWork();
        try
        {
            var receiveHeadMsg = await orm.Select<HeadMessage>()
                .Where(h => h.SenderId == messageModel.HeadMessage.ReceiverId
                            && h.ReceiverId == messageModel.HeadMessage.SenderId)
                .FirstAsync();
            var isNewHeadMessage = receiveHeadMsg == null;
            if (receiveHeadMsg == null)
            {
                messageModel.HeadMessage.ShallowCopy(new HeadMessage());
                receiveHeadMsg.SenderId = messageModel.HeadMessage.ReceiverId;
                receiveHeadMsg.ReceiverId = messageModel.HeadMessage.SenderId;
            }
            else
            {
                receiveHeadMsg.Content = messageModel.HeadMessage.Content;
                receiveHeadMsg.LastUpdateTime = DateTime.Now;
            }

            //头部消息需要验证，聊天消息一定是新的
            var receiveMsg = messageModel.ChatMessage.ShallowCopy(new ChatMessage());
            receiveMsg.SenderId = messageModel.ChatMessage.ReceiverId;
            receiveMsg.ReceiverId = messageModel.ChatMessage.SenderId;
            if (isNewHeadMessage)
                await worker.Orm.Insert(receiveHeadMsg).ExecuteAffrowsAsync();
            else
                await worker.Orm.Update<HeadMessage>()
                    .Set(h => h.Content, receiveHeadMsg.Content)
                    .Set(h => h.LastUpdateTime, receiveHeadMsg.LastUpdateTime)
                    .Where(h => h.Id == receiveHeadMsg.Id)
                    .ExecuteAffrowsAsync();
            await worker.Orm.Insert(messageModel.ChatMessage).ExecuteAffrowsAsync();
            worker.Commit();
        }
        catch (Exception e)
        {
            worker.Rollback();
            logger.LogError(e.ToString());
        }
    }
}