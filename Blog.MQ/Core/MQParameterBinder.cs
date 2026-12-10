using System.Reflection;
using Blog.MQ.Functional;
using Blog.MQ.Model.DTO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Blog.MQ.Core;

/// <summary>
/// 把消息信封中的标量/对象载荷绑定到动作参数。
/// </summary>
public static class MQParameterBinder
{
    public static object[] Bind(MQMessageModel model, ParameterInfo[] parameters, JsonSerializerSettings settings)
    {
        var values = new object[parameters.Length];
        if (parameters.Length == 0)
        {
            return values;
        }

        var body = (JObject?)JsonConvert.DeserializeObject(JsonConvert.SerializeObject(model.Body), settings);
        var query = (JObject?)JsonConvert.DeserializeObject(JsonConvert.SerializeObject(model.Query), settings);
        var serializer = JsonSerializer.Create(settings);

        for (var i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].ParameterType.IsBaseType())
            {
                var token = query?[parameters[i].Name!];
                values[i] = token?.ToObject(parameters[i].ParameterType, serializer)!;
            }
            else
            {
                values[i] = body?.ToObject(parameters[i].ParameterType, serializer)!;
            }
        }

        return values;
    }

    public static string SerializeParameters(MQMessageModel model, JsonSerializerSettings settings)
        => JsonConvert.SerializeObject(
            new MessageParameters { Query = model.Query, Body = model.Body },
            settings);
}
