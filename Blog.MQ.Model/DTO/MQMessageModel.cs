using Newtonsoft.Json;

namespace Blog.MQ.Model.DTO;

[JsonObject(MemberSerialization.OptIn)]
public class MQMessageModel : MessageParameters
{
    [JsonProperty]
    public DateTime ProduceTime { get; set; }
    [JsonProperty]
    public string RemoteIPAddr{ get; set; }
}