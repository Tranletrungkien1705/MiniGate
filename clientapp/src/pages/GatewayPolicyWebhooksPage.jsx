/**
 * GatewayPolicyWebhooksPage.jsx — Quản trị Scoped Rate-Limiting & Webhook Dead-Letter Queue (/gateway/policies).
 */
import React, { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api, exportCurrentTable, fmtDateTime } from '../api'
import { Badge, Field, Flash, Modal, Pagination, TableExportButtons, paginateList } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'

export function GatewayPolicyWebhooksPage() {
  const [sp] = useSearchParams()
  const initTab = sp.get('tab') || 'scopes'
  const validTabs = ['scopes', 'subs', 'dlq', 'app-access']
  const [tab, setTab] = useState(validTabs.includes(initTab) ? initTab : 'scopes') // scopes | subs | dlq | app-access

  useEffect(() => {
    const t = sp.get('tab')
    if (t && validTabs.includes(t)) setTab(t)
  }, [sp])
  const [scopes, setScopes] = useState([])
  const [clients, setClients] = useState([])
  const [routes, setRoutes] = useState([])
  const [subs, setSubs] = useState([])
  const [deliveries, setDeliveries] = useState([])
  const [appPolicies, setAppPolicies] = useState([])
  const [policyTypeFilter, setPolicyTypeFilter] = useState('')
  const [dlqFilter, setDlqFilter] = useState('')
  const [q, setQ] = useState('')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [scopeModal, setScopeModal] = useState(null)
  const [subModal, setSubModal] = useState(null)
  const [appPolicyModal, setAppPolicyModal] = useState(null)
  const [dispatchEventType, setDispatchEventType] = useState('invoice.issued')
  const [dispatchPayload, setDispatchPayload] = useState('{"invoiceCode":"INV20260088","total":12500000}')
  const [inspectDelivery, setInspectDelivery] = useState(null)
  const [msg, setMsg] = useState(null)

  const loadAll = async () => {
    try {
      const [rSc, rCl, rRt, rSub, rDel, rAp] = await Promise.all([
        api.routeScopes(),
        api.clients(),
        api.routes(),
        api.webhookSubscriptions(),
        api.webhookDeliveries(dlqFilter),
        api.appAccessPolicies()
      ])
      setScopes(rSc.data || [])
      setClients(rCl.data || [])
      setRoutes(rRt.data || [])
      setSubs(rSub.data || [])
      setDeliveries(rDel.data || [])
      setAppPolicies(rAp.data || [])
    } catch (e) {
      setMsg({ ok: false, text: e.message })
    }
  }

  useEffect(() => { loadAll() }, [dlqFilter])

  const saveScope = async (e) => {
    e.preventDefault()
    try {
      await api.saveRouteScope(scopeModal)
      setScopeModal(null)
      setMsg({ ok: true, text: 'Đã lưu chính sách Route Scope & Rate-Limit.' })
      loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const deleteScope = async (id) => {
    try { await api.deleteRouteScope(id); setMsg({ ok: true, text: 'Đã xóa Route Scope.' }); loadAll() }
    catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const saveSub = async (e) => {
    e.preventDefault()
    try {
      await api.saveWebhookSubscription(subModal)
      setSubModal(null)
      setMsg({ ok: true, text: 'Đã lưu cấu hình Webhook Subscription (HMAC-SHA256).' })
      loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const deleteSub = async (id) => {
    try { await api.deleteWebhookSubscription(id); setMsg({ ok: true, text: 'Đã xóa Webhook Subscription.' }); loadAll() }
    catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const dispatchTest = async (e) => {
    e.preventDefault()
    try {
      const r = await api.dispatchWebhook({ eventType: dispatchEventType, payloadJson: dispatchPayload })
      setMsg({ ok: true, text: `Đã phát sự kiện '${dispatchEventType}' tới ${r.data?.dispatched ?? 0} đối tác.` })
      loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const replayDelivery = async (id, forceSuccess) => {
    try {
      const r = await api.replayWebhookDelivery(id, forceSuccess)
      setMsg({ ok: true, text: `Delivery #${id} sau replay: ${r.data?.status} (HTTP ${r.data?.lastHttpStatus}).` })
      loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const saveAppPolicy = async (e) => {
    e.preventDefault()
    try {
      const payload = {
        principalType: appPolicyModal.principalType,
        principalKey: appPolicyModal.principalKey,
        displayName: appPolicyModal.displayName,
        allowedAppsCsv: appPolicyModal.allowedAppsCsv,
        allowCrossAppSwitcher: !!appPolicyModal.allowCrossAppSwitcher,
        isActive: !!appPolicyModal.isActive,
        note: appPolicyModal.note || ''
      }
      if (appPolicyModal.id) {
        await api.updateAppAccessPolicy(appPolicyModal.id, payload)
        setMsg({ ok: true, text: `Đã cập nhật chính sách App Access cho ${payload.principalType}:${payload.principalKey}.` })
      } else {
        await api.createAppAccessPolicy(payload)
        setMsg({ ok: true, text: `Đã thêm chính sách App Access cho ${payload.principalType}:${payload.principalKey}.` })
      }
      setAppPolicyModal(null)
      loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const togglePolicySwitcher = async (p) => {
    try {
      await api.updateAppAccessPolicy(p.id, {
        principalType: p.principalType,
        principalKey: p.principalKey,
        displayName: p.displayName,
        allowedAppsCsv: p.allowedAppsCsv,
        allowCrossAppSwitcher: !p.allowCrossAppSwitcher,
        isActive: p.isActive,
        note: p.note || ''
      })
      setMsg({
        ok: true,
        text: `${!p.allowCrossAppSwitcher ? 'Đã BẬT' : 'Đã TẮT'} App Switcher cho ${p.principalType}:${p.principalKey}.`
      })
      loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const deleteAppPolicy = async (id, label) => {
    try {
      await api.deleteAppAccessPolicy(id)
      setMsg({ ok: true, text: `Đã xóa chính sách App Access ${label}.` })
      loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const kw = q.trim().toLowerCase()
  const filteredScopes = scopes.filter(s => !kw || `${s.clientName} ${s.routePrefix} ${s.allowedMethods}`.toLowerCase().includes(kw))
  const filteredSubs = subs.filter(w => !kw || `${w.partnerName} ${w.targetUrl} ${w.eventTypes}`.toLowerCase().includes(kw))
  const filteredDel = deliveries.filter(d => !kw || `${d.partnerName} ${d.eventType} ${d.status} ${d.lastError || ''}`.toLowerCase().includes(kw))
  const filteredPolicies = appPolicies.filter(p => {
    if (policyTypeFilter && p.principalType !== policyTypeFilter) return false
    if (!kw) return true
    return `${p.principalType} ${p.principalKey} ${p.displayName} ${p.allowedAppsCsv} ${p.note || ''}`.toLowerCase().includes(kw)
  })

  const currentList = tab === 'scopes'
    ? filteredScopes
    : tab === 'subs'
      ? filteredSubs
      : tab === 'dlq'
        ? filteredDel
        : filteredPolicies
  const { slice, total, safePage } = paginateList(currentList, page, pageSize)
  const dlqCount = deliveries.filter(d => d.status === 'DEAD_LETTER').length

  useVinaPageExport({
    title: tab === 'scopes'
      ? 'Phân quyền Route Scope & Rate-Limit'
      : tab === 'subs'
        ? 'Danh sách Webhook Subscriptions'
        : tab === 'dlq'
          ? 'Hàng đợi Webhook Delivery & DLQ'
          : 'Phân quyền Ứng dụng (App Access RBAC)',
    onExportExcel: () => {
      if (tab === 'scopes') {
        return exportCurrentTable(
          'xlsx',
          'Phân quyền Route Scope và Rate-Limit',
          ['API Client', 'Tuyến (/gw)', 'HTTP Methods', 'Rate Limit Riêng', 'Chính sách'],
          filteredScopes.map(s => [s.clientName, `/gw/${s.routePrefix}`, s.allowedMethods, s.customRateLimitPerMin || 'Theo Client', s.isAllowed ? 'ALLOWED' : 'DENIED']),
          'RouteScopes'
        )
      }
      if (tab === 'subs') {
        return exportCurrentTable(
          'xlsx',
          'Danh sách Webhook Subscriptions',
          ['Đối tác nhận', 'Target URL', 'Sự kiện', 'Max Retries', 'Trạng thái'],
          filteredSubs.map(w => [w.partnerName, w.targetUrl, w.eventTypes, w.maxRetries, w.isActive ? 'ACTIVE' : 'SUSPENDED']),
          'WebhookSubs'
        )
      }
      if (tab === 'app-access') {
        return exportCurrentTable(
          'xlsx',
          'Phân quyền Ứng dụng (App Access RBAC)',
          ['Loại', 'Mã định danh', 'Tên hiển thị', 'App Switcher', 'Ứng dụng được phép', 'Trạng thái', 'Ghi chú'],
          filteredPolicies.map(p => [p.principalType, p.principalKey, p.displayName, p.allowCrossAppSwitcher ? 'ALLOWED' : 'HIDDEN', p.allowedAppsCsv || '(Ẩn toàn bộ)', p.isActive ? 'ACTIVE' : 'INACTIVE', p.note || '']),
          'AppAccessPolicies'
        )
      }
      return exportCurrentTable(
        'xlsx',
        'Hàng đợi Webhook Delivery và DLQ',
        ['Thời gian', 'Đối tác', 'Sự kiện', 'Lần thử', 'HTTP', 'Trạng thái', 'Lỗi / Ghi chú'],
        filteredDel.map(d => [fmtDateTime(d.createdAt), d.partnerName, d.eventType, d.attemptCount, d.lastHttpStatus || '—', d.status, d.lastError || '—']),
        'WebhookDLQ'
      )
    },
    onExportPdf: () => {
      if (tab === 'scopes') {
        return exportCurrentTable(
          'pdf',
          'PHÂN QUYỀN ROUTE SCOPE & RATE-LIMIT',
          ['API Client', 'Tuyến (/gw)', 'HTTP Methods', 'Rate Limit', 'Chính sách'],
          filteredScopes.map(s => [s.clientName, `/gw/${s.routePrefix}`, s.allowedMethods, s.customRateLimitPerMin || 'Theo Client', s.isAllowed ? 'ALLOWED' : 'DENIED'])
        )
      }
      if (tab === 'subs') {
        return exportCurrentTable(
          'pdf',
          'DANH SÁCH WEBHOOK SUBSCRIPTIONS',
          ['Đối tác nhận', 'Target URL', 'Sự kiện', 'Max Retries', 'Trạng thái'],
          filteredSubs.map(w => [w.partnerName, w.targetUrl, w.eventTypes, w.maxRetries, w.isActive ? 'ACTIVE' : 'SUSPENDED'])
        )
      }
      if (tab === 'app-access') {
        return exportCurrentTable(
          'pdf',
          'PHÂN QUYỀN ỨNG DỤNG (APP ACCESS RBAC)',
          ['Loại', 'Mã định danh', 'Tên hiển thị', 'App Switcher', 'Ứng dụng được phép', 'Trạng thái'],
          filteredPolicies.map(p => [p.principalType, p.principalKey, p.displayName, p.allowCrossAppSwitcher ? 'ALLOWED' : 'HIDDEN', p.allowedAppsCsv || '(Ẩn toàn bộ)', p.isActive ? 'ACTIVE' : 'INACTIVE'])
        )
      }
      return exportCurrentTable(
        'pdf',
        'HÀNG ĐỢI WEBHOOK DELIVERY & DLQ',
        ['Thời gian', 'Đối tác', 'Sự kiện', 'Lần thử', 'HTTP', 'Trạng thái'],
        filteredDel.map(d => [fmtDateTime(d.createdAt), d.partnerName, d.eventType, d.attemptCount, d.lastHttpStatus || '—', d.status])
      )
    }
  }, [tab, filteredScopes, filteredSubs, filteredDel, filteredPolicies])

  return (
    <>
      <div className="toolbar">
        <div style={{ flex: 1 }}>
          <h1 style={{ margin: 0 }}>Scoped Rate-Limiting &amp; Webhook Dead-Letter Queue</h1>
          <div className="muted">Kiểm soát hạn mức chi tiết theo từng cặp Client × Tuyến, ký HMAC-SHA256 và xử lý hàng đợi DLQ Replay</div>
        </div>
        <TableExportButtons />
      </div>

      {msg && <Flash msg={msg} onClose={() => setMsg(null)} />}

      <div className="toolbar" style={{ marginBottom: 12 }}>
        <div className="tabs" style={{ marginBottom: 0 }}>
          <button type="button" className={`tab-btn ${tab === 'scopes' ? 'active' : ''}`} onClick={() => { setTab('scopes'); setPage(1) }}>
            Route Scopes &amp; Rate-Limit ({scopes.length})
          </button>
          <button type="button" className={`tab-btn ${tab === 'subs' ? 'active' : ''}`} onClick={() => { setTab('subs'); setPage(1) }}>
            Webhook Endpoints ({subs.length})
          </button>
          <button type="button" className={`tab-btn ${tab === 'dlq' ? 'active' : ''}`} onClick={() => { setTab('dlq'); setPage(1) }}>
            Delivery Queue &amp; DLQ ({dlqCount} DLQ)
          </button>
          <button type="button" className={`tab-btn ${tab === 'app-access' ? 'active' : ''}`} onClick={() => { setTab('app-access'); setPage(1) }}>
            Phân quyền Ứng dụng (App Access) ({appPolicies.length})
          </button>
        </div>
        <div className="sp" />
        <Field style={{ maxWidth: 260 }}>
          <input value={q} onChange={e => { setQ(e.target.value); setPage(1) }} placeholder="Tìm kiếm nhanh..." />
        </Field>
        {tab === 'scopes' && (
          <button type="button" className="btn sm" onClick={() => setScopeModal({ id: 0, clientId: clients[0]?.id || 0, routePrefix: routes[0]?.prefix || 'invoice', allowedMethods: 'GET,POST', customRateLimitPerMin: 120, isAllowed: true })}>
            + Thêm Route Scope
          </button>
        )}
        {tab === 'subs' && (
          <button type="button" className="btn sm" onClick={() => setSubModal({ id: 0, partnerName: '', targetUrl: 'https://mock.vinacore.vn/hooks/partner', eventTypes: 'invoice.issued,contract.signed', maxRetries: 3, isActive: true })}>
            + Đăng ký Webhook
          </button>
        )}
        {tab === 'app-access' && (
          <button
            type="button"
            className="btn sm"
            onClick={() => setAppPolicyModal({
              id: 0,
              principalType: 'USER',
              principalKey: '',
              displayName: '',
              allowedAppsCsv: 'dropshipopsvn',
              allowCrossAppSwitcher: false,
              isActive: true,
              note: ''
            })}
          >
            + Thêm chính sách App Access
          </button>
        )}
      </div>

      {tab === 'subs' && (
        <div className="card">
          <h2 style={{ margin: '0 0 10px' }}>Phát sự kiện Webhook thử nghiệm (Dispatch Event)</h2>
          <form onSubmit={dispatchTest} className="row">
            <Field label="Event Type" style={{ maxWidth: 230 }}>
              <select value={dispatchEventType} onChange={e => setDispatchEventType(e.target.value)}>
                <option value="invoice.issued">invoice.issued</option>
                <option value="contract.signed">contract.signed</option>
                <option value="wms.stock_low">wms.stock_low</option>
                <option value="stamp.activated">stamp.activated</option>
                <option value="gateway.alert">gateway.alert</option>
              </select>
            </Field>
            <Field label="Payload JSON">
              <input value={dispatchPayload} onChange={e => setDispatchPayload(e.target.value)} />
            </Field>
            <div style={{ flex: 'none' }}>
              <button type="submit" className="btn primary">Phát Event &amp; Ký HMAC</button>
            </div>
          </form>
        </div>
      )}

      {tab === 'dlq' && (
        <div className="card">
          <div className="row">
            <Field label="Lọc trạng thái Delivery" style={{ maxWidth: 240 }}>
              <select value={dlqFilter} onChange={e => { setDlqFilter(e.target.value); setPage(1) }}>
                <option value="">-- Tất cả trạng thái --</option>
                <option value="DEAD_LETTER">DEAD_LETTER (Lỗi kiệt retry)</option>
                <option value="RETRYING">RETRYING (Đang chờ backoff)</option>
                <option value="DELIVERED">DELIVERED (Thành công)</option>
              </select>
            </Field>
            <div style={{ flex: 'none' }}>
              <button type="button" className="btn sm gray" onClick={loadAll}>Làm mới Queue</button>
            </div>
          </div>
        </div>
      )}

      {tab === 'app-access' && (
        <div className="card">
          <div className="row" style={{ alignItems: 'flex-end' }}>
            <Field label="Lọc nhóm đối tượng (Principal Type)" style={{ maxWidth: 260 }}>
              <select value={policyTypeFilter} onChange={e => { setPolicyTypeFilter(e.target.value); setPage(1) }}>
                <option value="">-- Tất cả (PUBLIC / ROLE / USER) --</option>
                <option value="PUBLIC">PUBLIC (Ẩn danh / Khách công khai)</option>
                <option value="ROLE">ROLE (Vai trò RBAC)</option>
                <option value="USER">USER (Ghi đè theo Email tài khoản)</option>
              </select>
            </Field>
            <div className="muted" style={{ flex: 1, fontSize: 12.5 }}>
              <strong>Thứ tự ưu tiên đánh giá:</strong> <code>USER</code> (theo email) → Hợp các <code>ROLE</code> đang kích hoạt → <code>PUBLIC</code> (mặc định ẩn hoàn toàn nút ⊞ Ứng dụng).
            </div>
            <div style={{ flex: 'none' }}>
              <button type="button" className="btn sm gray" onClick={loadAll}>Làm mới</button>
            </div>
          </div>
        </div>
      )}

      <div className="card" style={{ padding: 0 }}>
        <div className="table-wrap">
          {tab === 'scopes' && (
            <table>
              <thead>
                <tr><th>API Client</th><th>Tuyến (/gw)</th><th>HTTP Methods</th><th className="right">Rate Limit Riêng</th><th>Chính sách</th><th className="right">Thao tác</th></tr>
              </thead>
              <tbody>
                {slice.map(s => (
                  <tr key={s.id}>
                    <td style={{ fontWeight: 600 }}>{s.clientName}</td>
                    <td><code>/gw/{s.routePrefix}</code></td>
                    <td><Badge text={s.allowedMethods} css="info" /></td>
                    <td className="right tnum">{s.customRateLimitPerMin ? `${s.customRateLimitPerMin} req/phút` : 'Theo Client'}</td>
                    <td><Badge text={s.isAllowed ? 'ALLOWED' : 'DENIED'} /></td>
                    <td className="right nowrap">
                      <button type="button" className="btn xs ghost" onClick={() => setScopeModal({ ...s })}>Sửa</button>{' '}
                      <button type="button" className="btn xs danger" onClick={() => deleteScope(s.id)}>Xóa</button>
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={6} className="muted">Chưa có cấu hình Route Scope.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'subs' && (
            <table>
              <thead>
                <tr><th>Đối tác nhận</th><th>Webhook Target URL</th><th>Sự kiện (Events)</th><th>Secret (Masked)</th><th className="right">Max Retries</th><th>Trạng thái</th><th className="right">Thao tác</th></tr>
              </thead>
              <tbody>
                {slice.map(w => (
                  <tr key={w.id}>
                    <td style={{ fontWeight: 600 }}>{w.partnerName}</td>
                    <td className="mono muted" style={{ fontSize: 12 }}>{w.targetUrl}</td>
                    <td><code>{w.eventTypes}</code></td>
                    <td><code>{w.maskedSecret}</code></td>
                    <td className="right tnum">{w.maxRetries}</td>
                    <td><Badge text={w.isActive ? 'ACTIVE' : 'SUSPENDED'} /></td>
                    <td className="right nowrap">
                      <button type="button" className="btn xs ghost" onClick={() => setSubModal({ ...w, secretKey: '' })}>Sửa</button>{' '}
                      <button type="button" className="btn xs danger" onClick={() => deleteSub(w.id)}>Xóa</button>
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={7} className="muted">Chưa có Webhook Subscription.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'dlq' && (
            <table>
              <thead>
                <tr><th>Thời gian</th><th>Đối tác</th><th>Sự kiện</th><th className="right">Lần thử</th><th className="right">HTTP</th><th>Trạng thái</th><th>Lỗi / Ghi chú</th><th className="right">DLQ Replay</th></tr>
              </thead>
              <tbody>
                {slice.map(d => (
                  <tr key={d.id} className="clickable" onClick={() => setInspectDelivery(d)}>
                    <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(d.createdAt)}</td>
                    <td style={{ fontWeight: 600 }}>{d.partnerName}</td>
                    <td><code>{d.eventType}</code></td>
                    <td className="right tnum">{d.attemptCount}/{d.maxRetries}</td>
                    <td className="right"><Badge text={d.lastHttpStatus || '—'} /></td>
                    <td><Badge text={d.status} /></td>
                    <td className="muted" style={{ maxWidth: 240, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{d.lastError || 'OK'}</td>
                    <td className="right nowrap" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => setInspectDelivery(d)}>Payload</button>{' '}
                      {d.status !== 'DELIVERED' && (
                        <>
                          <button type="button" className="btn xs warning" onClick={() => replayDelivery(d.id, false)}>Replay</button>{' '}
                          <button type="button" className="btn xs success" onClick={() => replayDelivery(d.id, true)}>Force OK</button>
                        </>
                      )}
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={8} className="muted">Không có webhook delivery phù hợp.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'app-access' && (
            <table>
              <thead>
                <tr>
                  <th>Loại</th>
                  <th>Đối tượng (Principal)</th>
                  <th>App Switcher</th>
                  <th>Ứng dụng được phép (AllowedAppsCsv)</th>
                  <th>Trạng thái</th>
                  <th>Ghi chú &amp; Cập nhật</th>
                  <th className="right">Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {slice.map(p => (
                  <tr key={p.id}>
                    <td>
                      <Badge
                        text={p.principalType}
                        css={p.principalType === 'USER' ? 'info' : p.principalType === 'PUBLIC' ? 'danger' : 'warning'}
                      />
                    </td>
                    <td>
                      <div style={{ fontWeight: 600 }}>{p.principalKey}</div>
                      {p.displayName && p.displayName !== p.principalKey && (
                        <div className="muted" style={{ fontSize: 12 }}>{p.displayName}</div>
                      )}
                    </td>
                    <td>
                      <button
                        type="button"
                        className={`btn xs ${p.allowCrossAppSwitcher ? 'success' : 'gray'}`}
                        onClick={() => togglePolicySwitcher(p)}
                        title="Bấm để bật/tắt nhanh quyền hiển thị nút App Switcher"
                      >
                        {p.allowCrossAppSwitcher ? '✓ HIỆN SWITCHER' : '✕ ẨN SWITCHER'}
                      </button>
                    </td>
                    <td style={{ maxWidth: 320 }}>
                      {p.allowedAppsCsv === '*' ? (
                        <Badge text="* Toàn bộ 40 ứng dụng" css="success" />
                      ) : !p.allowedAppsCsv ? (
                        <Badge text="Ẩn toàn bộ (0 app)" css="danger" />
                      ) : (
                        <code style={{ fontSize: 12, wordBreak: 'break-word' }}>{p.allowedAppsCsv}</code>
                      )}
                    </td>
                    <td><Badge text={p.isActive ? 'ACTIVE' : 'INACTIVE'} /></td>
                    <td style={{ maxWidth: 260 }}>
                      <div className="muted" style={{ fontSize: 12 }}>{p.note || '—'}</div>
                      <div className="muted" style={{ fontSize: 11 }}>{p.updatedBy} · {fmtDateTime(p.updatedAtUtc)}</div>
                    </td>
                    <td className="right nowrap">
                      <button type="button" className="btn xs ghost" onClick={() => setAppPolicyModal({ ...p })}>Sửa</button>{' '}
                      <button
                        type="button"
                        className="btn xs danger"
                        onClick={() => deleteAppPolicy(p.id, `${p.principalType}:${p.principalKey}`)}
                      >
                        Xóa
                      </button>
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={7} className="muted">Không có chính sách App Access phù hợp.</td></tr>}
              </tbody>
            </table>
          )}
        </div>
        <div style={{ padding: '0 14px 12px' }}>
          <Pagination page={safePage} total={total} pageSize={pageSize} onPage={setPage} onPageSize={(sz) => { setPageSize(sz); setPage(1) }} />
        </div>
      </div>

      {scopeModal && (
        <Modal title={scopeModal.id ? 'Cập nhật Route Scope' : 'Thêm chính sách Route Scope & Rate-Limit'} onClose={() => setScopeModal(null)}>
          <form onSubmit={saveScope}>
            <div className="row" style={{ marginBottom: 10 }}>
              <Field label="API Client">
                <select value={scopeModal.clientId} onChange={e => setScopeModal({ ...scopeModal, clientId: Number(e.target.value) })}>
                  {clients.length === 0 && <option value="">— Chưa có API Client —</option>}
                  {clients.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
                </select>
              </Field>
              <Field label="Route Prefix">
                <select value={scopeModal.routePrefix} onChange={e => setScopeModal({ ...scopeModal, routePrefix: e.target.value })}>
                  {routes.length === 0 && <option value="">— Chưa có Route Prefix —</option>}
                  {routes.map(r => <option key={r.id} value={r.prefix}>/gw/{r.prefix} — {r.name}</option>)}
                </select>
              </Field>
            </div>
            <div className="row" style={{ marginBottom: 10 }}>
              <Field label="HTTP Methods (* hoặc GET,POST)">
                <input value={scopeModal.allowedMethods} onChange={e => setScopeModal({ ...scopeModal, allowedMethods: e.target.value })} />
              </Field>
              <Field label="Custom Rate Limit (req/phút)">
                <input type="number" min={0} value={scopeModal.customRateLimitPerMin ?? ''} onChange={e => setScopeModal({ ...scopeModal, customRateLimitPerMin: e.target.value === '' ? null : Number(e.target.value) })} />
              </Field>
            </div>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 14 }}>
              <input type="checkbox" checked={!!scopeModal.isAllowed} onChange={e => setScopeModal({ ...scopeModal, isAllowed: e.target.checked })} />
              Cho phép Client gọi tuyến này (bỏ chọn để DENY / 403)
            </label>
            <div className="right"><button type="submit" className="btn">Lưu Policy</button></div>
          </form>
        </Modal>
      )}

      {subModal && (
        <Modal title={subModal.id ? 'Sửa Webhook Subscription' : 'Đăng ký Webhook Đối tác'} onClose={() => setSubModal(null)}>
          <form onSubmit={saveSub}>
            <div className="row" style={{ marginBottom: 10 }}>
              <Field label="Tên đối tác"><input value={subModal.partnerName} onChange={e => setSubModal({ ...subModal, partnerName: e.target.value })} /></Field>
              <Field label="Max Retries" style={{ maxWidth: 130 }}><input type="number" min={1} max={10} value={subModal.maxRetries} onChange={e => setSubModal({ ...subModal, maxRetries: Number(e.target.value) })} /></Field>
            </div>
            <Field label="Target URL" style={{ marginBottom: 10 }}>
              <input value={subModal.targetUrl} onChange={e => setSubModal({ ...subModal, targetUrl: e.target.value })} />
            </Field>
            <div className="row" style={{ marginBottom: 12 }}>
              <Field label="Event Types (* hoặc cách nhau dấu phẩy)"><input value={subModal.eventTypes} onChange={e => setSubModal({ ...subModal, eventTypes: e.target.value })} /></Field>
              <Field label="HMAC Secret Key (bỏ trống để giữ/sinh mới)"><input value={subModal.secretKey || ''} onChange={e => setSubModal({ ...subModal, secretKey: e.target.value })} placeholder="whsec_..." /></Field>
            </div>
            <div className="right"><button type="submit" className="btn">Lưu Webhook</button></div>
          </form>
        </Modal>
      )}

      {appPolicyModal && (
        <Modal
          title={appPolicyModal.id ? `Sửa chính sách App Access #${appPolicyModal.id}` : 'Thêm chính sách Phân quyền Ứng dụng (App Access)'}
          onClose={() => setAppPolicyModal(null)}
        >
          <form onSubmit={saveAppPolicy}>
            <div className="row" style={{ marginBottom: 10 }}>
              <Field label="Loại đối tượng (PrincipalType)" style={{ maxWidth: 180 }}>
                <select
                  value={appPolicyModal.principalType}
                  onChange={e => setAppPolicyModal({
                    ...appPolicyModal,
                    principalType: e.target.value,
                    principalKey: e.target.value === 'PUBLIC' && !appPolicyModal.principalKey ? 'public' : appPolicyModal.principalKey
                  })}
                >
                  <option value="PUBLIC">PUBLIC</option>
                  <option value="ROLE">ROLE</option>
                  <option value="USER">USER</option>
                </select>
              </Field>
              <Field label="Mã định danh (PrincipalKey — public / tên Role / Email)">
                <input
                  required
                  value={appPolicyModal.principalKey}
                  onChange={e => setAppPolicyModal({ ...appPolicyModal, principalKey: e.target.value })}
                  placeholder={appPolicyModal.principalType === 'USER' ? 'custom@vinacore.vn' : appPolicyModal.principalType === 'PUBLIC' ? 'public' : 'DropshipPublic'}
                />
              </Field>
            </div>
            <Field label="Tên hiển thị (DisplayName)" style={{ marginBottom: 10 }}>
              <input
                value={appPolicyModal.displayName}
                onChange={e => setAppPolicyModal({ ...appPolicyModal, displayName: e.target.value })}
                placeholder="VD: Nhân viên vận hành / Tài khoản KOC"
              />
            </Field>
            <Field label="Danh sách slug ứng dụng được phép (AllowedAppsCsv: trống = ẩn hết, * = tất cả, hoặc cách nhau dấu phẩy)" style={{ marginBottom: 8 }}>
              <input
                value={appPolicyModal.allowedAppsCsv}
                onChange={e => setAppPolicyModal({ ...appPolicyModal, allowedAppsCsv: e.target.value })}
                placeholder="VD: minisso,dropshipopsvn,miniwms hoặc *"
              />
            </Field>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6, marginBottom: 12 }}>
              <button type="button" className="btn xs gray" onClick={() => setAppPolicyModal({ ...appPolicyModal, allowedAppsCsv: '', allowCrossAppSwitcher: false })}>
                Mẫu: Ẩn hoàn toàn
              </button>
              <button type="button" className="btn xs gray" onClick={() => setAppPolicyModal({ ...appPolicyModal, allowedAppsCsv: 'dropshipopsvn', allowCrossAppSwitcher: false })}>
                Mẫu: Chỉ DropshipOpsVN
              </button>
              <button type="button" className="btn xs gray" onClick={() => setAppPolicyModal({ ...appPolicyModal, allowedAppsCsv: 'minisso,dropshipopsvn,miniparts,miniservice,miniwms,qinvoice,ministamp,minitrace,minicskh', allowCrossAppSwitcher: true })}>
                Mẫu: 9 app Staff
              </button>
              <button type="button" className="btn xs gray" onClick={() => setAppPolicyModal({ ...appPolicyModal, allowedAppsCsv: '*', allowCrossAppSwitcher: true })}>
                Mẫu: Toàn bộ (*)
              </button>
            </div>
            <Field label="Ghi chú" style={{ marginBottom: 12 }}>
              <input
                value={appPolicyModal.note || ''}
                onChange={e => setAppPolicyModal({ ...appPolicyModal, note: e.target.value })}
                placeholder="Mô tả phạm vi áp dụng chính sách..."
              />
            </Field>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 8 }}>
              <input
                type="checkbox"
                checked={!!appPolicyModal.allowCrossAppSwitcher}
                onChange={e => setAppPolicyModal({ ...appPolicyModal, allowCrossAppSwitcher: e.target.checked })}
              />
              Cho phép hiển thị nút chuyển ứng dụng <strong>⊞ Ứng dụng (App Switcher)</strong> trên Topbar
            </label>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 14 }}>
              <input
                type="checkbox"
                checked={!!appPolicyModal.isActive}
                onChange={e => setAppPolicyModal({ ...appPolicyModal, isActive: e.target.checked })}
              />
              Kích hoạt chính sách (IsActive)
            </label>
            <div className="right">
              <button type="submit" className="btn">Lưu chính sách App Access</button>
            </div>
          </form>
        </Modal>
      )}

      {inspectDelivery && (
        <Modal title={`Chi tiết Webhook Delivery #${inspectDelivery.id}`} size="wide" onClose={() => setInspectDelivery(null)}>
          <div className="dl">
            <div className="dl-item"><span className="k">Đối tác</span><span className="v">{inspectDelivery.partnerName}</span></div>
            <div className="dl-item"><span className="k">Sự kiện &amp; Trạng thái</span><span className="v"><code>{inspectDelivery.eventType}</code> <Badge text={inspectDelivery.status} /></span></div>
            <div className="dl-item"><span className="k">HMAC-SHA256 Signature</span><span className="v mono" style={{ wordBreak: 'break-all' }}>{inspectDelivery.signatureHmac}</span></div>
            <div className="dl-item"><span className="k">Target URL</span><span className="v mono" style={{ wordBreak: 'break-all' }}>{inspectDelivery.targetUrl}</span></div>
          </div>
          <Field label="Payload JSON" style={{ marginBottom: 12 }}>
            <pre className="json">{inspectDelivery.payloadJson}</pre>
          </Field>
          {inspectDelivery.lastError && <Flash msg={{ ok: false, text: inspectDelivery.lastError }} />}
        </Modal>
      )}
    </>
  )
}
