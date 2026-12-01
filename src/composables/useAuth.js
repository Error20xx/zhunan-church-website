import { computed, readonly, ref } from 'vue'
import { supabase } from '../lib/supabase'

const session = ref(null)
const initialized = ref(false)
const loading = ref(false)
let listenerStarted = false

export function useAuth() {
  if (!listenerStarted && supabase) {
    listenerStarted = true
    supabase.auth.getSession().then(({ data }) => { session.value = data.session; initialized.value = true })
    supabase.auth.onAuthStateChange((_event, nextSession) => { session.value = nextSession })
  } else if (!supabase) initialized.value = true

  const user = computed(() => session.value?.user ?? null)
  async function signIn(email, password) {
    if (!supabase) return { error: new Error('尚未設定 Supabase 前端環境變數。') }
    loading.value = true
    try { return await supabase.auth.signInWithPassword({ email, password }) } finally { loading.value = false }
  }
  async function signOut() { if (supabase) await supabase.auth.signOut() }
  async function getAccessToken() { return (await supabase?.auth.getSession())?.data.session?.access_token ?? null }
  return { session: readonly(session), user, initialized: readonly(initialized), loading: readonly(loading), signIn, signOut, getAccessToken }
}
