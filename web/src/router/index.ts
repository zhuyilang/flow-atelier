import { createRouter, createWebHistory } from 'vue-router';
import { authStore, fetchMe, isAdmin } from '../stores/auth';
import LoginView from '../views/LoginView.vue';
import GuestShareView from '../views/GuestShareView.vue';
import AppLayout from '../layouts/AppLayout.vue';
import MyDiagramsView from '../views/MyDiagramsView.vue';
import SharedWithMeView from '../views/SharedWithMeView.vue';
import TrashView from '../views/TrashView.vue';
import EditorView from '../views/EditorView.vue';
import AdminView from '../views/AdminView.vue';

const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/login', name: 'login', component: LoginView, meta: { public: true } },
    { path: '/s/:token', name: 'guest-share', component: GuestShareView, meta: { public: true } },
    {
      path: '/',
      component: AppLayout,
      redirect: '/diagrams',
      children: [
        { path: 'diagrams', name: 'my-diagrams', component: MyDiagramsView },
        { path: 'shared', name: 'shared', component: SharedWithMeView },
        { path: 'trash', name: 'trash', component: TrashView },
        { path: 'admin', name: 'admin', component: AdminView, meta: { requiresAdmin: true } }
      ]
    },
    { path: '/editor/:id', name: 'editor', component: EditorView }
  ]
});

// R1 封闭系统：除登录页与只读分享页外，其余路由均须登录后访问
router.beforeEach(async (to) => {
  if (to.meta.public) {
    return true;
  }
  if (!authStore.loaded) {
    await fetchMe();
  }
  if (!authStore.user) {
    return { name: 'login', query: { redirect: to.fullPath } };
  }
  if (to.meta.requiresAdmin && !isAdmin()) {
    return { name: 'my-diagrams' };
  }
  return true;
});

export default router;
