import request, { type BasePageQuery } from '../modules/Request';

export const MessageType = {
    Comment: 1,
    GetLikeOrDislike: 2,
    MessageTrans: 3,
    ArticleCollected: 4,
    System: 5,
    GetFollowedOrNot: 6
} as const;

export type MessageType = (typeof MessageType)[keyof typeof MessageType];

export const MessageTypeLabels: Record<MessageType, string> = {
    [MessageType.Comment]: '评论',
    [MessageType.GetLikeOrDislike]: '点赞与踩',
    [MessageType.MessageTrans]: '我的消息',
    [MessageType.ArticleCollected]: '收藏',
    [MessageType.System]: '系统通知',
    [MessageType.GetFollowedOrNot]: '关注消息'
};

export interface MessageItem {
    messageId: number;
    type: MessageType;
    title?: string;
    content?: string;
    senderId?: number;
    senderName?: string;
    senderAvatar?: string;
    articleId?: string;
    isRead: boolean;
    createTime: string;
}

export interface MessageQuery extends BasePageQuery {
    // 不传时查询全部类型
    type?: MessageType;
}

export function GetUnreadMessageCount() {
    return request.get('api/Message/GetUnreadMessageCount');
}

export function GetMessages(query: MessageQuery) {
    return request.get('api/Message/GetMessages', { params: query });
}

export function MarkMessageRead(messageId: number) {
    return request.put(`api/Message/MarkMessageRead/${messageId}`);
}

export function MarkAllMessagesRead(type?: MessageType) {
    return request.put('api/Message/MarkAllMessagesRead', undefined, {
        params: { type }
    });
}
