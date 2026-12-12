import { createRouter, createWebHistory } from 'vue-router'

import { useAuthStore } from '@/stores/auth'

declare module 'vue-router' {
  interface RouteMeta {
    /** Translation key of the page name shown in the browser tab. */
    title?: string
    /** Host pages: only for a signed-in host. */
    requiresAuth?: boolean
    /** Sign-in pages: a signed-in host goes straight to their quizzes. */
    guestOnly?: boolean
  }
}

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    {
      path: '/',
      name: 'home',
      component: () => import('@/views/JoinView.vue'),
      meta: { title: 'join.title' },
    },
    {
      path: '/play/:code',
      name: 'play',
      component: () => import('@/views/PlayView.vue'),
      props: true,
      meta: { title: 'player.title' },
    },
    {
      path: '/host/login',
      name: 'login',
      component: () => import('@/views/host/AuthView.vue'),
      props: { mode: 'login' },
      meta: { guestOnly: true, title: 'host.auth.loginTitle' },
    },
    {
      path: '/host/register',
      name: 'register',
      component: () => import('@/views/host/AuthView.vue'),
      props: { mode: 'register' },
      meta: { guestOnly: true, title: 'host.auth.registerTitle' },
    },
    {
      path: '/host',
      component: () => import('@/layouts/HostLayout.vue'),
      meta: { requiresAuth: true },
      children: [
        {
          path: '',
          name: 'quizzes',
          component: () => import('@/views/host/QuizListView.vue'),
          meta: { title: 'host.quizzes.title' },
        },
        {
          path: 'quizzes/new',
          name: 'quiz-new',
          component: () => import('@/views/host/QuizEditorView.vue'),
          meta: { title: 'host.editor.newTitle' },
        },
        {
          path: 'quizzes/:id',
          name: 'quiz-edit',
          component: () => import('@/views/host/QuizEditorView.vue'),
          props: true,
          meta: { title: 'host.editor.editTitle' },
        },
        {
          path: 'history',
          name: 'history',
          component: () => import('@/views/host/HistoryView.vue'),
          meta: { title: 'host.history.title' },
        },
      ],
    },
    {
      path: '/host/games/:code',
      name: 'host-game',
      component: () => import('@/views/host/HostGameView.vue'),
      props: true,
      meta: { requiresAuth: true, title: 'host.game.title' },
    },
    { path: '/:pathMatch(.*)*', redirect: { name: 'home' } },
  ],
})

router.beforeEach((to) => {
  const auth = useAuthStore()
  if (to.meta.requiresAuth && !auth.isLoggedIn) {
    return { name: 'login', query: { redirect: to.fullPath } }
  }
  if (to.meta.guestOnly && auth.isLoggedIn) {
    return { name: 'quizzes' }
  }
})

export default router
