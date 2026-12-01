<script setup>
import { computed, onBeforeUnmount, ref, watch } from 'vue'; import ConfirmDialog from './ConfirmDialog.vue'
const props = defineProps({ modelValue: Object, saving: Boolean, error: String, featuredCount: Number }); const emit = defineEmits(['submit', 'cancel']); const form = ref({}); const storedImageUrl = ref(''); const selectedFile = ref(null); const previewUrl = ref(''); const imageError = ref(''); const errors = ref({}); const dirty = ref(false); const leaveDialogOpen = ref(false); const originalFeatured = ref(false); const initialSnapshot = ref(''); const categories = ['得救', '醫治', '特會心得']; const effectiveFeaturedCount = computed(() => props.featuredCount - (originalFeatured.value ? 1 : 0) + (form.value.featured ? 1 : 0)); const paragraphs = v => String(v || '').split(/\r?\n\s*\r?\n/).map(x => x.trim()).filter(Boolean); const normalize = v => JSON.stringify({ ...v, removeImage: false, image: v.image || null, content: paragraphs(v.content) }); function revoke() { if (previewUrl.value) URL.revokeObjectURL(previewUrl.value); previewUrl.value = '' } function getStoredImageUrl(v) { const candidate = v.imagePreviewUrl || v.image; if (!candidate || !/^https?:\/\//i.test(candidate)) return ''; try { const url = new URL(candidate); return url.href } catch { return '' } } function sync(v) { revoke(); selectedFile.value = null; imageError.value = ''; storedImageUrl.value = getStoredImageUrl(v); form.value = { ...v, removeImage: false, content: Array.isArray(v.content) ? v.content.join('\n\n') : '', image: v.image || null }; originalFeatured.value = !!v.featured; initialSnapshot.value = normalize(form.value); dirty.value = false } sync(props.modelValue); watch(() => props.modelValue, sync, { deep: true }); watch(form, v => dirty.value = normalize(v) !== initialSnapshot.value, { deep: true }); function chooseImage(e) { const f = e.target.files?.[0]; if (!f) return; const ext = f.name.split('.').pop()?.toLowerCase(); const t = { jpg: 'image/jpeg', jpeg: 'image/jpeg', png: 'image/png', webp: 'image/webp' }; if (t[ext] !== f.type) { imageError.value = '僅支援 JPG、JPEG、PNG 或 WebP。'; e.target.value = ''; return } if (f.size > 5242880) { imageError.value = '圖片大小不得超過 5 MB。'; e.target.value = ''; return } revoke(); selectedFile.value = f; previewUrl.value = URL.createObjectURL(f); imageError.value = ''; form.value.removeImage = false } function handleImageError() { storedImageUrl.value = ''; imageError.value = '圖片目前無法載入，請重新上傳圖片或稍後再試。' } function clearImage() { form.value.removeImage = true; storedImageUrl.value = ''; revoke(); selectedFile.value = null; imageError.value = '' } function validate() { errors.value = {}; if (!form.value.title?.trim()) errors.value.title = '請填寫標題'; if (!form.value.excerpt?.trim()) errors.value.excerpt = '請填寫摘要'; if (!form.value.author?.trim()) errors.value.author = '請填寫作者'; if (!categories.includes(form.value.category)) errors.value.category = '請選擇有效分類'; if (!form.value.date) errors.value.date = '請選擇日期'; if (!paragraphs(form.value.content).length) errors.value.content = '請填寫文章內容'; return !Object.keys(errors.value).length } function submit() { if (validate()) emit('submit', { ...form.value, content: paragraphs(form.value.content) }, selectedFile.value) } function markSaved() { initialSnapshot.value = normalize(form.value); dirty.value = false } function cancel() { if (dirty.value) leaveDialogOpen.value = true; else emit('cancel') } function discard() { leaveDialogOpen.value = false; markSaved(); emit('cancel') } function beforeUnload(e) { e.preventDefault(); e.returnValue = '' } watch(dirty, v => v ? window.addEventListener('beforeunload', beforeUnload) : window.removeEventListener('beforeunload', beforeUnload)); onBeforeUnmount(() => { window.removeEventListener('beforeunload', beforeUnload); revoke() }); defineExpose({ isDirty: dirty, markSaved })
</script>
<template>
    <form class="admin-form" @submit.prevent="submit">
        <div v-if="error" class="admin-alert error">{{ error }}</div><label>標題<input
                v-model="form.title"></label><label>摘要<textarea v-model="form.excerpt"></textarea></label>
        <div class="form-grid"><label>作者<input v-model="form.author"></label><label>分類<select v-model="form.category">
                    <option value="">請選擇分類</option>
                    <option v-for="c in categories" :key="c" :value="c">{{ c }}</option>
                </select><small v-if="errors.category" class="admin-field-error">{{ errors.category
                    }}</small></label><label>日期<input v-model="form.date" type="date"></label></div>
        <div class="admin-image-field"><label>選取圖片<input type="file"
                    accept=".jpg,.jpeg,.png,.webp,image/jpeg,image/png,image/webp" @change="chooseImage"></label><small
                class="admin-field-help">支援 JPG、JPEG、PNG、WebP，大小上限 5 MB。</small><small v-if="selectedFile"
                class="admin-field-help">{{ selectedFile.name }} · {{ selectedFile.type }} ·
                {{ (selectedFile.size / 1048576).toFixed(2) }} MB</small><small v-if="imageError"
                class="admin-field-error">{{ imageError }}</small>
            <div v-if="previewUrl || storedImageUrl" class="admin-image-preview"><img
                    :src="previewUrl || storedImageUrl" alt="文章圖片預覽" @error="handleImageError"><button v-if="storedImageUrl || selectedFile"
                    type="button" class="admin-button secondary" @click="clearImage">移除圖片</button></div>
            <div v-else class="admin-field-help">目前沒有圖片</div>
        </div><label>文章內容<textarea v-model="form.content" rows="12"></textarea><small v-if="errors.content"
                class="admin-field-error">{{ errors.content }}</small></label>
        <div class="form-checks"><label><input v-model="form.featured" type="checkbox"
                    :disabled="!form.featured && effectiveFeaturedCount >= 3">精選文章</label><small>目前精選文章數量：{{
                effectiveFeaturedCount }}
                / 3</small><label><input v-model="form.isPublished" type="checkbox">發布文章</label></div>
        <div class="admin-actions"><button type="button" class="admin-button secondary"
                @click="cancel">取消</button><button type="submit" class="admin-button primary" :disabled="saving">{{
                    saving ? '儲存中…' : '儲存文章' }}</button></div>
    </form>
    <ConfirmDialog :open="leaveDialogOpen" title="尚未儲存的變更" message="離開此頁面將會遺失尚未儲存的變更，確定要離開嗎？" confirm-text="放棄變更"
        cancel-text="繼續編輯" danger @cancel="leaveDialogOpen = false" @confirm="discard" />
</template>
