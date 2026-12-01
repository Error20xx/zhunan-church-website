import { describe, expect, it, beforeEach, vi } from 'vitest'
import { ref, readonly } from 'vue'

const state = { session: ref(null), initialized: ref(true) }
const apiRequest = vi.fn()
const signOut = vi.fn()

vi.mock('../composables/useAuth', () => ({ useAuth: () => ({ session: readonly(state.session), initialized: readonly(state.initialized), signOut }) }))
vi.mock('../services/apiClient', () => ({ apiRequest }))

describe('admin route guard', () => {
  beforeEach(() => { vi.resetModules(); window.scrollTo = vi.fn(); state.session.value = null; state.initialized.value = true; apiRequest.mockReset(); signOut.mockReset() })

  it('redirects unauthenticated /admin with original redirect', async () => {
    const { default: router } = await import('./index.js')
    await router.push('/admin/testimonies')
    expect(router.currentRoute.value.name).toBe('admin-login')
    expect(router.currentRoute.value.query.redirect).toBe('/admin/testimonies')
  })

  it('waits for session initialization before redirecting', async () => {
    state.initialized.value = false
    const { default: router } = await import('./index.js')
    const navigation = router.push('/admin')
    setTimeout(() => { state.session.value = { user: { id: 'user' } }; state.initialized.value = true; apiRequest.mockResolvedValue({ isAdmin: true }) }, 5)
    await navigation
    expect(router.currentRoute.value.path).toBe('/admin/testimonies')
  })

  it('signs out and redirects on AdminMe 401 or 403', async () => {
    state.session.value = { user: { id: 'user' } }
    apiRequest.mockRejectedValue({ status: 403 })
    const { default: router } = await import('./index.js')
    await router.push('/admin/testimonies')
    expect(signOut).toHaveBeenCalledOnce()
    expect(router.currentRoute.value.name).toBe('admin-login')
    expect(router.currentRoute.value.query.reason).toBe('forbidden')
  })

  it('signs out and redirects when AdminMe returns 401', async () => {
    state.session.value = { user: { id: 'expired' } }
    apiRequest.mockRejectedValue({ status: 401 })
    const { default: router } = await import('./index.js')
    await router.push('/admin/testimonies')
    expect(signOut).toHaveBeenCalledOnce()
    expect(router.currentRoute.value.query.reason).toBe('expired')
  })

  it('treats AdminMe network failure as expired session and never grants access', async () => {
    state.session.value = { user: { id: 'user' } }
    apiRequest.mockRejectedValue({ status: 0 })
    const { default: router } = await import('./index.js')
    await router.push('/admin')
    expect(signOut).toHaveBeenCalledOnce()
    expect(router.currentRoute.value.name).toBe('admin-login')
  })
})
