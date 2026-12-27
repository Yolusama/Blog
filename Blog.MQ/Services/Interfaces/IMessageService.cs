using Blog.MQ.Model.Entity;

namespace Blog.MQ.Services.Interfaces;

public interface IMessageService
{
    public Task CreateUserActionMessage(UserActionMessage message);
    public Task CreateCommentMessage(CommentMessage message);
    
}