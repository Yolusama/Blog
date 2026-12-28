using System.Net;
using Blog.Domain.Services.UserDomain.Interfaces;
using Blog.Domain.UserDomain.ValueObjects;
using Blog.Shared;
using Blog.Shared.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Blog.Controllers;

public abstract class ProjectControllerBase : ControllerBase
{
    [NonAction]
    public UserJwtInfo GetCurrentUser()
    {
        try
        {
            var jwtService = Request.HttpContext.RequestServices.GetRequiredService<IJwtService>();
            var token = Request.Headers[Constants.TokenHeader].ToString().Replace("Bearer ", "");
            if (string.IsNullOrEmpty(token))
                throw new ServiceException("没有授权令牌",401);
            return jwtService.Parse<UserJwtInfo>(token);
        }
        catch (Exception e)
        {
            throw new ServiceException(e.Message);
        }

    }

    protected MQMessageModel<T> GetMQMsgModel<T>(T model)
    {
        // 必须显式指定泛型参数并传入 params 实参，否则会重载解析回自身造成无限递归
        return GetMQMsgModel<T>(model, Array.Empty<ValueTuple<string, object>>());
    }
    
    protected MQMessageModel GetMQMsgModel(ValueTuple<string,object>[] query)
    {
        return GetMQMsgModel<object>(null, query);
    }
    
    protected MQMessageModel GetMQMsgModel(ValueTuple<string,object> query)
    {
        return GetMQMsgModel<object>(null, query);
    }
    
    protected MQMessageModel<T> GetMQMsgModel<T>(T? model = default(T),params ValueTuple<string,object>[] query)
    {
        return new MQMessageModel<T>
        {
            Query = query.ToDictionary(e=>e.Item1,e=>e.Item2),
            Body = model,
            ProduceTime = DateTime.Now,
            RemoteIPAddr = GetIpAddress(HttpContext) ?? string.Empty
        };
    }
    
    private static string? GetIpAddress(HttpContext context)
    {
        var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(forwarded))
        {
            var forwardedIp = forwarded.Split(',')[0].Trim();
            return IPAddress.TryParse(forwardedIp, out var forwardedAddress)
                ? NormalizeIpAddress(forwardedAddress) ?? forwardedIp
                : forwardedIp;
        }

        return NormalizeIpAddress(context.Connection.RemoteIpAddress);
    }

    /// <summary>
    /// 归一化 IP 地址：
    /// IPv4 映射的 IPv6 地址转回 IPv4；
    /// 回环地址（::1、127.0.0.1 等）统一记录为 127.0.0.1。
    /// </summary>
    private static string? NormalizeIpAddress(IPAddress? ip)
    {
        if (ip is null)
            return null;

        if (ip.IsIPv4MappedToIPv6)
            ip = ip.MapToIPv4();

        return IPAddress.IsLoopback(ip) ? "127.0.0.1" : ip.ToString();
    }
}