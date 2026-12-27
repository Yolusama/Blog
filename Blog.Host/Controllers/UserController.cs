using Blog.Application.Attributes;
using Blog.Application.Services.UserDomain.Interfaces;
using Blog.Domain.MessageDomain.Entity;
using Blog.Domain.UserDomain.DTO;
using Blog.Domain.UserDomain.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Blog.Controllers;

[ApplicationService]
public class UserController(IUserLoginService userLoginService,IUserService userService) : ProjectControllerBase
{
    [HttpPost]
    [UnitOfWork]
    public async Task<UserAuthVO> Login([FromBody] UserLoginDTO loginDto,[FromQuery] bool useVerificationCode)
    {
        return await userLoginService.Login(loginDto,useVerificationCode);
    }
    
    [HttpPut]
    [UnitOfWork]
    public async Task Register([FromBody] UserRegisterDTO registerDto)
    {
        await userLoginService.Register(registerDto);
    }
    
    [HttpGet]
    public async Task<string> GetVerificationCode([FromQuery] string email,[FromQuery] int codeLength)
    {
        return await userLoginService.GetVerificationCode(email, codeLength);
    }
    
    [HttpGet]
    public async Task<bool> UserExists([FromQuery] string email)
    {
        return await userLoginService.UserExists(email);
    }
    
    [HttpPost]
    public async Task<bool> VerifyToken([FromBody] UserVerifyTokenDTO verifyTokenDto)
    {
        return await userLoginService.VerifyToken(verifyTokenDto);
    }
    
      
    [HttpPost]
    [NoAuditLog]
    public async Task<bool> HeartbeatWith([FromBody] UserVerifyTokenDTO verifyTokenDto)
    {
        return await userLoginService.VerifyToken(verifyTokenDto);
    }
    
    [HttpPost("{userId}")]
    public async Task Logout([FromRoute] int userId)
    {
        await userLoginService.Logout(userId);
    }

    [HttpGet("{userId}")]
    [UnitOfWork]
    [Authorize]
    public async Task<UserProfile> GetUserProfile([FromRoute] int userId)
    {
        return await userService.GetUserProfile(userId);
    }

    [HttpPost]
    [UnitOfWork]
    [Authorize]
    public async Task<string> ChangeAvatar([FromForm] UserProfileDTO profileDto)
    {
        return await userService.ChangeAvatar(profileDto.AvatarFile,profileDto.Avatar,profileDto.UserId);
    }

    [HttpPatch]
    [UnitOfWork]
    [Authorize]
    public async Task FollowUserOrNot([FromBody] UserFollowDTO followDto)
    {
        await userService.FollowUserOrNot(followDto.UserId,followDto.TargetUserId,followDto.ToCancel,
            GetMQMsgModel<UserActionMessage>());
    }

    [HttpGet("{userId}")]
    [Authorize]
    public async Task<UserStatisticVO> GetUserStatisticData([FromRoute] int userId)
    {
        return await userService.GetUserStatisticData(userId);
    }
}