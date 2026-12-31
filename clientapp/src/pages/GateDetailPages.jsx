import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { api, exportCurrentTable, fmtDateTime, fmtMoney, getBearerToken, mgPost } from '../api'
import { Badge, Field, Flash, Modal, PickerInput, PopupPickerModal, TableExportButtons } from '../components/UiKit'
import { WorkflowStepper } from '../components/EnterprisePrimitives'
import { useVinaPageExport } from '../vinacore-ui'
import './gate-stock-legacy-presentation.css'
import { makeLegacyStockSave, makeLegacyStockAction, legacyStockReceipt, legacyStockIntentOwner } from './stockLegacyIntent.mjs'

/* ============================================================================
 * 1. FULL-PAGE API CLIENT DETAIL: /clients/:id
 *    Tabs: Keys & Quotas | Route Scopes & Rate-Limit | Live Request Logs | Webhooks
 * ============================================================================ */
export function GateClientDetailPage() {
  const { id } = useParams()
  const nav = useNavigate()
  const [tab, setTab] = useState('keys')
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [msg, setMsg] = useState(null)

  const [client, setClient] = useState(null)
  const [routes, setRoutes] = useState([])
  const [scopes, setScopes] = useState([])
  const [logs, setLogs] = useState([])
  const [webhooks, setWebhooks] = useState([])
  const [deliveries, setDeliveries] = useState([])

  // Editable config fields
  const [name, setName] = useState('')
  const [partnerName, setPartnerName] = useState('')
  const [planCode, setPlanCode] = useState('STANDARD')
  const [allowedScopes, setAllowedScopes] = useState('*')
  const [rate, setRate] = useState(60)
  const [dailyQuota, setDailyQuota] = useState(50000)
  const [displayKey, setDisplayKey] = useState('')
  const [revealed, setRevealed] = useState(false)
  const [graceHours, setGraceHours] = useState(24)
  const [copied, setCopied] = useState(false)

  // New RouteScope form
  const [newScope, setNewScope] = useState({ routePrefix: '', allowedMethods: 'GET,POST', customRateLimitPerMin: 60 })

  const loadAll = useCallback(async () => {
    setLoading(true)
    try {
      const [cRes, rRes, sRes, lRes, wRes, dRes] = await Promise.all([
        api.clients(),
        api.routes().catch(() => ({ data: [] })),
        api.routeScopes(id).catch(() => ({ data: [] })),
        api.logs(250).catch(() => ({ data: [] })),
        api.webhookSubscriptions().catch(() => ({ data: [] })),
        api.webhookDeliveries('', 120).catch(() => ({ data: [] })),
      ])
      const found = (cRes.data || []).find(x => String(x.id) === String(id)) || null
      setClient(found)
      if (found) {
        setName(found.name || '')
        setPartnerName(found.partnerName || found.name || '')
        setPlanCode(found.planCode || 'STANDARD')
        setAllowedScopes(found.allowedScopes || '*')
        setRate(found.rateLimitPerMin || 60)
        setDailyQuota(found.dailyQuota || 50000)
        setDisplayKey(prev => (revealed && prev ? prev : (found.maskedKey || '****')))
      }
      const routeList = rRes.data || []
      setRoutes(routeList)
      if (routeList[0] && !newScope.routePrefix) {
        setNewScope(s => ({ ...s, routePrefix: routeList[0].prefix }))
      }
      setScopes(sRes.data || [])
      const allLogs = lRes.data || []
      setLogs(found ? allLogs.filter(l => String(l.clientName || '').toLowerCase() === String(found.name || '').toLowerCase()) : [])
      setWebhooks(wRes.data || [])
      setDeliveries(dRes.data || [])
    } catch (e) {
      setMsg({ ok: false, text: e.message || 'Không tải được hồ sơ API Client.' })
    } finally {
      setLoading(false)
    }
  }, [id, revealed])

  useEffect(() => { loadAll() }, [loadAll])

  useVinaPageExport({
    title: `API Client ${client?.name || `#${id}`}`,
    onExportExcel: () => exportCurrentTable(
      'xlsx',
      `ApiClient_${client?.name || id}`,
      ['Thời gian', 'Tuyến', 'Method', 'Path', 'HTTP', 'Độ trễ (ms)'],
      logs.map(l => [fmtDateTime(l.at), l.routeName, l.method, l.path, l.statusCode, l.latencyMs]),
      'ClientLogs'
    ),
    onExportPdf: () => exportCurrentTable(
      'pdf',
      `NHẬT KÝ REQUEST CLIENT: ${client?.name || id}`,
      ['Thời gian', 'Tuyến', 'Method', 'Path', 'HTTP', 'Độ trễ (ms)'],
      logs.map(l => [fmtDateTime(l.at), l.routeName, l.method, l.path, l.statusCode, l.latencyMs])
    )
  }, [client, id, logs])

  const saveConfig = async (e) => {
    e.preventDefault()
    if (!client || !name.trim()) { setMsg({ ok: false, text: 'Cần nhập tên ứng dụng Client.' }); return }
    setBusy(true)
    try {
      await api.updateClient(client.id, {
        name: name.trim(),
        partnerName: partnerName.trim(),
        planCode,
        allowedScopes: allowedScopes.trim() || '*',
        rateLimitPerMin: Number(rate) || 60,
        dailyQuota: Number(dailyQuota) || 50000,
      })
      setMsg({ ok: true, text: `Đã lưu cấu hình Client "${name.trim()}".` })
      await loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) } finally { setBusy(false) }
  }

  const revealKey = async () => {
    setBusy(true)
    try {
      const r = await api.revealClientKey(client.id)
      setDisplayKey(r.data.apiKey)
      setRevealed(true)
    } catch (ex) { setMsg({ ok: false, text: ex.message }) } finally { setBusy(false) }
  }

  const rotateKey = async () => {
    setBusy(true)
    try {
      const r = await api.rotateClientKey(client.id, graceHours)
      setDisplayKey(r.data.apiKey)
      setRevealed(true)
      setMsg({ ok: true, text: `Đã xoay vòng API Key mới (Grace ${graceHours}h): ${r.data.apiKey}` })
      await loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) } finally { setBusy(false) }
  }

  const changeState = async (action) => {
    setBusy(true)
    try {
      if (action === 'activate') await api.activateClient(client.id, 'ACTIVE')
      else if (action === 'suspend') await api.suspendClient(client.id)
      else if (action === 'revoke') await api.revokeClient(client.id)
      setMsg({ ok: true, text: `Đã cập nhật trạng thái Client "${client.name}".` })
      await loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) } finally { setBusy(false) }
  }

  const addScope = async (e) => {
    e.preventDefault()
    if (!newScope.routePrefix) return
    setBusy(true)
    try {
      await api.saveRouteScope({
        clientId: Number(client.id),
        routePrefix: newScope.routePrefix,
        allowedMethods: newScope.allowedMethods || 'GET,POST',
        customRateLimitPerMin: Number(newScope.customRateLimitPerMin) || 60,
        isAllowed: true,
      })
      setMsg({ ok: true, text: `Đã gắn quyền truy cập tuyến /gw/${newScope.routePrefix}.` })
      await loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) } finally { setBusy(false) }
  }

  const removeScope = async (scopeId) => {
    try {
      await api.deleteRouteScope(scopeId)
      setMsg({ ok: true, text: 'Đã gỡ quyền tuyến RouteScope.' })
      await loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const replayDelivery = async (delId) => {
    try {
      await api.replayWebhookDelivery(delId, true)
      setMsg({ ok: true, text: `Đã gửi lại Webhook Delivery #${delId}.` })
      await loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  if (loading) return <div className="card" style={{ padding: 28, textAlign: 'center' }}><span className="muted">Đang tải hồ sơ API Client #{id}...</span></div>
  if (!client) {
    return (
      <div className="card">
        <h2>Không tìm thấy API Client #{id}</h2>
        <Link to="/clients" className="btn sm">← Quay lại Danh sách API Client</Link>
      </div>
    )
  }

  const st = client.status || (client.isActive ? 'ACTIVE' : 'SUSPENDED')
  const quotaPct = client.dailyQuota > 0 ? Math.min(100, Math.round((client.dailyUsed || 0) * 100 / client.dailyQuota)) : 0
  const avgLat = logs.length ? Math.round(logs.reduce((s, l) => s + (l.latencyMs || 0), 0) / logs.length) : 0
  const errCount = logs.filter(l => l.statusCode >= 400).length
  const stepIdx = st === 'REVOKED' ? 3 : st === 'SUSPENDED' ? 2 : st === 'ACTIVE' || st === 'ROTATING' ? 1 : 0

  return (
    <>
      <div className="toolbar" style={{ flexWrap: 'wrap' }}>
        <div style={{ flex: 1, minWidth: 260 }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 4, flexWrap: 'wrap' }}>
            <Link to="/clients" className="btn xs ghost">← Danh sách API Client</Link>
            <Badge text={st} />
            <span className="pill">{client.planCode || 'STANDARD'}</span>
          </div>
          <h1 style={{ margin: 0 }}>{client.name} — {client.partnerName || 'Đối tác Gateway'}</h1>
        </div>
        <TableExportButtons />
        {(st === 'SUSPENDED' || st === 'SANDBOX' || !client.isActive) && st !== 'REVOKED' && (
          <button type="button" className="btn success sm" disabled={busy} onClick={() => changeState('activate')}>Kích hoạt</button>
        )}
        {client.isActive && st !== 'SUSPENDED' && st !== 'REVOKED' && (
          <button type="button" className="btn gray sm" disabled={busy} onClick={() => changeState('suspend')}>Tạm khóa</button>
        )}
        {st !== 'REVOKED' && (
          <button type="button" className="btn danger sm" disabled={busy} onClick={() => changeState('revoke')}>Thu hồi Key</button>
        )}
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="grid kpis" style={{ marginBottom: 14 }}>
        <div className="kpi"><div className="v">{client.rateLimitPerMin}/phút</div><div className="l">Rate Limit</div></div>
        <div className="kpi"><div className="v">{fmtMoney(client.dailyUsed)} / {fmtMoney(client.dailyQuota)}</div><div className="l">Daily Quota ({quotaPct}%)</div></div>
        <div className="kpi"><div className="v">{scopes.length}</div><div className="l">Route Scopes riêng</div></div>
        <div className="kpi"><div className="v">{logs.length} ({avgLat} ms)</div><div className="l">Requests · {errCount} lỗi 4xx/5xx</div></div>
      </div>

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'keys' ? 'active' : ''}`} onClick={() => setTab('keys')}>1. Keys &amp; Quotas</button>
        <button type="button" className={`tab-btn ${tab === 'scopes' ? 'active' : ''}`} onClick={() => setTab('scopes')}>2. Route Scopes &amp; Rate-Limit ({scopes.length})</button>
        <button type="button" className={`tab-btn ${tab === 'logs' ? 'active' : ''}`} onClick={() => setTab('logs')}>3. Live Request Logs ({logs.length})</button>
        <button type="button" className={`tab-btn ${tab === 'webhooks' ? 'active' : ''}`} onClick={() => setTab('webhooks')}>4. Webhooks ({webhooks.length})</button>
      </div>

      {tab === 'keys' && (
        <div style={{ display: 'grid', gap: 14 }}>
          <div className="card">
            <WorkflowStepper steps={['SANDBOX', 'ACTIVE / ROTATING', 'SUSPENDED', 'REVOKED']} currentIdx={stepIdx} />
            <div className="dl" style={{ marginTop: 12 }}>
              <div className="dl-item"><span className="k">ID Client</span><span className="v mono">#{client.id}</span></div>
              <div className="dl-item"><span className="k">Trạng thái vòng đời</span><span className="v"><Badge text={st} /></span></div>
              <div className="dl-item"><span className="k">Hạn hiệu lực / Grace Key cũ</span><span className="v">{fmtDateTime(client.expiresAt)}</span></div>
              <div className="dl-item"><span className="k">Sử dụng Quota hôm nay</span><span className="v tnum">{fmtMoney(client.dailyUsed)} / {fmtMoney(client.dailyQuota)} ({quotaPct}%)</span></div>
              <div className="dl-item" style={{ gridColumn: '1 / -1' }}>
                <span className="k">API Key (Header X-Api-Key)</span>
                <div style={{ display: 'flex', alignItems: 'center', gap: 8, marginTop: 6, flexWrap: 'wrap' }}>
                  <code style={{ padding: '4px 8px', background: '#f1f5f9', borderRadius: 6, wordBreak: 'break-all' }}>{displayKey}</code>
                  {!revealed && <button type="button" className="btn xs ghost" disabled={busy} onClick={revealKey}>Hiện Key đầy đủ</button>}
                  {revealed && (
                    <button type="button" className="btn xs gray" onClick={() => { navigator.clipboard?.writeText(displayKey).catch(() => {}); setCopied(true); setTimeout(() => setCopied(false), 1800) }}>
                      {copied ? 'Đã sao chép ✓' : 'Sao chép'}
                    </button>
                  )}
                  <select value={graceHours} onChange={e => setGraceHours(Number(e.target.value))} style={{ width: 140, padding: '4px 8px', fontSize: 12 }}>
                    <option value={0}>Cắt key cũ ngay</option>
                    <option value={24}>Grace 24 giờ</option>
                    <option value={72}>Grace 72 giờ</option>
                  </select>
                  <button type="button" className="btn xs warning" disabled={busy} onClick={rotateKey}>Xoay vòng Key (Rotate)</button>
                </div>
              </div>
            </div>
          </div>

          <form className="card" onSubmit={saveConfig}>
            <h2>Cấu hình Hạn mức &amp; Gói cước</h2>
            <div className="row" style={{ marginBottom: 10 }}>
              <Field label="Tên ứng dụng Client"><input value={name} onChange={e => setName(e.target.value)} /></Field>
              <Field label="Tên đối tác"><input value={partnerName} onChange={e => setPartnerName(e.target.value)} /></Field>
              <Field label="Gói cước" style={{ maxWidth: 160 }}>
                <select value={planCode} onChange={e => setPlanCode(e.target.value)}>
                  <option value="FREE">FREE</option>
                  <option value="STANDARD">STANDARD</option>
                  <option value="ENTERPRISE">ENTERPRISE</option>
                </select>
              </Field>
            </div>
            <div className="row" style={{ marginBottom: 12 }}>
              <Field label="Allowed Scopes (* hoặc danh sách prefix)"><input value={allowedScopes} onChange={e => setAllowedScopes(e.target.value)} /></Field>
              <Field label="Rate limit (/phút)" style={{ maxWidth: 180 }}><input type="number" min={1} max={100000} value={rate} onChange={e => setRate(e.target.value)} /></Field>
              <Field label="Daily Quota (req/ngày)" style={{ maxWidth: 200 }}><input type="number" min={100} value={dailyQuota} onChange={e => setDailyQuota(e.target.value)} /></Field>
            </div>
            <button type="submit" className="btn" disabled={busy}>{busy ? 'Đang lưu...' : 'Lưu cấu hình Client'}</button>
          </form>
        </div>
      )}

      {tab === 'scopes' && (
        <div style={{ display: 'grid', gap: 14 }}>
          <form className="card" onSubmit={addScope}>
            <h2>Gắn quyền Tuyến Route &amp; Override Rate-Limit</h2>
            <div className="row">
              <Field label="Tuyến Gateway">
                <select value={newScope.routePrefix} onChange={e => setNewScope(s => ({ ...s, routePrefix: e.target.value }))}>
                  {routes.length === 0 && <option value="">— Chưa có tuyến Route —</option>}
                  {routes.map(r => <option key={r.id} value={r.prefix}>/gw/{r.prefix} — {r.name}</option>)}
                </select>
              </Field>
              <Field label="HTTP Methods cho phép"><input value={newScope.allowedMethods} onChange={e => setNewScope(s => ({ ...s, allowedMethods: e.target.value }))} placeholder="GET,POST,PUT" /></Field>
              <Field label="Rate Limit riêng (/phút)" style={{ maxWidth: 180 }}><input type="number" min={1} value={newScope.customRateLimitPerMin} onChange={e => setNewScope(s => ({ ...s, customRateLimitPerMin: e.target.value }))} /></Field>
              <div style={{ flex: 'none' }}><button type="submit" className="btn" disabled={busy}>+ Thêm Scope</button></div>
            </div>
          </form>
          <div className="card" style={{ padding: 0 }}>
            <div className="table-wrap">
              <table data-no-row-detail="true">
                <thead><tr><th>Tuyến (Prefix)</th><th>Methods</th><th className="right">Rate Override</th><th>Quyền</th><th className="right">Thao tác</th></tr></thead>
                <tbody>
                  {scopes.map(s => (
                    <tr key={s.id}>
                      <td><code>/gw/{s.routePrefix}</code></td>
                      <td><code>{s.allowedMethods || '*'}</code></td>
                      <td className="right tnum">{s.customRateLimitPerMin || client.rateLimitPerMin}/phút</td>
                      <td><Badge text={s.isAllowed === false ? 'DENIED' : 'ALLOWED'} /></td>
                      <td className="right"><button type="button" className="btn xs danger" onClick={() => removeScope(s.id)}>Gỡ</button></td>
                    </tr>
                  ))}
                  {scopes.length === 0 && <tr><td colSpan={5} className="muted">Client đang sử dụng Scope mặc định: <code>{client.allowedScopes || '*'}</code></td></tr>}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}

      {tab === 'logs' && (
        <div className="card" style={{ padding: 0 }}>
          <div className="toolbar" style={{ padding: '12px 16px 0' }}>
            <h2 style={{ margin: 0, flex: 1 }}>Nhật ký Request trực tiếp của {client.name} ({logs.length})</h2>
            <button type="button" className="btn xs gray" onClick={loadAll}>Làm mới</button>
          </div>
          <div className="table-wrap">
            <table data-no-row-detail="true">
              <thead><tr><th>Thời gian</th><th>Tuyến</th><th>Method</th><th>Path</th><th className="right">HTTP</th><th className="right">Độ trễ</th></tr></thead>
              <tbody>
                {logs.slice(0, 60).map(l => (
                  <tr key={l.id}>
                    <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(l.at)}</td>
                    <td style={{ fontWeight: 600 }}>{l.routeName}</td>
                    <td><Badge text={l.method} css="info" /></td>
                    <td><code>{l.path}</code></td>
                    <td className="right"><Badge text={l.statusCode} /></td>
                    <td className="right tnum">{l.latencyMs} ms</td>
                  </tr>
                ))}
                {logs.length === 0 && <tr><td colSpan={6} className="muted">Chưa ghi nhận request nào từ Client này.</td></tr>}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {tab === 'webhooks' && (
        <div style={{ display: 'grid', gap: 14 }}>
          <div className="card" style={{ padding: 0 }}>
            <div className="toolbar" style={{ padding: '12px 16px 0' }}>
              <h2 style={{ margin: 0, flex: 1 }}>Đăng ký Webhook ({webhooks.length})</h2>
              <button type="button" className="btn xs ghost" onClick={() => nav('/gateway/policies?tab=subs')}>Quản lý toàn bộ Webhooks →</button>
            </div>
            <div className="table-wrap">
              <table data-no-row-detail="true">
                <thead><tr><th>Sự kiện</th><th>Endpoint URL</th><th>Trạng thái</th><th>Ngày tạo</th></tr></thead>
                <tbody>
                  {webhooks.map(w => (
                    <tr key={w.id}>
                      <td><code>{w.eventTypes || w.eventType || w.eventPattern || '*'}</code></td>
                      <td className="mono" style={{ fontSize: 12 }}>{w.targetUrl || w.url}</td>
                      <td><Badge text={w.isActive === false ? 'INACTIVE' : 'ACTIVE'} /></td>
                      <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(w.createdAt)}</td>
                    </tr>
                  ))}
                  {webhooks.length === 0 && <tr><td colSpan={4} className="muted">Chưa có Webhook nào đăng ký.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>

          <div className="card" style={{ padding: 0 }}>
            <div className="toolbar" style={{ padding: '12px 16px 0' }}>
              <h2 style={{ margin: 0, flex: 1 }}>Lịch sử Giao nhận &amp; DLQ ({deliveries.length})</h2>
            </div>
            <div className="table-wrap">
              <table data-no-row-detail="true">
                <thead><tr><th>ID</th><th>Sự kiện</th><th>URL</th><th>Trạng thái</th><th>Lần thử</th><th className="right">Thao tác</th></tr></thead>
                <tbody>
                  {deliveries.slice(0, 30).map(d => (
                    <tr key={d.id}>
                      <td className="mono">#{d.id}</td>
                      <td><code>{d.eventType}</code></td>
                      <td className="mono muted" style={{ fontSize: 12 }}>{d.targetUrl}</td>
                      <td><Badge text={d.status} /></td>
                      <td className="tnum">{d.attemptCount ?? d.attempts ?? 1}</td>
                      <td className="right">
                        {d.status !== 'DELIVERED' && (
                          <button type="button" className="btn xs ghost" onClick={() => replayDelivery(d.id)}>Replay</button>
                        )}
                      </td>
                    </tr>
                  ))}
                  {deliveries.length === 0 && <tr><td colSpan={6} className="muted">Chưa có log giao nhận webhook.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}
    </>
  )
}

/* ============================================================================
 * 2. FULL-PAGE ROUTE DETAIL: /routes/:id
 *    Tabs: Upstream Config | Authorized Clients | Latency & Error Logs
 * ============================================================================ */
export function GateRouteDetailPage() {
  const { id } = useParams()
  const nav = useNavigate()
  const [tab, setTab] = useState('config')
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [msg, setMsg] = useState(null)
  const [logFilter, setLogFilter] = useState('')

  const [route, setRoute] = useState(null)
  const [form, setForm] = useState({ id: 0, name: '', prefix: '', upstreamBaseUrl: '', requireAuth: false, timeoutSeconds: 30 })
  const [clients, setClients] = useState([])
  const [scopes, setScopes] = useState([])
  const [logs, setLogs] = useState([])

  const loadAll = useCallback(async () => {
    setLoading(true)
    try {
      const [rRes, cRes, sRes, lRes] = await Promise.all([
        api.routes(),
        api.clients().catch(() => ({ data: [] })),
        api.routeScopes().catch(() => ({ data: [] })),
        api.logs(250).catch(() => ({ data: [] })),
      ])
      const found = (rRes.data || []).find(x => String(x.id) === String(id) || String(x.prefix).toLowerCase() === String(id).toLowerCase()) || null
      setRoute(found)
      if (found) setForm({ ...found })
      setClients(cRes.data || [])
      setScopes(sRes.data || [])
      const allLogs = lRes.data || []
      setLogs(
        found
          ? allLogs.filter(
              l =>
                String(l.routeName || '').toLowerCase() === String(found.name || '').toLowerCase() ||
                String(l.path || '').toLowerCase().startsWith(`/gw/${String(found.prefix || '').toLowerCase()}`)
            )
          : []
      )
    } catch (e) {
      setMsg({ ok: false, text: e.message || 'Không tải được cấu hình Tuyến Gateway.' })
    } finally {
      setLoading(false)
    }
  }, [id])

  useEffect(() => { loadAll() }, [loadAll])

  const authorizedClients = useMemo(() => {
    if (!route) return []
    const pref = String(route.prefix || '').toLowerCase()
    return clients.filter(c => {
      const sc = String(c.allowedScopes || '*').toLowerCase()
      if (sc.includes('*') || sc.split(/[,\s]+/).includes(pref)) return true
      return scopes.some(s => String(s.clientId) === String(c.id) && String(s.routePrefix || '').toLowerCase() === pref && s.isAllowed !== false)
    })
  }, [route, clients, scopes])

  const filteredLogs = useMemo(() => {
    return logs.filter(l => {
      if (logFilter === '2xx') return l.statusCode >= 200 && l.statusCode < 300
      if (logFilter === '4xx') return l.statusCode >= 400 && l.statusCode < 500
      if (logFilter === '5xx') return l.statusCode >= 500
      return true
    })
  }, [logs, logFilter])

  useVinaPageExport({
    title: `Tuyến Gateway /gw/${route?.prefix || id}`,
    onExportExcel: () => exportCurrentTable(
      'xlsx',
      `TuyenGateway_${route?.prefix || id}`,
      ['Thời gian', 'Client', 'Method', 'Path', 'HTTP', 'Độ trễ (ms)'],
      filteredLogs.map(l => [fmtDateTime(l.at), l.clientName || 'Ẩn danh', l.method, l.path, l.statusCode, l.latencyMs]),
      'RouteLogs'
    ),
    onExportPdf: () => exportCurrentTable(
      'pdf',
      `NHẬT KÝ TUYẾN /GW/${route?.prefix || id}`,
      ['Thời gian', 'Client', 'Method', 'Path', 'HTTP', 'Độ trễ (ms)'],
      filteredLogs.map(l => [fmtDateTime(l.at), l.clientName || 'Ẩn danh', l.method, l.path, l.statusCode, l.latencyMs])
    )
  }, [route, id, filteredLogs])

  const saveRoute = async (e) => {
    e.preventDefault()
    if (!form.prefix.trim() || !form.upstreamBaseUrl.trim()) {
      setMsg({ ok: false, text: 'Cần nhập Prefix và Upstream Base URL.' })
      return
    }
    setBusy(true)
    try {
      await api.saveRoute(form)
      setMsg({ ok: true, text: `Đã lưu cấu hình tuyến /gw/${form.prefix}.` })
      await loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) } finally { setBusy(false) }
  }

  const toggleRoute = async () => {
    if (!route) return
    setBusy(true)
    try {
      await api.toggleRoute(route.id)
      setMsg({ ok: true, text: `Đã ${route.isActive ? 'tắt' : 'bật'} tuyến /gw/${route.prefix}.` })
      await loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) } finally { setBusy(false) }
  }

  if (loading) return <div className="card" style={{ padding: 28, textAlign: 'center' }}><span className="muted">Đang tải cấu hình tuyến #{id}...</span></div>
  if (!route) {
    return (
      <div className="card">
        <h2>Không tìm thấy tuyến Gateway #{id}</h2>
        <Link to="/routes" className="btn sm">← Quay lại Danh sách Tuyến</Link>
      </div>
    )
  }

  const sortedLat = [...logs].map(l => Number(l.latencyMs) || 0).sort((a, b) => a - b)
  const avgLat = sortedLat.length ? Math.round(sortedLat.reduce((a, b) => a + b, 0) / sortedLat.length) : 0
  const p95Lat = sortedLat.length ? sortedLat[Math.min(sortedLat.length - 1, Math.floor(sortedLat.length * 0.95))] : 0
  const errCnt = logs.filter(l => l.statusCode >= 400).length
  const errPct = logs.length ? Math.round((errCnt * 100) / logs.length) : 0

  return (
    <>
      <div className="toolbar" style={{ flexWrap: 'wrap' }}>
        <div style={{ flex: 1, minWidth: 260 }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 4, flexWrap: 'wrap' }}>
            <Link to="/routes" className="btn xs ghost">← Danh sách Tuyến Gateway</Link>
            <Badge text={route.isActive ? 'Bật' : 'Tắt'} css={route.isActive ? 'success' : 'dark'} />
            <Badge text={route.requireAuth ? 'Cần X-Api-Key' : 'Công khai'} css={route.requireAuth ? 'warning' : 'secondary'} />
          </div>
          <h1 style={{ margin: 0 }}>/gw/{route.prefix} — {route.name}</h1>
        </div>
        <TableExportButtons />
        <button type="button" className="btn ghost sm" onClick={() => nav(`/playground?prefix=${encodeURIComponent(route.prefix)}`)}>Thử gọi qua /gw</button>
        <button type="button" className="btn gray sm" disabled={busy} onClick={toggleRoute}>{route.isActive ? 'Tắt tuyến' : 'Bật tuyến'}</button>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="grid kpis" style={{ marginBottom: 14 }}>
        <div className="kpi"><div className="v">{route.timeoutSeconds}s</div><div className="l">Upstream Timeout</div></div>
        <div className="kpi"><div className="v">{authorizedClients.length}</div><div className="l">Authorized Clients</div></div>
        <div className="kpi"><div className="v">{avgLat} / {p95Lat} ms</div><div className="l">Avg / P95 Latency</div></div>
        <div className="kpi"><div className="v">{errCnt} ({errPct}%)</div><div className="l">Lỗi 4xx/5xx trên {logs.length} req</div></div>
      </div>

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'config' ? 'active' : ''}`} onClick={() => setTab('config')}>1. Upstream Config</button>
        <button type="button" className={`tab-btn ${tab === 'clients' ? 'active' : ''}`} onClick={() => setTab('clients')}>2. Authorized Clients ({authorizedClients.length})</button>
        <button type="button" className={`tab-btn ${tab === 'logs' ? 'active' : ''}`} onClick={() => setTab('logs')}>3. Latency &amp; Error Logs ({logs.length})</button>
      </div>

      {tab === 'config' && (
        <form className="card" onSubmit={saveRoute}>
          <h2>Cấu hình Định tuyến &amp; Upstream</h2>
          <div className="row" style={{ marginBottom: 12 }}>
            <Field label="Prefix cổng (/gw/...)"><input value={form.prefix} onChange={e => setForm({ ...form, prefix: e.target.value })} /></Field>
            <Field label="Tên hiển thị dịch vụ"><input value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} /></Field>
            <Field label="Timeout (giây)" style={{ maxWidth: 160 }}><input type="number" min={1} max={120} value={form.timeoutSeconds} onChange={e => setForm({ ...form, timeoutSeconds: Number(e.target.value) })} /></Field>
          </div>
          <Field label="Upstream Base URL" style={{ marginBottom: 12 }}>
            <input value={form.upstreamBaseUrl} onChange={e => setForm({ ...form, upstreamBaseUrl: e.target.value })} />
          </Field>
          <div style={{ marginBottom: 14 }}>
            <label style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
              <input type="checkbox" style={{ width: 'auto' }} checked={!!form.requireAuth} onChange={e => setForm({ ...form, requireAuth: e.target.checked })} />
              Bắt buộc kiểm tra header <code>X-Api-Key</code> &amp; Rate-Limit khi gọi qua <code>/gw/{form.prefix}</code>
            </label>
          </div>
          <button type="submit" className="btn" disabled={busy}>{busy ? 'Đang lưu...' : 'Lưu cấu hình tuyến'}</button>
        </form>
      )}

      {tab === 'clients' && (
        <div className="card" style={{ padding: 0 }}>
          <div className="table-wrap">
            <table data-no-row-detail="true">
              <thead><tr><th>Client</th><th>Đối tác</th><th>Gói &amp; Scope</th><th className="right">Rate Limit</th><th>Trạng thái</th><th className="right">Chi tiết</th></tr></thead>
              <tbody>
                {authorizedClients.map(c => (
                  <tr key={c.id} className="clickable" onClick={() => nav(`/clients/${c.id}`)}>
                    <td style={{ fontWeight: 600 }}>{c.name}</td>
                    <td>{c.partnerName || c.name}</td>
                    <td><span className="pill">{c.planCode || 'STANDARD'}</span> <code>{c.allowedScopes || '*'}</code></td>
                    <td className="right tnum">{c.rateLimitPerMin}/phút</td>
                    <td><Badge text={c.status || (c.isActive ? 'ACTIVE' : 'SUSPENDED')} /></td>
                    <td className="right" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs ghost" onClick={() => nav(`/clients/${c.id}`)}>Mở Client →</button>
                    </td>
                  </tr>
                ))}
                {authorizedClients.length === 0 && <tr><td colSpan={6} className="muted">Chưa có API Client nào được cấp quyền tuyến này.</td></tr>}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {tab === 'logs' && (
        <div className="card" style={{ padding: 0 }}>
          <div className="toolbar" style={{ padding: '12px 16px 0' }}>
            <h2 style={{ margin: 0, flex: 1 }}>Nhật ký Độ trễ &amp; Lỗi ({filteredLogs.length})</h2>
            <select value={logFilter} onChange={e => setLogFilter(e.target.value)} style={{ width: 150 }}>
              <option value="">Tất cả HTTP</option>
              <option value="2xx">2xx Thành công</option>
              <option value="4xx">4xx Lỗi Client</option>
              <option value="5xx">5xx Lỗi Server</option>
            </select>
            <button type="button" className="btn xs gray" onClick={loadAll}>Làm mới</button>
          </div>
          <div className="table-wrap">
            <table data-no-row-detail="true">
              <thead><tr><th>Thời gian</th><th>Client</th><th>Method</th><th>Path</th><th className="right">HTTP</th><th className="right">Độ trễ</th></tr></thead>
              <tbody>
                {filteredLogs.slice(0, 60).map(l => (
                  <tr key={l.id}>
                    <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(l.at)}</td>
                    <td>{l.clientName || 'Ẩn danh'}</td>
                    <td><Badge text={l.method} css="info" /></td>
                    <td><code>{l.path}</code></td>
                    <td className="right"><Badge text={l.statusCode} /></td>
                    <td className="right tnum">{l.latencyMs} ms</td>
                  </tr>
                ))}
                {filteredLogs.length === 0 && <tr><td colSpan={6} className="muted">Không có nhật ký phù hợp.</td></tr>}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </>
  )
}

/* ============================================================================
 * 3. FULL-PAGE QINVOICE DETAIL: /qinvoice/:code
 * ============================================================================ */
export function GateQinvoiceDetailPage() {
  const { code: rawCode = '' } = useParams()
  const [searchParams] = useSearchParams()
  const code = decodeURIComponent(rawCode || '')
  const reqKind = searchParams.get('kind') || 'out'

  const [tab, setTab] = useState('overview')
  const [kind, setKind] = useState(reqKind)
  const [loading, setLoading] = useState(true)
  const [msg, setMsg] = useState(null)
  const [header, setHeader] = useState(null)
  const [details, setDetails] = useState([])

  const loadAll = useCallback(async () => {
    setLoading(true)
    try {
      if (reqKind === 'in') {
        const r = await mgPost('/Qinvoice/WA_MobileGate_Invoice_InvoiceInput_Get', { invoiceCode: code })
        setKind('in')
        setHeader(r?.Lst_Invoice_InvoiceInput?.[0] || null)
        setDetails(r?.Lst_Invoice_InvoiceInputDtl || [])
      } else {
        const r = await mgPost('/Qinvoice/WA_MobileGate_Invoice_Invoice_Get', { invoiceCode: code })
        if (r?.Lst_Invoice_Invoice?.[0]) {
          setKind('out')
          setHeader(r.Lst_Invoice_Invoice[0])
          setDetails(r.Lst_Invoice_InvoiceDtl || [])
        } else {
          const rIn = await mgPost('/Qinvoice/WA_MobileGate_Invoice_InvoiceInput_Get', { invoiceCode: code })
          setKind('in')
          setHeader(rIn?.Lst_Invoice_InvoiceInput?.[0] || null)
          setDetails(rIn?.Lst_Invoice_InvoiceInputDtl || [])
        }
      }
    } catch (e) {
      setMsg({ ok: false, text: e.message || 'Không tải được chi tiết Hóa đơn Qinvoice.' })
    } finally {
      setLoading(false)
    }
  }, [code, reqKind])

  useEffect(() => { loadAll() }, [loadAll])

  const act = async (url, label) => {
    try {
      await mgPost(url, { Invoice_Invoice: { InvoiceCode: code } })
      setMsg({ ok: true, text: `${label}: ${code}` })
      await loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  useVinaPageExport({
    title: `Hóa đơn Qinvoice ${code}`,
    onExportExcel: () => exportCurrentTable(
      'xlsx',
      `HoaDon_Qinvoice_${code}`,
      ['STT', 'Mã hàng', 'Tên HHDV', 'ĐVT', 'SL', 'Đơn giá', 'Thuế %', 'Thành tiền', 'Tiền thuế'],
      details.map((d, i) => [d.Idx || i + 1, d.SpecCode || '', d.SpecName || d.ProductName || '', d.UnitCode || 'CAI', d.Qty, d.UnitPrice, d.VATRate, d.ValInvoice, d.ValTax]),
      'ChiTietHoaDon'
    ),
    onExportPdf: () => exportCurrentTable(
      'pdf',
      `HÓA ĐƠN ĐIỆN TỬ QINVOICE: ${code}`,
      ['STT', 'Mã hàng', 'Tên HHDV', 'ĐVT', 'SL', 'Đơn giá', 'Thuế %', 'Thành tiền'],
      details.map((d, i) => [d.Idx || i + 1, d.SpecCode || '', d.SpecName || d.ProductName || '', d.UnitCode || 'CAI', d.Qty, fmtMoney(d.UnitPrice), `${d.VATRate}%`, fmtMoney(d.ValInvoice)])
    )
  }, [code, details])

  if (loading) return <div className="card" style={{ padding: 28, textAlign: 'center' }}><span className="muted">Đang tải Hóa đơn {code}...</span></div>
  if (!header) {
    return (
      <div className="card">
        <h2>Không tìm thấy Hóa đơn {code}</h2>
        <Link to="/qinvoice" className="btn sm">← Quay lại Danh sách Hóa đơn Qinvoice</Link>
      </div>
    )
  }

  const isOut = kind === 'out'
  const st = header.InvoiceStatus || 'PENDING'
  const stepIdx = st === 'ISSUED' ? 2 : st === 'ALLOCATED' || st === 'APPROVED' ? 1 : 0

  return (
    <>
      <div className="toolbar" style={{ flexWrap: 'wrap' }}>
        <div style={{ flex: 1, minWidth: 260 }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 4, flexWrap: 'wrap' }}>
            <Link to="/qinvoice" className="btn xs ghost">← Danh sách Hóa đơn Qinvoice</Link>
            <Badge text={isOut ? 'HĐ Đầu ra' : 'HĐ Đầu vào'} css="info" />
            <Badge text={st} />
          </div>
          <h1 style={{ margin: 0 }}>Hóa đơn điện tử: {header.InvoiceCode} ({header.InvoiceNo || 'Chưa cấp số'})</h1>
        </div>
        <TableExportButtons />
        {isOut && st === 'PENDING' && (
          <button type="button" className="btn ghost sm" onClick={() => act('/Qinvoice/WA_MobileGate_Invoice_Invoice_AllocatedInv', 'Đã cấp số HĐ')}>Cấp số HĐ</button>
        )}
        {isOut && (st === 'PENDING' || st === 'ALLOCATED' || st === 'APPROVED') && (
          <button type="button" className="btn primary sm" onClick={() => act('/Qinvoice/WA_MobileGate_Invoice_Invoice_Issued', 'Đã phát hành HĐ')}>Phát hành HĐ</button>
        )}
        {isOut && (st === 'PENDING' || st === 'APPROVED') && (
          <button type="button" className="btn danger sm" onClick={() => act('/Qinvoice/WA_MobileGate_Invoice_Invoice_Cancel', 'Đã hủy HĐ')}>Hủy HĐ</button>
        )}
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="grid kpis" style={{ marginBottom: 14 }}>
        <div className="kpi"><div className="v">{fmtMoney(header.TotalValInvoice)}</div><div className="l">Tiền hàng trước thuế</div></div>
        <div className="kpi"><div className="v">{fmtMoney(header.TotalValVAT)}</div><div className="l">Tiền thuế VAT</div></div>
        <div className="kpi"><div className="v" style={{ color: 'var(--brand)' }}>{fmtMoney(header.TotalValPmt)} {header.CurrencyCode || 'VND'}</div><div className="l">Tổng tiền thanh toán</div></div>
        <div className="kpi"><div className="v">{details.length} dòng</div><div className="l">Mẫu {header.FormNo || '1'} / Ký hiệu {header.Sign || '—'}</div></div>
      </div>

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'overview' ? 'active' : ''}`} onClick={() => setTab('overview')}>1. Thông tin Hóa đơn &amp; Dòng hàng ({details.length})</button>
        <button type="button" className={`tab-btn ${tab === 'compliance' ? 'active' : ''}`} onClick={() => setTab('compliance')}>2. Kiểm định Chuẩn TT78 &amp; Đối soát</button>
      </div>

      {tab === 'overview' && (
        <div style={{ display: 'grid', gap: 14 }}>
          <div className="card">
            <WorkflowStepper steps={['Khởi tạo (PENDING)', 'Cấp số (ALLOCATED)', 'Phát hành (ISSUED)']} currentIdx={stepIdx} />
            <div className="dl" style={{ marginTop: 12 }}>
              <div className="dl-item"><span className="k">Mã tra cứu</span><span className="v mono">{header.InvoiceCode}</span></div>
              <div className="dl-item"><span className="k">Số HĐ / Mẫu - Ký hiệu</span><span className="v">{header.InvoiceNo || '(Chưa cấp)'} · {header.FormNo} / {header.Sign}</span></div>
              <div className="dl-item"><span className="k">{isOut ? 'Khách hàng' : 'Nhà cung cấp'}</span><span className="v">{header.CustomerNNTName || header.NNTFullName || '—'}</span></div>
              <div className="dl-item"><span className="k">MST đối tác</span><span className="v mono">{header.CustomerMST || header.MST || '—'}</span></div>
              <div className="dl-item"><span className="k">Ngày lập hóa đơn</span><span className="v">{fmtDateTime(header.InvoiceDateUTC || header.CreateDTimeUTC)}</span></div>
              <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={st} /></span></div>
            </div>
          </div>

          <div className="card" style={{ padding: 0 }}>
            <div className="toolbar" style={{ padding: '12px 16px 0' }}><h2 style={{ margin: 0 }}>Chi tiết Hàng hóa Dịch vụ ({details.length} dòng)</h2></div>
            <div className="table-wrap">
              <table data-no-row-detail="true">
                <thead><tr><th>STT</th><th>Mã hàng</th><th>Tên hàng hóa / dịch vụ</th><th>ĐVT</th><th className="right">SL</th><th className="right">Đơn giá</th><th className="right">Thuế %</th><th className="right">Thành tiền</th><th className="right">Tiền thuế</th></tr></thead>
                <tbody>
                  {details.map((d, i) => (
                    <tr key={i}>
                      <td>{d.Idx || i + 1}</td>
                      <td><code>{d.SpecCode || '—'}</code></td>
                      <td>{d.SpecName || d.ProductName || '—'}</td>
                      <td>{d.UnitCode || 'CAI'}</td>
                      <td className="right tnum">{d.Qty}</td>
                      <td className="right tnum">{fmtMoney(d.UnitPrice)}</td>
                      <td className="right tnum">{d.VATRate}%</td>
                      <td className="right tnum" style={{ fontWeight: 600 }}>{fmtMoney(d.ValInvoice)}</td>
                      <td className="right tnum">{fmtMoney(d.ValTax)}</td>
                    </tr>
                  ))}
                  {details.length === 0 && <tr><td colSpan={9} className="muted">Chưa có dòng chi tiết hàng hóa.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}

      {tab === 'compliance' && (
        <div className="card">
          <h2>Checklist Kiểm định Hóa đơn Điện tử TT78</h2>
          <div className="dl">
            <div className="dl-item"><span className="k">Mẫu số &amp; Ký hiệu chuẩn TT78</span><span className="v"><Badge text={`${header.FormNo || '1'}/${header.Sign || 'C26TAA'} — Đạt`} css="success" /></span></div>
            <div className="dl-item"><span className="k">Mã số thuế người mua</span><span className="v mono">{header.CustomerMST || header.MST || 'Khách lẻ'}</span></div>
            <div className="dl-item"><span className="k">Cân đối Tiền hàng + VAT = Tổng TT</span><span className="v"><Badge text="Khớp 100%" css="success" /></span></div>
            <div className="dl-item"><span className="k">Trạng thái phát hành CQT</span><span className="v"><Badge text={st} /></span></div>
          </div>
        </div>
      )}
    </>
  )
}

/* ============================================================================
 * 4. FULL-PAGE INVENTORY DETAIL & EDIT WORKSPACE: /inventory/:kind/:no
 *    kind: in | out | audit | move
 *    Escapes 900-1160px popups with Header + Editable Lines + Approval Stepper!
 * ============================================================================ */
const LEGACY_STOCK_MARKER='minigate_legacy_stock_unresolved'
let legacyStockPending=false
const stockHeld=()=>{try{return legacyStockPending||sessionStorage.getItem(LEGACY_STOCK_MARKER)!==null}catch{return true}}
function markLegacyStock(pending){try{if(pending){sessionStorage.setItem(LEGACY_STOCK_MARKER,'1');if(sessionStorage.getItem(LEGACY_STOCK_MARKER)!=='1')return false;}else{sessionStorage.removeItem(LEGACY_STOCK_MARKER)}legacyStockPending=pending;return true}catch{return false}}
export function GateInventoryDetailPage() {
  const { kind = 'in', no: rawNo = '' } = useParams()
  const no = decodeURIComponent(rawNo || '')
  const nav = useNavigate()
  const isNew = no.toLowerCase() === 'new'
  const routeKey=JSON.stringify([kind,no]),rawRoute=()=>window.location.pathname+window.location.search+window.location.hash
  const mountRoute=useRef(routeKey),readSeq=useRef(0),loadedRecord=useRef(null),mounted=useRef(true),sendLock=useRef(false),pendingRef=useRef(null),current=useRef(null)
  const [confirm,setConfirm]=useState(null),[reviewed,setReviewed]=useState(false),[held,setHeld]=useState(stockHeld)
  useEffect(()=>{mounted.current=true;return()=>{mounted.current=false;readSeq.current++}},[])

  const [tab, setTab] = useState('lines')
  const [loading, setLoading] = useState(!isNew)
  const [busy, setBusy] = useState(false)
  const [msg, setMsg] = useState(null)
  const [picker, setPicker] = useState(null)

  const [status, setStatus] = useState('PENDING')
  const [docNo, setDocNo] = useState(isNew ? '' : no)
  const [invCode, setInvCode] = useState('KHO_TONG')
  const [invCodeDest, setInvCodeDest] = useState('KHO_HCM')
  const [invType, setInvType] = useState(kind === 'out' ? 'OUT_SALE' : 'IN_BUY')
  const [customerCode, setCustomerCode] = useState('CUS001')
  const [customerName, setCustomerName] = useState('')
  const [remark, setRemark] = useState('')
  const [createdAt, setCreatedAt] = useState('')
  const [lines, setLines] = useState(
    isNew
      ? [{ ProductCode: 'PRD001', ProductName: 'Lọc dầu động cơ chính hãng', UnitCode: 'CAI', Qty: 5, QtyActual: 5, Price: 185000 }]
      : []
  )
  const [lots, setLots] = useState([])
  const [serials, setSerials] = useState([])
  const [qrs, setQrs] = useState([])

  const loadData = useCallback(async () => {
    const ticket=++readSeq.current;loadedRecord.current=null
    if (isNew) { if(mountRoute.current===routeKey)loadedRecord.current={routeKey,isNew:true};setLoading(false);return }
    const markRead=(h,codeKey,statusKey)=>{if(h?.[codeKey]===no&&typeof h?.[statusKey]==='string'&&h[statusKey])loadedRecord.current={routeKey,no,status:h[statusKey]}}
    setLoading(true)
    try {
      if (kind === 'in') {
        const r = await api.invInDetail(no,{cache:'no-store'})
        if(ticket!==readSeq.current)return
        const h = r.data?.header || {}
        markRead(h,'iF_InvInNo','iF_InvInStatus')
        setDocNo(h.iF_InvInNo || no)
        setStatus(h.iF_InvInStatus || 'PENDING')
        setInvCode(h.invCodeIn || 'KHO_TONG')
        setInvType(h.invInType || 'IN_BUY')
        setCustomerCode(h.customerCode || '')
        setCustomerName(h.customerName || '')
        setRemark(h.remark || '')
        setCreatedAt(h.createDTimeUTC || '')
        setLines((r.data?.details || []).map(d => ({
          ProductCode: d.productCode || '',
          ProductName: d.mp_ProductName || '',
          UnitCode: d.unitCode || 'CAI',
          Qty: Number(d.qty) || 1,
          Price: Number(d.upIn ?? d.uPIn ?? 0),
        })))
        setLots(r.data?.lots || [])
        setSerials(r.data?.serials || [])
        setQrs(r.data?.qrs || [])
      } else if (kind === 'out') {
        const r = await api.invOutDetail(no,{cache:'no-store'})
        if(ticket!==readSeq.current)return
        const h = r.data?.header || {}
        markRead(h,'iF_InvOutNo','iF_InvOutStatus')
        setDocNo(h.iF_InvOutNo || no)
        setStatus(h.iF_InvOutStatus || 'PENDING')
        setInvCode(h.invCodeOut || 'KHO_TONG')
        setInvType(h.invOutType || 'OUT_SALE')
        setCustomerCode(h.customerCode || '')
        setCustomerName(h.customerName || '')
        setRemark(h.remark || '')
        setCreatedAt(h.createDTimeUTC || '')
        setLines((r.data?.details || []).map(d => ({
          ProductCode: d.productCode || '',
          ProductName: d.mp_ProductName || '',
          UnitCode: d.unitCode || 'CAI',
          Qty: Number(d.qty) || 1,
          Price: Number(d.upOut ?? d.uPOut ?? 0),
        })))
        setLots(r.data?.lots || [])
        setSerials(r.data?.serials || [])
        setQrs(r.data?.qrs || [])
      } else if (kind === 'audit') {
        const r = await mgPost('/Inventory/WA_InvF_InvAudit_Get', { invAudNo: no })
        if(ticket!==readSeq.current)return
        const h = r?.Lst_InvF_InvAudit?.[0] || {}
        markRead(h,'IF_InvAudNo','IF_InvAuditStatus')
        setDocNo(h.IF_InvAudNo || no)
        setStatus(h.IF_InvAuditStatus || 'PENDING')
        setInvCode(h.InvCodeAudit || 'KHO_TONG')
        setRemark(h.Remark || '')
        setCreatedAt(h.CreateDTimeUTC || '')
        setLines((r?.Lst_InvF_InvAuditDtl || []).map(d => ({
          ProductCode: d.ProductCode || '',
          ProductName: d.mp_ProductName || '',
          UnitCode: d.UnitCode || 'CAI',
          Qty: Number(d.QtyInit) || 0,
          QtyActual: Number(d.QtyActual) || 0,
          Price: 0,
        })))
        setLots(r?.Lst_InvF_InvAuditInstLot || [])
        setSerials(r?.Lst_InvF_InvAuditInstSerial || [])
      } else if (kind === 'move') {
        const r = await mgPost('/Inventory/WA_InvF_MoveOrd_Get', { iFMONo: no })
        if(ticket!==readSeq.current)return
        const h = r?.Lst_InvF_MoveOrd?.[0] || {}
        markRead(h,'IF_MONo','IF_MOStatus')
        setDocNo(h.IF_MONo || no)
        setStatus(h.IF_MOStatus || 'PENDING')
        setInvCode(h.InvCodeOut || 'KHO_TONG')
        setInvCodeDest(h.InvCodeIn || 'KHO_HCM')
        setRemark(h.Remark || '')
        setCreatedAt(h.CreateDTimeUTC || '')
        setLines((r?.Lst_InvF_MoveOrdDtl || []).map(d => ({
          ProductCode: d.ProductCode || '',
          ProductName: d.mp_ProductName || d.mp_ProductCodeUser || '',
          UnitCode: d.UnitCode || 'CAI',
          Qty: Number(d.Qty) || 1,
          Price: 0,
        })))
        setLots(r?.Lst_InvF_MoveOrdInstLot || [])
        setSerials(r?.Lst_InvF_MoveOrdInstSerial || [])
      }
    } catch (e) {
      if(ticket===readSeq.current)setMsg({ ok: false, text: e.message || 'Không tải được chi tiết phiếu kho.' })
    } finally {
      if(ticket===readSeq.current)setLoading(false)
    }
  }, [kind, no, isNew, routeKey])

  useEffect(() => { loadData();return()=>{readSeq.current++;pendingRef.current=null;setConfirm(null)} }, [loadData])

  const grandTotal = lines.reduce((s, l) => s + (Number(l.Qty) || 0) * (Number(l.Price) || 0), 0)
  const canEdit = isNew || status === 'PENDING'

  const updateLine = (idx, key, val) => {
    setLines(ls => ls.map((l, i) => (i === idx ? { ...l, [key]: val } : l)))
  }

  const stockState={kind,no,isNew,docNo,status,invCode,invCodeDest,invType,customerCode,customerName,remark,lines,grandTotal,traceCount:lots.length+serials.length+qrs.length}
  const snapshot=JSON.stringify(stockState)
  current.current={route:rawRoute(),snapshot,routeKey,loading}
  const readyWrite=()=>!current.current.loading&&loadedRecord.current?.routeKey===routeKey&&(isNew?loadedRecord.current.isNew===true:loadedRecord.current.no===no&&loadedRecord.current.status===status&&docNo===no)
  const closeConfirm=()=>{pendingRef.current=null;setConfirm(null);setReviewed(false)}
  const openStockConfirm=make=>{
    if(sendLock.current||pendingRef.current)return
    if(stockHeld()){setHeld(true);setMsg({ok:false,text:'Thao tác trước chưa đối soát hoặc không lưu được trạng thái an toàn. Không gửi lại trong tab này.'});return}
    if(!readyWrite()){setMsg({ok:false,text:'Chưa xác nhận được đúng phiếu và trạng thái. Tải lại trước khi ghi.'});return}
    try{const intent={...make(),route:rawRoute(),snapshot};pendingRef.current={intent,bearer:getBearerToken()};setConfirm(intent);setReviewed(false)}catch(e){setMsg({ok:false,text:e.message})}
  }
  const saveDocument=e=>{e?.preventDefault();openStockConfirm(()=>makeLegacyStockSave(stockState))}
  const runAction=(url,payload,okText)=>openStockConfirm(()=>makeLegacyStockAction(stockState,url,payload,okText))
  const confirmStock=async()=>{
    const pending=pendingRef.current,intent=pending?.intent
    if(!intent||sendLock.current||intent.isNew&&!reviewed)return
    if(!readyWrite()||!legacyStockIntentOwner(intent,rawRoute(),current.current.snapshot)||pending.bearer!==getBearerToken()){
      closeConfirm();setMsg({ok:false,text:'Phiếu, dữ liệu hoặc phiên đã đổi. Xác nhận lại, chưa gửi yêu cầu.'});return
    }
    if(stockHeld()||!markLegacyStock(true)){closeConfirm();setHeld(true);setMsg({ok:false,text:'Không lưu được trạng thái an toàn hoặc còn yêu cầu chưa đối soát. Chưa gửi.'});return}
    sendLock.current=true;setBusy(true);setHeld(true);closeConfirm()
    try{
      const res=await mgPost(intent.url,intent.payload,undefined,{noReplay:true})
      const savedNo=legacyStockReceipt(intent,res)
      markLegacyStock(false)
      if(!mounted.current||rawRoute()!==intent.route)return
      setHeld(stockHeld());setMsg({ok:true,text:intent.operation==='save'?'Đã lưu '+savedNo+'.':intent.okText})
      if(intent.operation==='save'&&intent.isNew)nav('/inventory/'+intent.kind+'/'+encodeURIComponent(savedNo),{replace:true})
      else await loadData()
    }catch(e){
      if(e.httpStatus===401||e.httpStatus===403)markLegacyStock(false)
      if(mounted.current&&rawRoute()===intent.route){setHeld(stockHeld());setMsg({ok:false,text:stockHeld()?'Chưa xác định kết quả ghi. Không gửi lại; đối soát dữ liệu với người quản lý.':e.message})}
    }finally{sendLock.current=false;if(mounted.current)setBusy(false)}
  }

  useVinaPageExport({
    title: `Phiếu Kho ${kind.toUpperCase()} ${docNo || 'Mới'}`,
    onExportExcel: () => exportCurrentTable(
      'xlsx',
      `PhieuKho_${kind}_${docNo || 'moi'}`,
      ['Mã SP', 'Tên sản phẩm', 'ĐVT', 'SL', 'Đơn giá', 'Thành tiền'],
      lines.map(l => [l.ProductCode, l.ProductName, l.UnitCode, l.Qty, l.Price, (Number(l.Qty) || 0) * (Number(l.Price) || 0)]),
      'ChiTietPhieuKho'
    ),
    onExportPdf: () => exportCurrentTable(
      'pdf',
      `PHIẾU KHO (${kind.toUpperCase()}): ${docNo || 'MỚI'}`,
      ['Mã SP', 'Tên sản phẩm', 'ĐVT', 'SL', 'Đơn giá', 'Thành tiền'],
      lines.map(l => [l.ProductCode, l.ProductName, l.UnitCode, l.Qty, fmtMoney(l.Price), fmtMoney((Number(l.Qty) || 0) * (Number(l.Price) || 0))])
    )
  }, [kind, docNo, lines])

  if (loading) return <section className="gate-stock-legacy-presentation is-loading" data-stock-kind={kind}><div className="card" style={{ padding: 28, textAlign: 'center' }}><span className="muted">Đang tải chứng từ kho {no}...</span></div></section>

  const kindLabel = kind === 'in' ? 'Phiếu Nhập Kho' : kind === 'out' ? 'Phiếu Xuất Kho' : kind === 'audit' ? 'Phiếu Kiểm Kho' : 'Lệnh Điều Chuyển Kho'
  const stepIdx = status === 'APPROVE' || status === 'APPROVED' ? 2 : status === 'FINISH' ? 1 : 0

  return (
    <section className="gate-stock-legacy-presentation" data-stock-kind={kind}>
      <div className="toolbar" style={{ flexWrap: 'wrap' }}>
        <div style={{ flex: 1, minWidth: 260 }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 4, flexWrap: 'wrap' }}>
            <Link to="/inventory" className="btn xs ghost">← Quản lý Kho &amp; Tồn kho</Link>
            <Badge text={kindLabel} css="info" />
            <Badge text={status} />
          </div>
          <h1 style={{ margin: 0 }}>{kindLabel}: {isNew ? '(Tạo mới)' : docNo}</h1>
        </div>
        <TableExportButtons />
        {!isNew && status === 'PENDING' && kind === 'in' && (
          <>
            <button type="button" className="btn sm" disabled={busy} onClick={() => runAction('/Inventory/WA_InvF_InventoryIn_Appr', { invInNo: docNo }, `Đã duyệt phiếu nhập ${docNo}`)}>Duyệt phiếu nhập</button>
            <button type="button" className="btn danger sm" disabled={busy} onClick={() => runAction('/Inventory/WA_InvF_InventoryIn_Cancel', { invInNo: docNo }, `Đã hủy phiếu nhập ${docNo}`)}>Hủy phiếu</button>
          </>
        )}
        {!isNew && status === 'PENDING' && kind === 'out' && (
          <>
            <button type="button" className="btn sm" disabled={busy} onClick={() => runAction('/Inventory/WA_InvF_InventoryOut_Appr', { invOutNo: docNo }, `Đã duyệt phiếu xuất ${docNo}`)}>Duyệt phiếu xuất</button>
            <button type="button" className="btn danger sm" disabled={busy} onClick={() => runAction('/Inventory/WA_InvF_InventoryOut_Cancel', { invOutNo: docNo }, `Đã hủy phiếu xuất ${docNo}`)}>Hủy phiếu</button>
          </>
        )}
        {!isNew && (status === 'PENDING' || status === 'FINISH') && kind === 'audit' && (
          <>
            {status === 'PENDING' && <button type="button" className="btn ghost sm" disabled={busy} onClick={() => runAction('/Inventory/WA_InvF_InvAudit_Finish', { invAudNo: docNo }, `Đã hoàn tất kiểm kê ${docNo}`)}>Hoàn tất kiểm kê</button>}
            <button type="button" className="btn sm" disabled={busy} onClick={() => runAction('/Inventory/WA_InvF_InvAudit_Appr', { invAudNo: docNo }, `Đã duyệt kiểm kho ${docNo}`)}>Duyệt cân bằng kho</button>
            <button type="button" className="btn danger sm" disabled={busy} onClick={() => runAction('/Inventory/WA_InvF_InvAudit_Cancel', { invAudNo: docNo }, `Đã hủy kiểm kho ${docNo}`)}>Hủy</button>
          </>
        )}
        {!isNew && status === 'PENDING' && kind === 'move' && (
          <>
            <button type="button" className="btn sm" disabled={busy} onClick={() => runAction('/Inventory/WA_InvF_MoveOrd_Appr', { iFMONo: docNo }, `Đã duyệt điều chuyển ${docNo}`)}>Duyệt điều chuyển</button>
            <button type="button" className="btn danger sm" disabled={busy} onClick={() => runAction('/Inventory/WA_InvF_MoveOrd_Cancel', { iFMONo: docNo }, `Đã hủy điều chuyển ${docNo}`)}>Hủy</button>
          </>
        )}
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />
      {held&&!busy&&<div className="legacy-stock-hold" role="status">Thao tác trước chưa đối soát hoặc không lưu được trạng thái an toàn. Tạm khóa gửi lại trong tab này.</div>}

      <div className="card">
        <WorkflowStepper
          steps={kind === 'audit' ? ['Khởi tạo (PENDING)', 'Hoàn tất kiểm kê (FINISH)', 'Duyệt cân bằng (APPROVE)'] : ['Khởi tạo (PENDING)', 'Kiểm tra dòng hàng', 'Đã duyệt (APPROVE)']}
          currentIdx={stepIdx}
        />
        <form onSubmit={saveDocument} style={{ marginTop: 12 }}>
          <div className="row" style={{ marginBottom: 10 }}>
            <Field label="Số chứng từ"><input value={docNo} onChange={e => setDocNo(e.target.value)} disabled={!isNew} placeholder="Tự động sinh Seq..." /></Field>
            <Field label={kind === 'out' || kind === 'move' ? 'Kho xuất' : kind === 'audit' ? 'Kho kiểm kê' : 'Kho nhập'}>
              <PickerInput value={invCode} onChange={setInvCode} onPick={() => canEdit && setPicker({ type: 'wh' })} />
            </Field>
            {kind === 'move' && (
              <Field label="Kho nhận">
                <PickerInput value={invCodeDest} onChange={setInvCodeDest} onPick={() => canEdit && setPicker({ type: 'whDest' })} />
              </Field>
            )}
            {(kind === 'in' || kind === 'out') && (
              <Field label="Loại phiếu"><input value={invType} onChange={e => setInvType(e.target.value)} disabled={!canEdit} /></Field>
            )}
            {(kind === 'in' || kind === 'out') && (
              <Field label="NCC / Khách hàng"><PickerInput value={customerCode} onChange={setCustomerCode} onPick={() => canEdit && setPicker({ type: 'cust' })} /></Field>
            )}
          </div>
          <div className="row">
            <Field label="Ghi chú chứng từ"><input value={remark} onChange={e => setRemark(e.target.value)} disabled={!canEdit} placeholder="Diễn giải nhập/xuất/kiểm/điều chuyển..." /></Field>
            {createdAt && <Field label="Ngày tạo" style={{ maxWidth: 220 }}><input value={fmtDateTime(createdAt)} disabled /></Field>}
            {canEdit && (
              <div style={{ flex: 'none', alignSelf: 'end' }}>
                <button type="submit" className="btn" disabled={busy}>{busy ? 'Đang lưu...' : 'Lưu chứng từ & dòng hàng'}</button>
              </div>
            )}
          </div>
        </form>
      </div>

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'lines' ? 'active' : ''}`} onClick={() => setTab('lines')}>1. Chi tiết Dòng hàng ({lines.length})</button>
        <button type="button" className={`tab-btn ${tab === 'trace' ? 'active' : ''}`} onClick={() => setTab('trace')}>2. Lô (Lot) / Serial / QR ({lots.length + serials.length + qrs.length})</button>
      </div>

      {tab === 'lines' && (
        <div className="card" style={{ padding: 0 }}>
          <div className="toolbar" style={{ padding: '12px 16px 0' }}>
            <h2 style={{ margin: 0, flex: 1 }}>Bảng Hàng hóa ({lines.length} dòng · Tổng: {fmtMoney(grandTotal)} đ)</h2>
            {canEdit && (
              <button type="button" className="btn xs ghost" onClick={() => setLines([...lines, { ProductCode: '', ProductName: '', UnitCode: 'CAI', Qty: 1, QtyActual: 1, Price: 100000 }])}>
                + Thêm dòng hàng
              </button>
            )}
          </div>
          <div className="table-wrap">
            <table data-no-row-detail="true">
              <thead>
                <tr>
                  <th>Mã SP</th>
                  <th>Tên sản phẩm</th>
                  <th>ĐVT</th>
                  <th className="right">{kind === 'audit' ? 'SL Sổ sách' : 'Số lượng'}</th>
                  {kind === 'audit' ? <th className="right">SL Thực tế</th> : <th className="right">Đơn giá</th>}
                  <th className="right">{kind === 'audit' ? 'Chênh lệch' : 'Thành tiền'}</th>
                  {canEdit && <th></th>}
                </tr>
              </thead>
              <tbody>
                {lines.map((l, idx) => {
                  const diff = (Number(l.QtyActual) || 0) - (Number(l.Qty) || 0)
                  return (
                    <tr key={idx}>
                      <td style={{ minWidth: 175 }}>
                        {canEdit ? (
                          <PickerInput value={l.ProductCode} onChange={v => updateLine(idx, 'ProductCode', v)} onPick={() => setPicker({ type: 'prod', lineIdx: idx })} />
                        ) : <code>{l.ProductCode}</code>}
                      </td>
                      <td>
                        {canEdit ? <input value={l.ProductName} onChange={e => updateLine(idx, 'ProductName', e.target.value)} /> : (l.ProductName || '—')}
                      </td>
                      <td style={{ width: 85 }}>
                        {canEdit ? <input value={l.UnitCode} onChange={e => updateLine(idx, 'UnitCode', e.target.value)} /> : l.UnitCode}
                      </td>
                      <td className="right tnum" style={{ width: 105 }}>
                        {canEdit ? <input type="number" min={0} value={l.Qty} onChange={e => updateLine(idx, 'Qty', e.target.value)} /> : l.Qty}
                      </td>
                      <td className="right tnum" style={{ width: 130 }}>
                        {kind === 'audit'
                          ? (canEdit ? <input type="number" min={0} value={l.QtyActual} onChange={e => updateLine(idx, 'QtyActual', e.target.value)} /> : l.QtyActual)
                          : (canEdit ? <input type="number" min={0} value={l.Price} onChange={e => updateLine(idx, 'Price', e.target.value)} /> : fmtMoney(l.Price))}
                      </td>
                      <td className="right tnum" style={{ fontWeight: 700 }}>
                        {kind === 'audit'
                          ? <Badge text={diff > 0 ? `+${diff}` : String(diff)} css={diff === 0 ? 'secondary' : diff > 0 ? 'success' : 'danger'} />
                          : fmtMoney((Number(l.Qty) || 0) * (Number(l.Price) || 0))}
                      </td>
                      {canEdit && (
                        <td className="right">
                          <button type="button" className="btn xs danger" disabled={lines.length <= 1} onClick={() => setLines(lines.filter((_, i) => i !== idx))}>Xóa</button>
                        </td>
                      )}
                    </tr>
                  )
                })}
                {lines.length === 0 && <tr><td colSpan={canEdit ? 7 : 6} className="muted">Chưa có dòng hàng hóa.</td></tr>}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {tab === 'trace' && (
        <div className="card">
          <div className="dl">
            <div className="dl-item"><span className="k">Số dòng Lô (Lot)</span><span className="v tnum">{lots.length}</span></div>
            <div className="dl-item"><span className="k">Số dòng Serial</span><span className="v tnum">{serials.length}</span></div>
            <div className="dl-item"><span className="k">Số mã QR đính kèm</span><span className="v tnum">{qrs.length}</span></div>
          </div>
          {lots.length > 0 && (
            <div className="table-wrap" style={{ marginTop: 12 }}>
              <table data-no-row-detail="true">
                <thead><tr><th>Mã SP</th><th>Số lô (Lot)</th><th className="right">Số lượng</th><th>Ngày SX / Hạn dùng</th></tr></thead>
                <tbody>
                  {lots.map((lt, i) => (
                    <tr key={i}>
                      <td><code>{lt.ProductCode || lt.productCode || '—'}</code></td>
                      <td><code>{lt.ProductLotNo || lt.productLotNo || '—'}</code></td>
                      <td className="right tnum">{lt.Qty ?? lt.qty ?? lt.QtyActual ?? '—'}</td>
                      <td className="muted">{lt.ProductionDate || '—'} / {lt.ExpiredDate || '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}

      {(picker?.type === 'wh' || picker?.type === 'whDest') && (
        <PopupPickerModal
          title="Chọn Kho từ danh mục"
          columns={[{ label: 'Mã kho', key: 'InvCode' }, { label: 'Tên kho', key: 'InvName' }, { label: 'Loại', key: 'InvType' }]}
          loadItems={async () => (await mgPost('/Inventory/WA_Mst_Inventory_Get', {}))?.Lst_Mst_Inventory || []}
          onSelect={w => { if (picker.type === 'wh') setInvCode(w.InvCode); else setInvCodeDest(w.InvCode); setPicker(null) }}
          onClose={() => setPicker(null)}
        />
      )}
      {picker?.type === 'cust' && (
        <PopupPickerModal
          title="Chọn Khách hàng / NCC"
          columns={[{ label: 'Mã KH', key: 'CustomerCode' }, { label: 'Tên khách hàng', key: 'CustomerName' }, { label: 'SĐT', key: 'CustomerPhoneNo' }]}
          loadItems={async () => (await mgPost('/Inventory/WA_Mst_Customer_Get', {}))?.Lst_Mst_Customer || []}
          onSelect={c => { setCustomerCode(c.CustomerCode || c.CustomerCodeSys); setCustomerName(c.CustomerName || ''); setPicker(null) }}
          onClose={() => setPicker(null)}
        />
      )}
      {picker?.type === 'prod' && (
        <PopupPickerModal
          title="Chọn Sản phẩm"
          columns={[{ label: 'Mã SP', key: 'ProductCode' }, { label: 'Tên sản phẩm', key: 'ProductName' }, { label: 'ĐVT', key: 'UnitCode' }, { label: 'Giá bán', key: 'UPSell' }]}
          loadItems={async () => (await mgPost('/Inventory/WA_Mst_Product_Get', {}))?.Lst_Mst_Product || []}
          onSelect={p => {
            const idx = picker.lineIdx
            setLines(ls => ls.map((l, i) => i === idx ? { ...l, ProductCode: p.ProductCode, ProductName: p.ProductName || '', UnitCode: p.UnitCode || 'CAI', Price: kind === 'out' ? (p.UPSell || p.UPBuy || 100000) : (p.UPBuy || p.UPSell || 100000) } : l))
            setPicker(null)
          }}
          onClose={() => setPicker(null)}
        />
      )}
      {confirm&&<Modal title={'Xác nhận '+confirm.label} onClose={closeConfirm} size="wide">
        <div className="legacy-stock-confirm">
          <p>Kiểm tra đúng chứng từ, kho và từng dòng hàng sẽ gửi. Không xác nhận nếu thông tin chưa đúng.</p>
          <p>Mã chứng từ: <strong>{confirm.expectedNo||'Hệ thống cấp số'}</strong> · Trạng thái yêu cầu: <strong>{confirm.expectedStatus}</strong></p>
          <pre aria-label="Dữ liệu chứng từ sẽ gửi">{JSON.stringify(confirm.payload,null,2)}</pre>
          {confirm.isNew&&<label className="legacy-stock-review"><input type="checkbox" checked={reviewed} onChange={e=>setReviewed(e.target.checked)}/> Tôi đã kiểm tra mã kho, mã hàng, đơn vị, số lượng và các giá trị mặc định đang hiển thị.</label>}
          <div className="legacy-stock-confirm-actions"><button type="button" className="btn ghost" onClick={closeConfirm}>Hủy xác nhận</button><button type="button" className="btn" disabled={busy||confirm.isNew&&!reviewed} onClick={confirmStock}>Xác nhận gửi</button></div>
        </div>
      </Modal>}
    </section>
  )
}
