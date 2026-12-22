<script setup lang="ts">
import { onMounted, onUnmounted } from 'vue';
import { isAxiosError } from 'axios';
import { HeatbeatWith, type User } from './api/user';
import stateStroge from './modules/StateStorage';
import { Route } from './modules/Route';
let timer: number | undefined;
const interval = 1000 * 60 * 3;

onMounted(() => {
    const user = stateStroge.get<User>("User");
    if (!user || !user.token || !user.userId) {
        stateStroge.remove("User");
        if (window.location.pathname !== "/login")
            Route.switch("/login");
        return;
    }

    let checking = false;
    let stopped = false;

    const redirectToLogin = () => {
        stopped = true;
        stateStroge.remove("User");
        if (timer !== undefined)
            clearInterval(timer);
        Route.switch("/login");
    };

    const checkToken = async () => {
        if (checking || stopped)
            return;

        checking = true;
        try {
            const response = await HeatbeatWith(user.token, user.userId);
            if (!response.success || !response.data)
                redirectToLogin();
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
