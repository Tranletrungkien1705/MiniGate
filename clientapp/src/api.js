const V1_BASE = '/api/v1'

let activeBearerToken = 'Bearer gk_demo_mobile'
export function getBearerToken() { return activeBearerToken }
export function setBearerToken(tok) {
  const clean = (tok || '').trim()
  if (!clean) return
  activeBearerToken = clean.startsWith('Bearer ') ? clean : `Bearer ${clean}`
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
  // Gateway & BI
  dashboard: () => reqJson(`${V1_BASE}/dashboard`),
  overview: () => reqJson(`${V1_BASE}/overview`),
  homeDiagnostics: () => reqJson(`${V1_BASE}/home/diagnostics`),
  partnerEmailPreview: (contractCode, partyCode = '') => reqJson(`${V1_BASE}/qcontract/partner-email-preview?contractCode=${encodeURIComponent(contractCode || '')}&partyCode=${encodeURIComponent(partyCode || '')}`),
  biSummary: (days = 7) => reqJson(`/api/bi/summary?days=${days}`),
  routes: () => reqJson(`${V1_BASE}/routes`),
  saveRoute: (b) => reqJson(`${V1_BASE}/routes`, { method: 'POST', body: b }),
  toggleRoute: (id) => reqJson(`${V1_BASE}/routes/${id}/toggle`, { method: 'POST' }),
  clients: () => reqJson(`${V1_BASE}/clients`),
  createClient: (b) => reqJson(`${V1_BASE}/clients`, { method: 'POST', body: b }),
  updateClient: (id, b) => reqJson(`${V1_BASE}/clients/${id}`, { method: 'PUT', body: b }),
  rotateClientKey: (id) => reqJson(`${V1_BASE}/clients/${id}/rotate-key`, { method: 'POST' }),
  toggleClient: (id) => reqJson(`${V1_BASE}/clients/${id}/toggle`, { method: 'POST' }),
  logs: (take = 200) => reqJson(`${V1_BASE}/logs?take=${take}`),
  orgs: () => reqJson(`${V1_BASE}/orgs`),
  registerOrg: (name) => reqJson('/api/orgs/register', { method: 'POST', body: { Name: name } }),
  switchOrg: (apiKey) => reqJson(`${V1_BASE}/orgs/switch`, { method: 'POST', body: { apiKey } }),

  // REST helpers for Inventory & InBrand/QRBrand
  invInList: (q = '', status = '') => reqJson(`${V1_BASE}/inventory/in?q=${encodeURIComponent(q)}&status=${encodeURIComponent(status)}`),
  invInDetail: (no) => reqJson(`${V1_BASE}/inventory/in/${encodeURIComponent(no)}`),
  invInCreate: (b) => reqJson(`${V1_BASE}/inventory/in`, { method: 'POST', body: b }),
  invOutList: (q = '', status = '', invCode = '') => reqJson(`${V1_BASE}/inventory/out?q=${encodeURIComponent(q)}&status=${encodeURIComponent(status)}&invCode=${encodeURIComponent(invCode)}`),
  invOutDetail: (no) => reqJson(`${V1_BASE}/inventory/out/${encodeURIComponent(no)}`),
  invBalance: (invCode = '', productCode = '') => reqJson(`${V1_BASE}/inventory/balance?invCode=${encodeURIComponent(invCode)}&productCode=${encodeURIComponent(productCode)}`),

  stamps: (q = '', boxNo = '') => reqJson(`${V1_BASE}/inbrand/stamps?q=${encodeURIComponent(q)}&boxNo=${encodeURIComponent(boxNo)}`),
  stampDetail: (idNo) => reqJson(`${V1_BASE}/inbrand/stamps/${encodeURIComponent(idNo)}`),
  mapBoxRest: (b) => reqJson(`${V1_BASE}/inbrand/map-box`, { method: 'POST', body: b }),
  boxes: (q = '') => reqJson(`${V1_BASE}/inbrand/boxes?q=${encodeURIComponent(q)}`),
  blocks: () => reqJson(`${V1_BASE}/inbrand/blocks`),
  qrBrandSummary: () => reqJson(`${V1_BASE}/qrbrand/summary`)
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

// Gọi trực tiếp các action POST MobileGate chuẩn /{Controller}/{Action}
export async function mgPost(url, payload = {}, customToken) {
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
    credentials: 'same-origin',
    headers,
    body: JSON.stringify(body)
  })
  const text = await res.text()
  let json = null
  try { json = text ? JSON.parse(text) : null } catch { throw new Error(`Phản hồi không hợp lệ (${res.status})`) }
  if (!res.ok) throw new Error(json?.error || json?.Message || `Lỗi HTTP ${res.status}`)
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
  if (['APPROVE', 'APPROVED', 'ISSUED', 'SIGNED', 'FINISHED', 'DONE', 'PROCESSED', 'CONFIRMED', 'ACTIVE', 'PUBLIC', '1', 'TRUE', 'BẬT'].includes(s)) return 'success'
  if (['CANCEL', 'CANCELED', 'CANCELLED', 'REJECT', 'REJECTED', 'DELETED', 'NG', 'LOCKED', '0', 'FALSE', 'TẮT'].includes(s)) return 'danger'
  if (['PENDING', 'WAITCHECK', 'ALLOCATED', 'PROCESSING', 'OPEN', 'NEW'].includes(s)) return 'warning'
  if (['IN', 'OUT', 'SO', 'DL', 'SR'].includes(s)) return 'info'
  return 'secondary'
}
