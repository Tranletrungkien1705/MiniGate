import React, { useEffect, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { api, callGw, fmtDateTime } from '../api'
import { Badge, Field, Flash, Modal, Pagination, PickerInput, PopupPickerModal, paginateList } from '../components/UiKit'
export { DashboardPage } from './DashboardPage'

export function RoutesPage() {
  const [rows, setRows] = useState([])
  const [q, setQ] = useState('')
  const [status, setStatus] = useState('')
  const [page, setPage] = useState(1)
  const [edit, setEdit] = useState(null)
  const [detail, setDetail] = useState(null)
  const [msg, setMsg] = useState(null)
  const navigate = useNavigate()

  const load = () => api.routes().then(r => setRows(r.data || [])).catch(e => setMsg({ ok: false, text: e.message }))
  useEffect(() => { load() }, [])

  const toggle = async (id) => {
    try {
      await api.toggleRoute(id)
      setMsg({ ok: true, text: 'Đã đổi trạng thái tuyến.' })
      load()
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  const filtered = rows.filter(r => {
    if (status === '1' && !r.isActive) return false
    if (status === '0' && r.isActive) return false
    if (q.trim()) {
      const kw = q.trim().toLowerCase()
      return `${r.prefix} ${r.name} ${r.upstreamBaseUrl}`.toLowerCase().includes(kw)
    }
    return true
  })
  const { slice, total, safePage } = paginateList(filtered, page, 12)

  return (
    <>
      <div className="toolbar">
        <h1 style={{ margin: 0, flex: 1 }}>Tuyến định tuyến Gateway (Routes)</h1>
        <button type="button" className="btn" onClick={() => setEdit({ id: 0, name: '', prefix: '', upstreamBaseUrl: '', requireAuth: false, timeoutSeconds: 30 })}>+ Thêm tuyến</button>
      </div>
      <Flash msg={msg} onClose={() => setMsg(null)} />
      <div className="card">
        <div className="row">
          <Field label="Tìm theo Prefix / Tên / Upstream">
            <input value={q} onChange={e => { setQ(e.target.value); setPage(1) }} placeholder="sso, pim, wms, https://..." />
          </Field>
          <Field label="Trạng thái" style={{ maxWidth: 200 }}>
            <select value={status} onChange={e => { setStatus(e.target.value); setPage(1) }}>
              <option value="">-- Tất cả --</option>
              <option value="1">Đang bật</option>
              <option value="0">Đang tắt</option>
            </select>
          </Field>
        </div>
      </div>
      <div className="card" style={{ padding: 0 }}>
        <div className="table-wrap">
          <table>
            <thead>
              <tr><th>Prefix</th><th>Tên dịch vụ</th><th>Upstream Base URL</th><th>Timeout</th><th>Xác thực</th><th>Trạng thái</th><th className="right">Thao tác</th></tr>
            </thead>
            <tbody>
              {slice.map(r => (
                <tr key={r.id} className="clickable" onClick={() => setDetail(r)}>
                  <td><code>/gw/{r.prefix}</code></td>
                  <td style={{ fontWeight: 600 }}>{r.name}</td>
                  <td className="muted" style={{ fontSize: 12.5 }}>{r.upstreamBaseUrl}</td>
                  <td>{r.timeoutSeconds}s</td>
                  <td>{r.requireAuth ? <Badge text="Cần X-Api-Key" css="warning" /> : <span className="muted">Công khai</span>}</td>
                  <td><Badge text={r.isActive ? 'Bật' : 'Tắt'} css={r.isActive ? 'success' : 'dark'} /></td>
                  <td className="right nowrap" onClick={e => e.stopPropagation()}>
                    <button type="button" className="btn gray xs" onClick={() => setDetail(r)}>Chi tiết</button>{' '}
                    <button type="button" className="btn ghost xs" onClick={() => setEdit(r)}>Sửa</button>{' '}
                    <button type="button" className="btn gray xs" onClick={() => toggle(r.id)}>{r.isActive ? 'Tắt' : 'Bật'}</button>
                  </td>
                </tr>
              ))}
              {slice.length === 0 && <tr><td colSpan={7} className="muted">Không có tuyến phù hợp.</td></tr>}
            </tbody>
          </table>
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={12} onPage={setPage} /></div>
      </div>

      {detail && (
        <Modal title={`Chi tiết tuyến /gw/${detail.prefix}`} size="wide" onClose={() => setDetail(null)}>
          <div className="dl">
            <div className="dl-item"><span className="k">Tên dịch vụ</span><span className="v">{detail.name}</span></div>
            <div className="dl-item"><span className="k">Prefix cổng</span><span className="v mono">/gw/{detail.prefix}</span></div>
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={detail.isActive ? 'Đang bật' : 'Đang tắt'} css={detail.isActive ? 'success' : 'dark'} /></span></div>
            <div className="dl-item"><span className="k">Xác thực</span><span className="v"><Badge text={detail.requireAuth ? 'Bắt buộc X-Api-Key' : 'Công khai'} css={detail.requireAuth ? 'warning' : 'secondary'} /></span></div>
            <div className="dl-item"><span className="k">Timeout</span><span className="v tnum">{detail.timeoutSeconds} giây</span></div>
            <div className="dl-item"><span className="k">Upstream Base URL</span><span className="v mono" style={{ wordBreak: 'break-all' }}>{detail.upstreamBaseUrl}</span></div>
          </div>
          <div className="modal-foot" style={{ margin: '12px -20px -18px' }}>
            <button type="button" className="btn ghost sm" onClick={() => { const p = detail.prefix; setDetail(null); navigate(`/playground?prefix=${encodeURIComponent(p)}`) }}>Thử gọi qua /gw</button>
            <button type="button" className="btn gray sm" onClick={() => { const r = detail; setDetail(null); setEdit(r) }}>Chỉnh sửa</button>
            <button type="button" className="btn sm" onClick={async () => { await toggle(detail.id); setDetail(null) }}>{detail.isActive ? 'Tắt tuyến' : 'Bật tuyến'}</button>
          </div>
        </Modal>
      )}

      {edit && <RouteModal r={edit} onClose={() => setEdit(null)} onSaved={() => { setEdit(null); setMsg({ ok: true, text: 'Đã lưu tuyến định tuyến.' }); load() }} />}
    </>
  )
}

function RouteModal({ r, onClose, onSaved }) {
  const [f, setF] = useState({ ...r })
  const [err, setErr] = useState('')
  const up = (k, v) => setF(s => ({ ...s, [k]: v }))
  const save = async (e) => {
    e.preventDefault()
    if (!f.prefix.trim() || !f.upstreamBaseUrl.trim()) { setErr('Cần nhập Prefix và Upstream Base URL.'); return }
    try { await api.saveRoute(f); onSaved() } catch (ex) { setErr(ex.message) }
  }
  return (
    <Modal title={f.id ? `Sửa tuyến /gw/${f.prefix}` : 'Thêm tuyến Gateway mới'} onClose={onClose}>
      {err && <Flash msg={{ ok: false, text: err }} />}
      <form onSubmit={save}>
        <div className="row" style={{ marginBottom: 10 }}>
          <Field label="Prefix (sau /gw/)"><input value={f.prefix} onChange={e => up('prefix', e.target.value)} placeholder="vd: pim" /></Field>
          <Field label="Tên hiển thị"><input value={f.name} onChange={e => up('name', e.target.value)} placeholder="Product Center (PIM)" /></Field>
        </div>
        <Field label="Upstream Base URL" style={{ marginBottom: 10 }}>
          <input value={f.upstreamBaseUrl} onChange={e => up('upstreamBaseUrl', e.target.value)} placeholder="https://minipim.onrender.com" />
        </Field>
        <div className="row" style={{ marginBottom: 12 }}>
          <Field label="Timeout (giây)"><input type="number" min={1} max={120} value={f.timeoutSeconds} onChange={e => up('timeoutSeconds', Number(e.target.value))} /></Field>
          <Field label="Bảo mật">
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, marginTop: 8, color: 'var(--ink)' }}>
              <input type="checkbox" style={{ width: 'auto' }} checked={!!f.requireAuth} onChange={e => up('requireAuth', e.target.checked)} />
              Bắt buộc header X-Api-Key
            </label>
          </Field>
        </div>
        <div className="right"><button type="submit" className="btn">Lưu tuyến</button></div>
      </form>
    </Modal>
  )
}

export function ClientsPage() {
  const [rows, setRows] = useState([])
  const [name, setName] = useState('')
  const [rate, setRate] = useState(60)
  const [q, setQ] = useState('')
  const [page, setPage] = useState(1)
  const [editClient, setEditClient] = useState(null)
  const [msg, setMsg] = useState(null)

  const load = () => api.clients().then(r => setRows(r.data || [])).catch(e => setMsg({ ok: false, text: e.message }))
  useEffect(() => { load() }, [])

  const add = async (e) => {
    e.preventDefault()
    if (!name.trim()) { setMsg({ ok: false, text: 'Cần nhập tên ứng dụng Client.' }); return }
    try {
      await api.createClient({ name: name.trim(), rateLimitPerMin: Number(rate) || 60 })
      setName('')
      setMsg({ ok: true, text: 'Đã cấp API Key mới cho Client.' })
      load()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const toggle = async (id) => {
    try {
      await api.toggleClient(id)
      setMsg({ ok: true, text: 'Đã cập nhật trạng thái API Client.' })
      load()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const filtered = rows.filter(c => !q.trim() || `${c.name} ${c.apiKey}`.toLowerCase().includes(q.trim().toLowerCase()))
  const { slice, total, safePage } = paginateList(filtered, page, 12)

  return (
    <>
      <h1>API Client &amp; Hạn mức (Rate Limit)</h1>
      <Flash msg={msg} onClose={() => setMsg(null)} />
      <div className="card">
        <form onSubmit={add} className="row">
          <Field label="Tên ứng dụng Client"><input value={name} onChange={e => setName(e.target.value)} placeholder="VD: Mobile App POS / ERP Sync" /></Field>
          <Field label="Rate limit (request / phút)" style={{ maxWidth: 200 }}><input type="number" min={1} value={rate} onChange={e => setRate(e.target.value)} /></Field>
          <div style={{ flex: 'none' }}><button type="submit" className="btn">+ Cấp API Key</button></div>
        </form>
      </div>
      <div className="card">
        <Field label="Lọc danh sách Client">
          <input value={q} onChange={e => { setQ(e.target.value); setPage(1) }} placeholder="Tìm theo tên hoặc API Key..." />
        </Field>
      </div>
      <div className="card" style={{ padding: 0 }}>
        <div className="table-wrap">
          <table>
            <thead><tr><th>Tên ứng dụng</th><th>API Key</th><th className="right">Rate Limit</th><th>Ngày tạo</th><th>Trạng thái</th><th className="right">Thao tác</th></tr></thead>
            <tbody>
              {slice.map(c => (
                <tr key={c.id} className="clickable" onClick={() => setEditClient({ ...c })}>
                  <td style={{ fontWeight: 600 }}>{c.name}</td>
                  <td><code>{c.apiKey}</code></td>
                  <td className="right tnum">{c.rateLimitPerMin}/phút</td>
                  <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(c.createdAt)}</td>
                  <td><Badge text={c.isActive ? 'Hoạt động' : 'Đã khóa'} css={c.isActive ? 'success' : 'dark'} /></td>
                  <td className="right nowrap" onClick={e => e.stopPropagation()}>
                    <button type="button" className="btn ghost xs" onClick={() => setEditClient({ ...c })}>Chi tiết / Sửa</button>{' '}
                    <button type="button" className="btn gray xs" onClick={() => toggle(c.id)}>{c.isActive ? 'Khóa' : 'Mở khóa'}</button>
                  </td>
                </tr>
              ))}
              {slice.length === 0 && <tr><td colSpan={6} className="muted">Chưa có API Client.</td></tr>}
            </tbody>
          </table>
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={12} onPage={setPage} /></div>
      </div>

      {editClient && (
        <ClientDetailModal
          client={editClient}
          onClose={() => setEditClient(null)}
          onSaved={(text) => { setEditClient(null); setMsg({ ok: true, text }); load() }}
        />
      )}
    </>
  )
}

function ClientDetailModal({ client, onClose, onSaved }) {
  const [name, setName] = useState(client.name)
  const [rate, setRate] = useState(client.rateLimitPerMin)
  const [apiKey, setApiKey] = useState(client.apiKey)
  const [err, setErr] = useState('')
  const [busy, setBusy] = useState(false)
  const [copied, setCopied] = useState(false)

  const save = async (e) => {
    e.preventDefault()
    if (!name.trim()) { setErr('Cần nhập tên ứng dụng Client.'); return }
    setBusy(true); setErr('')
    try {
      await api.updateClient(client.id, { name: name.trim(), rateLimitPerMin: Number(rate) || 60 })
      onSaved(`Đã cập nhật hạn mức & thông tin Client "${name.trim()}".`)
    } catch (ex) { setErr(ex.message) } finally { setBusy(false) }
  }

  const rotateKey = async () => {
    setBusy(true); setErr('')
    try {
      const r = await api.rotateClientKey(client.id)
      setApiKey(r.data.apiKey)
      onSaved(`Đã xoay vòng API Key mới cho "${name.trim()}".`)
    } catch (ex) { setErr(ex.message) } finally { setBusy(false) }
  }

  const copyKey = () => {
    navigator.clipboard?.writeText(apiKey).catch(() => {})
    setCopied(true)
    setTimeout(() => setCopied(false), 1800)
  }

  return (
    <Modal title={`Chi tiết API Client — ${client.name}`} size="wide" onClose={onClose}>
      {err && <Flash msg={{ ok: false, text: err }} />}
      <div className="dl">
        <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={client.isActive ? 'Hoạt động' : 'Đã khóa'} css={client.isActive ? 'success' : 'dark'} /></span></div>
        <div className="dl-item"><span className="k">Ngày tạo</span><span className="v">{fmtDateTime(client.createdAt)}</span></div>
        <div className="dl-item" style={{ gridColumn: 'span 2' }}>
          <span className="k">API Key (Header X-Api-Key)</span>
          <div style={{ display: 'flex', alignItems: 'center', gap: 8, marginTop: 4, flexWrap: 'wrap' }}>
            <code style={{ wordBreak: 'break-all' }}>{apiKey}</code>
            <button type="button" className="btn xs gray" onClick={copyKey}>{copied ? 'Đã sao chép ✓' : 'Sao chép'}</button>
            <button type="button" className="btn xs warning" disabled={busy} onClick={rotateKey}>Xoay vòng Key mới</button>
          </div>
        </div>
      </div>
      <form onSubmit={save}>
        <div className="row" style={{ marginBottom: 12 }}>
          <Field label="Tên ứng dụng Client"><input value={name} onChange={e => setName(e.target.value)} /></Field>
          <Field label="Rate limit (request / phút)" style={{ maxWidth: 220 }}><input type="number" min={1} max={100000} value={rate} onChange={e => setRate(e.target.value)} /></Field>
        </div>
        <div className="modal-foot" style={{ margin: '12px -20px -18px' }}>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="submit" className="btn" disabled={busy}>{busy ? 'Đang lưu...' : 'Lưu thay đổi'}</button>
        </div>
      </form>
    </Modal>
  )
}

export function LogsPage() {
  const [rows, setRows] = useState([])
  const [q, setQ] = useState('')
  const [cls, setCls] = useState('')
  const [page, setPage] = useState(1)
  const [selectedLog, setSelectedLog] = useState(null)
  const [err, setErr] = useState('')

  const load = () => api.logs(250).then(r => setRows(r.data || [])).catch(e => setErr(e.message))
  useEffect(() => { load() }, [])

  const filtered = rows.filter(l => {
    if (cls === '2xx' && (l.statusCode < 200 || l.statusCode >= 300)) return false
    if (cls === '4xx' && (l.statusCode < 400 || l.statusCode >= 500)) return false
    if (cls === '5xx' && l.statusCode < 500) return false
    if (q.trim()) {
      const kw = q.trim().toLowerCase()
      return `${l.routeName} ${l.clientName} ${l.method} ${l.path}`.toLowerCase().includes(kw)
    }
    return true
  })
  const { slice, total, safePage } = paginateList(filtered, page, 15)

  return (
    <>
      <div className="toolbar">
        <h1 style={{ margin: 0, flex: 1 }}>Nhật ký Request qua cổng (/gw)</h1>
        <button type="button" className="btn sm gray" onClick={load}>Làm mới</button>
      </div>
      {err && <Flash msg={{ ok: false, text: err }} />}
      <div className="card">
        <div className="row">
          <Field label="Tìm theo Tuyến / Client / Path"><input value={q} onChange={e => { setQ(e.target.value); setPage(1) }} placeholder="/gw/..., Mobile App Demo..." /></Field>
          <Field label="Nhóm mã HTTP" style={{ maxWidth: 180 }}>
            <select value={cls} onChange={e => { setCls(e.target.value); setPage(1) }}>
              <option value="">-- Tất cả --</option>
              <option value="2xx">2xx Thành công</option>
              <option value="4xx">4xx Lỗi Client</option>
              <option value="5xx">5xx Lỗi Server</option>
            </select>
          </Field>
        </div>
      </div>
      <div className="card" style={{ padding: 0 }}>
        <div className="table-wrap">
          <table>
            <thead><tr><th>Thời gian</th><th>Tuyến</th><th>Client</th><th>Method</th><th>Path</th><th className="right">HTTP</th><th className="right">Độ trễ</th><th className="right">Chi tiết</th></tr></thead>
            <tbody>
              {slice.map(l => (
                <tr key={l.id} className="clickable" onClick={() => setSelectedLog(l)}>
                  <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(l.at)}</td>
                  <td style={{ fontWeight: 600 }}>{l.routeName}</td>
                  <td>{l.clientName}</td>
                  <td><Badge text={l.method} css="info" /></td>
                  <td><code>{l.path}</code></td>
                  <td className="right"><Badge text={l.statusCode} /></td>
                  <td className="right tnum">{l.latencyMs} ms</td>
                  <td className="right" onClick={e => e.stopPropagation()}>
                    <button type="button" className="btn xs gray" onClick={() => setSelectedLog(l)}>Xem</button>
                  </td>
                </tr>
              ))}
              {slice.length === 0 && <tr><td colSpan={8} className="muted">Chưa có nhật ký request.</td></tr>}
            </tbody>
          </table>
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={15} onPage={setPage} /></div>
      </div>

      {selectedLog && (
        <Modal title={`Chi tiết Request #${selectedLog.id}`} size="wide" onClose={() => setSelectedLog(null)}>
          <div className="dl">
            <div className="dl-item"><span className="k">Thời gian ghi nhận</span><span className="v">{fmtDateTime(selectedLog.at)}</span></div>
            <div className="dl-item"><span className="k">Tuyến dịch vụ</span><span className="v">{selectedLog.routeName}</span></div>
            <div className="dl-item"><span className="k">Client gọi</span><span className="v">{selectedLog.clientName || 'Ẩn danh'}</span></div>
            <div className="dl-item"><span className="k">Phương thức &amp; HTTP</span><span className="v"><Badge text={selectedLog.method} css="info" /> <Badge text={selectedLog.statusCode} /></span></div>
            <div className="dl-item"><span className="k">Độ trễ xử lý</span><span className="v tnum">{selectedLog.latencyMs} ms</span></div>
            <div className="dl-item"><span className="k">Đường dẫn cổng</span><span className="v mono">{selectedLog.path}</span></div>
            <div className="dl-item" style={{ gridColumn: '1 / -1' }}>
              <span className="k">Upstream đích (Target URL)</span>
              <span className="v mono" style={{ wordBreak: 'break-all' }}>{selectedLog.upstreamUrl || '(Bị chặn trước khi chuyển tiếp tới upstream)'}</span>
            </div>
          </div>
          <div className="flash ok" style={{ marginBottom: 0 }}>
            <span>
              {selectedLog.statusCode >= 500
                ? 'Yêu cầu gặp lỗi phía dịch vụ đích hoặc timeout.'
                : selectedLog.statusCode === 429
                  ? 'Yêu cầu vượt quá hạn mức Rate Limit của Client.'
                  : selectedLog.statusCode >= 400
                    ? 'Yêu cầu bị từ chối do thiếu khóa X-Api-Key hoặc sai đường dẫn.'
                    : 'Yêu cầu được định tuyến và phản hồi bình thường qua Gateway.'}
            </span>
          </div>
        </Modal>
      )}
    </>
  )
}

export function PlaygroundPage() {
  const [searchParams] = useSearchParams()
  const [f, setF] = useState({ method: 'GET', prefix: searchParams.get('prefix') || 'sso', path: 'healthz', apiKey: '', body: '' })
  const [res, setRes] = useState(null)
  const [err, setErr] = useState('')
  const [loading, setLoading] = useState(false)
  const [picker, setPicker] = useState(null) // 'route' | 'client'

  useEffect(() => {
    const qp = searchParams.get('prefix')
    if (qp) { setF(s => ({ ...s, prefix: qp })); return }
    api.routes().then(r => {
      if (r.data?.[0]) setF(s => ({ ...s, prefix: r.data[0].prefix }))
    }).catch(() => {})
  }, [searchParams])

  const send = async (e) => {
    e.preventDefault()
    setLoading(true); setErr('')
    try {
      const r = await callGw(f.method, f.prefix, f.path, f.apiKey, f.body)
      setRes(r)
    } catch (ex) { setErr(ex.message) } finally { setLoading(false) }
  }

  return (
    <>
      <div className="toolbar">
        <h1 style={{ margin: 0, flex: 1 }}>Thử nghiệm Cổng Gateway (/gw/&#123;prefix&#125;/...)</h1>
        <button type="button" className="btn sm ghost" onClick={() => setF(s => ({ ...s, method: 'GET', path: 'healthz', body: '' }))}>Mẫu: Healthz</button>
        <button type="button" className="btn sm gray" onClick={() => setF(s => ({ ...s, method: 'GET', path: 'api/products', body: '' }))}>Mẫu: Products</button>
      </div>
      <form onSubmit={send} className="card">
        <div className="row" style={{ marginBottom: 10 }}>
          <Field label="HTTP Method" style={{ maxWidth: 140 }}>
            <select value={f.method} onChange={e => setF({ ...f, method: e.target.value })}>
              <option>GET</option><option>POST</option><option>PUT</option><option>DELETE</option>
            </select>
          </Field>
          <Field label="Tuyến (Prefix)">
            <PickerInput value={f.prefix} onChange={v => setF({ ...f, prefix: v })} placeholder="sso, pim..." onPick={() => setPicker('route')} />
          </Field>
          <Field label="Đường dẫn con">
            <input value={f.path} onChange={e => setF({ ...f, path: e.target.value })} placeholder="healthz" />
          </Field>
          <Field label="X-Api-Key (nếu tuyến yêu cầu)">
            <PickerInput value={f.apiKey} onChange={v => setF({ ...f, apiKey: v })} placeholder="gk_demo_mobile" onPick={() => setPicker('client')} />
          </Field>
        </div>
        {['POST', 'PUT'].includes(f.method) && (
          <Field label="JSON Body" style={{ marginBottom: 10 }}>
            <textarea rows={3} value={f.body} onChange={e => setF({ ...f, body: e.target.value })} placeholder='{"key":"value"}' />
          </Field>
        )}
        <button type="submit" className="btn" disabled={loading}>
          {loading ? 'Đang gửi...' : `Gửi ${f.method} /gw/${f.prefix}/${f.path}`}
        </button>
      </form>

      {err && <Flash msg={{ ok: false, text: err }} />}
      {res && (
        <div className="card">
          <div className="toolbar" style={{ marginBottom: 10 }}>
            <Badge text={`HTTP ${res.status}`} css={res.status >= 500 ? 'danger' : res.status >= 400 ? 'warning' : 'success'} />
            <span className="pill">{res.ms} ms</span>
            {res.route && <span className="pill">X-Gateway-Route: {res.route}</span>}
            <code style={{ marginLeft: 'auto' }}>{res.url}</code>
          </div>
          <pre className="json">{res.body || '(Empty response body)'}</pre>
        </div>
      )}

      {picker === 'route' && (
        <PopupPickerModal
          title="Chọn Tuyến Gateway"
          columns={[
            { label: 'Prefix', key: 'prefix', render: r => <code>{r.prefix}</code> },
            { label: 'Tên tuyến', key: 'name' },
            { label: 'Upstream', key: 'upstreamBaseUrl' }
          ]}
          loadItems={async () => (await api.routes()).data || []}
          onSelect={r => { setF(s => ({ ...s, prefix: r.prefix })); setPicker(null) }}
          onClose={() => setPicker(null)}
        />
      )}
      {picker === 'client' && (
        <PopupPickerModal
          title="Chọn API Client Key"
          columns={[
            { label: 'Tên Client', key: 'name' },
            { label: 'API Key', key: 'apiKey', render: r => <code>{r.apiKey}</code> },
            { label: 'Rate Limit', key: 'rateLimitPerMin' }
          ]}
          loadItems={async () => (await api.clients()).data || []}
          onSelect={c => { setF(s => ({ ...s, apiKey: c.apiKey })); setPicker(null) }}
          onClose={() => setPicker(null)}
        />
      )}
    </>
  )
}

export function OrgsPage({ onOrgChanged }) {
  const [data, setData] = useState({ currentApiKey: '', items: [] })
  const [name, setName] = useState('')
  const [msg, setMsg] = useState(null)

  const load = async () => {
    try {
      const r = await api.orgs()
      setData(r.data)
      if (onOrgChanged) onOrgChanged(r.data.currentName)
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }
  useEffect(() => { load() }, [])

  const register = async (e) => {
    e.preventDefault()
    if (!name.trim()) { setMsg({ ok: false, text: 'Cần nhập tên tổ chức.' }); return }
    try {
      const r = await api.registerOrg(name.trim())
      await api.switchOrg(r.data.apiKey)
      setName('')
      setMsg({ ok: true, text: `Đã tạo và chuyển sang tổ chức mới (Key: ${r.data.apiKey}).` })
      load()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const switchTo = async (apiKey) => {
    try {
      const r = await api.switchOrg(apiKey)
      setMsg({ ok: true, text: `Đã chuyển tenant sang "${r.data.name}".` })
      load()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  return (
    <>
      <h1>Quản lý Tổ chức (Multi-Tenant Isolation)</h1>
      <Flash msg={msg} onClose={() => setMsg(null)} />
      <div className="grid" style={{ gridTemplateColumns: 'minmax(280px, 1fr) 2fr' }}>
        <div className="card">
          <h2>Thêm tổ chức mới</h2>
          <form onSubmit={register}>
            <Field label="Tên doanh nghiệp / tổ chức" style={{ marginBottom: 12 }}>
              <input value={name} onChange={e => setName(e.target.value)} placeholder="VD: Công ty TNHH Thành Công" />
            </Field>
            <button type="submit" className="btn" style={{ width: '100%' }}>+ Tạo &amp; Chuyển sang</button>
          </form>
          <p className="muted" style={{ fontSize: 12, marginTop: 12 }}>
            Mỗi tổ chức có dữ liệu Tuyến, API Client, Nhật ký và MobileGate được cô lập theo <code>OrgId</code>.
          </p>
        </div>
        <div className="card" style={{ padding: 0 }}>
          <div className="toolbar" style={{ padding: '14px 16px 0' }}>
            <h2 style={{ margin: 0, flex: 1 }}>Danh sách Tổ chức ({data.items.length})</h2>
            <button type="button" className="btn sm gray" onClick={() => switchTo('')}>Về mặc định</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Tổ chức</th><th>API Key</th><th>Ngày tạo</th><th className="right">Thao tác</th></tr></thead>
              <tbody>
                {data.items.map(o => {
                  const isCur = o.apiKey === data.currentApiKey
                  return (
                    <tr key={o.id}>
                      <td style={{ fontWeight: 600 }}>{o.name} {isCur && <Badge text="Đang xem" css="success" />}</td>
                      <td><code>{o.apiKey}</code></td>
                      <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(o.createdAt)}</td>
                      <td className="right">
                        {!isCur && <button type="button" className="btn sm ghost" onClick={() => switchTo(o.apiKey)}>Chuyển sang</button>}
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        </div>
      </div>
    </>
  )
}
