using System.Text;
using Blog.MQ.Functional.Services.Interfaces;
using Blog.MQ.Model;
using Blog.MQ.Model.DTO;
using Blog.MQ.Services.Interfaces;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Blog.MQ.Services;

public class ApiService(IHttpService httpService,
    IRedisCache redisCache,
    IConfiguration configuration) : IApiService
{
    private readonly string _baseUrl = configuration["SystemUrl"];
    private const string AuthorHeader = "Authorization";
    private const string TokenKey = "UserToken";
    private const string JsonContentType = "application/json";
    private const string ContentTypeHeader = "Content-Type";
    private readonly JsonSerializerSettings _serializerSettings = new()
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver()
    };
    
    public async Task<ResponseResult> Post(string url,int userId, object? model = null)
    {
        var dto = new HttpRequestDTO();
        dto.Url = _baseUrl + url;
        dto.HttpMethod = HttpMethod.Post;
        dto.Headers = [];
        var key = $"{userId}_{TokenKey}";
        if(!await redisCache.ExistsAsync(key))
            throw new InvalidOperationException($"用户id:{userId},当前token已过期");
        var token = await redisCache.GetAsync<string>(key);
        dto.Headers.Add(AuthorHeader,$"Bearer {token}");
        if (model != null)
        {
            dto.HttpContent = new StringContent(JsonConvert.SerializeObject(model),Encoding.UTF8);
            dto.Headers.Add(ContentTypeHeader,JsonContentType);
        }

        var responseStr = await httpService.Request(dto);
        var responseResult = JsonConvert.DeserializeObject<ResponseResult>(responseStr,_serializerSettings);
        return responseResult;
    }
}