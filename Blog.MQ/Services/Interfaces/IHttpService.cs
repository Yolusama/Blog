using Blog.MQ.Model.DTO;

namespace Blog.MQ.Services.Interfaces;

public interface IHttpService
{
    public Task<string> Request(HttpRequestDTO requestDto);
}