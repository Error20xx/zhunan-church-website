<script setup>
import { onMounted, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { apiRequest } from '../../services/apiClient'
const loading = ref(true); const error = ref(''); const items = ref([]); const stats = ref({ total: 0, published: 0, drafts: 0, featuredPublished: 0 })
async function load() { loading.value = true; error.value = ''; try { const result = await apiRequest('/api/admin/testimonies?page=1&pageSize=50'); items.value = result.items || []; stats.value = { total: result.totalCount, published: items.value.filter(x => x.isPublished).length, drafts: items.value.filter(x => !x.isPublished).length, featuredPublished: items.value.filter(x => x.isPublished && x.featured).length } } catch (e) { error.value = e.message } finally { loading.value = false } }
onMounted(load)
</script>
<template>
  <section>
    <div class="admin-page-head">
      <div>
        <h1>管理儀表板</h1>
        <p>查看生命見證統計與最近更新。</p>
      </div>
      <RouterLink class="admin-button primary" to="/admin/testimonies/new">
        新增生命見證
      </RouterLink>
    </div>

    <div v-if="loading" class="admin-empty">載入中…</div>
    <div v-else-if="error" class="admin-alert error">{{ error }}</div>
    <template v-else>
      <div class="admin-stats">
        <div class="admin-stat">
          <strong>{{ stats.total }}</strong>
          <span>生命見證總數</span>
        </div>
        <div class="admin-stat">
          <strong>{{ stats.published }}</strong>
          <span>已發布</span>
        </div>
        <div class="admin-stat">
          <strong>{{ stats.drafts }}</strong>
          <span>草稿</span>
        </div>
        <div class="admin-stat">
          <strong>{{ stats.featuredPublished }}</strong>
          <span>已發布精選</span>
        </div>
      </div>

      <div class="admin-card">
        <div class="admin-page-head">
          <h2>最近更新的文章</h2>
          <RouterLink to="/admin/testimonies">管理全部文章</RouterLink>
        </div>
        <div v-if="!items.length" class="admin-empty">目前沒有文章。</div>
        <ul v-else class="recent-list">
          <li v-for="item in items.slice(0, 5)" :key="item.id">
            <span>{{ item.title }}</span>
            <small>{{ item.updatedAt?.slice(0, 10) }} · {{ item.isPublished ? '已發布' : '草稿' }}</small>
          </li>
        </ul>
      </div>
    </template>
  </section>
</template>
