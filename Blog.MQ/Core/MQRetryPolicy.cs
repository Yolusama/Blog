using System.Text;

namespace Blog.MQ.Core;

/// <summary>
/// 消息重试的计数约定：计数保存在消息头中，随重投一起传递。
/// </summary>
internal static class MQRetryPolicy
{
    internal const int MaxRetryCount = 10;
    internal const string RetryCountHeader = "x-retry-count";

    internal static int GetRetryCount(IDictionary<string, object?>? headers)
    {
        if (headers is null || !headers.TryGetValue(RetryCountHeader, out var value))
        {
            return 0;
        }

        return value switch
        {
            byte[] bytes when int.TryParse(Encoding.UTF8.GetString(bytes), out var parsed) => parsed,
            int intValue => intValue,
            long longValue => (int)longValue,
            string stringValue when int.TryParse(stringValue, out var parsed) => parsed,
            _ => 0
        };
    }
}
