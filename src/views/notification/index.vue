<template>
    <div class="message-page">
        <app-header />

        <main class="message-main">
            <aside class="message-sidebar" aria-label="消息分类">
                <h1 class="sidebar-title">
                    <el-icon class="sidebar-title-icon">
                        <ChatDotSquare />
                    </el-icon>
                    消息中心
                </h1>
                <ul class="category-list">
                    <li v-for="item in categories" :key="item.key" class="category-item"
                        :class="{ 'is-active': item.type === activeType }" tabindex="0"
                        @click="selectCategory(item.type)" @keydown.enter="selectCategory(item.type)">
                        <span class="category-dot" aria-hidden="true"></span>
                        <span class="category-name">{{ item.label }}</span>
                    </li>
                </ul>
            </aside>

            <section class="message-panel" aria-label="消息列表">
                <header class="panel-header">
                    <h2 class="panel-title">{{ activeLabel }}</h2>
                    <el-button class="panel-action" text
                        :disabled="!hasUnreadMessages || markingAll || loading"
                        :loading="markingAll" @click="markAllRead">
                        全部已读
                    </el-button>
                </header>

                <div ref="scrollRef" class="message-scroll" @scroll.passive="handleScroll">
                    <ul v-if="messages.length" class="message-list">
                        <li v-for="item in messages" :key="item.messageId" class="message-item"
                            :class="{ 'is-unread': !item.isRead }" tabindex="0"
                            @click="openMessage(item)" @keydown.enter="openMessage(item)">
                            <el-avatar :size="44" :src="avatarOf(item)" class="message-avatar">
                                {{ initialOf(item) }}
                            </el-avatar>
                            <div class="message-body">
                                <div class="message-meta">
                                    <span class="message-sender">{{ item.senderName || '系统通知' }}</span>
                                    <span class="message-type">{{ typeLabelOf(item) }}</span>
                                    <span class="message-time">{{ formatDateTime(item.createTime) }}</span>
                                </div>
                                <p class="message-content" :title="item.content || item.title">
                                    {{ item.content || item.title || '暂无内容' }}
                                </p>
                            </div>
                            <span v-if="!item.isRead" class="unread-dot" aria-label="未读"></span>
                        </li>
                    </ul>

                    <el-empty v-else-if="!loading" description="暂无消息" :image-size="110" />

                    <div class="message-footer">
                        <span v-if="loading" class="footer-loading">
                            <el-icon class="is-loading">
                                <Loading />
                            </el-icon>
                            加载中...
                        </span>
                        <span v-else-if="messages.length && reachEnd" class="footer-end">已经到底了</span>
                    </div>
                </div>
            </section>
        </main>
    </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { Loading } from '@element-plus/icons-vue';
import AppHeader from '../../components/AppHeader.vue';
import { type User } from '../../api/user';
import { getSource, type PageResult } from '../../modules/Request.ts';
import stateStorage from '../../modules/StateStorage';
import {
    GetUserActionMessages,
    MakeAllMessageRead,
    MarkMessageRead,
    NotificationDetailType,
    MessageType,
    MessageTypeLabels,
    type MessageItem
} from '../../api/message.ts';

interface CategoryItem {
    key: string;
    label: string;
    type: MessageType;
}

const pageSize = 20;

const orderedMessageTypes = [
    MessageType.MessageTrans,
    ...Object.values(MessageType).filter(type => type !== MessageType.MessageTrans)
];

const categories: CategoryItem[] = [
    ...orderedMessageTypes.map(type => ({
        key: `type-${type}`,
        label: MessageTypeLabels[type],
        type
    }))
];

const router = useRouter();
const route = useRoute();
const activeType = ref<MessageType>(parseTypeQuery(route.query.type));
const messages = ref<MessageItem[]>([]);
const loading = ref(false);
const markingAll = ref(false);
const page = ref(1);
const totalPage = ref(0);
const scrollRef = ref<HTMLDivElement | null>(null);

const activeLabel = computed(
    () => categories.find(item => item.type === activeType.value)?.label ?? '我的消息'
);
const reachEnd = computed(() => page.value >= totalPage.value);
const hasUnreadMessages = computed(() => messages.value.some(item => !item.isRead));

watch(activeType, () => {
    loadMessages();
});

watch(() => route.query.type, value => {
    activeType.value = parseTypeQuery(value);
});

onMounted(() => {
    loadMessages();
});

function parseTypeQuery(value: unknown): MessageType {
    const raw = Array.isArray(value) ? value[0] : value;
    const type = Number(raw);
    return Object.values(MessageType).includes(type as MessageType)
        ? (type as MessageType)
        : MessageType.MessageTrans;
}

function selectCategory(type: MessageType) {
    if (type === activeType.value) {
        return;
    }
    router.replace({ path: '/notification', query: { type: String(type) } }).catch(() => undefined);
    scrollRef.value?.scrollTo({ top: 0 });
}

async function loadMessages(append = false) {
    if (loading.value || (append && reachEnd.value)) {
        return;
    }
    const userId = stateStorage.get<User>('User')?.userId;
    if (!userId) {
        ElMessage.error('请先登录后查看消息');
        return;
    }
    const nextPage = append ? page.value + 1 : 1;
    loading.value = true;
    try {
        const res = await GetUserActionMessages({
            page: nextPage,
            pageSize,
            notificationDetailType: NotificationDetailType.Messaging,
            userId,
            notificationType: activeType.value
        });
        if (!res.success) {
            ElMessage.error(res.message);
            return;
        }
        const result = res.data as PageResult<MessageItem>;
        const list = result?.data ?? [];
        messages.value = append ? [...messages.value, ...list] : list;
        totalPage.value = result?.totalPage ?? 0;
        page.value = result?.page ?? nextPage;
    } catch (error) {
        ElMessage.error(error instanceof Error ? error.message : '消息加载失败');
    } finally {
        loading.value = false;
    }
}

function handleScroll() {
    const el = scrollRef.value;
    if (!el || loading.value || reachEnd.value) {
        return;
    }
    if (el.scrollTop + el.clientHeight >= el.scrollHeight - 80) {
        loadMessages(true);
    }
}

function openMessage(item: MessageItem) {
    if (!item.isRead) {
        item.isRead = true;
        MarkMessageRead(item.messageId).catch(() => undefined);
    }
    if (item.articleId) {
        router.push(`/article/detail/${item.articleId}`).catch(() => undefined);
    }
}

async function markAllRead() {
    if (!hasUnreadMessages.value || markingAll.value || loading.value) {
        return;
    }
    const userId = stateStorage.get<User>('User')?.userId;
    if (!userId) {
        ElMessage.error('请先登录后操作');
        return;
    }
    markingAll.value = true;
    try {
        const res = await MakeAllMessageRead(userId);
        if (!res.success) {
            ElMessage.error(res.message);
            return;
        }
        messages.value.forEach(item => {
            item.isRead = true;
        });
        ElMessage.success('已全部标记为已读');
    } catch (error) {
        ElMessage.error(error instanceof Error ? error.message : '操作失败');
    } finally {
        markingAll.value = false;
    }
}

function avatarOf(item: MessageItem) {
    return item.senderAvatar ? getSource(item.senderAvatar, 'Images') : undefined;
}

function initialOf(item: MessageItem) {
    return (item.senderName || '系统').slice(0, 1);
}

function typeLabelOf(item: MessageItem) {
    return MessageTypeLabels[item.type] ?? '消息';
}

function formatDateTime(value?: string) {
    if (!value) return '';
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return '';
    const pad = (num: number) => String(num).padStart(2, '0');
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())} ${pad(date.getHours())}:${pad(date.getMinutes())}`;
}
</script>

<style scoped>
.message-page {
    min-height: 100vh;
    background: #fff;
    color: #222226;
    text-align: left;
}

.message-main {
    display: grid;
    grid-template-columns: 200px minmax(0, 1fr);
    gap: 24px;
    width: 100%;
    max-width: 980px;
    margin: 24px auto 40px;
    padding: 0 20px;
    box-sizing: border-box;
}

.sidebar-title {
    display: flex;
    align-items: center;
    gap: 8px;
    margin: 4px 0 16px;
    color: #222226;
    font-size: 18px;
    font-weight: 600;
}

.sidebar-title-icon {
    font-size: 20px;
    color: #fc5531;
}

.category-list {
    margin: 0;
    padding: 0;
    list-style: none;
}

.category-item {
    position: relative;
    display: flex;
    align-items: center;
    gap: 10px;
    padding: 10px 12px;
    border-radius: 8px;
    color: #4e5969;
    font-size: 15px;
    cursor: pointer;
    transition: background-color 0.2s, color 0.2s;
}

.category-item:focus-visible {
    outline: 2px solid #fc5531;
    outline-offset: -2px;
}

.category-item:hover {
    background: #f7f8fa;
}

.category-item.is-active {
    color: #fc5531;
    font-weight: 600;
    background: #fff1ec;
}

.category-dot {
    width: 6px;
    height: 6px;
    border-radius: 50%;
    background: #c9cdd4;
    flex-shrink: 0;
}

.category-item.is-active .category-dot {
    background: #fc5531;
}

.message-panel {
    display: flex;
    flex-direction: column;
    min-width: 0;
    height: calc(100vh - 160px);
    min-height: 420px;
    border: 1px solid #e5e4e7;
    border-radius: 12px;
    background: #fff;
    overflow: hidden;
}

.panel-header {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 12px;
    flex: none;
    padding: 14px 20px;
    border-bottom: 1px solid #e5e4e7;
}

.panel-title {
    margin: 0;
    color: #222226;
    font-size: 16px;
    font-weight: 600;
}

.panel-action {
    --el-button-text-color: #8a8f99;
    --el-button-hover-text-color: #fc5531;
    --el-button-hover-bg-color: #fff1ec;
}

.message-scroll {
    flex: 1 1 auto;
    min-height: 0;
    overflow-y: auto;
}

.message-list {
    margin: 0;
    padding: 0;
    list-style: none;
}

.message-item {
    position: relative;
    display: flex;
    align-items: flex-start;
    gap: 12px;
    padding: 16px 20px;
    border-bottom: 1px solid #f2f3f5;
    cursor: pointer;
    transition: background-color 0.2s;
}

.message-item:last-child {
    border-bottom: 0;
}

.message-item:hover {
    background: #fafbfc;
}

.message-item:focus-visible {
    outline: 2px solid #fc5531;
    outline-offset: -2px;
}

.message-avatar {
    flex-shrink: 0;
    background: linear-gradient(135deg, #f2a65a, #d97541);
    color: #fff;
    font-size: 15px;
    font-weight: 600;
}

.message-body {
    min-width: 0;
    flex: 1;
}

.message-meta {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 8px;
    padding-right: 16px;
    font-size: 13px;
    color: #8a8f99;
}

.message-sender {
    color: #222226;
    font-size: 14px;
    font-weight: 600;
}

.message-type {
    padding: 1px 8px;
    border: 1px solid #e5e4e7;
    border-radius: 999px;
    color: #8a8f99;
    font-size: 12px;
}

.message-time {
    margin-left: auto;
}

.message-content {
    margin: 6px 0 0;
    color: #6b7280;
    font-size: 14px;
    line-height: 1.6;
    word-break: break-word;
    display: -webkit-box;
    overflow: hidden;
    -webkit-box-orient: vertical;
    -webkit-line-clamp: 2;
}

.message-item.is-unread .message-content {
    color: #222226;
}

.unread-dot {
    position: absolute;
    top: 20px;
    right: 14px;
    width: 8px;
    height: 8px;
    border-radius: 50%;
    background: #fc5531;
}

.message-footer {
    display: flex;
    align-items: center;
    justify-content: center;
    min-height: 48px;
    color: #8a8f99;
    font-size: 13px;
}

.footer-loading {
    display: inline-flex;
    align-items: center;
    gap: 6px;
}

.footer-end {
    color: #b8bcc4;
}

@media (max-width: 800px) {
    .message-main {
        grid-template-columns: minmax(0, 1fr);
        gap: 16px;
        margin: 16px auto 24px;
    }

    .category-list {
        display: flex;
        flex-wrap: wrap;
        gap: 8px;
    }

    .category-item {
        padding: 8px 12px;
    }

    .message-panel {
        height: calc(100vh - 240px);
    }

    .message-item {
        padding: 14px 16px;
    }

    .unread-dot {
        top: 18px;
        right: 10px;
    }
}
</style>