const V1_BASE = '/api/v1'

let activeBearerToken = '' // rỗng = dùng phiên đăng nhập SSO (cookie)
export function getBearerToken() { return activeBearerToken }
export function setBearerToken(tok) {
  const clean = (tok || '').trim()
  activeBearerToken = !clean || clean.startsWith('Bearer ') ? clean : `Bearer ${clean}`
}

async function reqJson(url, opts = {}) {
  const res = await fetch(url, {
    credentials: 'same-origin',
    ...opts,
    headers: {
      'Content-Type': 'application/json',
      ...(opts.headers || {})
    },
    body: opts.body !== undefined ? JSON.stringify(opts.body) : undefined
  })
  const text = await res.text()
  let data = null
  try { data = text ? JSON.parse(text) : null } catch { data = { raw: text } }
  if (!res.ok) {
    throw new Error(data?.error || data?.Message || data?.Detail || `Lỗi HTTP ${res.status}`)
  }
  return { data, cache: res.headers.get('X-Cache') }
}

export const api = {
  // Gateway Core, Lifecycle, Scope, Webhooks & Telemetry BI
  dashboard: () => reqJson(`${V1_BASE}/dashboard`),
  overview: () => reqJson(`${V1_BASE}/overview`),
  homeDiagnostics: () => reqJson(`${V1_BASE}/home/diagnostics`),
  partnerEmailPreview: (contractCode, partyCode = '') => reqJson(`${V1_BASE}/qcontract/partner-email-preview?contractCode=${encodeURIComponent(contractCode || '')}&partyCode=${encodeURIComponent(partyCode || '')}`),
  biSummary: (days = 7) => reqJson(`/api/bi/summary?days=${days}`),
  telemetry: (days = 7) => reqJson(`${V1_BASE}/gateway/telemetry?days=${days}`),

  routes: () => reqJson(`${V1_BASE}/routes`),
  saveRoute: (b) => reqJson(`${V1_BASE}/routes`, { method: 'POST', body: b }),
  toggleRoute: (id) => reqJson(`${V1_BASE}/routes/${id}/toggle`, { method: 'POST' }),

  clients: () => reqJson(`${V1_BASE}/clients`),
  resetAccountPassword: (b) => reqJson(`${V1_BASE}/accounts/reset-password`, { method: 'POST', body: b }),
  createClient: (b) => reqJson(`${V1_BASE}/clients`, { method: 'POST', body: b }),
  updateClient: (id, b) => reqJson(`${V1_BASE}/clients/${id}`, { method: 'PUT', body: b }),
  rotateClientKey: (id, graceHours = 24) => reqJson(`${V1_BASE}/clients/${id}/rotate-key?graceHours=${graceHours}`, { method: 'POST' }),
  toggleClient: (id) => reqJson(`${V1_BASE}/clients/${id}/toggle`, { method: 'POST' }),
  activateClient: (id, mode = 'ACTIVE') => reqJson(`${V1_BASE}/clients/${id}/activate?mode=${encodeURIComponent(mode)}`, { method: 'POST' }),
  suspendClient: (id) => reqJson(`${V1_BASE}/clients/${id}/suspend`, { method: 'POST' }),
  revokeClient: (id) => reqJson(`${V1_BASE}/clients/${id}/revoke`, { method: 'POST' }),
  revealClientKey: (id) => reqJson(`${V1_BASE}/clients/${id}/reveal`, { method: 'POST' }),

  routeScopes: (clientId = '') => reqJson(`${V1_BASE}/gateway/scopes${clientId ? `?clientId=${clientId}` : ''}`),
  saveRouteScope: (b) => reqJson(`${V1_BASE}/gateway/scopes`, { method: 'POST', body: b }),
  deleteRouteScope: (id) => reqJson(`${V1_BASE}/gateway/scopes/${id}`, { method: 'DELETE' }),

  appAccessPolicies: (q = '', principalType = '') => reqJson(`${V1_BASE}/app-access/policies?q=${encodeURIComponent(q)}&principalType=${encodeURIComponent(principalType)}`),
  createAppAccessPolicy: (b) => reqJson(`${V1_BASE}/app-access/policies`, { method: 'POST', body: b }),
  updateAppAccessPolicy: (id, b) => reqJson(`${V1_BASE}/app-access/policies/${id}`, { method: 'PUT', body: b }),
  deleteAppAccessPolicy: (id) => reqJson(`${V1_BASE}/app-access/policies/${id}`, { method: 'DELETE' }),
  evalAppAccess: (email = '', roles = '', currentApp = '') => reqJson(`${V1_BASE}/app-access/allowed-apps?email=${encodeURIComponent(email)}&roles=${encodeURIComponent(roles)}&currentApp=${encodeURIComponent(currentApp)}`),

  webhookSubscriptions: () => reqJson(`${V1_BASE}/gateway/webhooks`),
  saveWebhookSubscription: (b) => reqJson(`${V1_BASE}/gateway/webhooks`, { method: 'POST', body: b }),
  deleteWebhookSubscription: (id) => reqJson(`${V1_BASE}/gateway/webhooks/${id}`, { method: 'DELETE' }),
  webhookDeliveries: (status = '', take = 150) => reqJson(`${V1_BASE}/gateway/webhooks/deliveries?status=${encodeURIComponent(status)}&take=${take}`),
  dispatchWebhook: (b) => reqJson(`${V1_BASE}/gateway/webhooks/dispatch`, { method: 'POST', body: b }),
  replayWebhookDelivery: (id, forceSuccess = false) => reqJson(`${V1_BASE}/gateway/webhooks/deliveries/${id}/replay?forceSuccess=${forceSuccess}`, { method: 'POST' }),

  logs: (take = 200) => reqJson(`${V1_BASE}/logs?take=${take}`),
  orgs: () => reqJson(`${V1_BASE}/orgs`),
  registerOrg: (name) => reqJson('/api/orgs/register', { method: 'POST', body: { Name: name } }),
  switchOrg: (target) => reqJson(`${V1_BASE}/orgs/switch`, { method: 'POST', body: typeof target === 'object' && target !== null ? target : { apiKey: target } }),

  // REST helpers for Inventory & InBrand/QRBrand
  invInList: (q = '', status = '') => reqJson(`${V1_BASE}/inventory/in?q=${encodeURIComponent(q)}&status=${encodeURIComponent(status)}`),
  invInDetail: (no, opts = {}) => reqJson(`${V1_BASE}/inventory/in/${encodeURIComponent(no)}`, opts.cache === 'no-store' ? { cache: 'no-store' } : {}),
  invInCreate: (b) => reqJson(`${V1_BASE}/inventory/in`, { method: 'POST', body: b }),
  invOutList: (q = '', status = '', invCode = '') => reqJson(`${V1_BASE}/inventory/out?q=${encodeURIComponent(q)}&status=${encodeURIComponent(status)}&invCode=${encodeURIComponent(invCode)}`),
  invOutDetail: (no, opts = {}) => reqJson(`${V1_BASE}/inventory/out/${encodeURIComponent(no)}`, opts.cache === 'no-store' ? { cache: 'no-store' } : {}),
  invBalance: (invCode = '', productCode = '') => reqJson(`${V1_BASE}/inventory/balance?invCode=${encodeURIComponent(invCode)}&productCode=${encodeURIComponent(productCode)}`),

  stamps: (q = '', boxNo = '') => reqJson(`${V1_BASE}/inbrand/stamps?q=${encodeURIComponent(q)}&boxNo=${encodeURIComponent(boxNo)}`),
  stampDetail: (idNo) => reqJson(`${V1_BASE}/inbrand/stamps/${encodeURIComponent(idNo)}`),
  mapBoxRest: (b) => reqJson(`${V1_BASE}/inbrand/map-box`, { method: 'POST', body: b }),
  boxes: (q = '') => reqJson(`${V1_BASE}/inbrand/boxes?q=${encodeURIComponent(q)}`),
  blocks: () => reqJson(`${V1_BASE}/inbrand/blocks`),
  qrBrandSummary: () => reqJson(`${V1_BASE}/qrbrand/summary`),

  // Mobile Catalog Sync (Model / Spec / SpecPrice / ProductID)
  syncMobileCatalog: (sinceUtc = '', deviceCode = 'PDA01') => reqJson(`${V1_BASE}/mobile-catalog/sync?sinceUtc=${encodeURIComponent(sinceUtc)}&deviceCode=${encodeURIComponent(deviceCode)}`),
  mobileCatalogSyncLogs: () => reqJson(`${V1_BASE}/mobile-catalog/sync-logs`)
}

export async function downloadExportFile(endpoint, fallbackName) {
  const res = await fetch(`${V1_BASE}/export/${endpoint}`, { credentials: 'same-origin' })
  if (!res.ok) throw new Error(`Xuất file thất bại (${res.status})`)
  const blob = await res.blob()
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = fallbackName
  document.body.appendChild(a)
  a.click()
  a.remove()
  setTimeout(() => URL.revokeObjectURL(url), 1000)
}

export async function exportCurrentTable(kind, title, columns, rows, sheetName) {
  const endpoint = kind === 'xlsx' ? 'table.xlsx' : 'table.pdf'
  const slug = String(title || 'minigate-export')
    .toLowerCase()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/đ/g, 'd')
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/(^-|-$)/g, '')
  const filename = `${slug || 'minigate-export'}.${kind}`
  const res = await fetch(`${V1_BASE}/export/${endpoint}`, {
    method: 'POST',
    credentials: 'same-origin',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ title, columns, rows, sheetName })
  })
  if (!res.ok) throw new Error(`Xuất tệp thất bại (${res.status})`)
  const blob = await res.blob()
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = filename
  document.body.appendChild(a)
  a.click()
  a.remove()
  setTimeout(() => URL.revokeObjectURL(url), 1500)
}

// Gọi trực tiếp các action POST MobileGate chuẩn /{Controller}/{Action}
export async function mgPost(url, payload = {}, customToken, opts = {}) {
  const token = (customToken || activeBearerToken || '').trim()
  const body = {
    GwUserCode: 'GW_USER',
    GwPassword: 'GW_PASSWORD',
    NetworkID: 'DEMO',
    OrgID: '1001',
    WAUserCode: 'kien',
    ...payload
  }
  const headers = { 'Content-Type': 'application/json' }
  if (token) headers['Authorization'] = token.startsWith('Bearer ') ? token : `Bearer ${token}`
  const res = await fetch(url, {
    method: 'POST',
    ...(opts.noReplay === true ? { redirect: 'error', _vcRefreshRetried: true } : {}),
    credentials: 'same-origin',
    headers,
    body: JSON.stringify(body)
  })
  const text = await res.text()
  let json = null
  try { json = text ? JSON.parse(text) : null } catch {
    const error = new Error(`Phản hồi không hợp lệ (${res.status})`)
    if (opts.noReplay === true && !res.ok) error.httpStatus=res.status
    throw error
  }
  if (!res.ok) {
    const error = new Error(json?.error || json?.Message || `Lỗi HTTP ${res.status}`)
    if (opts.noReplay === true) error.httpStatus=res.status
    throw error
  }
  if (json && json.Success === false) {
    const msg = json?.ErrorData?.Message || json?.Detail || json?.Message || 'Thao tác thất bại'
    throw new Error(msg)
  }
  return json?.Data ?? json
}

export async function callGw(method, prefix, path, apiKey, bodyText) {
  const cleanPrefix = (prefix || '').replace(/^\/+|\/+$/g, '')
  const cleanPath = (path || '').replace(/^\/+/, '')
  const headers = {}
  if (apiKey) headers['X-Api-Key'] = apiKey
  const opts = { method: method || 'GET', headers }
  if (bodyText && ['POST', 'PUT', 'PATCH'].includes(opts.method.toUpperCase())) {
    headers['Content-Type'] = 'application/json'
    opts.body = bodyText
  }
  const t0 = performance.now()
  const res = await fetch(`/gw/${cleanPrefix}/${cleanPath}`, opts)
  const body = await res.text()
  return {
    url: `/gw/${cleanPrefix}/${cleanPath}`,
    status: res.status,
    ms: Math.round(performance.now() - t0),
    route: res.headers.get('X-Gateway-Route') || '',
    rateLimit: res.headers.get('X-RateLimit-Limit') || '',
    rateRemaining: res.headers.get('X-RateLimit-Remaining') || '',
    corrId: res.headers.get('X-Correlation-ID') || '',
    body: body.slice(0, 4000)
  }
}

export const fmtDateTime = (s) => {
  if (!s) return '—'
  const d = new Date(s)
  return isNaN(d.getTime()) ? String(s) : d.toLocaleString('vi-VN')
}

export const fmtMoney = (n) => {
  const v = Number(n ?? 0)
  return isNaN(v) ? '0' : v.toLocaleString('vi-VN')
}

export function statusCss(val) {
  if (typeof val === 'number') {
    if (val >= 500) return 'danger'
    if (val >= 400) return 'warning'
    if (val >= 200 && val < 300) return 'success'
    return 'secondary'
  }
  const s = String(val || '').toUpperCase()
  if (['OK', 'ACTIVE', 'DONE', 'DELIVERED', 'SIGNED', 'FINISHED', 'APPROVED', 'ISSUED', '1', 'TRUE', 'SUCCESS', 'HEALTHY', 'ALLOWED'].includes(s)) return 'success'
  if (['PENDING', 'WAITCHECK', 'ROTATING', 'RETRYING', 'SANDBOX', 'ALLOCATED', 'INPROGRESS', 'WARNING', 'DEGRADED'].includes(s)) return 'warning'
  if (['FAIL', 'ERROR', 'DEAD_LETTER', 'REVOKED', 'CANCEL', 'CANCELED', 'DENIED', 'BROKEN'].includes(s)) return 'danger'
  if (['SUSPENDED', 'INACTIVE', '0', 'FALSE', 'OFF'].includes(s)) return 'dark'
  return 'secondary'
}
