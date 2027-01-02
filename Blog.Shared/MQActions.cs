namespace Blog.Shared;

public static class MQActions
{
    public const string ArticleQueue = "Article";
    public const string ArticleAuditAction = "Article.Audit";
    public const string NotificationQueue = "Notification";
    public const string NotificationMakeAction = "Notification.Make";
    public const string MessageQueue = "Message";
    public const string MessageCheckUserActionMessage = "Message.CheckUserActionMessage";
    public const string MessageCreateUserActionMessage  = "Message.CreateUserActionMessage";
    public const string MessageCreateCommentMessage = "Message.CreateCommentMessage";
    public const string SendChatMessage = "Message.SendChatMessage";
}