using Blog.Application.Attributes;
using Blog.Domain.MessageDomain.Entity;
using Blog.Domain.UserDomain.ValueObjects;
using Blog.Shared;

namespace Blog.Application.Services.UserDomain.Interfaces;

[ServiceInjection]
public interface IUserService
{
    public Task<UserProfile> GetUserProfile(int userId);
    public Task<string> ChangeAvatar(IFormFile file,string originalName,int userId);
    public Task FollowUserOrNot(int userId,int targetUserId,bool toCancel,MQMessageModel<UserActionMessage> messageModel);
    public Task<UserStatisticVO> GetUserStatisticData(int userId);
}