import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, callGw, fmtDateTime, fmtMoney } from '../api'
import { Badge, Field, Flash, Modal, Pagination, PickerInput, PopupPickerModal, paginateList } from '../components/UiKit'

export function DashboardPage() {
  const [dash, setDash] = useState(null)
  const [ov, setOv] = useState(null)
  const [bi, setBi] = useState(null)
  const [days, setDays] = useState(7)
  const [cache, setCache] = useState('')
  const [err, setErr] = useState('')

  const loadAll = async (d) => {
    try {
      const [rDash, rOv, rBi] = await Promise.all([api.dashboard(), api.overview(), api.biSummary(d)])
      setDash(rDash.data)
      setCache(rDash.cache || '')
      setOv(rOv.data)
      setBi(rBi.data)
    } catch (e) {
      setErr(e.message)
    }
  }

  useEffect(() => { loadAll(days) }, [days])

  if (err) return <Flash msg={{ ok: false, text: err }} />
  if (!dash || !ov || !bi) return <p className="muted">Đang tải số liệu live từ MiniGate…</p>

  const maxRoute = Math.max(1, ...(dash.topRoutes || []).map(x => x.count))
  const maxDay = Math.max(1, ...(bi.perDay || []).map(x => x.count))

  return (
    <>
      <div className="toolbar">
        <h1 style={{ margin: 0, flex: 1 }}>
          Tổng quan MiniGate &amp; Fleet BI {cache && <span className="pill">cache: {cache}</span>}
        </h1>
        <select value={days} onChange={e => setDays(Number(e.target.value))} style={{ width: 140 }}>
          <option value={1}>1 ngày qua</option>
          <option value={7}>7 ngày qua</option>
          <option value={30}>30 ngày qua</option>
          <option value={90}>90 ngày qua</option>
        </select>
        <button type="button" className="btn sm gray" onClick={() => loadAll(days)}>Làm mới</button>
      </div>

      <div className="grid kpis" style={{ marginBottom: 16 }}>
        <div className="kpi">
          <div className="v">{dash.routes} <span className="muted" style={{ fontSize: 13 }}>({dash.activeRoutes} bật)</span></div>
          <div className="l">Tuyến Gateway</div>
          <div className="sub"><Link to="/routes">Quản lý tuyến →</Link></div>
        </div>
        <div className="kpi">
          <div className="v">{dash.clients}</div>
          <div className="l">API Client</div>
          <div className="sub"><Link to="/clients">Cấp khóa &amp; hạn mức →</Link></div>
        </div>
        <div className="kpi">
          <div className="v">{fmtMoney(bi.totals?.requests ?? dash.requests24h)}</div>
          <div className="l">Requests ({days} ngày)</div>
          <div className="sub">24h: {dash.requests24h} · Lỗi: {bi.totals?.errorRatePct ?? 0}%</div>
        </div>
        <div className="kpi">
          <div className="v">{bi.totals?.avgLatencyMs ?? dash.avgLatency} ms</div>
          <div className="l">Độ trễ trung bình</div>
          <div className="sub">5xx: {bi.totals?.serverErrors ?? 0}</div>
        </div>
        <div className="kpi">
          <div className="v">{ov.invIns} / {ov.invOuts}</div>
          <div className="l">Phiếu Nhập / Xuất kho</div>
          <div className="sub">Kiểm: {ov.invAudits} · ĐC: {ov.moveOrds}</div>
        </div>
        <div className="kpi">
          <div className="v">{ov.stamps}</div>
          <div className="l">Tem InBrand / QR</div>
          <div className="sub">Thùng: {ov.boxMaps} · Block: {ov.blocks}</div>
        </div>
        <div className="kpi">
          <div className="v">{ov.ordersSO + ov.ordersDL + ov.ordersSR}</div>
          <div className="l">Đơn hàng DMS</div>
          <div className="sub">SO:{ov.ordersSO} · DL:{ov.ordersDL} · SR:{ov.ordersSR}</div>
        </div>
        <div className="kpi">
          <div className="v">{ov.contracts} / {ov.invoices}</div>
          <div className="l">Hợp đồng / Hóa đơn</div>
          <div className="sub">Trình ký: {ov.approvals} · NNT: {ov.nnts}</div>
        </div>
      </div>

      <div className="grid" style={{ gridTemplateColumns: 'repeat(auto-fit, minmax(320px, 1fr))' }}>
        <div className="card">
          <h2>Lưu lượng cổng theo ngày ({days} ngày)</h2>
          <div className="spark">
            {(bi.perDay || []).length === 0 ? <span className="muted">Chưa có lưu lượng qua /gw.</span> :
              bi.perDay.map((d, i) => (
                <div key={i} title={`${d.day}: ${d.count} req (${d.errors} lỗi)`} style={{ height: `${Math.max(5, Math.round((d.count / maxDay) * 100))}%` }} />
              ))}
          </div>
        </div>
        <div className="card">
          <h2>Top tuyến 24h</h2>
          <div className="funnel">
            {(dash.topRoutes || []).length === 0 && <p className="muted">Chưa có request qua cổng.</p>}
            {(dash.topRoutes || []).map((x, i) => (
              <div className="bar" key={i}>
                <div className="lbl" title={x.route}>{x.route}</div>
                <div className="track"><div className="fill" style={{ width: `${(x.count / maxRoute) * 100}%` }} /></div>
                <div className="n">{x.count}</div>
              </div>
            ))}
          </div>
        </div>
        <div className="card">
          <h2>Phân bố mã HTTP ({days} ngày)</h2>
          <table>
            <thead><tr><th>Nhóm mã</th><th className="right">Số lượng</th></tr></thead>
            <tbody>
              {(bi.perStatus || []).map((x, i) => (
                <tr key={i}><td><Badge text={x.klass} css={x.klass.startsWith('5') ? 'danger' : x.klass.startsWith('4') ? 'warning' : 'success'} /></td><td className="right">{fmtMoney(x.count)}</td></tr>
              ))}
              {(bi.perStatus || []).length === 0 && <tr><td colSpan={2} className="muted">Chưa có dữ liệu.</td></tr>}
            </tbody>
          </table>
        </div>
      </div>

      <div className="card">
        <h2>Toàn cảnh Phân hệ MobileGate đang vận hành</h2>
        <div className="grid" style={{ gridTemplateColumns: 'repeat(auto-fit, minmax(210px, 1fr))' }}>
          <Link to="/inventory" className="kpi"><b>Kho &amp; Tồn kho</b><div className="sub">{ov.warehouses} kho · {ov.products} SP · {ov.balances} dòng tồn</div></Link>
          <Link to="/inbrand" className="kpi"><b>Tem InBrand &amp; Thùng</b><div className="sub">{ov.genTimes} lô sinh · {ov.brokenStamps} tem hỏng</div></Link>
          <Link to="/eqr-qrbrand" className="kpi"><b>EQR · QRBrand · ETemNN</b><div className="sub">{ov.sessions} phiên SX · {ov.frmOuts} lệnh xuất · {ov.events} sự kiện</div></Link>
          <Link to="/dms" className="kpi"><b>DMS &amp; LQDMS</b><div className="sub">{ov.promotions} KM · {ov.potentials} deal · {ov.payments} thanh toán</div></Link>
          <Link to="/qcontract" className="kpi"><b>QContract HĐĐT</b><div className="sub">{ov.contracts} hợp đồng đang theo dõi</div></Link>
          <Link to="/qinvoice" className="kpi"><b>Qinvoice HĐĐT</b><div className="sub">{ov.invoices} HĐ bán · {ov.invoiceInputs} HĐ mua</div></Link>
          <Link to="/approvals" className="kpi"><b>Approvals Trình ký</b><div className="sub">{ov.approvals} hồ sơ · {ov.templates} mẫu ký</div></Link>
          <Link to="/igoss" className="kpi"><b>iGoss CSKH &amp; Việc</b><div className="sub">{ov.conversations} hội thoại · {ov.works} việc · {ov.kbs} KB</div></Link>
          <Link to="/master-data" className="kpi"><b>NNT, Đại lý &amp; Người dùng</b><div className="sub">{ov.nnts} NNT · {ov.dealers} ĐL · {ov.sysUsers} tài khoản</div></Link>
        </div>
      </div>
    </>
  )
}

export function RoutesPage() {
  const [rows, setRows] = useState([])
  const [q, setQ] = useState('')
  const [status, setStatus] = useState('')
  const [page, setPage] = useState(1)
  const [edit, setEdit] = useState(null)
  const [msg, setMsg] = useState(null)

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
                <tr key={r.id}>
                  <td><code>/gw/{r.prefix}</code></td>
                  <td style={{ fontWeight: 600 }}>{r.name}</td>
                  <td className="muted" style={{ fontSize: 12.5 }}>{r.upstreamBaseUrl}</td>
                  <td>{r.timeoutSeconds}s</td>
                  <td>{r.requireAuth ? <Badge text="Cần X-Api-Key" css="warning" /> : <span className="muted">Công khai</span>}</td>
                  <td><Badge text={r.isActive ? 'Bật' : 'Tắt'} css={r.isActive ? 'success' : 'dark'} /></td>
                  <td className="right nowrap">
                    <button type="button" className="btn ghost sm" onClick={() => setEdit(r)}>Sửa</button>{' '}
                    <button type="button" className="btn gray sm" onClick={() => toggle(r.id)}>{r.isActive ? 'Tắt' : 'Bật'}</button>
                  </td>
                </tr>
              ))}
              {slice.length === 0 && <tr><td colSpan={7} className="muted">Không có tuyến phù hợp.</td></tr>}
            </tbody>
          </table>
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={12} onPage={setPage} /></div>
      </div>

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
                <tr key={c.id}>
                  <td style={{ fontWeight: 600 }}>{c.name}</td>
                  <td><code>{c.apiKey}</code></td>
                  <td className="right">{c.rateLimitPerMin}/phút</td>
                  <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(c.createdAt)}</td>
                  <td><Badge text={c.isActive ? 'Hoạt động' : 'Đã khóa'} css={c.isActive ? 'success' : 'dark'} /></td>
                  <td className="right nowrap">
                    <button type="button" className="btn gray sm" onClick={() => toggle(c.id)}>{c.isActive ? 'Khóa' : 'Mở khóa'}</button>
                  </td>
                </tr>
              ))}
              {slice.length === 0 && <tr><td colSpan={6} className="muted">Chưa có API Client.</td></tr>}
            </tbody>
          </table>
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={12} onPage={setPage} /></div>
      </div>
    </>
  )
}

export function LogsPage() {
  const [rows, setRows] = useState([])
  const [q, setQ] = useState('')
  const [cls, setCls] = useState('')
  const [page, setPage] = useState(1)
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
            <thead><tr><th>Thời gian</th><th>Tuyến</th><th>Client</th><th>Method</th><th>Path</th><th className="right">HTTP</th><th className="right">Độ trễ</th></tr></thead>
            <tbody>
              {slice.map(l => (
                <tr key={l.id}>
                  <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(l.at)}</td>
                  <td style={{ fontWeight: 600 }}>{l.routeName}</td>
                  <td>{l.clientName}</td>
                  <td><Badge text={l.method} css="info" /></td>
                  <td><code>{l.path}</code></td>
                  <td className="right"><Badge text={l.statusCode} /></td>
                  <td className="right">{l.latencyMs} ms</td>
                </tr>
              ))}
              {slice.length === 0 && <tr><td colSpan={7} className="muted">Chưa có nhật ký request.</td></tr>}
            </tbody>
          </table>
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={15} onPage={setPage} /></div>
      </div>
    </>
  )
}

export function PlaygroundPage() {
  const [f, setF] = useState({ method: 'GET', prefix: 'sso', path: 'healthz', apiKey: '', body: '' })
  const [res, setRes] = useState(null)
  const [err, setErr] = useState('')
  const [loading, setLoading] = useState(false)
  const [picker, setPicker] = useState(null) // 'route' | 'client'

  useEffect(() => {
    api.routes().then(r => {
      if (r.data?.[0]) setF(s => ({ ...s, prefix: r.data[0].prefix }))
    }).catch(() => {})
  }, [])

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
      <h1>Thử nghiệm Cổng Gateway (/gw/&#123;prefix&#125;/...)</h1>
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
