using Blog.Domain.MessageDomain.DTO;
using Blog.Shared;
using Blog.Shared.Enums;
using Blog.Shared.Functional;
using Microsoft.AspNetCore.SignalR;

namespace Blog.Infrastructure.WebSocket;

public class ProjectHub : Hub
{
    private const string ReceiveMessageMethodName = "ReceiveMessage";
    /// <summary>
    /// 发送消息
    /// </summary>
    public Task SendMessage<T>(int userId, T messageModel,MessageTransferType messageTransferType)
    {
        var messageTransferData = new MessageTransferDataDTO<T>
        {
            Type = messageTransferType,
            Body = messageModel
        };
        //发送者为发送行为，接收方检测名为接收行为
        return Clients.User(userId.ToString()).SendAsync(ReceiveMessageMethodName,
            messageTransferData.ToJson(Constants.SmallCamelcase));
    }
    
    public Task CheckUserActionMessage(int userId, int notificationDetailType) 
    {
        return Clients.User(userId.ToString()).SendAsync(nameof(CheckUserActionMessage), 
            new CheckUserActionMessageDTO { NotificationDetailType = notificationDetailType,UserId = userId });
    }
}