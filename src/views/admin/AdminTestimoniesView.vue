<script setup>
import { computed, onMounted, ref, watch } from 'vue'
import { RouterLink } from 'vue-router'
import { BookOpen, Pencil, Plus, Search, Star, Trash2 } from 'lucide-vue-next'
import ConfirmDialog from '../../components/admin/ConfirmDialog.vue'
import { apiRequest } from '../../services/apiClient'
const data = ref({ items: [], totalCount: 0, totalPages: 0, page: 1, pageSize: 6 }); const stats = ref({ totalCount: 0, publishedCount: 0, draftCount: 0, publishedFeaturedCount: 0 }); const keyword = ref(''); const category = ref(''); const featured = ref(''); const published = ref(''); const selected = ref([]); const loading = ref(false); const statsLoading = ref(false); const error = ref(''); const message = ref(''); const dialogOpen = ref(false); const dialogItem = ref(null); const dialogLoading = ref(false)
const allSelected = computed(() => data.value.items.length > 0 && data.value.items.every(x => selected.value.includes(x.id))); const someSelected = computed(() => selected.value.length > 0 && !allSelected.value)
async function load() { loading.value = true; error.value = ''; try { const p = new URLSearchParams({ page: data.value.page, pageSize: 6 }); if (keyword.value.trim()) p.set('keyword', keyword.value.trim()); if (category.value) p.set('category', category.value); if (featured.value) p.set('featured', featured.value); if (published.value) p.set('isPublished', published.value); data.value = await apiRequest('/api/admin/testimonies?' + p); selected.value = [] } catch (e) { error.value = e.message } finally { loading.value = false } }
async function loadStats() { statsLoading.value = true; try { stats.value = await apiRequest('/api/admin/testimonies/statistics') } catch (e) { error.value = e.message } finally { statsLoading.value = false } }
function search() { data.value.page = 1; load() } function clearFilters() { keyword.value = ''; category.value = ''; featured.value = ''; published.value = ''; search() } function toggleAll(e) { selected.value = e.target.checked ? data.value.items.map(x => x.id) : [] } function askDelete(item = null) { dialogItem.value = item; dialogOpen.value = true } async function confirmDelete() { dialogLoading.value = true; try { const ids = dialogItem.value ? [dialogItem.value.id] : selected.value; if (ids.length === 1) await apiRequest('/api/admin/testimonies/' + ids[0], { method: 'DELETE' }); else await apiRequest('/api/admin/testimonies/bulk-delete', { method: 'POST', body: JSON.stringify({ ids }) }); message.value = '見證故事已刪除。'; dialogOpen.value = false; selected.value = []; await Promise.all([load(), loadStats()]) } catch (e) { error.value = e.message } finally { dialogLoading.value = false } } function goPage(page) { data.value.page = page; load() } onMounted(() => { load(); loadStats() }); watch([category, featured, published], search)
</script>
<template>
    <section>
        <div class="admin-page-head">
            <div>
                <h1>
                    <BookOpen :size="28" />見證故事管理
                </h1>
                <p>管理文章內容、發布狀態與精選文章。</p>
            </div>
            <RouterLink class="admin-button primary" to="/admin/testimonies/new">
                <Plus :size="18" />新增見證故事
            </RouterLink>
        </div>
        <div v-if="error" class="admin-alert error">{{ error }}</div>
        <div v-if="message" class="admin-alert success">{{ message }}</div>
        <div class="admin-stats">
            <div class="admin-stat"><strong>{{ statsLoading ? '—' : stats.totalCount }}</strong><span>全部見證故事</span>
            </div>
            <div class="admin-stat"><strong>{{ statsLoading ? '—' : stats.publishedCount }}</strong><span>已發布</span>
            </div>
            <div class="admin-stat"><strong>{{ statsLoading ? '—' : stats.draftCount }}</strong><span>草稿</span></div>
            <div class="admin-stat"><strong>{{ statsLoading ? '—' : stats.publishedFeaturedCount
                    }}</strong><span>已發布精選</span>
            </div>
        </div>
        <div class="admin-toolbar">
            <div class="admin-search">
                <Search :size="18" /><input v-model="keyword" placeholder="搜尋標題、摘要或作者" @keyup.enter="search" />
            </div><select v-model="category">
                <option value="">全部分類</option>
                <option>得救</option>
                <option>醫治</option>
                <option>特會心得</option>
            </select><select v-model="featured">
                <option value="">全部文章</option>
                <option value="true">精選文章</option>
                <option value="false">非精選文章</option>
            </select><select v-model="published">
                <option value="">全部狀態</option>
                <option value="true">已發布</option>
                <option value="false">草稿</option>
            </select><button class="admin-button secondary" type="button" @click="search">
                <Search :size="17" />搜尋
            </button><button class="admin-button ghost" type="button" @click="clearFilters">清除篩選</button>
        </div>
        <div v-if="selected.length" class="admin-bulk-bar"><span>已選取 {{ selected.length }} 篇</span><button
                class="admin-button danger" type="button" @click="askDelete()">
                <Trash2 :size="17" />刪除選取見證故事
            </button></div>
        <div v-if="loading" class="admin-empty">載入中…</div>
        <div v-else-if="!data.items.length" class="admin-card admin-empty">目前沒有符合條件的見證故事。</div>
        <div v-else class="admin-table-wrap">
            <table class="admin-table">
                <thead>
                    <tr>
                        <th><input type="checkbox" :checked="allSelected" :indeterminate="someSelected"
                                aria-label="選取目前頁面全部見證故事" @change="toggleAll" /></th>
                        <th>標題</th>
                        <th>作者</th>
                        <th>分類</th>
                        <th>日期</th>
                        <th>狀態</th>
                        <th>操作</th>
                    </tr>
                </thead>
                <tbody>
                    <tr v-for="item in data.items" :key="item.id">
                        <td><input v-model="selected" type="checkbox" :value="item.id"
                                :aria-label="'選取 ' + item.title" />
                        </td>
                        <td>{{ item.title }}</td>
                        <td>{{ item.author }}</td>
                        <td>{{ item.category }}</td>
                        <td>{{ item.date }}</td>
                        <td><span class="status" :class="item.isPublished ? 'published' : 'draft'">{{ item.isPublished ?
                                '已發布' : '草稿' }}</span><span v-if="item.featured" class="status featured">
                                <Star :size="13" />精選
                            </span></td>
                        <td class="row-actions">
                            <RouterLink class="icon-action" title="編輯見證故事"
                                :to="'/admin/testimonies/' + item.id + '/edit'">
                                <Pencil :size="17" />
                            </RouterLink><button class="icon-action danger" title="刪除見證故事" type="button"
                                @click="askDelete(item)">
                                <Trash2 :size="17" />
                            </button>
                        </td>
                    </tr>
                </tbody>
            </table>
        </div>
        <div v-if="data.totalPages > 1" class="admin-pagination"><button class="admin-button secondary" type="button"
                :disabled="data.page <= 1" @click="goPage(data.page - 1)">上一頁</button><span>第 {{ data.page }} /
                {{ data.totalPages }} 頁</span><button class="admin-button secondary" type="button"
                :disabled="data.page >= data.totalPages" @click="goPage(data.page + 1)">下一頁</button></div>
        <ConfirmDialog :open="dialogOpen" :count="dialogItem ? 1 : selected.length"
            :message="dialogItem ? ('確定要刪除「' + dialogItem.title + '」嗎？') : '確定要刪除選取的見證故事嗎？'" :loading="dialogLoading"
            @cancel="dialogOpen = false" @confirm="confirmDelete" />
    </section>
</template>
