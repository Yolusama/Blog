using System.Net;
using Blog.Application.Attributes;
using Blog.Application.Services.Interfaces.MessageDomain;
using Blog.Application.Services.UserDomain.Interfaces;
using Blog.Domain.ArticleDomain.Entity;
using Blog.Domain.MessageDomain.DTO;
using Blog.Domain.MessageDomain.Entity;
using Blog.Domain.UserDomain.Entity;
using Blog.Domain.UserDomain.ValueObjects;
using Blog.Infrastructure.Interfaces;
using Blog.Shared;
using Blog.Shared.Enums;
using Blog.Shared.Exceptions;
using Blog.Shared.Functional;
using Microsoft.EntityFrameworkCore;

namespace Blog.Application.Services.UserDomain;

[ServiceInjection]
public class UserService(
    IConfiguration configuration,
    IMessageService messageService,
    ILogger<UserService> logger,
    IRepository<User, int> userRepository,
    IRepository<UserOptions, string> userOptionsRepository,
    IRepository<ArticleComment,long> articleCommentRepository,
    IRepository<Article, string> articleRepository) : IUserService
{
    private const string ImageBase = "Images";
    public async Task<UserProfile> GetUserProfile(int userId)
    {
        var user = await userRepository.NoTracking.Where(u => u.Status == (UserStatus.Normal.IntValue()))
            .Where(u => u.Id == userId)
            .FirstOrDefaultAsync();
        if (user == null)
            throw new ServiceException("用户不存在!", (int)HttpStatusCode.NotFound);
        var userCreationsCount = await articleRepository.NoTracking
            .Where(a => a.AuthorId == userId && a.PublishStatus == ArticlePublishStatus.Published.IntValue())
            .Where(a => !a.IsDeleted && !a.IsDraft)
            .CountAsync();
        return user.ShallowCopy(new UserProfile(), (src, dest) =>
        {
            dest.CreationCount = userCreationsCount;
            dest.JoinTime = src.CreateTime?.ToString("yyyy-MM-dd HH:mm:ss");
            dest.UserId = src.Id;
        });
    }

    public async Task<string> ChangeAvatar(IFormFile file,string originalName,int userId)
    {
        var path = Path.Combine(configuration[Constants.StaticFilesStorePath], ImageBase);
        if (originalName != Constants.DefaultUserAvatar)
            File.Delete(Path.Combine(path, originalName));
        var newFileName = RandomGenerator.Guid() + Path.GetExtension(file.FileName);
        var fileInfo = new FileInfo(Path.Combine(path, newFileName));
        fileInfo.CreateIfNotExists();
        using var stream = fileInfo.OpenWrite();
        await file.CopyToAsync(stream);
        var user =await userRepository.All.Where(u => u.Status == (int)UserStatus.AbNormal)
            .Where(u => u.Id == userId)
            .FirstOrDefaultAsync();
        if(user == null)
            throw new ServiceException("用户不存在！",(int)HttpStatusCode.NotFound);
        user.Avatar = newFileName;
        return newFileName;
    }

    public async Task FollowUserOrNot(int userId, int targetUserId, bool toCancel,MQMessageModel<UserActionMessage> messageModel)
    {
        if(userId == targetUserId)
            throw new ServiceException("不能关注自己！", HttpStatusCode.BadRequest.IntValue());
        var targetUser = await userRepository.All
            .Where(u => u.Status == (int)UserStatus.Normal)
            .Where(u => u.Id == targetUserId)
            .FirstOrDefaultAsync();
        if (targetUser == null)
            throw new ServiceException("用户不存在！", HttpStatusCode.NotFound.IntValue());
        var user =
            await userRepository.All.FirstOrDefaultAsync(u => u.Status == UserStatus.Normal.IntValue() && u.Id == userId);
        if(user == null)
            throw new ServiceException("用户不存在！",HttpStatusCode.NotFound.IntValue());
        var userOption = await userOptionsRepository.NoTracking
            .FirstOrDefaultAsync(o => o.UserId == userId && o.ObjectId == targetUserId);
        if (userOption == null)
        {
            userOption = new UserOptions
            {
                UserId = userId,
                ObjectId = targetUserId,
                IsFollowing = true
            };
            targetUser.BeFollowed();
            user.Follow();
            await userOptionsRepository.AddAsync(userOption);
        }
        else
        {
            if(toCancel)
            {
                userOption.IsFollowing = false;
                targetUser.NotBeFollowed();
                user.Unfollow();
            }
            else
            {
                userOption.IsFollowing = true;
                targetUser.BeFollowed();
                user.Follow();
            }
          
            userOption.LastUpdateTime = DateTime.Now;
            userOptionsRepository.Update(userOption);
        }
        
        var actionDesc = toCancel ? $"{user.Nickname}关注了你" : $"{user.Nickname}取消了对你的关注";
        if(userId != targetUserId)
        {
            await messageService.CreateUserActionMessage(messageModel, new UserActionMessageDTO
            {
                NotificationDetailType = toCancel ? NotificationTypeDetail.Unfollow : NotificationTypeDetail.Follow,
                NotificationType = NotificationType.GetFollowedOrNot,
                SenderId = userId,
                SenderName = user.Nickname,
                SenderAvatar = user.Avatar,
                ReceiverId = targetUserId,
                ActionDesc = actionDesc
            });
        }
    }

    public async Task<UserStatisticVO> GetUserStatisticData(int userId)
    {
        var userQuery = userRepository.NoTracking.Where(u => u.Status == UserStatus.Normal.IntValue());
        var userFollowingQuery = userOptionsRepository.NoTracking
            .Where(e => e.IsFollowing && e.UserId == userId);
        var articleLikesQuery = articleRepository.NoTracking.Where(a=>!a.IsDraft && a.PublishStatus ==
                ArticlePublishStatus.Published.IntValue() && !a.IsDeleted)
            .Where(a=>a.AuthorId == userId);
        var commentLikesQuery = articleCommentRepository.NoTracking.Where(c => c.UserId == userId);
        var user =await userQuery.Where(u=>u.Id == userId).Select(u=>new {u.FansCount,u.FollowingCount})
            .FirstOrDefaultAsync();
        if(user == null)
            throw new ServiceException("用户不存在！",HttpStatusCode.NotFound.IntValue());
        var likesCount = await articleLikesQuery.SumAsync(a => a.LikeCount) + await commentLikesQuery.SumAsync(c => c.LikeCount);
        return new UserStatisticVO
        {
            FansCount = user.FansCount,
            FollowingCount = user.FollowingCount,
            LikesCount = likesCount
        };
    }
}