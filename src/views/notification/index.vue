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
                            @click="openMessage(item)" @keydown.enter.self="openMessage(item)">
                            <el-avatar :size="44" :src="avatarOf(item)" class="message-avatar">
                                {{ initialOf(item) }}
                            </el-avatar>
                            <div class="message-body">
                                <div class="message-meta"
                                    :class="{ 'has-article': Boolean(item.articleTitle) }">
                                    <div class="message-meta-main">
                                        <el-tooltip :content="item.senderName || '系统通知'" placement="top"
                                            :show-after="200">
                                            <span class="message-sender">
                                                {{ item.senderName || '系统通知' }}
                                            </span>
                                        </el-tooltip>
                                        <span class="message-action"
                                            :class="{
                                                'is-comment': isCommentMessage(item),
                                                'is-emphasis': isCommentMessage(item) && Boolean(item.referenceContent)
                                            }">
                                            {{ actionTextOf(item) }}
                                        </span>
                                    </div>
                                    <template v-if="item.articleTitle">
                                        <el-tooltip v-if="item.articleId" :content="item.articleTitle"
                                            placement="top" :show-after="200">
                                            <router-link class="message-article-link"
                                                :to="`/article/detail/${item.articleId}`"
                                                @click.stop="markItemRead(item)">
                                                {{ item.articleTitle }}
                                            </router-link>
                                        </el-tooltip>
                                        <span v-else class="message-article-link is-plain">
                                            {{ item.articleTitle }}
                                        </span>
                                    </template>
                                </div>
                                <div v-if="showContent(item)" class="message-content-row"
                                    :class="{ 'has-reference': Boolean(item.referenceContent) }">
                                    <el-tooltip :content="item.content || item.title || '暂无内容'"
                                        placement="top" :show-after="200">
                                        <p class="message-content">
                                            {{ item.content || item.title || '暂无内容' }}
                                        </p>
                                    </el-tooltip>
                                    <el-tooltip v-if="item.referenceContent" :content="item.referenceContent"
                                        placement="top" :show-after="200">
                                        <span class="message-reference">
                                            {{ item.referenceContent }}
                                        </span>
                                    </el-tooltip>
                                </div>
                                <div class="message-actions">
                                    <span class="message-time">{{ formatDateTime(item.createTime) }}</span>
                                    <button v-if="isCommentMessage(item) && item.articleId"
                                        class="message-action-btn" type="button"
                                        title="回复" @click.stop="replyMessage(item)">
                                        <el-icon><ChatRound /></el-icon>
                                        回复
                                    </button>
                                    <button class="message-action-btn" type="button" title="删除该通知"
                                        :disabled="removingMessageIds.has(item.messageId)"
                                        @click.stop="removeMessage(item)">
                                        <el-icon><Delete /></el-icon>
                                        删除该通知
                                    </button>
                                </div>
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
import { ChatRound, Delete, Loading } from '@element-plus/icons-vue';
import AppHeader from '../../components/AppHeader.vue';
import { type User } from '../../api/user';
import { getSource, type PageResult } from '../../modules/Request.ts';
import stateStorage from '../../modules/StateStorage';
import {
    GetUserActionMessages,
    MakeAllMessageRead,
    MakeMessageRead,
    MessageType,
    MessageTypeLabels,
    RemoveMessage,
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
const removingMessageIds = ref(new Set<number>());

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

function markItemRead(item: MessageItem) {
    if (item.isRead) {
        return;
    }
    item.isRead = true;
    const type = resolveMessageType(item) ?? activeType.value;
    MakeMessageRead({ id: item.messageId, type }).catch(() => undefined);
}

function openMessage(item: MessageItem) {
    markItemRead(item);
    if (item.articleId) {
        router.push(`/article/detail/${item.articleId}`).catch(() => undefined);
    }
}

function resolveMessageType(item: MessageItem): MessageType | undefined {
    const record = item as unknown as Record<string, unknown>;
    const candidates = [item.type, record.messageType, record.notificationType];
    for (const raw of candidates) {
        if (raw == null) {
            continue;
        }
        if (typeof raw === 'number' && raw in MessageTypeLabels) {
            return raw as MessageType;
        }
        const text = String(raw);
        const numeric = Number(text);
        if (Number.isFinite(numeric) && numeric in MessageTypeLabels) {
            return numeric as MessageType;
        }
        const matched = Object.entries(MessageType).find(([key]) => key.toLowerCase() === text.toLowerCase());
        if (matched) {
            return matched[1];
        }
    }
    const detailType = resolveDetailType(item);
    return detailType !== undefined ? detailTypeToMessageType[detailType] : undefined;
}

function resolveDetailType(item: MessageItem): number | undefined {
    const record = item as unknown as Record<string, unknown>;
    const candidates = [item.notificationDetailType, record.detailType];
    for (const raw of candidates) {
        if (raw == null) {
            continue;
        }
        const numeric = Number(raw);
        if (Number.isFinite(numeric) && numeric > 0) {
            return numeric;
        }
    }
    return undefined;
}

function isCommentMessage(item: MessageItem) {
    const type = resolveMessageType(item);
    if (type !== undefined) {
        return type === MessageType.Comment;
    }
    const detailType = resolveDetailType(item);
    if (detailType !== undefined) {
        return detailType === 1 || detailType === 2;
    }
    if (activeType.value === MessageType.Comment) {
        return true;
    }
    return Boolean(item.referenceContent);
}

function commentActionOf(item: MessageItem) {
    return item.referenceContent ? '回复了你的评论' : '评论了你的文章';
}

const detailTypeToMessageType: Record<number, MessageType> = {
    1: MessageType.Comment,
    2: MessageType.Comment,
    3: MessageType.GetLikeOrDislike,
    4: MessageType.GetLikeOrDislike,
    5: MessageType.GetFollowedOrNot,
    6: MessageType.GetFollowedOrNot,
    7: MessageType.ArticleCollected,
    8: MessageType.ArticleCollected,
    9: MessageType.System,
    10: MessageType.At,
    11: MessageType.GetFollowedOrNot,
    12: MessageType.GetLikeOrDislike,
    13: MessageType.GetLikeOrDislike,
    14: MessageType.MessageTrans
};

const detailTypeActions: Record<number, string> = {
    3: '赞了你的文章',
    4: '踩了你的文章',
    5: '关注了你',
    6: '取消关注了你',
    7: '收藏了你的文章',
    8: '取消收藏了你的文章',
    10: '@了你',
    11: '取消关注了你',
    12: '赞了你的评论',
    13: '踩了你的评论'
};

function nonCommentActionOf(item: MessageItem) {
    if (item.actionDesc) {
        return item.actionDesc;
    }
    const detailType = resolveDetailType(item);
    return detailType !== undefined ? detailTypeActions[detailType] : undefined;
}

function actionTextOf(item: MessageItem) {
    if (isCommentMessage(item)) {
        return commentActionOf(item);
    }
    return nonCommentActionOf(item) ?? typeLabelOf(item);
}

function showContent(item: MessageItem) {
    return isCommentMessage(item) || !nonCommentActionOf(item);
}

function replyMessage(item: MessageItem) {
    markItemRead(item);
    if (!item.articleId) {
        return;
    }
    router.push(`/article/detail/${item.articleId}#comments`).catch(() => undefined);
}

async function removeMessage(item: MessageItem) {
    if (removingMessageIds.value.has(item.messageId)) {
        return;
    }
    removingMessageIds.value = new Set(removingMessageIds.value).add(item.messageId);
    try {
        const res = await RemoveMessage(item.messageId);
        if (!res.success) {
            ElMessage.error(res.message || '删除消息失败');
            return;
        }
        messages.value = messages.value.filter(message => message.messageId !== item.messageId);
    } catch (error) {
        ElMessage.error(error instanceof Error ? error.message : '删除消息失败');
    } finally {
        const next = new Set(removingMessageIds.value);
        next.delete(item.messageId);
        removingMessageIds.value = next;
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
    const type = resolveMessageType(item);
    return (type !== undefined ? MessageTypeLabels[type] : undefined) ?? '通知';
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
    --el-button-hover-text-color: #00aeec;
    --el-button-hover-bg-color: rgba(0, 174, 236, 0.08);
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

.message-meta.has-article {
    position: relative;
    display: flex;
    align-items: center;
    min-height: 22px;
}

.message-meta.has-article .message-meta-main {
    max-width: 27%;
}

.message-meta.has-article .message-article-link {
    position: absolute;
    top: 50%;
    left: 50%;
    max-width: 44%;
    transform: translate(-50%, -50%);
}

.message-meta-main {
    display: flex;
    align-items: center;
    gap: 8px;
    min-width: 0;
    overflow: hidden;
}

.message-sender {
    min-width: 0;
    overflow: hidden;
    color: #222226;
    font-size: 14px;
    font-weight: 600;
    text-overflow: ellipsis;
    white-space: nowrap;
}

.message-action {
    flex-shrink: 0;
    color: #8a8f99;
    font-size: 13px;
    white-space: nowrap;
}

.message-action.is-comment {
    font-size: 12px;
}

.message-action.is-emphasis {
    color: #fc5531;
    font-weight: 500;
}

.message-article-link {
    display: block;
    min-width: 0;
    max-width: 100%;
    overflow: hidden;
    color: #4e5969;
    font-size: 13px;
    font-weight: 600;
    text-align: center;
    text-decoration: none;
    text-overflow: ellipsis;
    white-space: nowrap;
    transition: color 0.2s;
}

.message-article-link:hover {
    color: #00aeec;
    text-decoration: underline;
}

.message-article-link.is-plain {
    cursor: default;
}

.message-article-link.is-plain:hover {
    color: #4e5969;
    text-decoration: none;
}

.message-time {
    color: #b8bcc4;
    white-space: nowrap;
}

.message-content-row {
    display: flex;
    align-items: baseline;
    gap: 16px;
    margin-top: 6px;
}

.message-content-row.has-reference .message-content {
    max-width: 45%;
}

.message-content {
    flex: 1 1 auto;
    min-width: 0;
    margin: 0;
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

.message-reference {
    flex: 0 1 55%;
    max-width: 55%;
    overflow: hidden;
    color: #b8bcc4;
    font-size: 13px;
    text-align: right;
    text-overflow: ellipsis;
    white-space: nowrap;
}

.message-actions {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 18px;
    margin-top: 8px;
    color: #8a8f99;
    font-size: 13px;
}

.message-action-btn {
    display: inline-flex;
    align-items: center;
    gap: 5px;
    padding: 0;
    border: 0;
    background: transparent;
    color: #8a8f99;
    font: inherit;
    cursor: pointer;
    transition: color 0.2s;
}

.message-action-btn:hover {
    color: #00aeec;
}

.message-action-btn:disabled {
    color: #c9cdd4;
    cursor: not-allowed;
}

.message-action-btn .el-icon,
.message-action-btn svg {
    width: 15px;
    height: 15px;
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