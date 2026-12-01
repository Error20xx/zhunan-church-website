<script setup>
import { nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { AlertTriangle, Trash2, X } from 'lucide-vue-next'
const props = defineProps({ open: Boolean, title: { type: String, default: '確認操作' }, message: { type: String, required: true }, count: { type: Number, default: 1 }, loading: Boolean, icon: { type: Object, default: () => AlertTriangle }, confirmText: { type: String, default: '確認' }, cancelText: { type: String, default: '取消' }, danger: { type: Boolean, default: false } })
const emit = defineEmits(['confirm', 'cancel']); const cancelButton = ref(null)
function keydown(e) { if (props.open && e.key === 'Escape') emit('cancel') }
function focusCancel() { if (props.open) nextTick(() => cancelButton.value?.focus()) }
watch(() => props.open, focusCancel); onMounted(() => window.addEventListener('keydown', keydown)); onBeforeUnmount(() => window.removeEventListener('keydown', keydown))
</script>
<template>
    <Teleport to="body">
        <div v-if="open" class="admin-modal-backdrop" @click.self="emit('cancel')">
            <section class="admin-confirm-dialog" role="dialog" aria-modal="true" aria-labelledby="confirm-title">
                <button class="admin-modal-close" type="button" aria-label="關閉確認視窗" @click="emit('cancel')">
                    <X :size="20" />
                </button>
                <div class="confirm-icon">
                    <component :is="icon" :size="28" />
                </div>
                <h2 id="confirm-title">{{ title }}</h2>
                <p>{{ message }}</p>
                <p v-if="count > 1" class="confirm-count">將刪除 {{ count }} 篇文章</p>
                <div class="admin-actions"><button ref="cancelButton" class="admin-button secondary" type="button"
                        :disabled="loading" @click="emit('cancel')">{{ cancelText }}</button><button
                        class="admin-button" :class="danger ? 'danger' : 'primary'" type="button" :disabled="loading"
                        @click="emit('confirm')">
                        <Trash2 v-if="danger" :size="17" />{{ loading ? '處理中…' : confirmText }}
                    </button></div>
            </section>
        </div>
    </Teleport>
</template>
