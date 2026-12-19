<template>
    <section id="comments" class="comments-section" aria-labelledby="comments-title">
        <header class="comments-header">
            <h2 id="comments-title">评论</h2>
            <span class="comments-count">{{ comments.total }}</span>
        </header>

        <CommentComposer
            v-model="commentDraft"
            class="top-composer"
            :submitting="submitting"
            @submit="submitComment"
        />

        <div v-if="loading && !comments.data.length" class="comments-state">评论加载中...</div>
        <div v-else-if="loadError && !comments.data.length" class="comments-state comments-error">
            评论加载失败，请重试
            <el-button link type="primary" @click="loadComments(1)">重试</el-button>
        </div>
        <div v-else-if="!loading && !loadError && comments.total === 0" class="comments-state">暂无评论</div>

        <ul v-if="comments.data.length" class="comment-list">
            <li v-for="comment in comments.data" :key="comment.commentId" class="comment-item">
                <el-avatar :size="44" :src="avatarUrl(comment.commentUserAvatar)" class="comment-avatar">
                    {{ (comment.commentUserName || '?').slice(0, 1) }}
                </el-avatar>
                <div class="comment-main">
                    <div class="comment-author">{{ comment.commentUserName || '匿名用户' }}</div>
                    <p class="comment-content">{{ comment.commentContent }}</p>
                    <div class="comment-meta">
                        <time>{{ formatCommentTime(comment.commentTime) }}</time>
                        <span class="comment-reaction" :class="{ 'is-active': comment.liked }" title="点赞">
                            <ThumbUpIcon />
                            {{ FormatCount(comment.likeCount) }}
                        </span>
                        <span class="comment-reaction" :class="{ 'is-active': comment.disliked }" title="点踩">
                            <ThumbDownIcon />
                            {{ FormatCount(comment.dislikeCount) }}
                        </span>
                        <button class="comment-reply" type="button" @click="replyToComment(comment)">回复</button>
                    </div>

                    <template v-if="comment.commentResponseCount > 0">
                        <div v-if="!isExpanded(comment) && getPreviewComments(comment).length"
                            class="subcomment-preview">
                            <p v-for="reply in getPreviewComments(comment)" :key="reply.commentId">
                                <span class="preview-author">{{ reply.commentUserName || '匿名用户' }}</span>
                                {{ reply.commentContent }}
                            </p>
                        </div>
                        <button class="replies-toggle" type="button" @click="toggleReplies(comment)">
                            {{ isExpanded(comment) ? '收起回复' : `共${comment.commentResponseCount}条回复，点击查看` }}
                        </button>

                        <div v-if="isExpanded(comment)" class="subcomment-list">
                            <div v-if="getChildState(comment).loading && getChildState(comment).page.page === 0"
                                class="subcomment-state">回复加载中...</div>
                            <div v-else-if="getChildState(comment).error && getChildState(comment).page.page === 0"
                                class="subcomment-state subcomment-error">
                                回复加载失败
                                <el-button link type="primary" @click="loadSubComments(comment, 1)">重试</el-button>
                            </div>

                            <template v-for="reply in getChildState(comment).page.data" :key="reply.commentId">
                                <article class="subcomment-item">
                                    <el-avatar :size="30" :src="avatarUrl(reply.commentUserAvatar)" class="subcomment-avatar">
                                        {{ (reply.commentUserName || '?').slice(0, 1) }}
                                    </el-avatar>
                                    <div class="subcomment-main">
                                        <div class="subcomment-line">
                                            <span class="subcomment-author">{{ reply.commentUserName || '匿名用户' }}</span>
                                            <span v-if="reply.commentToId != null" class="reply-target">
                                                回复
                                                <a v-if="reply.commentToUserId > 0"
                                                    :href="profileUrl(reply.commentToUserId)" target="_blank"
                                                    rel="noopener noreferrer">
                                                    @{{ reply.commentToUserName || '用户' }}
                                                </a>
                                                <span v-else>@{{ reply.commentToUserName || '用户' }}</span>
                                            </span>
                                            <span class="subcomment-content">{{ reply.commentContent }}</span>
                                        </div>
                                        <div class="comment-meta subcomment-meta">
                                            <time>{{ formatCommentTime(reply.commentTime) }}</time>
                                            <span class="comment-reaction" :class="{ 'is-active': reply.liked }"
                                                title="点赞">
                                                <ThumbUpIcon />
                                                {{ FormatCount(reply.likeCount) }}
                                            </span>
                                            <span class="comment-reaction" :class="{ 'is-active': reply.disliked }"
                                                title="点踩">
                                                <ThumbDownIcon />
                                                {{ FormatCount(reply.dislikeCount) }}
                                            </span>
                                            <button class="comment-reply" type="button"
                                                @click="replyToSubComment(comment, reply)">回复</button>
                                        </div>
                                    </div>
                                </article>
                                <CommentComposer
                                    v-if="isReplying(comment.commentId, reply.commentId)"
                                    v-model="replyDraft"
                                    class="reply-composer subcomment-reply-composer"
                                    :placeholder="replyPlaceholder"
                                    submit-label="发布"
                                    :submitting="replySubmitting"
                                    autofocus
                                    @submit="submitReply"
                                />
                            </template>

                            <div v-if="getChildState(comment).page.page > 0"
                                v-load-more="() => loadMoreSubComments(comment)" class="infinite-sentinel subcomment-sentinel">
                                <span v-if="getChildState(comment).error" class="subcomment-error">
                                    加载失败
                                    <el-button link type="primary"
                                        @click.stop="loadSubComments(comment, getChildState(comment).page.page + 1)">
                                        重试
                                    </el-button>
                                </span>
                                <span v-else-if="getChildState(comment).loading">回复加载中...</span>
                                <span v-else-if="getChildState(comment).page.data.length < getChildState(comment).page.total">
                                    滚动加载更多回复
                                </span>
                                <span v-else>没有更多了</span>
                            </div>
                        </div>
                    </template>

                    <CommentComposer
                        v-if="isReplying(comment.commentId, comment.commentId)"
                        v-model="replyDraft"
                        class="reply-composer root-reply-composer"
                        :placeholder="replyPlaceholder"
                        submit-label="发布"
                        :submitting="replySubmitting"
                        autofocus
                        @submit="submitReply"
                    />
                </div>
            </li>
        </ul>

        <div v-if="comments.data.length"
            v-load-more="loadMoreComments" class="infinite-sentinel">
            <span v-if="rootLoadMoreError" class="comments-error">
                加载失败
                <el-button link type="primary" @click.stop="retryMoreComments">重试</el-button>
            </span>
            <span v-else-if="loading">评论加载中...</span>
            <span v-else-if="hasMoreComments">滚动加载更多评论</span>
            <span v-else>没有更多了</span>
        </div>
    </section>
</template>

<script setup lang="ts">
import { computed, ref, watch, type Directive } from 'vue';
import { ElMessage } from 'element-plus';
import { GetArticleComments, WriteComment } from '../api/comment';
import type { ArticleCommentBaseVO, ArticleCommentQuery, ArticleCommentVO } from '../api/comment';
import { getSource, type Pagination } from '../modules/Request';
import { FormatCount } from '../modules/Common';
import type { User } from '../api/user';
import stateStorage from '../modules/StateStorage';
import CommentComposer from './CommentComposer.vue';
import ThumbDownIcon from './icons/ThumbDownIcon.vue';
import ThumbUpIcon from './icons/ThumbUpIcon.vue';

interface ChildCommentState {
    page: Pagination<ArticleCommentBaseVO>;
    loading: boolean;
    error: boolean;
    loaded: boolean;
    requestId: number;
}

const loadMoreHandlers = new WeakMap<HTMLElement, () => void>();
const loadMoreObservers = new WeakMap<HTMLElement, IntersectionObserver>();
const vLoadMore: Directive<HTMLElement, () => void> = {
    mounted(element, binding) {
        loadMoreHandlers.set(element, binding.value);
        const observer = new IntersectionObserver((entries) => {
            if (entries.some((entry) => entry.isIntersecting)) {
                loadMoreHandlers.get(element)?.();
            }
        });
        loadMoreObservers.set(element, observer);
        observer.observe(element);
    },
    updated(element, binding) {
        loadMoreHandlers.set(element, binding.value);
        const observer = loadMoreObservers.get(element);
        if (observer) {
            observer.unobserve(element);
            observer.observe(element);
        }
    },
    unmounted(element) {
        loadMoreObservers.get(element)?.disconnect();
        loadMoreObservers.delete(element);
        loadMoreHandlers.delete(element);
    },
};

const props = defineProps<{
    articleId: string;
}>();

interface ReplyTarget {
    rootId: number;
    commentToId: number;
    userName: string;
}

const commentDraft = ref('');
const submitting = ref(false);
const replyTarget = ref<ReplyTarget | null>(null);
const replyDraft = ref('');
const replySubmitting = ref(false);
const replyPlaceholder = computed(() => `回复 @${replyTarget.value?.userName ?? ''}：`);

const query = ref<ArticleCommentQuery>({
    articleId: props.articleId,
    page: 1,
    pageSize: 10,
    userId: stateStorage.get<User>('User')?.userId ?? 0,
});
const comments = ref<Pagination<ArticleCommentVO>>({
    page: 1,
    pageSize: 10,
    total: 0,
    data: [],
});
const childStates = ref<Record<string, ChildCommentState>>({});
const expandedComments = ref<Record<string, boolean>>({});
const loading = ref(false);
const loadError = ref(false);
const rootLoadMoreError = ref(false);
const hasMoreComments = computed(() => comments.value.data.length < comments.value.total);
let requestId = 0;

watch(() => props.articleId, (articleId) => {
    query.value = { ...query.value, articleId, page: 1 };
    comments.value = { page: 1, pageSize: query.value.pageSize, total: 0, data: [] };
    childStates.value = {};
    expandedComments.value = {};
    rootLoadMoreError.value = false;
    commentDraft.value = '';
    closeReply();
    void loadComments(1);
}, { immediate: true });

async function loadComments(page: number) {
    const currentQuery = { ...query.value, page, pageSize: 10 };
    const currentRequestId = ++requestId;
    loading.value = true;
    if (page === 1) {
        loadError.value = false;
    } else {
        rootLoadMoreError.value = false;
    }
    try {
        const result = await GetArticleComments(currentQuery);
        if (currentRequestId !== requestId) return;
        if (!result.success) {
            if (comments.value.data.length) {
                rootLoadMoreError.value = true;
            } else {
                loadError.value = true;
            }
            ElMessage.error(result.message);
            return;
        }

        const data = result.data as Pagination<ArticleCommentVO> | undefined;
        if (!isPagination(data) || (data.total > 0 && data.data.length === 0)) {
            throw new Error('根评论接口返回的数据格式无效');
        }
        const existingIds = new Set(comments.value.data.map((comment) => comment.commentId));
        const newComments = page === 1
            ? data.data
            : data.data.filter((comment) => !existingIds.has(comment.commentId));
        comments.value = {
            ...data,
            page: data.page,
            pageSize: 10,
            data: page === 1 ? newComments : [...comments.value.data, ...newComments],
        };
        query.value = { ...query.value, page: data.page, pageSize: 10 };
        const newChildStates = Object.fromEntries(data.data.map((comment) => {
            const preview = Array.isArray(comment.subComments) ? comment.subComments.slice(0, 3) : [];
            return [String(comment.commentId), {
                page: {
                    page: 0,
                    pageSize: 20,
                    total: comment.commentResponseCount,
                    data: preview,
                },
                loading: false,
                error: false,
                loaded: false,
                requestId: 0,
            }];
        }));
        childStates.value = page === 1
            ? newChildStates
            : { ...childStates.value, ...newChildStates };
        rootLoadMoreError.value = false;
    } catch (error) {
        if (currentRequestId !== requestId) return;
        if (comments.value.data.length) {
            rootLoadMoreError.value = true;
        } else {
            loadError.value = true;
        }
        ElMessage.error(error instanceof Error ? error.message : '评论加载失败');
    } finally {
        if (currentRequestId === requestId) {
            loading.value = false;
        }
    }
}

function loadMoreComments() {
    if (loading.value || rootLoadMoreError.value || !hasMoreComments.value) return;
    void loadComments(comments.value.page + 1);
}

function retryMoreComments() {
    if (loading.value || !hasMoreComments.value) return;
    void loadComments(comments.value.page + 1);
}

function isPagination<T>(value: unknown): value is Pagination<T> {
    if (!value || typeof value !== 'object') return false;
    const page = value as Pagination<T>;
    return Array.isArray(page.data) && typeof page.total === 'number'
        && typeof page.page === 'number' && typeof page.pageSize === 'number';
}

function getChildState(comment: ArticleCommentVO) {
    return childStates.value[String(comment.commentId)] ?? {
        page: { page: 0, pageSize: 20, total: 0, data: [] },
        loading: false,
        error: false,
        loaded: false,
        requestId: 0,
    };
}

function isExpanded(comment: ArticleCommentVO) {
    return Boolean(expandedComments.value[String(comment.commentId)]);
}

function getPreviewComments(comment: ArticleCommentVO) {
    return Array.isArray(comment.subComments) ? comment.subComments.slice(0, 3) : [];
}

function toggleReplies(comment: ArticleCommentVO) {
    const key = String(comment.commentId);
    if (expandedComments.value[key]) {
        expandedComments.value[key] = false;
        return;
    }
    expandedComments.value[key] = true;
    const state = getChildState(comment);
    if (!state.loaded) {
        void loadSubComments(comment);
    }
}

async function loadSubComments(comment: ArticleCommentVO, page = 1) {
    const state = getChildState(comment);
    if (state.loading) return;
    if (page > 1 && state.page.data.length >= state.page.total) return;
    const currentRequestId = ++state.requestId;
    state.loading = true;
    state.error = false;
    try {
        const result = await GetArticleComments({
            ...query.value,
            page,
            pageSize: 20,
            rootCommentId: comment.commentId,
        });
        if (currentRequestId !== state.requestId) return;
        if (!result.success) {
            state.error = true;
            ElMessage.error(result.message);
            return;
        }

        const data = result.data as Pagination<ArticleCommentBaseVO> | undefined;
        if (!isPagination(data) || (data.total > 0 && data.data.length === 0)) {
            throw new Error('子评论接口返回的数据格式无效');
        }
        const existingIds = new Set(state.page.data.map((reply) => reply.commentId));
        const replies = page === 1
            ? data.data
            : data.data.filter((reply) => !existingIds.has(reply.commentId));
        state.page = {
            ...data,
            page: data.page,
            pageSize: 20,
            data: page === 1 ? replies : [...state.page.data, ...replies],
        };
        if (page === 1) {
            comment.commentResponseCount = data.total;
            comment.subComments = data.data.slice(0, 3);
        }
        state.loaded = true;
    } catch (error) {
        if (currentRequestId !== state.requestId) return;
        state.error = true;
        ElMessage.error(error instanceof Error ? error.message : '回复加载失败');
    } finally {
        if (currentRequestId === state.requestId) {
            state.loading = false;
        }
    }
}

function loadMoreSubComments(comment: ArticleCommentVO) {
    const state = getChildState(comment);
    if (state.loading || state.error || state.page.data.length >= state.page.total) return;
    void loadSubComments(comment, Math.max(1, state.page.page + 1));
}

function avatarUrl(value?: string | null) {
    if (!value) return undefined;
    if (/^(https?:)?\/\//.test(value) || value.startsWith('data:') || value.startsWith('blob:')) {
        return value;
    }
    return getSource(value.replace(/^\/+/, ''), 'Images');
}

function profileUrl(userId: number) {
    return `/user/profile?userId=${encodeURIComponent(String(userId))}`;
}

function formatCommentTime(value?: string | null) {
    if (!value) return '';
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return '';
    const pad = (part: number) => String(part).padStart(2, '0');
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())} ${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

function isReplying(rootId: number, commentToId: number) {
    return replyTarget.value?.rootId === rootId && replyTarget.value?.commentToId === commentToId;
}

function toggleReplyTarget(target: ReplyTarget) {
    if (isReplying(target.rootId, target.commentToId)) {
        closeReply();
        return;
    }
    replyTarget.value = target;
    replyDraft.value = '';
}

function replyToComment(comment: ArticleCommentVO) {
    toggleReplyTarget({
        rootId: comment.commentId,
        commentToId: comment.commentId,
        userName: comment.commentUserName || '匿名用户',
    });
}

function replyToSubComment(comment: ArticleCommentVO, reply: ArticleCommentBaseVO) {
    toggleReplyTarget({
        rootId: comment.commentId,
        commentToId: reply.commentId,
        userName: reply.commentUserName || '匿名用户',
    });
}

function closeReply() {
    replyTarget.value = null;
    replyDraft.value = '';
}

async function submitComment(content: string) {
    if (submitting.value) return;
    const userId = stateStorage.get<User>('User')?.userId;
    if (!userId) {
        ElMessage.warning('请先登录后再发表评论');
        return;
    }
    submitting.value = true;
    try {
        const result = await WriteComment({
            articleId: props.articleId,
            userId,
            content,
            rootId: 0,
            commentToId: null,
        });
        if (!result.success) {
            ElMessage.error(result.message || '评论发表失败');
            return;
        }
        ElMessage.success('评论发表成功');
        commentDraft.value = '';
        await loadComments(1);
    } catch (error) {
        ElMessage.error(error instanceof Error ? error.message : '评论发表失败');
    } finally {
        submitting.value = false;
    }
}

async function submitReply(content: string) {
    const target = replyTarget.value;
    if (!target || replySubmitting.value) return;
    const userId = stateStorage.get<User>('User')?.userId;
    if (!userId) {
        ElMessage.warning('请先登录后再发表评论');
        return;
    }
    replySubmitting.value = true;
    try {
        const result = await WriteComment({
            articleId: props.articleId,
            userId,
            content,
            rootId: target.rootId,
            commentToId: target.commentToId,
        });
        if (!result.success) {
            ElMessage.error(result.message || '回复发表失败');
            return;
        }
        ElMessage.success('回复发表成功');
        const rootId = target.rootId;
        closeReply();
        await refreshReplies(rootId);
    } catch (error) {
        ElMessage.error(error instanceof Error ? error.message : '回复发表失败');
    } finally {
        replySubmitting.value = false;
    }
}

async function refreshReplies(rootId: number) {
    const rootComment = comments.value.data.find((item) => item.commentId === rootId);
    if (!rootComment) return;
    expandedComments.value[String(rootId)] = true;
    await loadSubComments(rootComment, 1);
}
</script>

<style scoped>
.comments-section {
    max-width: 860px;
    margin-top: 40px;
    padding: 28px 24px 8px;
    border-radius: 14px;
    background: #fff;
    scroll-margin-top: 24px;
}

.comments-header {
    display: flex;
    align-items: baseline;
    gap: 10px;
    margin-bottom: 20px;
}

.comments-header h2 {
    margin: 0;
    color: #2b2f36;
    font-size: 22px;
}

.comments-count {
    color: #9c9484;
    font-size: 14px;
}

.top-composer {
    margin-bottom: 20px;
}

.reply-composer {
    margin-top: 14px;
}

.root-reply-composer {
    margin-left: 18px;
}

.subcomment-reply-composer {
    margin: 4px 0 12px 40px;
}

.comments-state {
    padding: 28px 16px;
    border-radius: 10px;
    background: rgba(255, 255, 255, 0.62);
    color: #8a8376;
    text-align: center;
}

.comments-error,
.subcomment-error {
    color: #c45656;
}

.comment-list {
    margin: 0;
    padding: 0;
    list-style: none;
}

.comment-item {
    display: flex;
    gap: 16px;
    padding: 20px 0;
    border-bottom: 1px solid #eee9df;
}

.comment-avatar,
.subcomment-avatar {
    display: flex;
    flex: none;
    align-items: center;
    justify-content: center;
    border-radius: 50%;
    background: #e9e2d5;
    color: #766b58;
    font-weight: 600;
    overflow: hidden;
}

.comment-avatar :deep(img),
.subcomment-avatar :deep(img) {
    display: block;
    width: 100%;
    height: 100%;
    object-fit: cover;
    border-radius: 50%;
}

.comment-avatar {
    width: 44px;
    height: 44px;
    font-size: 18px;
}

.comment-main,
.subcomment-main {
    flex: 1;
    min-width: 0;
}

.comment-author,
.subcomment-author {
    color: #646a73;
    font-size: 15px;
}

.comment-content {
    margin: 8px 0 12px;
    color: #30343a;
    font-size: 17px;
    line-height: 1.65;
    white-space: pre-wrap;
    overflow-wrap: anywhere;
}

.comment-meta {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 20px;
    color: #9298a1;
    font-size: 14px;
}

.comment-reaction {
    display: inline-flex;
    align-items: center;
    gap: 5px;
}

.comment-reaction :deep(svg) {
    width: 19px;
    height: 19px;
}

.comment-reaction.is-active {
    color: #fc5531;
}

.comment-reply {
    padding: 0;
    border: 0;
    background: transparent;
    color: inherit;
    font: inherit;
    cursor: pointer;
}

.comment-reply:hover {
    color: #fc5531;
}

.replies-toggle {
    margin-top: 14px;
    padding: 0;
    border: 0;
    background: transparent;
    color: #9298a1;
    font: inherit;
    cursor: pointer;
}

.subcomment-preview {
    margin-top: 10px;
    padding-left: 18px;
    color: #777e88;
    font-size: 14px;
    line-height: 1.6;
}

.subcomment-preview p {
    margin: 4px 0;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
}

.preview-author {
    margin-right: 8px;
    color: #646a73;
}

.replies-toggle:hover {
    color: #fc5531;
}

.subcomment-list {
    margin-top: 14px;
    padding: 4px 0 0 18px;
    border-left: 2px solid #eee9df;
}

.subcomment-item {
    display: flex;
    gap: 10px;
    padding: 10px 0;
}

.subcomment-avatar {
    width: 30px;
    height: 30px;
    font-size: 13px;
}

.subcomment-line {
    color: #30343a;
    font-size: 14px;
    line-height: 1.7;
    overflow-wrap: anywhere;
}

.subcomment-author {
    margin-right: 10px;
}

.reply-target {
    margin-right: 6px;
    color: #8a8f99;
}

.reply-target a {
    color: #1688c9;
    text-decoration: none;
}

.reply-target a:hover {
    text-decoration: underline;
}

.subcomment-meta {
    gap: 16px;
    margin-top: 4px;
    font-size: 13px;
}

.infinite-sentinel {
    display: flex;
    justify-content: center;
    min-height: 36px;
    padding: 12px 0;
    color: #9298a1;
    font-size: 13px;
}

.subcomment-sentinel {
    min-height: 28px;
    padding: 8px 0;
}

.subcomment-state {
    padding: 12px 0;
    color: #9298a1;
    font-size: 13px;
}

@media (max-width: 600px) {
    .comments-section {
        padding: 22px 14px 8px;
    }

    .comment-item {
        gap: 10px;
    }

    .root-reply-composer {
        margin-left: 0;
    }

    .subcomment-reply-composer {
        margin-left: 0;
    }

    .comment-avatar {
        width: 36px;
        height: 36px;
        font-size: 15px;
    }

    .comment-meta {
        gap: 12px;
        font-size: 13px;
    }

    .subcomment-list {
        padding-left: 10px;
    }
}
</style>
