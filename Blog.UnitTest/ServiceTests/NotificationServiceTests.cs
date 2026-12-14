using Blog.Application.Services.CommonDomain;
using Blog.Application.Services.Interfaces.CommonDomain;
using Blog.Application.Services.UserDomain.Configuration;
using Blog.Domain.CommonDomain;
using Blog.Domain.CommonDomain.DTO;
using Blog.Infrastructure.Interfaces;
using Blog.Shared;
using Blog.Shared.Enums;
using Blog.Shared.Functional;
using Blog.UnitTest.TestSupport;
using Moq;

namespace Blog.UnitTest.ServiceTests;

/// <summary>
/// 应用服务测试示例：以 Mock 替换仓储与消息发布器，验证用例的编排与分支结果，
/// 不接触数据库、Redis、RabbitMQ 等外部依赖。
/// </summary>
public class NotificationServiceTests
{
    private readonly Mock<IRepository<Notification, long>> _repository = new();
    private readonly Mock<IMQProducer> _producer = new();
    private readonly Mock<IWebSocketService> _webSocketService = new();
    private readonly RabbitMQConfig _config = new() { ClientProvideName = "test-exchange" };

    private NotificationService CreateService() => new(_repository.Object, _producer.Object, _config, _webSocketService.Object);

    private static List<Notification> SampleNotifications() =>
    [
        new() { ReceiverId = 1, IsRead = false, Type = NotificationType.Comment.IntValue(), Content = "a" },
        new() { ReceiverId = 1, IsRead = false, Type = NotificationType.Comment.IntValue(), Content = "b" },
        new() { ReceiverId = 1, IsRead = false, Type = NotificationType.GetLikeOrDislike.IntValue(), Content = "c" },
        new() { ReceiverId = 1, IsRead = true, Type = NotificationType.Comment.IntValue(), Content = "d" },
        new() { ReceiverId = 2, IsRead = false, Type = NotificationType.Comment.IntValue(), Content = "e" }
    ];

    [Fact]
    public async Task GetNotificationUnredCount_CountsOnlyUnreadOfTargetUser()
    {
        _repository.Setup(r => r.NoTracking).Returns(SampleNotifications().AsAsyncQueryable());
        var service = CreateService();

        var count = await service.GetNotificationUnredCount(1);

        Assert.Equal(3L, count);
    }

    [Fact]
    public async Task GetNotificationTabCount_GroupsUnreadByType()
    {
        _repository.Setup(r => r.NoTracking).Returns(SampleNotifications().AsAsyncQueryable());
        var service = CreateService();

        var tabs = await service.GetNotificationTabCount(1);

        Assert.Equal(2, tabs.Count);
        Assert.Equal(2, tabs.Single(t => t.NotificationType == NotificationType.Comment.IntValue()).Count);
        Assert.Equal(1, tabs.Single(t => t.NotificationType == NotificationType.GetLikeOrDislike.IntValue()).Count);
    }

    [Fact]
    public async Task MakeNotification_DelegatesToProducerWithDeclaredQueueAndAction()
    {
        var model = new MQMessageModel<NotificationDTO>();
        var service = CreateService();

        await service.MakeNotification(model);

        _producer.Verify(p => p.Produce(
            MQActions.NotificationQueue,
            _config.ClientProvideName,
            MQActions.NotificationMakeAction,
            model), Times.Once);
    }

    [Fact]
    public async Task NotifyNewNotification_DelegatesToWebSocketService()
    {
        var service = CreateService();

        await service.NotifyNewNotification(1);

        _webSocketService.Verify(w => w.NotifyNewNotification(1), Times.Once);
    }
}
