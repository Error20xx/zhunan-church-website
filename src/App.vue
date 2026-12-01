<script setup>
import { useRoute } from 'vue-router'
import AppHeader from './components/AppHeader.vue'
import AppFooter from './components/AppFooter.vue'
import ScrollToTop from './components/ScrollToTop.vue'
import AdminLayout from './components/admin/AdminLayout.vue'

const route = useRoute()
</script>

<template>
  <div v-if="route.meta.admin || route.meta.adminLayout === false" class="admin-app">
    <AdminLayout v-if="route.meta.admin" />
    <RouterView v-else />
  </div>
  <div v-else class="site-shell">
    <AppHeader v-if="!route.meta.hideLayout" />

    <main id="main-content">
      <RouterView />
    </main>

    <AppFooter v-if="!route.meta.hideLayout" />

    <ScrollToTop v-if="!route.meta.hideLayout" />
  </div>
</template>
