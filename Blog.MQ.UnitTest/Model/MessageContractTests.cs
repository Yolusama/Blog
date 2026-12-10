using Blog.MQ.Model.DTO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace Blog.MQ.UnitTest.Model;

public class MessageContractTests
{
    private static readonly JsonSerializerSettings Settings = new()
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver()
    };

    [Fact]
    public void Serialize_UsesCamelCaseEnvelopeFields()
    {
        var model = new MQMessageModel
        {
            ProduceTime = new DateTime(2026, 12, 10, 20, 0, 0),
            RemoteIPAddr = "127.0.0.1",
            Query = new { articleId = "a-1001" },
            Body = new { content = "hello" }
        };

        var node = JObject.Parse(JsonConvert.SerializeObject(model, Settings));

        Assert.True(node.ContainsKey("produceTime"));
        Assert.True(node.ContainsKey("remoteIPAddr"));
        Assert.True(node.ContainsKey("query"));
        Assert.True(node.ContainsKey("body"));
    }

    [Fact]
    public void Deserialize_ReadsEnvelopeFields()
    {
        const string json = """
                            {
                              "produceTime": "2026-12-10T20:00:00",
                              "remoteIPAddr": "127.0.0.1",
                              "query": { "articleId": "a-1001" },
                              "body": { "content": "hello" }
                            }
                            """;

        var model = JsonConvert.DeserializeObject<MQMessageModel>(json, Settings)!;

        Assert.Equal(new DateTime(2026, 12, 10, 20, 0, 0), model.ProduceTime);
        Assert.Equal("127.0.0.1", model.RemoteIPAddr);
        Assert.Equal("a-1001", Assert.IsType<JObject>(model.Query)["articleId"]!.Value<string>());
        Assert.Equal("hello", Assert.IsType<JObject>(model.Body)["content"]!.Value<string>());
    }

    [Fact]
    public void MessageParameters_SerializesOnlyOptedInMembers()
    {
        var node = JObject.Parse(JsonConvert.SerializeObject(
            new MessageParameters { Query = 1, Body = 2 }, Settings));

        Assert.Equal(2, node.Count);
        Assert.True(node.ContainsKey("query"));
        Assert.True(node.ContainsKey("body"));
    }
}
