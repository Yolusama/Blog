using Blog.MQ.Model.Entity;

namespace Blog.MQ.Services.Interfaces;

public interface IMessageService
{
    public Task CheckUserActionMessage(int userId,int notificationDetailType);
    public Task CreateUserActionMessage(UserActionMessage message);
    public Task CreateCommentMessage(CommentMessage message);
    
}