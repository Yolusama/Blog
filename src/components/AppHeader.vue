<template>
    <el-row class="header" :gutter="16" align="middle">
        <el-col :span="4" class="header-logo">
            <el-tooltip content="Blog首页" placement="bottom">
                <el-image src="/blog.jpg" fit="cover" class="blog-image" alt="Blog Logo" role="button" tabindex="0"
                    aria-label="返回首页" @click="goHome" @keydown.enter="goHome" />
            </el-tooltip>
        </el-col>
        <el-col :span="14" class="header-search">
            <div class="search-bar" @keydown.enter="submitSearch">
                <el-select v-model="keyWord" class="search-select" placeholder="搜索" filterable clearable remote
                    :remote-method="getRemoteContent">
                    <el-option v-for="item in searchContent" :key="item" :label="item" :value="item" />
                </el-select>
                <el-button type="primary" @click="submitSearch">
                    <el-icon>
                        <Search />
                    </el-icon>
                </el-button>
            </div>
        </el-col>
        <el-col :span="6" class="header-actions">
            <el-popover placement="bottom-end" trigger="click" :width="268" :popper-style="{ padding: '0' }">
                <template #reference>
                    <el-avatar circle :size="40" :src="getSource(user.avatar, 'Images')" class="user-avatar" />
                </template>
                <div class="user-card">
                    <div class="user-card-profile">
                        <el-avatar circle :size="56" :src="getSource(user.avatar, 'Images')"
                            class="user-card-avatar" />
                        <span class="user-card-name">{{ user.nickname || '未登录' }}</span>
                    </div>
                    <div class="user-card-email" :class="{ 'is-empty': !user.email }" :title="user.email || '未绑定邮箱'">
                        <el-icon class="user-card-email-icon">
                            <Message />
                        </el-icon>
                        <span class="user-card-email-text">{{ user.email || '未绑定邮箱' }}</span>
                    </div>
                    <div class="user-card-stats">
                        <div v-for="stat in stats" :key="stat.label" class="user-card-stat">
                            <span class="stat-value">{{ stat.value }}</span>
                            <span class="stat-label">{{ stat.label }}</span>
                        </div>
                    </div>
                    <ul class="user-card-menu">
                        <li v-for="item in menus" :key="item.key" class="user-card-menu-item"
                            @click="handleMenuSelect(item.key)">
                            <el-icon class="menu-icon">
                                <component :is="item.icon" />
                            </el-icon>
                            <span>{{ item.label }}</span>
                        </li>
                    </ul>
                </div>
            </el-popover>
            <el-popover placement="bottom-end" trigger="hover" :width="150" :popper-style="{ padding: '6px' }">
                <template #reference>
                    <el-badge class="message-badge" :value="unreadMessageCount" :max="99"
                        :hidden="!unreadMessageCount">
                        <button class="message-entry" type="button" aria-label="消息中心" @click="openMessages">
                            <el-icon class="message-icon">
                                <ChatDotSquare />
                            </el-icon>
                            <span class="message-label">消息</span>
                        </button>
                    </el-badge>
                </template>
                <ul class="message-menu">
                    <li v-for="item in messageMenus" :key="item.key" class="message-menu-item"
                        @click="openMessageCategory(item.type)">
                        {{ item.label }}
                    </li>
                </ul>
            </el-popover>
            <el-button type="warning" class="create-button" @click="createArticle">
                <el-icon>
                    <Plus />
                </el-icon>
                创作
            </el-button>
        </el-col>
    </el-row>
    <div class="header-spacer" aria-hidden="true"></div>
</template>

<script setup lang="ts">
import { onMounted, onUnmounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { getSource } from '../modules/Request.ts';
import { Route } from '../modules/Route.ts';
import stateStorage from '../modules/StateStorage.ts';
import { GetUserStatisticData, type User } from '../api/user.ts';
import { MessageType, MessageTypeLabels } from '../api/message.ts';
import { CheckNotifications, GetUnreadNotificationCount } from '../api/Notification.ts';
import { subscribeNotification } from '../modules/NotificationHub.ts';

/**
 * 站点顶部导航：Logo 回首页、关键字搜索并跳转搜索页、用户卡片与创作入口。
 * 同时通过 SignalR 订阅 ReceiveMessage 推送，实时刷新未读消息角标。
 * initialKeyword 用于在搜索页回显当前搜索词。
 */
const props = withDefaults(defineProps<{
    initialKeyword?: string;
}>(), {
    initialKeyword: '',
});

const router = useRouter();
const route = useRoute();

const keyWord = ref(props.initialKeyword);
const searchContent = ref<string[]>([]);
const unreadMessageCount = ref(0);
const user = ref<User>({
    userId: 0,
    nickname: '',
    email: '',
    token: '',
    gender: 0,
    avatar: ''
});

const stats = ref([
    { label: '粉丝', value: '--' },
    { label: '关注', value: '--' },
    { label: '获赞', value: '--' }
]);

const menus = [
    { key: 'home', label: '我的主页', icon: 'House', path: '/index' },
    { key: 'profile', label: '个人中心', icon: 'User', path: '/user/profile' },
    { key: 'content', label: '内容管理', icon: 'Opportunity', path: '/article/creation' }
];

const orderedMessageTypes = [
    MessageType.MessageTrans,
    ...Object.values(MessageType).filter(type => type !== MessageType.MessageTrans)
];

const messageMenus = [
    ...orderedMessageTypes.map(type => ({
        key: `type-${type}`,
        label: MessageTypeLabels[type],
        type: type as MessageType
    }))
];

let contentRequestId = 0;
let unreadCountRequestId = 0;
let unsubscribeNotification: (() => void) | null = null;
let checkingNotifications = false;

onMounted(() => {
    const storedUser = stateStorage.get<User>('User');
    if (storedUser) {
        user.value = storedUser;
    }
    loadUnreadNotificationCount();
    void loadUserStatistics();
    // 未登录时不建立 Hub 连接：/ws-hub 需要 JWT 中的用户身份
    if (user.value.userId) {
        unsubscribeNotification = subscribeNotification(() => {
            void loadUnreadNotificationCount();
        });
    }
});

onUnmounted(() => {
    unsubscribeNotification?.();
    unsubscribeNotification = null;
});

async function loadUserStatistics() {
    const userId = user.value.userId;
    if (!userId) {
        stats.value = [
            { label: '粉丝', value: '--' },
            { label: '关注', value: '--' },
            { label: '获赞', value: '--' }
        ];
        return;
    }
    try {
        const res = await GetUserStatisticData(userId);
        if (!res.success) return;
        const data = res.data as {
            fansCount?: number;
            followingCount?: number;
            likesCount?: number;
        } | undefined;
        stats.value = [
            { label: '粉丝', value: String(Number(data?.fansCount) || 0) },
            { label: '关注', value: String(Number(data?.followingCount) || 0) },
            { label: '获赞', value: String(Number(data?.likesCount) || 0) }
        ];
    } catch {
        // 统计数据获取失败时保留占位值
    }
}

async function loadUnreadNotificationCount() {
    const userId = user.value.userId;
    if (!userId) {
        return;
    }
    const requestId = ++unreadCountRequestId;
    try {
        const res = await GetUnreadNotificationCount(userId);
        if (res.success && requestId === unreadCountRequestId) {
            unreadMessageCount.value = Number(res.data) || 0;
        }
    } catch {
        // 未读数获取失败不影响导航使用
    }
}

async function openMessages() {
    if (checkingNotifications) {
        return;
    }
    await markNotificationsChecked();
    router.push({ path: '/notification', query: { type: String(MessageType.MessageTrans) } }).catch(() => {});
}

async function markNotificationsChecked() {
    const userId = user.value.userId;
    if (!userId || checkingNotifications) {
        return;
    }
    checkingNotifications = true;
    unreadCountRequestId += 1;
    try {
        const res = await CheckNotifications(userId);
        if (res.success) {
            unreadCountRequestId += 1;
            unreadMessageCount.value = 0;
        }
    } catch {
        // 标记已读失败时保留角标，下次点击或推送会重新同步
    } finally {
        checkingNotifications = false;
    }
}

function openMessageCategory(type: MessageType) {
    const query = { type: String(type) };
    router.push({ path: '/notification', query }).catch(() => undefined);
}

watch(() => props.initialKeyword, value => {
    keyWord.value = value;
});

function goHome() {
    if (route.name === 'Index') return;
    router.push('/index').catch(() => undefined);
}

function submitSearch() {
    const keyword = keyWord.value.trim();
    if (!keyword) {
        ElMessage.warning('请输入搜索内容');
        return;
    }
    router.push({ name: 'ArticleSearch', query: { q: keyword } }).catch(() => undefined);
}

function createArticle() {
    router.push('/article/editor').catch(() => undefined);
}

function handleMenuSelect(key: string) {
    const menu = menus.find(item => item.key === key);
    if (menu?.path) {
        Route.open(menu.path);
    }
}

async function getRemoteContent(query: string) {
    const keyword = query.trim();
    const requestId = ++contentRequestId;
    if (!keyword) {
        searchContent.value = [];
        return;
    }
    // Simulate an API call
    const results = await new Promise<string[]>(resolve => {
        setTimeout(() => {
            resolve([`${keyword} result 1`, `${keyword} result 2`, `${keyword} result 3`]);
        }, 500);
    });
    if (requestId !== contentRequestId) return;
    searchContent.value = results;
}
</script>

<style scoped>
.header,
.header-spacer {
    --app-header-height: 60px;
}

.header {
    position: fixed;
    top: 0;
    right: 0;
    left: 0;
    z-index: 1000;
    box-sizing: border-box;
    height: var(--app-header-height);
    padding: 0 24px;
    background: var(--bg);
    background: color-mix(in srgb, var(--bg) 88%, transparent);
    border-bottom: 1px solid var(--border);
    backdrop-filter: blur(10px);
    flex-wrap: nowrap;
    width: 100%;
    text-align: left;
}

.header-spacer {
    height: var(--app-header-height);
}

.header-logo,
.header-search,
.header-actions {
    display: flex;
    align-items: center;
    min-width: 0;
    flex-wrap: nowrap;
}

.search-bar {
    display: flex;
    align-items: center;
    gap: 8px;
    width: 100%;
    max-width: 420px;
}

.search-select {
    flex: 1;
    min-width: 0;
}

.header-actions {
    justify-content: flex-end;
    gap: 12px;
}

.create-button {
    flex-shrink: 0;
}

.blog-image {
    width: 40px;
    height: 40px;
    border-radius: 8px;
    flex-shrink: 0;
    cursor: pointer;
}

.blog-image:focus-visible {
    outline: 2px solid #fc5531;
    outline-offset: 2px;
}

.user-avatar {
    flex-shrink: 0;
    cursor: pointer;
}

.message-entry {
    display: flex;
    flex-direction: column;
    align-items: center;
    gap: 2px;
    padding: 0 4px;
    border: 0;
    background: none;
    color: #6b6a72;
    font: inherit;
    cursor: pointer;
    transition: color 0.2s;
}

.message-entry:hover,
.message-entry:focus-visible {
    color: #fc5531;
}

.message-icon {
    font-size: 21px;
}

.message-label {
    font-size: 12px;
    line-height: 1;
}

.message-menu {
    margin: 0;
    padding: 0;
    list-style: none;
}

.message-menu-item {
    padding: 8px 12px;
    border-radius: 6px;
    color: #4e5969;
    font-size: 14px;
    line-height: 1.4;
    cursor: pointer;
    transition: background-color 0.2s, color 0.2s;
}

.message-menu-item:hover {
    background: #fff1ec;
    color: #fc5531;
}

.user-card {
    text-align: left;
}

.user-card-profile {
    display: flex;
    align-items: center;
    justify-content: center;
    gap: 14px;
    padding: 16px 16px 12px;
}

.user-card-avatar {
    flex-shrink: 0;
}

.user-card-name {
    flex: 1;
    min-width: 0;
    font-size: 19px;
    font-weight: 600;
    color: var(--text-h);
    overflow: hidden;
    white-space: nowrap;
    text-overflow: ellipsis;
}

.user-card-email {
    display: flex;
    align-items: center;
    gap: 6px;
    margin: 0 16px;
    padding: 6px 10px;
    border-radius: 8px;
    background: var(--accent-bg);
    color: #6b6a72;
    font-size: 13px;
    line-height: 1.4;
    cursor: default;
    transition: background-color 0.2s, color 0.2s;
}

.user-card-email:hover {
    color: var(--text-h);
}

.user-card-email.is-empty {
    color: #9c9ba1;
    font-style: italic;
}

.user-card-email-icon {
    flex-shrink: 0;
    font-size: 14px;
}

.user-card-email-text {
    flex: 1;
    min-width: 0;
    overflow: hidden;
    white-space: nowrap;
    text-overflow: ellipsis;
}

.user-card-stats {
    display: flex;
    padding: 12px 0 14px;
    border-bottom: 1px solid var(--border);
}

.user-card-stat {
    flex: 1;
    display: flex;
    flex-direction: column;
    align-items: center;
    gap: 6px;
}

.stat-value {
    font-size: 17px;
    font-weight: 600;
    color: var(--text-h);
}

.stat-label {
    font-size: 13px;
    color: #9c9ba1;
}

.user-card-menu {
    list-style: none;
    margin: 0;
    padding: 8px 0;
}

.user-card-menu-item {
    display: flex;
    align-items: center;
    gap: 14px;
    padding: 12px 16px;
    font-size: 16px;
    color: var(--text-h);
    cursor: pointer;
    transition: background-color 0.2s;
}

.user-card-menu-item:hover {
    background: var(--accent-bg);
}

.menu-icon {
    font-size: 20px;
    color: var(--text-h);
}

@media (max-width: 640px) {
    .header {
        padding: 0 16px;
    }

    .message-label {
        display: none;
    }

    .blog-image {
        width: 34px;
        height: 34px;
    }

    .user-avatar {
        width: 34px;
        height: 34px;
    }

    .create-button {
        padding: 8px 12px;
    }
}
</style>
