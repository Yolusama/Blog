
using Newtonsoft.Json;

namespace Blog.MQ.Model.DTO;

[JsonObject(MemberSerialization.OptIn)]
public class MessageParameters
{
    [JsonProperty]
    public object Body { get; set; }
    [JsonProperty]
    public object Query { get; set; }
}