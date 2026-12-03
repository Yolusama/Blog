import { createRouter, createWebHistory, type RouteRecordRaw } from 'vue-router';


const routes: RouteRecordRaw[] = [];

routes.push({
    path: '/',
    redirect: '/login'
});
routes.push({
    path: '/login',
    name: 'Login',
    component: () => import('../views/user/UserLogin.vue')
});
routes.push({
    path: '/index',
    name: 'Index',
    component: () => import('../views/index.vue')
});
routes.push({
    path: '/article/editor/:articleId?',
    name: 'ArticleEditor',
    component: () => import('../views/article/ArticleEditorView.vue')
});
routes.push({
    path: '/article/creation',
    name: 'ArticleCreation',
    component: () => import('../views/article/UserCreationView.vue')
});
routes.push({
    path: '/user/profile',
    name: 'UserProfile',
    component: () => import('../views/user/UserProfile.vue')
});
routes.push({
    path: '/article/search',
    name: 'ArticleSearch',
    component: () => import('../views/article/ArticleSearchView.vue')
});
routes.push({
    path: '/article/detail/:id',
    name: "ArticleDetail",
    component: () => import('../views/article/ArticleDetailView.vue')
})
routes.push({
    path: '/notification',
    name: 'Notification',
    component: () => import('../views/notification/index.vue')
})

const router = createRouter({
    history: createWebHistory(),
    routes: routes
})

export default router;