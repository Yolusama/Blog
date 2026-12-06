using Blog.Infrastructure.WebSocket;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;

namespace Blog.Infrastructure.Expansions;

public static class WebSocketExpansion
{
    public static void AddWebSocketWithSignalR(this IServiceCollection services)
    {
        services.AddSignalR();
        services.AddSingleton<IUserIdProvider, CustomIdProvider>();
    }
}