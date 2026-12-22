import request, { type BasePageQuery, type PageResult } from '../modules/Request';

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
    isAuthor: boolean;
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
    subCommentsPage?: PageResult<ArticleCommentBaseVO>;
}

export interface ArticleCommentDTO {
    articleId: string;
    userId: number;
    content: string;
    rootId: number;
    commentToId?: number | null;
    referenceCommentContent?: string;
}

export function GetArticleComments(query: ArticleCommentQuery) {
    return request.get('/api/Article/GetArticleComments', { params: query });
}

export function WriteComment(comment: ArticleCommentDTO) {
    return request.post('/api/Article/WriteComment', comment);
}
