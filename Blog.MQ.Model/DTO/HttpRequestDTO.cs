namespace Blog.MQ.Model.DTO;

public struct HttpRequestDTO
{
    public HttpMethod HttpMethod { get; set; }
    public string Url { get; set; }
    public HttpContent? HttpContent { get; set; }
    public Dictionary<string, string>? Headers { get; set; }

    public HttpRequestMessage ToMessage()
    {
        var message = new HttpRequestMessage(HttpMethod,Url);
        message.Content = HttpContent;
        if (Headers != null)
        {
            foreach (var header in Headers)
                message.Headers.Add(header.Key, header.Value);
        }
        return message;
    }
}