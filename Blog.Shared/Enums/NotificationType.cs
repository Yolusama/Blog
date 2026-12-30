namespace Blog.Shared.Enums;

/// <summary>
/// 通知大类
/// </summary>
public enum NotificationType
{
    Comment = 1,GetLikeOrDislike, MessageTrans, ArticleCollected, System,GetFollowedOrNot,At
}
/// <summary>
/// 通知详细类型
/// </summary>
public enum NotificationTypeDetail
{
    ArticleComment  = 1,CommentResponse,Like,Dislike,Follow,UnFollow,Collect,UnCollect,System,At,
    Unfollow,CommentLike,CommentDislike,Messaging
}
