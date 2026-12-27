import request from "../modules/Request"

export const NotificationType = {
    Comment: 1,
    GetLikeOrDislike: 2,
    MessageTrans: 3,
    ArticleCollected: 4,
    System: 5,
    GetFollowedOrNot: 6,
    At: 7,
} as const

export type NotificationType = (typeof NotificationType)[keyof typeof NotificationType]

export function GetUnreadNotificationCount(userId: number)
{
    return request.get(`api/Notification/GetUnreadNotificationCount/${userId}`);
}

export function CheckNotifications(userId: number,type?:NotificationType)
{
    return request.patch(`api/Notification/CheckNotifications/${userId}`,{},{
        params:{type}
    });
}