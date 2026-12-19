import request, { type BasePageQuery } from '../modules/Request';

export interface ArticleCommentQuery extends BasePageQuery {
    articleId: string;
    rootCommentId?: number;
    userId: number;
}

export interface ArticleCommentBaseVO {
    articleId: string;
    commentId: number;
    commentToId?: number | null;
    commentToUserName?: string | null;
    commentToUserId: number;
    commentContent: string;
    commentUserName: string;
    commentUserAvatar: string;
    commentUserId: number;
    likeCount: number;
    dislikeCount: number;
    commentResponseCount: number;
    liked: boolean;
    disliked: boolean;
    commentRootId: number;
    commentTime?: string | null;
}

export interface ArticleCommentVO extends ArticleCommentBaseVO {
    subComments: ArticleCommentBaseVO[];
}

export interface ArticleCommentDTO {
    articleId: string;
    userId: number;
    content: string;
    rootId: number;
    commentToId?: number | null;
}

export function GetArticleComments(query: ArticleCommentQuery) {
    return request.get('/api/Article/GetArticleComments', { params: query });
}

export function WriteComment(comment: ArticleCommentDTO) {
    return request.post('/api/Article/WriteComment', comment);
}
