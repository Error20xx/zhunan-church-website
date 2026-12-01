import { createRouter, createWebHistory } from 'vue-router'
import HomeView from '../views/HomeView.vue'
import { useAuth } from '../composables/useAuth'
import { apiRequest } from '../services/apiClient'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    { path: '/', name: 'home', component: HomeView },
    { path: '/attendance-notice', name: 'attendance-notice', component: () => import('../views/AttendanceNoticeView.vue'), meta: { hideLayout: true } },
    { path: '/about', name: 'about', component: () => import('../views/AboutView.vue') },
    { path: '/testimonies', name: 'testimonies', component: () => import('../views/TestimoniesView.vue') },
    { path: '/testimonies/:id', name: 'testimony-detail', component: () => import('../views/TestimonyDetailView.vue') },
    { path: '/gallery', name: 'gallery', component: () => import('../views/GalleryView.vue') },
    { path: '/admin/login', name: 'admin-login', component: () => import('../views/admin/AdminLoginView.vue'), meta: { adminLayout: false, publicAdmin: true } },
    { path: '/admin', name: 'admin-dashboard', redirect: '/admin/testimonies', meta: { admin: true, adminLayout: true } },
    { path: '/admin/testimonies', name: 'admin-testimonies', component: () => import('../views/admin/AdminTestimoniesView.vue'), meta: { admin: true, adminLayout: true } },
    { path: '/admin/testimonies/new', name: 'admin-testimony-new', component: () => import('../views/admin/AdminTestimonyFormView.vue'), meta: { admin: true, adminLayout: true } },
    { path: '/admin/testimonies/:id/edit', name: 'admin-testimony-edit', component: () => import('../views/admin/AdminTestimonyFormView.vue'), meta: { admin: true, adminLayout: true } },
    { path: '/:pathMatch(.*)*', name: 'not-found', component: () => import('../views/NotFoundView.vue') },
  ],
  scrollBehavior(to, from, savedPosition) {
    if (savedPosition) return savedPosition
    if (to.hash) return { el: to.hash, top: 86, behavior: 'smooth' }
    return { top: 0, behavior: 'smooth' }
  },
})

router.beforeEach(async (to) => {
  if (!to.meta.admin) return true
  const auth = useAuth()
  while (!auth.initialized.value) await new Promise(resolve => setTimeout(resolve, 10))
  if (!auth.session.value) return { name: 'admin-login', query: { redirect: to.fullPath } }
  try { await apiRequest('/api/admin/me'); return true } catch (error) { await auth.signOut(); return { name: 'admin-login', query: { reason: error.status === 403 ? 'forbidden' : 'expired' } } }
})

router.afterEach((to) => {
  const titles = {
    home: '基督教竹南靈糧堂',
    about: '關於我們｜基督教竹南靈糧堂',
    testimonies: '見證故事｜基督教竹南靈糧堂',
    'testimony-detail': '見證故事｜基督教竹南靈糧堂',
    gallery: '活動照片｜基督教竹南靈糧堂',
    'not-found': '找不到頁面｜基督教竹南靈糧堂',
    'attendance-notice': '赴會通知',
  }
  document.title = titles[to.name] || titles.home
})

export default router
