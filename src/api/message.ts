import request, { type BasePageQuery } from '../modules/Request';

export const MessageType = {
    Comment: 1,
    GetLikeOrDislike: 2,
    MessageTrans: 3,
    ArticleCollected: 4,
    System: 5,
    GetFollowedOrNot: 6,
    At: 7
} as const;

export type MessageType = (typeof MessageType)[keyof typeof MessageType];

export const MessageTypeLabels: Record<MessageType, string> = {
    [MessageType.Comment]: '评论',
    [MessageType.GetLikeOrDislike]: '点赞与踩',
    [MessageType.MessageTrans]: '我的消息',
    [MessageType.ArticleCollected]: '收藏',
    [MessageType.System]: '系统通知',
    [MessageType.GetFollowedOrNot]: '关注消息',
    [MessageType.At]: '@我的'
};

export interface MessageItem {
    messageId: number;
    type?: MessageType | string | number;
    notificationDetailType?: number;
    actionDesc?: string;
    title?: string;
    content?: string;
    senderId?: number;
    senderName?: string;
    senderAvatar?: string;
    articleId?: string;
    articleTitle?: string;
    referenceContent?: string;
    isRead: boolean;
    createTime: string;
}

export interface UserActionMessageQuery extends BasePageQuery {
    userId: number;
    notificationType: MessageType;
}

export function GetUnreadMessageCount() {
    return request.get('api/Message/GetUnreadMessageCount');
}

export function GetUserActionMessages(query: UserActionMessageQuery) {
    return request.get('api/Message/GetUserActionMessages', { params: query });
}

export interface MakeMessageReadParams {
    id: number;
    type: MessageType | string | number;
}

export function MakeMessageRead(params: MakeMessageReadParams) {
    return request.put('api/Message/MakeMessageRead', params);
}

export function MakeAllMessageRead(userId: number) {
    return request.post(`api/Message/MakeAllMessageRead/${userId}`);
}

export function RemoveMessage(messageId: number) {
    return request.delete(`api/Message/RemoveMessage/${messageId}`);
}
