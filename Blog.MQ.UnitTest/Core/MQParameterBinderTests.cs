using Blog.MQ.Core;
using Blog.MQ.Model.DTO;
using Blog.MQ.Model.Enum;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace Blog.MQ.UnitTest.Core;

public class MQParameterBinderTests
{
    private static readonly JsonSerializerSettings Settings = new()
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver()
    };

    private class Payload
    {
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    private static void Scalar(string articleId)
    {
    }

    private static void Scalars(string articleId, int page)
    {
    }

    private static void Object(Payload payload)
    {
    }

    private static void Mixed(string articleId, Payload payload)
    {
    }

    private static void Status(ArticlePublishStatus status)
    {
    }

    private static void When(DateTime when)
    {
    }

    private static void NoArgs()
    {
    }

    [Fact]
    public void Bind_ReadsScalarFromQuery()
    {
        var values = Bind(new { articleId = "a-1001" }, null, (Action<string>)Scalar);

        Assert.Equal("a-1001", values[0]);
    }

    [Fact]
    public void Bind_ReadsMultipleScalarsByName()
    {
        var values = Bind(new { articleId = "a-1001", page = 3 }, null, (Action<string, int>)Scalars);

        Assert.Equal("a-1001", values[0]);
        Assert.Equal(3, Assert.IsType<int>(values[1]));
    }

    [Fact]
    public void Bind_ReadsObjectFromBody()
    {
        var values = Bind(null, new { name = "blog", count = 2 }, (Action<Payload>)Object);

        var payload = Assert.IsType<Payload>(values[0]);
        Assert.Equal("blog", payload.Name);
        Assert.Equal(2, payload.Count);
    }

    [Fact]
    public void Bind_CombinesQueryAndBody()
    {
        var values = Bind(new { articleId = "a-1001" }, new { name = "blog", count = 1 },
            (Action<string, Payload>)Mixed);

        Assert.Equal("a-1001", values[0]);
        Assert.Equal("blog", Assert.IsType<Payload>(values[1]).Name);
    }

    [Fact]
    public void Bind_ReadsEnumFromQuery()
    {
        var values = Bind(new { status = "Auditing" }, null, (Action<ArticlePublishStatus>)Status);

        Assert.Equal(ArticlePublishStatus.Auditing, Assert.IsType<ArticlePublishStatus>(values[0]));
    }

    [Fact]
    public void Bind_ReadsDateFromQuery()
    {
        var values = Bind(new { when = "2026-12-10T20:00:00" }, null, (Action<DateTime>)When);

        Assert.Equal(new DateTime(2026, 12, 10, 20, 0, 0), Assert.IsType<DateTime>(values[0]));
    }

    [Fact]
    public void Bind_ReturnsNullWhenScalarMissing()
    {
        var values = Bind(new { }, null, (Action<string>)Scalar);

        Assert.Null(values[0]);
    }

    [Fact]
    public void Bind_ReturnsEmptyArrayWhenNoParameters()
    {
        var values = Bind(null, null, (Action)NoArgs);

        Assert.Empty(values);
    }

    [Fact]
    public void Bind_AcceptsJObjectEnvelope()
    {
        var query = JObject.Parse("""{"articleId":"a-1001"}""");

        var values = Bind(query, null, (Action<string>)Scalar);

        Assert.Equal("a-1001", values[0]);
    }

    [Fact]
    public void SerializeParameters_KeepsQueryAndBodyChannels()
    {
        var model = Envelope(new { articleId = "a-1001" }, new { name = "blog" });

        var node = JObject.Parse(MQParameterBinder.SerializeParameters(model, Settings));

        Assert.Equal("a-1001", node["query"]!["articleId"]!.Value<string>());
        Assert.Equal("blog", node["body"]!["name"]!.Value<string>());
    }

    private static object[] Bind(object? query, object? body, Delegate action)
        => MQParameterBinder.Bind(Envelope(query, body), action.Method.GetParameters(), Settings);

    private static MQMessageModel Envelope(object? query, object? body) => new()
    {
        ProduceTime = DateTime.Now,
        RemoteIPAddr = "127.0.0.1",
        Query = query!,
        Body = body!
    };
}
