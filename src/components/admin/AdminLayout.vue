<script setup>
import { ref } from 'vue'
import { RouterLink, useRouter } from 'vue-router'
import { BookOpen, CircleUserRound, ExternalLink, LogOut, Menu, X } from 'lucide-vue-next'
import { useAuth } from '../../composables/useAuth'
import { adminBrand } from '../../data/adminBrand'
const open = ref(false); const router = useRouter(); const { user, signOut } = useAuth(); const t = { nav: '見證故事管理', back: '返回公開網站', logout: '登出' }
async function logout() { const result = await router.push({ name: 'admin-login' }); if (!result) await signOut() }
</script>
<template>
    <div class="admin-layout">
        <aside class="admin-sidebar" :class="{ 'is-open': open }">
            <div class="admin-brand">{{ adminBrand.name }}<span>{{ adminBrand.systemName }}</span></div>
            <nav aria-label="管理後台導覽">
                <RouterLink to="/admin/testimonies" @click="open = false">
                    <BookOpen :size="18" />{{ t.nav }}
                </RouterLink>
            </nav>
            <RouterLink class="admin-back" to="/">
                <ExternalLink :size="16" />{{ t.back }}
            </RouterLink>
        </aside>
        <div v-if="open" class="admin-overlay" @click="open = false" />
        <section class="admin-main">
            <header class="admin-topbar"><button class="admin-menu" type="button" aria-label="開啟側邊欄"
                    @click="open = !open">
                    <X v-if="open" :size="22" />
                    <Menu v-else :size="22" />
                </button><span class="admin-user">
                    <CircleUserRound :size="18" />{{ user?.email || adminBrand.name }}
                </span><button class="admin-logout" type="button" @click="logout">
                    <LogOut :size="17" />{{ t.logout }}
                </button></header>
            <main class="admin-content">
                <RouterView />
            </main>
        </section>
    </div>
</template>
