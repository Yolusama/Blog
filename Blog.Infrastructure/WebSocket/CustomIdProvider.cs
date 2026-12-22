using Blog.Domain.Services.UserDomain.Interfaces;
using Blog.Domain.UserDomain.ValueObjects;
using Blog.Shared;
using Blog.Shared.Exceptions;
using Microsoft.AspNetCore.SignalR;

namespace Blog.Infrastructure.WebSocket;

public class CustomIdProvider(IJwtService jwtService) : IUserIdProvider
{
    public string GetUserId(HubConnectionContext connection)
    {
        var httpContext = connection.GetHttpContext();
        if(httpContext == null) throw new ServiceException("Not Http protocol");
        var token = httpContext.Request.Query[Constants.WSTokenHeader].ToString();

        if(string.IsNullOrEmpty(token)) throw new ServiceException("没有授权令牌",401);
        try
        {
            var user = jwtService.Parse<UserJwtInfo>(token);
            return user.UserId.ToString();
        }
        catch (Exception e)
        {
           throw new ServiceException(e.Message);
        }
    }
}