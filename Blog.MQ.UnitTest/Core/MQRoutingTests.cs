using System.Reflection;
using Blog.MQ.Core;
using Blog.MQ.Core.Attributes;

namespace Blog.MQ.UnitTest.Core;

public class MQRoutingTests
{
    [MQController]
    private class ArticleController
    {
    }

    [MQController(Pattern = "custom-pattern", QueueName = "custom-queue")]
    private class CustomController
    {
    }

    private class PlainHandler
    {
    }

    [MQController]
    private class ActionContainerController
    {
        [MQAction]
        public void Audit()
        {
        }

        [MQAction(Route = "custom-route")]
        public void Publish()
        {
        }
    }

    [Fact]
    public void ResolvePattern_TrimsControllerSuffixByDefault()
        => Assert.Equal("Article", MQRouting.ResolvePattern(typeof(ArticleController)));

    [Fact]
    public void ResolveQueue_TrimsControllerSuffixByDefault()
        => Assert.Equal("Article", MQRouting.ResolveQueue(typeof(ArticleController)));

    [Fact]
    public void ResolvePattern_KeepsNameWithoutSuffix()
        => Assert.Equal("PlainHandler", MQRouting.ResolvePattern(typeof(PlainHandler)));

    [Fact]
    public void ResolvePattern_PrefersAttributeValue()
        => Assert.Equal("custom-pattern", MQRouting.ResolvePattern(typeof(CustomController)));

    [Fact]
    public void ResolveQueue_PrefersAttributeValue()
        => Assert.Equal("custom-queue", MQRouting.ResolveQueue(typeof(CustomController)));

    [Fact]
    public void ResolveRouteKey_UsesActionNameByDefault()
        => Assert.Equal("ActionContainer.Audit",
            MQRouting.ResolveRouteKey("ActionContainer", GetAction(nameof(ActionContainerController.Audit))));

    [Fact]
    public void ResolveRouteKey_PrefersAttributeRoute()
        => Assert.Equal("ActionContainer.custom-route",
            MQRouting.ResolveRouteKey("ActionContainer", GetAction(nameof(ActionContainerController.Publish))));

    private static MethodInfo GetAction(string name)
        => typeof(ActionContainerController).GetMethod(name, BindingFlags.Instance | BindingFlags.Public)!;
}
