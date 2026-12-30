<script setup lang="ts">
import { onMounted, onUnmounted } from 'vue';
import { isAxiosError } from 'axios';
import { ElMessage } from 'element-plus';
import { useRouter } from 'vue-router';
import { HeatbeatWith, type User } from './api/user';
import stateStroge from './modules/StateStorage';
let timer: number | undefined;
const interval = 1000 * 60 * 3;
const router = useRouter();

onMounted(() => {
    const user = stateStroge.get<User>("User");
    if (!user || !user.token || !user.userId) {
        stateStroge.remove("User");
        if (window.location.pathname !== "/login")
            void router.replace('/login');
        return;
    }

    let checking = false;
    let stopped = false;

    const redirectToLogin = () => {
        if (stopped)
            return;

        stopped = true;
        stateStroge.remove("User");
        if (timer !== undefined)
            clearInterval(timer);
        ElMessage.warning('登录状态已失效，请重新登录');
        void router.replace('/login');
    };

    const checkToken = async () => {
        if (checking || stopped)
            return;

        checking = true;
        try {
            const response = await HeatbeatWith(user.token, user.userId);
            if (!response.success || !response.data)
                {
                    redirectToLogin();
                    stateStroge.clear();
                }
        } catch (error) {
            if (isAxiosError(error) && (error.response?.status === 401 || error.response?.status === 403))
                redirectToLogin();
            else
                console.error("Heartbeat request failed", error);
        } finally {
            checking = false;
        }
    };

    void checkToken();
    if (user)
        timer = window.setInterval(() => void checkToken(), interval);
});

onUnmounted(() => {
    if (timer !== undefined)
        clearInterval(timer);
});
</script>

<template>
    <RouterView />
</template>

<style>
#app {
    height: 100vh;
}
</style>
