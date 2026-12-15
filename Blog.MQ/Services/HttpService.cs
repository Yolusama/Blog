using Blog.MQ.Model.DTO;
using Blog.MQ.Services.Interfaces;

namespace Blog.MQ.Services;

public class HttpService(IHttpClientFactory clientFactory) : IHttpService
{
    public async Task<string> Request(HttpRequestDTO requestDto)
    {
        var client = clientFactory.CreateClient();
        using var httpMsg = requestDto.ToMessage();
        var response = await client.SendAsync(httpMsg);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }
}