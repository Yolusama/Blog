using System.Reflection;
using Blog.MQ.Core.Attributes;

namespace Blog.MQ.Core;

/// <summary>
/// 从控制器/动作的命名与特性推导路由要素，供注册与消费两处共用。
/// </summary>
internal static class MQRouting
{
    private const string ControllerSuffix = "Controller";

    internal static string ResolvePattern(Type controllerType, MQControllerAttribute? attribute = null)
    {
        attribute ??= controllerType.GetCustomAttribute<MQControllerAttribute>();
        var pattern = attribute?.Pattern;
        return string.IsNullOrEmpty(pattern)
            ? TrimControllerSuffix(controllerType.Name)
            : pattern;
    }

    internal static string ResolveQueue(Type controllerType, MQControllerAttribute? attribute = null)
    {
        attribute ??= controllerType.GetCustomAttribute<MQControllerAttribute>();
        var queue = attribute?.QueueName;
        return string.IsNullOrEmpty(queue)
            ? TrimControllerSuffix(controllerType.Name)
            : queue;
    }

    internal static string ResolveRouteKey(string pattern, MethodInfo action, MQActionAttribute? attribute = null)
    {
        attribute ??= action.GetCustomAttribute<MQActionAttribute>();
        var route = attribute?.Route;
        return $"{pattern}.{(string.IsNullOrEmpty(route) ? action.Name : route)}";
    }

    private static string TrimControllerSuffix(string name)
        => name.EndsWith(ControllerSuffix, StringComparison.Ordinal)
            ? name[..^ControllerSuffix.Length]
            : name;
}
