using Blog.MQ.Core;

namespace Blog.MQ.UnitTest.Core;

public class MQRetryPolicyTests
{
    [Fact]
    public void GetRetryCount_ReturnsZeroWhenHeadersMissing()
        => Assert.Equal(0, MQRetryPolicy.GetRetryCount(null));

    [Fact]
    public void GetRetryCount_ReturnsZeroWhenHeaderMissing()
        => Assert.Equal(0, MQRetryPolicy.GetRetryCount(new Dictionary<string, object?>()));

    [Fact]
    public void GetRetryCount_ReadsByteArray()
        => Assert.Equal(3, MQRetryPolicy.GetRetryCount(Headers("3"u8.ToArray())));

    [Fact]
    public void GetRetryCount_ReadsInt()
        => Assert.Equal(4, MQRetryPolicy.GetRetryCount(Headers(4)));

    [Fact]
    public void GetRetryCount_ReadsLong()
        => Assert.Equal(5, MQRetryPolicy.GetRetryCount(Headers(5L)));

    [Fact]
    public void GetRetryCount_ReadsString()
        => Assert.Equal(6, MQRetryPolicy.GetRetryCount(Headers("6")));

    [Fact]
    public void GetRetryCount_ReturnsZeroForUnknownType()
        => Assert.Equal(0, MQRetryPolicy.GetRetryCount(Headers(new object())));

    [Fact]
    public void GetRetryCount_ReturnsZeroForInvalidPayload()
        => Assert.Equal(0, MQRetryPolicy.GetRetryCount(Headers("not-a-number"u8.ToArray())));

    [Fact]
    public void MaxRetryCount_IsTen()
        => Assert.Equal(10, MQRetryPolicy.MaxRetryCount);

    private static Dictionary<string, object?> Headers(object value)
        => new() { [MQRetryPolicy.RetryCountHeader] = value };
}
