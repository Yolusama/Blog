using Blog.MQ.Model.Entity;

namespace Blog.MQ.Services.Interfaces;

public interface IMessageService
{
    public Task CheckUserActionMessage(int userId,int notificationDetailType);
    public void CreateUserActionMessage(UserActionMessage message);
    public void CreateCommentMessage(CommentMessage message);
}