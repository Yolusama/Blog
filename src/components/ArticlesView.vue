<template>
    <div class="article-views" :style="{ height: heightValue }">
        <div ref="scrollRef" class="article-scroll" @scroll.passive="handleScroll">
            <ul v-if="articles.data.length" class="article-list">
                <li v-for="article in articles.data" :key="article.articleId" class="article-item" tabindex="0"
                    :class="{ 'has-actions': withUserCreation, 'has-cover': Boolean(article.cover) }"
                    @click="handleArticleClick(article)"
                    @keydown.enter="handleItemKeydown($event, article)">
                    <div class="article-author article-author-top">
                        <el-image :src="getSource(article.authorAvatar, 'Images')" class="author-avatar"></el-image>
                        <span class="author-name">{{ article.authorName || '匿名用户' }}</span>
                    </div>
                    <h2 class="article-title">{{ article.title || '未命名文章' }}</h2>

                    <div v-if="article.cover || article.abstract" class="article-summary">
                        <el-image v-if="article.cover" :src="resolveCover(article)" fit="fill"
                           class="article-cover" alt="文章封面" />
                        <p v-if="article.abstract" class="article-abstract">{{ article.abstract }}</p>
                    </div>

                    <div class="article-meta">
                        <span v-if="article.createTime" class="meta-item meta-time"
                            :title="`发布于 ${formatTime(article.createTime)}`">{{ formatTime(article.createTime) }}</span>
                        <div v-if="!article.isDraft" class="article-stats">
                            <span class="meta-item" title="阅读">
                                <el-icon class="meta-icon">
                                    <View />
                                </el-icon>
                                {{ FormatCount(article.viewCount) }}
                            </span>
                            <button type="button" class="meta-item meta-action" :class="{ 'is-active': article.liked }"
                                :title="article.liked ? '取消点赞' : '点赞'" :aria-pressed="Boolean(article.liked)"
                                @click.stop="toggleArticleLike(article)">
                                <el-icon class="meta-icon">
                                    <ThumbUpIcon />
                                </el-icon>
                                {{ FormatCount(article.likeCount) }}
                            </button>
                            <button v-if="article.dislikeCount != null" type="button"
                                class="meta-item meta-action" :class="{ 'is-active': article.disliked }"
                                :title="article.disliked ? '取消点踩' : '点踩'" :aria-pressed="Boolean(article.disliked)"
                                @click.stop="toggleArticleDislike(article)">
                                <el-icon class="meta-icon">
                                    <ThumbDownIcon />
                                </el-icon>
                                {{ FormatCount(article.dislikeCount) }}
                            </button>
                            <button v-if="article.commentCount != null" type="button"
                                class="meta-item meta-action" title="查看评论" @click.stop="openComments(article)">
                                <el-icon class="meta-icon">
                                    <ChatDotRound />
                                </el-icon>
                                {{ FormatCount(article.commentCount) }}
                            </button>
                            <button type="button" class="meta-item meta-action"
                                :class="{ 'is-active': article.collected }"
                                :title="article.collected ? '取消收藏' : '收藏'"
                                :aria-pressed="Boolean(article.collected)" @click.stop="toggleArticleCollect(article)">
                                <el-icon class="meta-icon">
                                    <StarFilled v-if="article.collected" />
                                    <Star v-else />
                                </el-icon>
                                {{ FormatCount(article.collectCount) }}
                            </button>
                        </div>
                    </div>
                    <el-button v-if="withUserCreation" class="delete-button" link type="danger" circle
                        aria-label="删除文章" title="删除文章" @click.stop="handleDelete(article)">
                        <el-icon>
                            <Close />
                        </el-icon>
                    </el-button>
                </li>
            </ul>

            <div v-else class="article-empty">
                <slot name="empty">
                    <el-empty description="当前内容为空">
                        <el-button v-if="withUserCreation && !query.isDeleted" type="primary" class="create-button"
                            @click="handleCreate">创建文章</el-button>
                    </el-empty>
                </slot>
            </div>
        </div>

        <div v-if="!usePagination" class="article-footer">
            <span v-if="loading" class="footer-loading">
                <el-icon class="is-loading">
                    <Loading />
                </el-icon>
                加载中...
            </span>
            <transition name="footer-fade">
                <span v-if="reachEndVisible" class="footer-end">已经到底了</span>
            </transition>
        </div>

        <div v-if="usePagination && articles.total > 0" class="article-pager">
            <el-pagination :total="articles.total" :page-size="query.pageSize" :current-page="query.page"
                @current-change="handlePageChange" />
        </div>
    </div>
</template>

<script setup lang="ts">
import { ChatDotRound, Close, Loading, Star, StarFilled, View } from '@element-plus/icons-vue';
import ThumbUpIcon from './icons/ThumbUpIcon.vue';
import ThumbDownIcon from './icons/ThumbDownIcon.vue';
import {
    toggleArticleCollect,
    toggleArticleDislike,
    toggleArticleLike,
} from '../modules/ArticleInteraction.ts';
import { computed, nextTick, onBeforeUnmount, ref, watch } from 'vue';
import type { ArticleListItem, UserArticleQuery } from '../api/article.ts';
import { getSource, type Pagination } from '../modules/Request.ts';
import { DefaultArticleCover, FormatCount } from '../modules/Common.ts';
import { Route } from '../modules/Route.ts';

/**
 * 文章列表：articles 为外部数据源（Pagination<T>），query 为查询条件；
 * usePagination 为 true 时使用分页器，否则滚动到底部时通过 change 事件请求下一页并追加数据，
 * 筛选条件变化时重置为第一页；withUserCreation 为 true 时展示编辑/删除操作，height 控制列表容器高度。
 */
const props = withDefaults(defineProps<{
    articles: Pagination<ArticleListItem>;
    query: UserArticleQuery;
    usePagination?: boolean;
    loading?: boolean;
    withUserCreation?: boolean;
    height?: string | number;
}>(), {
    usePagination: true,
    loading: false,
    withUserCreation: false,
    height: '520px',
});

const emit = defineEmits<{
    (e: 'update:query', query: UserArticleQuery): void;
    (e: 'change', query: UserArticleQuery): void;
    (e: 'article-click', article: ArticleListItem): void;
    (e: 'create'): void;
    (e: 'edit', article: ArticleListItem): void;
    (e: 'delete', article: ArticleListItem): void;
}>();

const scrollRef = ref<HTMLDivElement>();
const reachEndVisible = ref(false);
let reachEndTimer: ReturnType<typeof setTimeout> | undefined;
let lastRequestedPage = 0;

const heightValue = computed(() =>
    typeof props.height === 'number' ? `${props.height}px` : props.height,
);

const hasMore = computed(() => props.articles.data.length < props.articles.total);

const queryKey = computed(() => [
    props.query.userId,
    props.query.isDraft,
    props.query.isDeleted,
    props.query.publishStatus ?? '',
    props.query.startDate ?? '',
    props.query.endDate ?? '',
    props.query.search ?? '',
].join('|'));

watch(queryKey, () => {
    // 筛选条件变化：清空翻页进度、回到顶部并从第一页重新加载，
    // 避免新查询的数据被追加到旧列表后面
    lastRequestedPage = 0;
    reachEndVisible.value = false;
    scrollToTop();
    if (!props.usePagination) {
        emitQuery({ ...props.query, page: 1 });
    }
});

// 跟随父组件实际加载到的页码；父组件重置列表（回到第一页）时同步归零
watch(
    [() => props.articles, () => props.articles.data.length],
    ([articles]) => {
        const length = articles.data.length;
        if (length === 0) {
            lastRequestedPage = 0;
            return;
        }
        lastRequestedPage = articles.page > 1
            ? articles.page
            : Math.max(1, Math.ceil(length / (props.query.pageSize || 1)));
    },
    { immediate: true },
);

watch(() => props.articles.data.length, async () => {
    await nextTick();
    checkContainerFilled();
});

onBeforeUnmount(() => clearTimeout(reachEndTimer));

function emitQuery(query: UserArticleQuery) {
    emit('update:query', query);
    emit('change', query);
}

function handlePageChange(page: number) {
    scrollToTop();
    emitQuery({ ...props.query, page });
}

function handleScroll() {
    if (props.usePagination) return;
    const el = scrollRef.value;
    if (!el) return;
    if (el.scrollHeight - el.scrollTop - el.clientHeight > 16) return;
    loadNextPage();
}

function loadNextPage() {
    if (props.loading) return;
    if (!hasMore.value) {
        showReachEnd();
        return;
    }
    // 基于已记录的页码递增，避免用 data.length 计算时重复请求同一页
    const nextPage = lastRequestedPage + 1;
    lastRequestedPage = nextPage;
    emitQuery({ ...props.query, page: nextPage });
}

function checkContainerFilled() {
    if (props.usePagination || props.loading) return;
    const el = scrollRef.value;
    if (!el || el.scrollHeight > el.clientHeight + 1) return;
    loadNextPage();
}

function showReachEnd() {
    reachEndVisible.value = true;
    clearTimeout(reachEndTimer);
    reachEndTimer = setTimeout(() => {
        reachEndVisible.value = false;
    }, 2000);
}

function scrollToTop() {
    scrollRef.value?.scrollTo({ top: 0 });
}

function handleArticleClick(article: ArticleListItem) {
    emit('article-click', article);
}

function handleItemKeydown(event: KeyboardEvent, article: ArticleListItem) {
    if (event.target !== event.currentTarget) return;
    emit('article-click', article);
}

function openComments(article: ArticleListItem) {
    Route.open(`/article/detail/${article.articleId}#comments`);
}

function handleCreate() {
    emit('create');
}

function handleDelete(article: ArticleListItem) {
    emit('delete', article);
}

function formatTime(value?: string | Date) {
    if (!value) return '';
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return '';
    const pad = (num: number) => String(num).padStart(2, '0');
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())} ${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

function resolveCover(articleItem:ArticleListItem) {
    const value = (articleItem.cover ?? '').trim();
    if (!value) return '';
    if (/^(https?:|data:|blob:)/i.test(value) || value.startsWith('/')) return value;
    if(value == DefaultArticleCover) return getSource(value,"Images");
    return getSource(value, `Creations/${articleItem.authorId}`);
}

defineExpose({ scrollToTop });
</script>

<style scoped>
.article-views {
    display: flex;
    flex-direction: column;
    min-height: 0;
    text-align: left;
}

.article-scroll {
    flex: 1 1 auto;
    min-height: 0;
    overflow-y: auto;
}

.article-list {
    margin: 0;
    padding: 0;
    list-style: none;
}

.article-item {
    position: relative;
    padding: 20px 4px 18px;
    border-bottom: 1px solid #f2f3f5;
    cursor: pointer;
    transition: background-color 0.2s;
}

.delete-button {
    position: absolute;
    top: 14px;
    right: 4px;
    font-size: 18px;
}

.article-item:last-child {
    border-bottom: 0;
}

.article-item:hover {
    background: #fafbfc;
}

.article-item:focus-visible {
    outline: 2px solid #fc5531;
    outline-offset: -2px;
}

.article-author {
    display: flex;
    align-items: center;
    gap: 8px;
    font-size: 14px;
    color: #55575c;
}

.article-author-top {
    margin-bottom: 16px;
}

.article-summary {
    display: block;
}

.article-item.has-cover {
    padding-right: 212px;
}

.article-cover {
    position: absolute;
    top: 50%;
    right: 4px;
    width: 192px;
    height: 126px;
    border-radius: 12px;
    overflow: hidden;
    background: #f2f3f5;
    transform: translateY(-50%);
}

.author-avatar {
    display: block;
    width: 26px;
    height: 26px;
    border-radius: 50%;
    object-fit: cover;
}

.author-avatar-fallback {
    display: flex;
    align-items: center;
    justify-content: center;
    background: linear-gradient(135deg, #f2a65a, #d97541);
    color: #fff;
    font-size: 13px;
    font-weight: 600;
}

.author-name {
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
}

.article-title {
    margin: 0 0 10px;
    font-size: 21px;
    line-height: 1.4;
    font-weight: 600;
    letter-spacing: normal;
    color: #222226;
    transition: color 0.2s;
}

.article-item:hover .article-title {
    color: #fc5531;
}

.article-item.has-actions .article-title {
    padding-right: 32px;
}

.article-abstract {
    flex: 1 1 auto;
    min-width: 0;
    margin: 0;
    overflow: hidden;
    font-size: 15px;
    line-height: 1.6;
    color: #8a8f99;
    word-break: break-word;
    display: -webkit-box;
    -webkit-box-orient: vertical;
    -webkit-line-clamp: 2;
}

.article-meta {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 6px 20px;
    margin-top: 14px;
    font-size: 14px;
    color: #8a8f99;
}

.article-stats {
    display: flex;
    align-items: center;
    gap: 18px;
}

.meta-time {
    color: #8a8f99;
}

.article-actions {
    display: flex;
    align-items: center;
    gap: 8px;
    margin-right: auto;
}

.article-actions .item-action {
    margin-left: 0;
    padding: 0;
    font-size: 14px;
}

.meta-item {
    display: inline-flex;
    align-items: center;
    gap: 6px;
}

.meta-action {
    padding: 0;
    border: 0;
    background: none;
    color: inherit;
    font: inherit;
    line-height: inherit;
    cursor: pointer;
    transition: color 0.2s;
}

.meta-action:hover {
    color: #fc5531;
}

.meta-action.is-active {
    color: #fc5531;
}

.meta-icon {
    font-size: 16px;
}

.article-empty {
    display: flex;
    align-items: center;
    justify-content: center;
    box-sizing: border-box;
    min-height: 320px;
    padding: 24px 0;
}

.create-button {
    --el-button-bg-color: #fc5531;
    --el-button-border-color: #fc5531;
    --el-button-hover-bg-color: #ff7045;
    --el-button-hover-border-color: #ff7045;
    --el-button-active-bg-color: #e64a28;
    --el-button-active-border-color: #e64a28;
    padding: 0 22px;
}

.article-footer {
    flex: none;
    display: flex;
    align-items: center;
    justify-content: center;
    min-height: 40px;
    font-size: 14px;
    color: #9aa0aa;
}

.footer-loading {
    display: inline-flex;
    align-items: center;
    gap: 6px;
}

.footer-end {
    padding: 2px 12px;
    border-radius: 999px;
    background: #f2f3f5;
    font-size: 13px;
}

.footer-fade-enter-active,
.footer-fade-leave-active {
    transition: opacity 0.2s;
}

.footer-fade-enter-from,
.footer-fade-leave-to {
    opacity: 0;
}

.article-pager {
    flex: none;
    display: flex;
    justify-content: center;
    padding-top: 16px;
}

@media (max-width: 640px) {
    .article-item {
        padding: 16px 4px;
    }

    .article-item.has-cover {
        padding-right: 116px;
    }

    .article-cover {
        right: 4px;
        width: 104px;
        height: 80px;
        border-radius: 8px;
    }
}
</style>
