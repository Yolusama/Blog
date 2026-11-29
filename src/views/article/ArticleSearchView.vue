<template>
    <div class="search-page">
        <header class="search-header">
            <app-header :initial-keyword="keyword" />
        </header>

        <main class="search-main">
            <div class="search-overview">
                <h1 class="search-title">
                    搜索<span v-if="keyword" class="search-word">“{{ keyword }}”</span>
                </h1>
                <p v-if="keyword" class="search-count">共找到 {{ total }} 篇相关文章</p>
            </div>

            <div ref="scrollRef" class="article-scroll" @scroll.passive="handleScroll">
                <ul v-if="articles.length" class="article-list">
                    <li v-for="article in articles" :key="article.articleId" class="article-item" tabindex="0"
                        :class="{ 'has-cover': Boolean(article.articleCover) }" @click="openArticle(article)"
                        @keydown.enter="handleItemKeydown($event, article)">
                        <h2 class="article-title" v-html="highlight(article.articleTitle, '未命名文章')"></h2>
                        <p v-if="article.articleAbstract" class="article-abstract"
                            v-html="highlight(article.articleAbstract)"></p>

                        <div class="article-meta">
                            <span v-if="article.publishTime" class="meta-item">{{ formatDate(article.publishTime) }}</span>
                            <span class="meta-item" title="浏览">
                                <el-icon class="meta-icon">
                                    <View />
                                </el-icon>
                                {{ formatCount(article.viewCount) }}
                            </span>
                            <button type="button" class="meta-item meta-action" :class="{ 'is-active': article.liked }"
                                :title="article.liked ? '取消点赞' : '点赞'" :aria-pressed="Boolean(article.liked)"
                                @click.stop="toggleArticleLike(article)">
                                <el-icon class="meta-icon">
                                    <ThumbUpIcon />
                                </el-icon>
                                {{ formatCount(article.likeCount) }}
                            </button>
                            <button type="button" class="meta-item meta-action" :class="{ 'is-active': article.disliked }"
                                :title="article.disliked ? '取消点踩' : '点踩'" :aria-pressed="Boolean(article.disliked)"
                                @click.stop="toggleArticleDislike(article)">
                                <el-icon class="meta-icon">
                                    <ThumbDownIcon />
                                </el-icon>
                                {{ formatCount(article.dislikeCount) }}
                            </button>
                            <span class="meta-item" title="评论">
                                <el-icon class="meta-icon">
                                    <ChatDotRound />
                                </el-icon>
                                {{ formatCount(article.commentCount) }}
                            </span>
                            <button type="button" class="meta-item meta-action"
                                :class="{ 'is-active': article.collected }"
                                :title="article.collected ? '取消收藏' : '收藏'"
                                :aria-pressed="Boolean(article.collected)" @click.stop="toggleArticleCollect(article)">
                                <el-icon class="meta-icon">
                                    <StarFilled v-if="article.collected" />
                                    <Star v-else />
                                </el-icon>
                                {{ formatCount(article.collectCount) }}
                            </button>
                            <div class="article-author">
                                <el-image class="author-avatar" :src="getSource(article.authorAvatar, 'Images')" />
                                <span class="author-name">{{ article.authorName || '匿名用户' }}</span>
                            </div>
                        </div>

                        <el-image v-if="article.articleCover" class="article-cover" :src="resolveCover(article)"
                            fit="cover" alt="文章封面" />
                    </li>
                </ul>

                <div v-else-if="!loading" class="article-empty">
                    <el-empty :description="emptyDescription" :image-size="110">
                        <el-button class="home-button" type="primary" round @click="goHome">回到首页</el-button>
                    </el-empty>
                </div>

                <div class="article-footer">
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
            </div>
        </main>
    </div>
</template>
<script setup lang="ts">
import { ChatDotRound, Loading, Star, StarFilled, View } from '@element-plus/icons-vue';
import ThumbUpIcon from '../../components/icons/ThumbUpIcon.vue';
import ThumbDownIcon from '../../components/icons/ThumbDownIcon.vue';
import {
    toggleArticleCollect,
    toggleArticleDislike,
    toggleArticleLike,
} from '../../modules/ArticleInteraction.ts';
import { ElMessage } from 'element-plus';
import { computed, nextTick, onBeforeUnmount, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import AppHeader from '../../components/AppHeader.vue';
import { SearchArticles, type ArticleSearchItem } from '../../api/article.ts';
import { DefaultArticleCover } from '../../modules/Common.ts';
import { getSource, type Pagination } from '../../modules/Request.ts';
import { Route } from '../../modules/Route.ts';

const pageSize = 10;

const route = useRoute();
const router = useRouter();

// 搜索词放在地址栏，便于刷新与分享
const keyword = computed(() => String(route.query.q ?? '').trim());

const scrollRef = ref<HTMLDivElement>();
const articles = ref<ArticleSearchItem[]>([]);
const total = ref(0);
const loading = ref(false);
const reachEndVisible = ref(false);
const hasMore = computed(() => articles.value.length < total.value);

const emptyDescription = computed(() => (keyword.value
    ? '没有找到相关文章，换个关键字试试'
    : '输入关键字后即可搜索文章'));

let loadedPage = 0;
let requestId = 0;
let reachEndTimer: ReturnType<typeof setTimeout> | undefined;

// 关键字变化时清空列表，从第一页重新搜索
watch(keyword, () => {
    articles.value = [];
    total.value = 0;
    loadedPage = 0;
    reachEndVisible.value = false;
    scrollToTop();
    loadPage(1, true);
}, { immediate: true });

watch(() => articles.value.length, async () => {
    await nextTick();
    checkContainerFilled();
});

onBeforeUnmount(() => clearTimeout(reachEndTimer));

async function loadPage(page: number, reset: boolean) {
    if (!keyword.value) return;
    const currentRequest = ++requestId;
    loading.value = true;
    try {
        const res = await SearchArticles({ page, pageSize, search: keyword.value });
        // 丢弃过期请求的响应，避免旧关键字的结果混入当前列表
        if (currentRequest !== requestId) return;
        if (!res.success) {
            ElMessage.error(res.message);
            return;
        }
        const data = (res.data ?? {}) as Pagination<ArticleSearchItem>;
        const list = Array.isArray(data.data) ? data.data : [];
        articles.value = reset ? list : [...articles.value, ...list];
        total.value = data.total ?? articles.value.length;
        loadedPage = page;
    } catch (error) {
        if (currentRequest === requestId) {
            ElMessage.error(error instanceof Error ? error.message : '文章搜索失败');
        }
    } finally {
        if (currentRequest === requestId) loading.value = false;
    }
}

function handleScroll() {
    const el = scrollRef.value;
    if (!el) return;
    if (el.scrollHeight - el.scrollTop - el.clientHeight > 16) return;
    loadNextPage();
}

function loadNextPage() {
    if (loading.value || !keyword.value) return;
    if (!hasMore.value) {
        showReachEnd();
        return;
    }
    loadPage(loadedPage + 1, false);
}

function checkContainerFilled() {
    if (loading.value || !hasMore.value) return;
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

function openArticle(article: ArticleSearchItem) {
    Route.open(`/article/detail/${article.articleId}`);
}

function handleItemKeydown(event: KeyboardEvent, article: ArticleSearchItem) {
    if (event.target !== event.currentTarget) return;
    openArticle(article);
}

function goHome() {
    router.push('/index').catch(() => undefined);
}

function formatCount(value?: number) {
    const count = value ?? 0;
    if (count >= 10000) return `${(count / 10000).toFixed(1)}w`;
    if (count >= 1000) return `${(count / 1000).toFixed(1)}k`;
    return `${count}`;
}

function formatDate(value?: string | null) {
    if (!value) return '';
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return '';
    const pad = (num: number) => String(num).padStart(2, '0');
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

function escapeHtml(value: string) {
    return value.replace(/[&<>"']/g, char => {
        switch (char) {
            case '&': return '&amp;';
            case '<': return '&lt;';
            case '>': return '&gt;';
            case '"': return '&quot;';
            default: return '&#39;';
        }
    });
}

/** 转义文本并把命中的关键字包成 <mark> */
function highlight(value?: string, fallback = '') {
    const text = value || fallback;
    if (!keyword.value) return escapeHtml(text);
    const pattern = new RegExp(`(${keyword.value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')})`, 'gi');
    return text
        .split(pattern)
        .map((part, index) => (index % 2 === 1 ? `<mark class="search-hit">${escapeHtml(part)}</mark>` : escapeHtml(part)))
        .join('');
}

function resolveCover(article: ArticleSearchItem) {
    const value = (article.articleCover ?? '').trim();
    if (!value) return '';
    if (/^(https?:|data:|blob:)/i.test(value) || value.startsWith('/')) return value;
    if (value === DefaultArticleCover) return getSource(value, 'Images');
    return getSource(value, `Creations/${article.authorId}`);
}
</script>
<style scoped>
.search-page {
    display: flex;
    flex-direction: column;
    height: 100vh;
    text-align: left;
}

.search-header {
    flex: none;
    padding: 10px 20px;
    border-bottom: 1px solid var(--border);
}

.search-main {
    flex: 1 1 auto;
    display: flex;
    flex-direction: column;
    min-height: 0;
    width: 100%;
    max-width: 980px;
    margin: 0 auto;
    padding: 0 20px 24px;
    box-sizing: border-box;
}

.search-overview {
    flex: none;
    display: flex;
    flex-wrap: wrap;
    align-items: baseline;
    gap: 4px 12px;
    padding: 20px 4px 12px;
}

.search-title {
    margin: 0;
    color: #222226;
    font-size: 20px;
    font-weight: 600;
}

.search-word {
    margin-left: 4px;
    color: #fc5531;
}

.search-count {
    margin: 0;
    color: #8a8f99;
    font-size: 14px;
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

.article-item.has-cover {
    padding-right: 212px;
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

.article-title {
    margin: 0 0 8px;
    color: #222226;
    font-size: 21px;
    font-weight: 600;
    line-height: 1.4;
    letter-spacing: normal;
    transition: color 0.2s;
}

.article-item:hover .article-title {
    color: #fc5531;
}

.article-abstract {
    margin: 0;
    overflow: hidden;
    color: #8a8f99;
    font-size: 15px;
    line-height: 1.6;
    word-break: break-word;
    display: -webkit-box;
    -webkit-box-orient: vertical;
    -webkit-line-clamp: 2;
}

.article-item :deep(.search-hit) {
    padding: 0 1px;
    border-radius: 3px;
    background: #ffe9a8;
    color: #d4380d;
    font-weight: 600;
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

.article-meta {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 8px;
    margin-top: 12px;
    color: #8a8f99;
    font-size: 14px;
}

.meta-item {
    display: inline-flex;
    align-items: center;
    gap: 4px;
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
    font-size: 15px;
}

.meta-item + .meta-item::before {
    content: '·';
    margin-right: 8px;
    color: #c9cdd4;
}

.article-author {
    display: flex;
    align-items: center;
    gap: 8px;
    margin-left: auto;
    color: #55575c;
    font-size: 14px;
}

.author-avatar {
    display: block;
    flex: none;
    width: 26px;
    height: 26px;
    border-radius: 50%;
    overflow: hidden;
    object-fit: cover;
}

.author-name {
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
}

.article-empty {
    display: flex;
    align-items: center;
    justify-content: center;
    min-height: 320px;
    padding: 24px 0;
    box-sizing: border-box;
}

.home-button {
    --el-button-bg-color: #fc5531;
    --el-button-border-color: #fc5531;
    --el-button-hover-bg-color: #ff7045;
    --el-button-hover-border-color: #ff7045;
    padding: 0 22px;
}

.article-footer {
    display: flex;
    align-items: center;
    justify-content: center;
    min-height: 40px;
    color: #9aa0aa;
    font-size: 14px;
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

@media (max-width: 640px) {
    .search-header {
        padding: 10px 12px;
    }

    .search-main {
        padding: 0 12px 20px;
    }

    .article-item {
        padding: 16px 4px;
    }

    .article-item.has-cover {
        padding-right: 116px;
    }

    .article-cover {
        width: 104px;
        height: 80px;
        border-radius: 8px;
    }

    .article-author {
        margin-left: 0;
    }
}
</style>