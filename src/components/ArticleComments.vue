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
                    <div class="comment-author">
                        <span>{{ comment.commentUserName || '匿名用户' }}</span>
                        <el-tag v-if="comment.isAuthor" class="author-badge" type="danger" effect="plain" size="small">
                            作者
                        </el-tag>
                    </div>
                    <p class="comment-content">{{ comment.commentContent }}</p>
                    <div class="comment-meta">
                        <time>{{ formatCommentTime(comment.commentTime) }}</time>
                        <button class="comment-reaction" :class="{ 'is-active': comment.liked }" type="button"
                            title="点赞" @click="toggleCommentReaction(comment, CommentReaction.Like)">
                            <ThumbUpIcon />
                            {{ FormatCount(comment.likeCount) }}
                        </button>
                        <button class="comment-reaction" :class="{ 'is-active': comment.disliked }" type="button"
                            title="点踩" @click="toggleCommentReaction(comment, CommentReaction.Dislike)">
                            <ThumbDownIcon />
                            {{ FormatCount(comment.dislikeCount) }}
                        </button>
                        <button class="comment-reply" type="button" @click="replyToComment(comment)">回复</button>
                    </div>

                    <template v-if="comment.commentResponseCount > 0">
                        <div v-if="!isExpanded(comment) && getPreviewComments(comment).length"
                            class="subcomment-preview">
                            <div v-for="reply in getPreviewComments(comment)" :key="reply.commentId"
                                class="preview-item">
                                <div class="preview-line">
                                    <el-avatar :size="22" :src="avatarUrl(reply.commentUserAvatar)" class="preview-avatar">
                                        {{ (reply.commentUserName || '?').slice(0, 1) }}
                                    </el-avatar>
                                    <span class="preview-author">{{ reply.commentUserName || '匿名用户' }}</span>
                                    <el-tag v-if="reply.isAuthor" class="author-badge" type="danger" effect="plain" size="small">
                                        作者
                                    </el-tag>
                                    <span class="preview-content">{{ reply.commentContent }}</span>
                                    <el-dropdown class="comment-menu" trigger="click"
                                        placement="bottom-end" popper-class="comment-menu-popper"
                                        @command="handleCommentMenuCommand($event, comment, reply)">
                                        <button class="comment-menu-trigger" type="button" title="评论操作"
                                            aria-label="评论操作">
                                            <el-icon class="comment-menu-icon">
                                                <MoreFilled />
                                            </el-icon>
                                        </button>
                                        <template #dropdown>
                                            <el-dropdown-menu>
                                                <el-dropdown-item command="copy-link">复制评论链接</el-dropdown-item>
                                                <el-dropdown-item v-if="isOwnComment(reply)" command="remove">
                                                    <span class="comment-menu-danger">删除</span>
                                                </el-dropdown-item>
                                            </el-dropdown-menu>
                                        </template>
                                    </el-dropdown>
                                </div>
                                <div class="comment-meta preview-meta">
                                    <time>{{ formatCommentTime(reply.commentTime) }}</time>
                                    <button class="comment-reaction" :class="{ 'is-active': reply.liked }" type="button"
                                        title="点赞" @click="toggleCommentReaction(reply, CommentReaction.Like)">
                                        <ThumbUpIcon />
                                        {{ FormatCount(reply.likeCount) }}
                                    </button>
                                    <button class="comment-reaction" :class="{ 'is-active': reply.disliked }" type="button"
                                        title="点踩" @click="toggleCommentReaction(reply, CommentReaction.Dislike)">
                                        <ThumbDownIcon />
                                        {{ FormatCount(reply.dislikeCount) }}
                                    </button>
                                    <button class="comment-reply" type="button"
                                        @click="replyToSubComment(comment, reply)">回复</button>
                                </div>
                                <CommentComposer
                                    v-if="isReplying(comment.commentId, reply.commentId) && !isExpanded(comment)"
                                    v-model="replyDraft"
                                    class="reply-composer preview-reply-composer"
                                    :placeholder="replyPlaceholder"
                                    submit-label="发布"
                                    :submitting="replySubmitting"
                                    @submit="submitReply"
                                />
                            </div>
                        </div>
                        <button v-if="!isExpanded(comment) || getChildPage(comment).page === 0"
                            class="replies-toggle" type="button" @click="toggleReplies(comment)">
                            <template v-if="isExpanded(comment)">收起回复</template>
                            <template v-else>
                                共<span class="reply-count">{{ comment.commentResponseCount }}</span>条回复，点击查看
                            </template>
                        </button>

                        <div v-if="isExpanded(comment)" class="subcomment-list">
                            <div v-if="getChildState(comment).loading && getChildPage(comment).page === 0"
                                class="subcomment-state">回复加载中...</div>
                            <div v-else-if="getChildState(comment).error && getChildPage(comment).page === 0"
                                class="subcomment-state subcomment-error">
                                回复加载失败
                                <el-button link type="primary" @click="loadSubComments(comment, 1)">重试</el-button>
                            </div>

                            <template v-for="reply in getChildPage(comment).data" :key="reply.commentId">
                                <article class="subcomment-item">
                                    <el-avatar :size="30" :src="avatarUrl(reply.commentUserAvatar)" class="subcomment-avatar">
                                        {{ (reply.commentUserName || '?').slice(0, 1) }}
                                    </el-avatar>
                                    <div class="subcomment-main">
                                        <div class="subcomment-line">
                                            <span class="subcomment-author">{{ reply.commentUserName || '匿名用户' }}</span>
                                            <el-tag v-if="reply.isAuthor" class="author-badge" type="danger" effect="plain" size="small">
                                                作者
                                            </el-tag>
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
                                            <button class="comment-reaction" :class="{ 'is-active': reply.liked }"
                                                type="button" title="点赞"
                                                @click="toggleCommentReaction(reply, CommentReaction.Like)">
                                                <ThumbUpIcon />
                                                {{ FormatCount(reply.likeCount) }}
                                            </button>
                                            <button class="comment-reaction" :class="{ 'is-active': reply.disliked }"
                                                type="button" title="点踩"
                                                @click="toggleCommentReaction(reply, CommentReaction.Dislike)">
                                                <ThumbDownIcon />
                                                {{ FormatCount(reply.dislikeCount) }}
                                            </button>
                                            <button class="comment-reply" type="button"
                                                @click="replyToSubComment(comment, reply)">回复</button>
                                        </div>
                                    </div>
                                    <el-dropdown class="comment-menu" trigger="click"
                                        placement="bottom-end" popper-class="comment-menu-popper"
                                        @command="handleCommentMenuCommand($event, comment, reply)">
                                        <button class="comment-menu-trigger" type="button" title="评论操作"
                                            aria-label="评论操作">
                                            <el-icon class="comment-menu-icon">
                                                <MoreFilled />
                                            </el-icon>
                                        </button>
                                        <template #dropdown>
                                            <el-dropdown-menu>
                                                <el-dropdown-item command="copy-link">复制评论链接</el-dropdown-item>
                                                <el-dropdown-item v-if="isOwnComment(reply)" command="remove">
                                                    <span class="comment-menu-danger">删除</span>
                                                </el-dropdown-item>
                                            </el-dropdown-menu>
                                        </template>
                                    </el-dropdown>
                                </article>
                                <CommentComposer
                                    v-if="isReplying(comment.commentId, reply.commentId)"
                                    v-model="replyDraft"
                                    class="reply-composer subcomment-reply-composer"
                                    :placeholder="replyPlaceholder"
                                    submit-label="发布"
                                    :submitting="replySubmitting"
                                    @submit="submitReply"
                                />
                            </template>

                            <div v-if="getChildPage(comment).page > 0" class="subcomment-pagination">
                                <span v-if="getChildPage(comment).totalPage > 0">
                                    共{{ getChildPage(comment).totalPage }}页
                                </span>
                                <el-pagination
                                    v-if="getChildPage(comment).totalPage > 1"
                                    :current-page="getChildPage(comment).page"
                                    :page-count="getChildPage(comment).totalPage"
                                    layout="prev, pager, next"
                                    prev-text="上一页"
                                    next-text="下一页"
                                    :disabled="getChildState(comment).loading"
                                    @current-change="handleSubCommentPageChange(comment, $event)"
                                />
                                <span v-if="getChildState(comment).loading" class="subcomment-loading">回复加载中...</span>
                                <span v-if="getChildState(comment).error" class="subcomment-error">
                                    加载失败
                                    <el-button link type="primary"
                                        @click="loadSubComments(comment, getChildState(comment).requestedPage)">
                                        重试
                                    </el-button>
                                </span>
                                <button class="replies-toggle" type="button" @click="toggleReplies(comment)">收起</button>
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
                        @submit="submitReply"
                    />
                </div>
                <el-dropdown class="comment-menu" trigger="click" placement="bottom-end"
                    popper-class="comment-menu-popper" @command="handleCommentMenuCommand($event, comment)">
                    <button class="comment-menu-trigger" type="button" title="评论操作" aria-label="评论操作">
                        <el-icon class="comment-menu-icon">
                            <MoreFilled />
                        </el-icon>
                    </button>
                    <template #dropdown>
                        <el-dropdown-menu>
                            <el-dropdown-item command="copy-link">复制评论链接</el-dropdown-item>
                            <el-dropdown-item v-if="isOwnComment(comment)" command="remove">
                                <span class="comment-menu-danger">删除</span>
                            </el-dropdown-item>
                        </el-dropdown-menu>
                    </template>
                </el-dropdown>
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
import { ElMessage, ElMessageBox } from 'element-plus';
import {
    CommentReaction,
    GetArticleComments,
    LikeOrDislikeComment,
    RemoveComment,
    WriteComment,
} from '../api/comment';
import type { ArticleCommentBaseVO, ArticleCommentQuery, ArticleCommentVO } from '../api/comment';
import { getSource, type PageResult } from '../modules/Request';
import { FormatCount } from '../modules/Common';
import type { User } from '../api/user';
import stateStorage from '../modules/StateStorage';
import CommentComposer from './CommentComposer.vue';
import ThumbDownIcon from './icons/ThumbDownIcon.vue';
import ThumbUpIcon from './icons/ThumbUpIcon.vue';

interface ChildCommentState {
    loading: boolean;
    error: boolean;
    loaded: boolean;
    requestId: number;
    requestedPage: number;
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
    referenceCommentContent: string;
}

const commentDraft = ref('');
const submitting = ref(false);
const replyTarget = ref<ReplyTarget | null>(null);
const replyDraft = ref('');
const replySubmitting = ref(false);
const replyPlaceholder = computed(() => `回复 @${replyTarget.value?.userName ?? ''}：`);
const currentUserId = stateStorage.get<User>('User')?.userId ?? 0;

const query = ref<ArticleCommentQuery>({
    articleId: props.articleId,
    page: 1,
    pageSize: 10,
    userId: stateStorage.get<User>('User')?.userId ?? 0,
});
const comments = ref<PageResult<ArticleCommentVO>>({
    page: 1,
    pageSize: 10,
    total: 0,
    totalPage: 0,
    data: [],
});
const childStates = ref<Record<string, ChildCommentState>>({});
const expandedComments = ref<Record<string, boolean>>({});
const loading = ref(false);
const loadError = ref(false);
const rootLoadMoreError = ref(false);
const hasMoreComments = computed(() => comments.value.page < comments.value.totalPage);
let requestId = 0;

watch(() => props.articleId, (articleId) => {
    query.value = { ...query.value, articleId, page: 1 };
    comments.value = { page: 1, pageSize: query.value.pageSize, total: 0, totalPage: 0, data: [] };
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

        const data = result.data as PageResult<ArticleCommentVO> | undefined;
        if (!isPagination(data) || (data.total > 0 && data.data.length === 0)) {
            throw new Error('根评论接口返回的数据格式无效');
        }
        const commentsWithChildPages = data.data.map((comment) => {
            const preview = Array.isArray(comment.subComments) ? comment.subComments.slice(0, 3) : [];
            return {
                ...comment,
                subComments: Array.isArray(comment.subComments) ? comment.subComments : [],
                subCommentsPage: {
                    page: 0,
                    pageSize: 20,
                    total: comment.commentResponseCount,
                    totalPage: Math.ceil(comment.commentResponseCount / 20),
                    data: preview,
                },
            };
        });
        const existingIds = new Set(comments.value.data.map((comment) => comment.commentId));
        const newComments = page === 1
            ? commentsWithChildPages
            : commentsWithChildPages.filter((comment) => !existingIds.has(comment.commentId));
        comments.value = {
            ...data,
            page: data.page,
            pageSize: 10,
            data: page === 1 ? newComments : [...comments.value.data, ...newComments],
        };
        query.value = { ...query.value, page: data.page, pageSize: 10 };
        const newChildStates = Object.fromEntries(data.data.map((comment) => {
            return [String(comment.commentId), {
                loading: false,
                error: false,
                loaded: false,
                requestId: 0,
                requestedPage: 1,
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

function isPagination<T>(value: unknown): value is PageResult<T> {
    if (!value || typeof value !== 'object') return false;
    const page = value as PageResult<T>;
    return Array.isArray(page.data) && typeof page.total === 'number'
        && typeof page.totalPage === 'number'
        && typeof page.page === 'number' && typeof page.pageSize === 'number';
}

function getChildState(comment: ArticleCommentVO) {
    return childStates.value[String(comment.commentId)] ?? {
        loading: false,
        error: false,
        loaded: false,
        requestId: 0,
        requestedPage: 1,
    };
}

function getChildPage(comment: ArticleCommentVO): PageResult<ArticleCommentBaseVO> {
    return comment.subCommentsPage ?? {
        page: 0,
        pageSize: 20,
        total: comment.commentResponseCount,
        totalPage: Math.ceil(comment.commentResponseCount / 20),
        data: getPreviewComments(comment),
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

function handleSubCommentPageChange(comment: ArticleCommentVO, page: number) {
    void loadSubComments(comment, page);
}

async function loadSubComments(comment: ArticleCommentVO, page = 1) {
    const state = getChildState(comment);
    if (state.loading) return;
    const currentPage = getChildPage(comment);
    if (currentPage.page > 0 && page > currentPage.totalPage) return;
    const currentRequestId = ++state.requestId;
    state.requestedPage = page;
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

        const data = result.data as PageResult<ArticleCommentBaseVO> | undefined;
        if (!isPagination(data) || (data.total > 0 && data.data.length === 0)) {
            throw new Error('子评论接口返回的数据格式无效');
        }
        comment.subCommentsPage = {
            ...data,
            page: data.page,
            pageSize: 20,
            data: data.data,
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

const reactionPending = new Set<string>();

async function toggleCommentReaction(target: ArticleCommentBaseVO, type: CommentReaction) {
    const key = `${target.commentId}:${type}`;
    if (reactionPending.has(key)) return;
    if (!currentUserId) {
        ElMessage.warning('请先登录后再操作');
        return;
    }
    reactionPending.add(key);
    try {
        const toCancel = type === CommentReaction.Like
            ? Boolean(target.liked)
            : Boolean(target.disliked);
        const result = await LikeOrDislikeComment({
            userId: currentUserId,
            commentId: target.commentId,
            type,
            toCancel,
        });
        if (!result.success) {
            ElMessage.error(result.message || '操作失败');
            return;
        }
        if (type === CommentReaction.Like) {
            const cancel = Boolean(target.liked);
            target.liked = !cancel;
            target.likeCount = Math.max(0, target.likeCount + (cancel ? -1 : 1));
            if (!cancel && target.disliked) {
                target.disliked = false;
                target.dislikeCount = Math.max(0, target.dislikeCount - 1);
            }
            return;
        }
        const cancel = Boolean(target.disliked);
        target.disliked = !cancel;
        target.dislikeCount = Math.max(0, target.dislikeCount + (cancel ? -1 : 1));
        if (!cancel && target.liked) {
            target.liked = false;
            target.likeCount = Math.max(0, target.likeCount - 1);
        }
    } catch (error) {
        ElMessage.error(error instanceof Error ? error.message : '操作失败');
    } finally {
        reactionPending.delete(key);
    }
}

function isOwnComment(comment: ArticleCommentBaseVO) {
    return currentUserId > 0 && comment.commentUserId === currentUserId;
}

const deletingCommentIds = new Set<number>();

function handleCommentMenuCommand(command: string, root: ArticleCommentVO, sub?: ArticleCommentBaseVO) {
    if (command === 'remove') {
        void removeComment(root, sub);
        return;
    }
    if (command === 'copy-link') {
        // 复制评论链接功能待设计实现
    }
}

async function removeComment(root: ArticleCommentVO, sub?: ArticleCommentBaseVO) {
    const target = sub ?? root;
    if (deletingCommentIds.has(target.commentId)) return;
    try {
        await ElMessageBox.confirm('确定删除这条评论吗？删除后无法恢复。', '删除评论', {
            confirmButtonText: '删除',
            cancelButtonText: '取消',
            type: 'warning',
        });
    } catch {
        return;
    }
    deletingCommentIds.add(target.commentId);
    try {
        const result = await RemoveComment(target.commentId);
        if (!result.success) {
            ElMessage.error(result.message || '删除评论失败');
            return;
        }
        ElMessage.success('评论已删除');
        if (sub) {
            removeSubComment(root, sub.commentId);
        } else {
            removeRootComment(root.commentId);
        }
    } catch (error) {
        ElMessage.error(error instanceof Error ? error.message : '删除评论失败');
    } finally {
        deletingCommentIds.delete(target.commentId);
    }
}

function removeRootComment(commentId: number) {
    const before = comments.value.data.length;
    comments.value.data = comments.value.data.filter((item) => item.commentId !== commentId);
    if (comments.value.data.length !== before) {
        comments.value.total = Math.max(0, comments.value.total - 1);
    }
    const key = String(commentId);
    const childStateMap = { ...childStates.value };
    delete childStateMap[key];
    childStates.value = childStateMap;
    const expandedMap = { ...expandedComments.value };
    delete expandedMap[key];
    expandedComments.value = expandedMap;
    if (replyTarget.value?.rootId === commentId) {
        closeReply();
    }
}

function removeSubComment(root: ArticleCommentVO, commentId: number) {
    root.commentResponseCount = Math.max(0, root.commentResponseCount - 1);
    root.subComments = root.subComments.filter((item) => item.commentId !== commentId);
    const page = root.subCommentsPage;
    if (page) {
        page.data = page.data.filter((item) => item.commentId !== commentId);
        page.total = Math.max(0, page.total - 1);
        page.totalPage = Math.ceil(page.total / page.pageSize);
    }
    if (replyTarget.value?.rootId === root.commentId && replyTarget.value?.commentToId === commentId) {
        closeReply();
    }
    if (page && page.page > 0 && page.data.length === 0 && page.total > 0) {
        void loadSubComments(root, Math.min(page.page, page.totalPage) || page.totalPage);
    }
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
        referenceCommentContent: comment.commentContent,
    });
}

function replyToSubComment(comment: ArticleCommentVO, reply: ArticleCommentBaseVO) {
    toggleReplyTarget({
        rootId: comment.commentId,
        commentToId: reply.commentId,
        userName: reply.commentUserName || '匿名用户',
        referenceCommentContent: reply.commentContent,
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
            referenceCommentContent: target.referenceCommentContent,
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

.comment-author {
    display: flex;
    align-items: center;
    gap: 6px;
}

.author-badge {
    margin: 0 4px;
    vertical-align: middle;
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
    padding: 0;
    border: 0;
    background: transparent;
    color: inherit;
    font: inherit;
    cursor: pointer;
}

.comment-reaction:hover {
    color: #fc5531;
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

.comment-menu {
    flex: none;
    align-self: flex-start;
}

.comment-menu-trigger {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    width: 26px;
    height: 26px;
    padding: 0;
    border: 0;
    border-radius: 6px;
    background: transparent;
    color: #9298a1;
    cursor: pointer;
}

.comment-menu-trigger:hover,
.comment-menu-trigger:focus-visible {
    background: #f2f3f5;
    color: #646a73;
}

.comment-menu-icon {
    font-size: 17px;
    transform: rotate(90deg);
}

.replies-toggle {
    margin-top: 14px;
    padding: 0;
    border: 0;
    background: transparent;
    color: #9298a1;
    font: inherit;
    font-size: 13px;
    cursor: pointer;
}

.subcomment-preview {
    display: flex;
    flex-direction: column;
    gap: 8px;
    margin-top: 10px;
    padding-left: 18px;
    color: #777e88;
    font-size: 14px;
    line-height: 1.6;
}

.preview-item {
    min-width: 0;
}

.preview-line {
    display: flex;
    align-items: center;
    gap: 6px;
    min-width: 0;
}

.preview-meta {
    gap: 14px;
    margin: 2px 0 0 28px;
    font-size: 12px;
}

.preview-line .comment-menu {
    align-self: center;
    margin-left: auto;
}

.preview-meta .comment-reaction :deep(svg) {
    width: 15px;
    height: 15px;
}

.preview-reply-composer {
    margin-top: 8px;
    margin-left: 28px;
}

.preview-avatar {
    flex: none;
    width: 22px;
    height: 22px;
    font-size: 10px;
}

.preview-author {
    flex: none;
    color: #646a73;
}

.preview-content {
    min-width: 0;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
}

.reply-count {
    margin: 0 2px;
    color: #fc5531;
    font-weight: 600;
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

.subcomment-pagination {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 8px;
    min-height: 32px;
    padding: 8px 0;
    color: #9298a1;
    font-size: 13px;
}

.subcomment-pagination :deep(.el-pagination) {
    --el-pagination-font-size: 13px;
}

.subcomment-pagination .replies-toggle {
    margin-top: 0;
}

.subcomment-loading {
    color: #9298a1;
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

<style>
.comment-menu-popper .el-dropdown-menu__item .comment-menu-danger {
    color: #c45656;
}
</style>
