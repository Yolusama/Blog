using Blog.Application.Attributes;
using Blog.Shared.Enums;

namespace Blog.Application.Services.Interfaces.CommonDomain;

[ServiceInjection]
public interface IWebSocketService
{
    public Task SendMessage<T>(int userId, T messageModel, MessageTransferType messageTransferType);
    public Task NotifyNewNotification(int userId);
    public Task CheckUserActionMessage(int userId, int notificationDetailType);
   
}