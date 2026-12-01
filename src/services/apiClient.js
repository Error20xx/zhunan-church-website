import { useAuth } from '../composables/useAuth'

const baseUrl = (import.meta.env.VITE_API_BASE_URL || 'http://127.0.0.1:5188').replace(/\/$/, '')

export class ApiError extends Error {
  constructor(status, message, details = null) { super(message); this.status = status; this.details = details }
}

function messageForStatus(status, fallback) {
  if (status === 400) return '請求資料格式不正確。'
  if (status === 401) return '登入狀態已失效，請重新登入。'
  if (status === 403) return '目前帳號沒有存取權限。'
  if (status === 404) return '找不到指定內容。'
  if (status >= 500) return '伺服器暫時發生錯誤，請稍後再試。'
  return fallback
}

export async function apiRequest(path, options = {}) {
  const { getAccessToken } = useAuth()
  const token = await getAccessToken()
  const headers = new Headers(options.headers || {})
  if (options.body && !(options.body instanceof FormData)) headers.set('Content-Type', 'application/json; charset=utf-8')
  if (token) headers.set('Authorization', `Bearer ${token}`)
  let response
  try { response = await fetch(`${baseUrl}${path}`, { ...options, headers }) } catch (error) { throw new ApiError(0, '無法連線至 API，請確認後端服務與網址設定。', error) }
  const text = await response.text()
  let data = null
  try { data = text ? JSON.parse(text) : null } catch { data = text }
  if (!response.ok) {
    const message = data?.message || (response.status === 401 ? '登入狀態已失效，請重新登入。' : response.status === 403 ? '目前帳號沒有管理權限。' : response.status === 404 ? '找不到指定文章。' : response.status === 503 ? '服務暫時無法使用，請稍後再試。' : '請求失敗，請檢查輸入內容。')
    throw new ApiError(response.status, message, data?.errors || data)
  }
  return data
}

export async function publicApiRequest(path, options = {}) {
  const headers = new Headers(options.headers || {})
  let response
  try { response = await fetch(`${baseUrl}${path}`, { ...options, headers }) } catch (error) { throw new ApiError(0, '無法連線至公開內容服務。', error) }
  const text = await response.text()
  let data = null
  try { data = text ? JSON.parse(text) : null } catch { data = text }
  if (!response.ok) throw new ApiError(response.status, messageForStatus(response.status, '公開內容暫時無法取得。'), data?.errors || data)
  return data
}
