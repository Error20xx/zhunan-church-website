<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuth } from '../../composables/useAuth'
import { apiRequest } from '../../services/apiClient'
import { adminBrand } from '../../data/adminBrand'
import logo from '../../assets/images/church-logo.png'
const email = ref(''); const password = ref(''); const error = ref(''); const loading = ref(false); const show = ref(false); const router = useRouter(); const auth = useAuth()
async function submit() { error.value = ''; loading.value = true; try { const result = await auth.signIn(email.value, password.value); if (result.error) throw result.error; await apiRequest('/api/admin/me'); await router.replace('/admin') } catch (e) { await auth.signOut(); error.value = e.message || 'Login failed.' } finally { loading.value = false } }
</script>
<template>
    <main class="admin-login">
        <form class="admin-login-card" @submit.prevent="submit"><img class="admin-login-logo" :src="logo"
                :alt="adminBrand.name" />
            <div class="admin-brand login-brand">{{ adminBrand.name }}<span>{{ adminBrand.systemName }}</span></div>
            <h1>管理員登入</h1>
            <div v-if="error" class="admin-alert error">{{ error }}</div><label>電子郵件<input v-model="email" type="email"
                    autocomplete="username" required /></label><label>密碼<div class="password-field"><input
                        v-model="password" :type="show ? 'text' : 'password'" autocomplete="current-password"
                        required /><button type="button" :aria-label="show ? '隱藏密碼' : '顯示密碼'" @click="show = !show">{{
                            show ? '隱藏' : '顯示' }}</button></div></label><button class="admin-button primary login-submit"
                type="submit" :disabled="loading">{{ loading ? '登入中…' : '登入管理後台' }}</button>
            <RouterLink to="/" class="login-back">← 返回公開網站</RouterLink>
        </form>
    </main>
</template>
<style scoped>
.admin-login-card {
    text-align: center
}

.admin-login-card label {
    text-align: left;
    font-weight: 500
}

.admin-login-card input {
    border: 1px solid #cbd7db;
    border-radius: 10px;
    padding: 0 14px;
    font: inherit
}

.admin-login-card input:focus {
    border-color: #1e5267;
    box-shadow: 0 0 0 3px #1e526733;
    outline: none
}

.login-brand {
    font-weight: 800
}

.login-brand span {
    color: #1e5267
}

.login-back {
    display: inline-flex;
    justify-content: center;
    align-items: center
}
</style>
