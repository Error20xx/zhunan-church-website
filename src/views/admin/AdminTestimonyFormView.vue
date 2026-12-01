<script setup>
import { computed, onMounted, ref } from 'vue'; import { onBeforeRouteLeave, useRoute, useRouter } from 'vue-router'; import TestimonyForm from '../../components/admin/TestimonyForm.vue'; import ConfirmDialog from '../../components/admin/ConfirmDialog.vue'; import { apiRequest } from '../../services/apiClient'
const route = useRoute(), router = useRouter(), editing = computed(() => !!route.params.id), loading = ref(editing.value), saving = ref(false), error = ref(''), formRef = ref(null), leaveDialogOpen = ref(false); let resolveLeave = null; const form = ref({ title: '', excerpt: '', author: '', category: '', date: new Date().toISOString().slice(0, 10), image: null, featured: false, content: [], isPublished: false }); const featuredCount = ref(0)
onMounted(async () => { try { if (editing.value) form.value = await apiRequest('/api/admin/testimonies/' + route.params.id); const r = await apiRequest('/api/admin/testimonies?featured=true&page=1&pageSize=50'); featuredCount.value = r.totalCount || 0 } catch (e) { error.value = e.message } finally { loading.value = false } }); onBeforeRouteLeave(() => { if (!formRef.value?.isDirty) return true; leaveDialogOpen.value = true; return new Promise(r => resolveLeave = r) }); function continueEditing() { leaveDialogOpen.value = false; resolveLeave?.(false); resolveLeave = null } function discardLeave() { leaveDialogOpen.value = false; formRef.value?.markSaved(); resolveLeave?.(true); resolveLeave = null }
async function save(value, imageFile) { saving.value = true; error.value = ''; let id = null; try { const { removeImage, ...article } = value; const saved = editing.value ? await apiRequest('/api/admin/testimonies/' + route.params.id, { method: 'PUT', body: JSON.stringify(article) }) : await apiRequest('/api/admin/testimonies', { method: 'POST', body: JSON.stringify(article) }); id = saved?.id ?? route.params.id; if (removeImage && editing.value) await apiRequest(`/api/admin/testimonies/${id}/image`, { method: 'DELETE' }); if (imageFile) { const body = new FormData(); body.append('file', imageFile); try { await apiRequest(`/api/admin/testimonies/${id}/image`, { method: 'POST', body }) } catch (e) { error.value = '文章已儲存，但圖片上傳失敗，請重新上傳圖片。'; return } } form.value = await apiRequest('/api/admin/testimonies/' + id); const r = await apiRequest('/api/admin/testimonies?featured=true&page=1&pageSize=50'); featuredCount.value = r.totalCount || 0; formRef.value?.markSaved(); await router.push('/admin/testimonies') } catch (e) { error.value = e.message || '圖片操作失敗，請稍後再試。' } finally { saving.value = false } }
</script>
<template>
    <section>
        <div class="admin-page-head">
            <h1>{{ editing ? '編輯見證故事' : '新增見證故事' }}</h1>
        </div>
        <div v-if="loading" class="admin-empty">載入中…</div>
        <TestimonyForm v-else ref="formRef" :model-value="form" :saving="saving" :error="error"
            :featured-count="featuredCount" @submit="save" @cancel="router.push('/admin/testimonies')" />
        <ConfirmDialog :open="leaveDialogOpen" title="尚未儲存的變更" message="離開此頁面將會遺失尚未儲存的變更，確定要離開嗎？" confirm-text="放棄變更"
            cancel-text="繼續編輯" danger @cancel="continueEditing" @confirm="discardLeave" />
    </section>
</template>
