import { ElMessage } from 'element-plus';
import { CollectArticle, LikeOrDislike, LikeOrDislikeArticle } from '../api/article.ts';

/** 列表项中参与点赞/点踩/收藏交互的字段 */
export interface ArticleInteractionTarget {
    articleId: string;
    liked?: boolean;
    disliked?: boolean;
    collected?: boolean;
    likeCount: number;
    dislikeCount?: number;
    collectCount: number;
}

// 同一篇文章的同类操作在响应返回前不重复提交
const pending = new Set<string>();

function shift(count: number | undefined, delta: number) {
    return Math.max(0, (count ?? 0) + delta);
}

async function guard(key: string, action: () => Promise<void>) {
    if (pending.has(key)) return;
    pending.add(key);
    try {
        await action();
    } catch (error) {
        ElMessage.error(error instanceof Error ? error.message : '操作失败');
    } finally {
        pending.delete(key);
    }
}

/** 切换点赞：已赞再点即取消，点赞会抵消此前的点踩 */
export function toggleArticleLike(target: ArticleInteractionTarget) {
    return guard(`${target.articleId}:like`, async () => {
        const toCancel = Boolean(target.liked);
        const res = await LikeOrDislikeArticle(target.articleId, LikeOrDislike.Like, toCancel);
        if (!res.success) {
            ElMessage.error(res.message);
            return;
        }
        target.liked = !toCancel;
        target.likeCount = shift(target.likeCount, toCancel ? -1 : 1);
        if (!toCancel && target.disliked) {
            target.disliked = false;
            target.dislikeCount = shift(target.dislikeCount, -1);
        }
    });
}

/** 切换点踩：已踩再点即取消，点踩会抵消此前的点赞 */
export function toggleArticleDislike(target: ArticleInteractionTarget) {
    return guard(`${target.articleId}:dislike`, async () => {
        const toCancel = Boolean(target.disliked);
        const res = await LikeOrDislikeArticle(target.articleId, LikeOrDislike.Dislike, toCancel);
        if (!res.success) {
            ElMessage.error(res.message);
            return;
        }
        target.disliked = !toCancel;
        target.dislikeCount = shift(target.dislikeCount, toCancel ? -1 : 1);
        if (!toCancel && target.liked) {
            target.liked = false;
            target.likeCount = shift(target.likeCount, -1);
        }
    });
}

/** 切换收藏，后端按 toCollect 直接写入目标状态 */
export function toggleArticleCollect(target: ArticleInteractionTarget) {
    return guard(`${target.articleId}:collect`, async () => {
        const collected = !target.collected;
        const res = await CollectArticle(target.articleId, collected);
        if (!res.success) {
            ElMessage.error(res.message);
            return;
        }
        target.collected = collected;
        target.collectCount = shift(target.collectCount, collected ? 1 : -1);
        ElMessage.info(collected ? '已收藏' : '已取消收藏');
    });
}
