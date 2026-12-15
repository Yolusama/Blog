using Blog.MQ.Model;

namespace Blog.MQ.Services.Interfaces;

public interface IApiService
{
    public Task<ResponseResult> Post(string url, int userId, object? model = null);
}