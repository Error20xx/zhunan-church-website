import { createApp } from 'vue'
import App from './App.vue'
import router from './router'
import './assets/styles/variables.css'
import './assets/styles/reset.css'
import './assets/styles/animations.css'
import './assets/styles/global.css'
import './assets/styles/admin.css'
import './assets/styles/admin-overrides.css'
import './assets/styles/admin-form-fixes.css'

createApp(App).use(router).mount('#app')
