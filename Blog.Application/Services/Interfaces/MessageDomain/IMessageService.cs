using Blog.Application.Attributes;
using Blog.Domain.MessageDomain.DTO;
using Blog.Domain.MessageDomain.Entity;
using Blog.Domain.MessageDomain.ValueObjects;
using Blog.Shared;
using Blog.Shared.Enums;

namespace Blog.Application.Services.Interfaces.MessageDomain;

[ServiceInjection]
public interface IMessageService
{
    public Task<BasePageQueryResult<UserActionMessageVO>> GetUserActionMessages(UserActionMessageQuery query);
    public Task CreateUserActionMessage(MQMessageModel<UserActionMessage> messageModel, UserActionMessageDTO dto);
    public Task<BasePageQueryResult<CommentMessageVO>> GetCommentMessages(UserActionMessageQuery query);
    public Task MakeAllMessageRead(int userId,NotificationType? type);
    public Task MakeMessageRead(long messageId, NotificationType type);
    public Task<string> GetCommentSourceId(long messageId);
    public Task<BasePageQueryResult<HeadMessageVO>> GetHeadMessages(HeadMessageQuery query);
    public Task<BasePageQueryResult<ChatMessageVO>> GetChatMessages(ChatMessageQuery query);
    public Task SendMessage(ChatMessageDTO dto, MQMessageModel<UserActionMessage> messageModel);
}