<template>
    <div id="main">
        <app-header />
        <main class="home-content">
            <section class="home-articles" aria-label="文章列表">
                <h1 class="section-title">文章列表</h1>
                <articles-view v-model:query="articleQuery" :articles="articles" :loading="articlesLoading"
                    height="calc(100vh - 210px)" @change="loadArticles" @create="createArticle"
                    :withUserCreation="false" @article-click="openArticle" />
            </section>
            <aside class="home-sidebar">
                <ArticleRanking />
            </aside>
        </main>
    </div>
</template>
<script setup lang="ts">
import { ref, onMounted } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { GetRecentArticles, type ArticleListItem } from '../api/article';
import type { BasePageQuery, PageResult } from '../modules/Request';
import ArticleRanking from '../components/ArticleRanking.vue';
import AppHeader from '../components/AppHeader.vue';
import { Route } from '../modules/Route.ts';

const router = useRouter();

onMounted(() => {
    loadArticles();
});

function createArticle() {
    router.push('/article/editor');
}

const articleQuery = ref<BasePageQuery>({
    page: 1,
    pageSize: 10,
});
const articlesLoading = ref(false);
const articles = ref<PageResult<ArticleListItem>>({
    page: 1,
    pageSize: 10,
    total: 0,
    totalPage: 0,
    data: [],
});

let articleRequestId = 0;

async function loadArticles(query = articleQuery.value) {
    articleQuery.value = query;
    const requestId = ++articleRequestId;
    articlesLoading.value = true;
    try {
        const result = await GetRecentArticles({ ...query });
        // 丢弃过期请求的响应，避免旧分页条件的数据混进当前列表
        if (requestId !== articleRequestId) return;
        if (!result.success) {
            ElMessage.error(result.message);
            return;
        }
        const data = result.data ?? {
            page: query.page,
            pageSize: query.pageSize,
            total: 0,
            totalPage: 0,
            data: [],
        };
        articles.value = data;
    } catch (error) {
        if (requestId !== articleRequestId) return;
        ElMessage.error(error instanceof Error ? error.message : '文章加载失败');
    } finally {
        if (requestId === articleRequestId) {
            articlesLoading.value = false;
        }
    }
}

function openArticle(article: ArticleListItem) {
    Route.open(`/article/detail/${article.articleId}`);
}

</script>
<style scoped>
#main {
    padding: 10px 20px;
    border-bottom: 1px solid var(--border);
    text-align: left;
}

.home-content {
    display: grid;
    grid-template-columns: minmax(0, 1fr) minmax(320px, 30%);
    gap: 24px;
    width: 100%;
    max-width: 1440px;
    margin: 24px 0 0;
}

.home-articles {
    min-width: 0;
    padding: 0 16px;
}

.section-title {
    margin: 0;
    padding: 0 4px 12px;
    color: #222226;
    font-size: 20px;
    font-weight: 600;
}

.home-sidebar {
    min-width: 0;
}

@media (max-width: 800px) {
    .home-content {
        grid-template-columns: minmax(0, 1fr);
        gap: 20px;
    }

    .home-articles {
        padding: 0;
    }

    .home-sidebar {
        margin-top: 20px;
    }
}
</style>