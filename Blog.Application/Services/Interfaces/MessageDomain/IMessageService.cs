using Blog.Application.Attributes;
using Blog.Domain.MessageDomain.DTO;
using Blog.Domain.MessageDomain.Entity;
using Blog.Shared;

namespace Blog.Application.Services.Interfaces.MessageDomain;

[ServiceInjection]
public interface IMessageService
{
    public Task<BasePageQueryResult<UserActionMessage>> GetUserActionMessage(UserActionMessageQuery query,MQMessageModel messageModel);
    public Task CreateUserActionMessage(MQMessageModel<UserActionMessage> messageModel,UserActionMessageDTO dto,string? sourceId=null);
}