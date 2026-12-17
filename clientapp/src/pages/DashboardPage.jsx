/**
 * DashboardPage.jsx — Bảng điều hành tổng quan & Fleet BI cho VinaCore API Gateway (MiniGate).
 */
import React, { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, downloadExportFile, fmtMoney } from '../api'
import { Badge, Flash, TableExportButtons } from '../components/UiKit'
import { EnterpriseBarChart, EnterpriseDonutChart, Icon } from '../components/EnterprisePrimitives'
import { VinaWorkflowMap, useVinaPageExport } from '../vinacore-ui/index.js'

export function DashboardPage() {
  const navigate = useNavigate()
  const [dash, setDash] = useState(null)
  const [ov, setOv] = useState(null)
  const [bi, setBi] = useState(null)
  const [routes, setRoutes] = useState([])
  const [diag, setDiag] = useState(null)
  const [days, setDays] = useState(7)
  const [chartMode, setChartMode] = useState('day')
  const [cache, setCache] = useState('')
  const [err, setErr] = useState('')

  const loadAll = async (d) => {
    try {
      const [rDash, rOv, rBi, rRoutes, rDiag] = await Promise.all([
        api.dashboard(),
        api.overview(),
        api.biSummary(d),
        api.routes(),
        api.homeDiagnostics()
      ])
      setDash(rDash.data)
      setCache(rDash.cache || '')
      setOv(rOv.data)
      setBi(rBi.data)
      setRoutes(rRoutes.data || [])
      setDiag(rDiag.data || null)
      setErr('')
    } catch (e) {
      setErr(e.message)
    }
  }

  useEffect(() => {
    loadAll(days)
    const onRefresh = () => loadAll(days)
    window.addEventListener('vinacore:refresh', onRefresh)
    return () => window.removeEventListener('vinacore:refresh', onRefresh)
  }, [days])

  useVinaPageExport({
    title: 'Tổng quan hoạt động hệ thống',
    onExportExcel: () => downloadExportFile('gateway.xlsx', 'minigate-gateway.xlsx'),
    onExportPdf: () => downloadExportFile('gateway.pdf', 'minigate-gateway-report.pdf')
  }, [])

  const dayBars = useMemo(() => {
    const items = bi?.perDay || []
    return items.map(x => ({
      label: String(x.day || '').slice(5),
      value: Number(x.count) || 0,
      color: x.errors > 0 ? '#3b82f6' : '#1e293b'
    }))
  }, [bi])

  const routeBars = useMemo(() => {
    const items = (bi?.perApp || []).slice(0, 8)
    return items.map(x => ({
      label: String(x.app || '').split('(')[0].trim().slice(0, 12),
      value: Number(x.count) || 0,
      color: x.errors > 0 ? '#d97706' : '#3b82f6'
    }))
  }, [bi])

  const statusSlices = useMemo(() => {
    const list = bi?.perStatus || []
    const colorMap = { '2xx': '#059669', '3xx': '#0284c7', '4xx': '#d97706', '5xx': '#dc2626' }
    if (list.length === 0) {
      return [
        { label: '2xx Thành công', value: 0, color: '#059669' },
        { label: '4xx Lỗi Client', value: 0, color: '#d97706' },
        { label: '5xx Lỗi Server', value: 0, color: '#dc2626' }
      ]
    }
    return list.map(x => ({
      label: x.klass === '2xx' ? '2xx Thành công' : x.klass === '4xx' ? '4xx Lỗi Client' : x.klass === '5xx' ? '5xx Lỗi Server' : `${x.klass} Khác`,
      value: Number(x.count) || 0,
      color: colorMap[x.klass] || '#64748b'
    }))
  }, [bi])

  const routeStatMap = useMemo(() => {
    const map = new Map()
    for (const r of (bi?.perApp || [])) map.set(r.app, r)
    return map
  }, [bi])

  if (err) return <Flash msg={{ ok: false, text: err }} />
  if (!dash || !ov || !bi) {
    return (
      <div className="card">
        <div className="skel" style={{ width: '40%', marginBottom: 12 }} />
        <div className="skel" style={{ width: '100%', height: 90 }} />
      </div>
    )
  }

  const errRate = Number(bi.totals?.errorRatePct ?? 0)
  const dlqCount = ov.deadLetterWebhooks ?? bi.totals?.deadLetterWebhooks ?? 0

  const workflowSteps = [
    {
      id: 'b1',
      stepNo: 1,
      phase: 'input',
      title: 'Đăng ký Đối tác KYC & Gói cước',
      subtitle: 'Khởi tạo Tenant tổ chức, định danh đối tác KYC & cấu hình gói cước SaaS.',
      role: 'Kinh doanh',
      count: bi.totals?.activeClients ?? dash.clients ?? 0,
      countLabel: 'đối tác',
      status: 'ok',
      to: '/orgs',
    },
    {
      id: 'b2',
      stepNo: 2,
      phase: 'input',
      title: 'Cấp phát API Key & Phân quyền Route',
      subtitle: 'Phát hành khóa API SANDBOX/ACTIVE, xoay khóa Grace 24h & gắn Scope tuyến.',
      role: 'Quản trị',
      count: ov.routeScopes ?? dash.clients ?? 0,
      countLabel: 'scopes / key',
      status: 'ok',
      to: '/clients',
    },
    {
      id: 'b3',
      stepNo: 3,
      phase: 'process',
      title: 'Định tuyến Upstream & Rate Limit',
      subtitle: 'Cấu hình proxy /gw/{prefix}, timeout & ngưỡng giới hạn tốc độ theo phút.',
      role: 'Kỹ thuật',
      count: dash.activeRoutes ?? 0,
      countLabel: 'tuyến bật',
      status: 'ok',
      to: '/routes',
    },
    {
      id: 'b4',
      stepNo: 4,
      phase: 'process',
      title: 'Giám sát Telemetry, Latency & Circuit Breaker',
      subtitle: 'Đo độ trễ P50/P95/P99, tỷ lệ lỗi 5xx & sức khỏe toàn cụm dịch vụ.',
      role: 'SRE',
      count: bi.totals?.p95LatencyMs ?? dash.avgLatency ?? 0,
      countLabel: 'ms P95',
      status: (bi.totals?.serverErrors ?? 0) > 0 ? 'warn' : 'ok',
      to: '/bi?tab=routes',
      passLabel: 'Ổn định → Đối soát Quota',
      passRoute: '/bi?tab=quotas',
      failLabel: 'Lỗi 5xx/Ngắt mạch → Logs',
      failRoute: '/logs',
    },
    {
      id: 'b5',
      stepNo: 5,
      phase: 'approve',
      title: 'Cảnh báo Sự cố & Quản lý Webhook',
      subtitle: 'Giám sát giao nhận HMAC-SHA256 & xử lý replay hàng đợi Dead-Letter (DLQ).',
      role: 'SRE',
      count: dlqCount,
      countLabel: 'DLQ',
      pendingCount: dlqCount,
      status: dlqCount > 0 ? 'danger' : 'ok',
      to: '/gateway/policies?tab=dlq',
      passLabel: 'Webhook OK → Đối soát Cước',
      passRoute: '/bi?tab=quotas',
      failLabel: 'Lỗi DLQ → Hàng đợi DLQ',
      failRoute: '/gateway/policies?tab=dlq',
    },
    {
      id: 'b6',
      stepNo: 6,
      phase: 'finance',
      title: 'Đo đếm Quota Overage & Đối soát Cước',
      subtitle: 'Theo dõi sản lượng sử dụng Daily Quota theo gói cước & đối soát hóa đơn.',
      role: 'Kế toán',
      count: bi.perClient?.length ?? dash.clients ?? 0,
      countLabel: 'bảng cước',
      status: 'ok',
      to: '/bi?tab=quotas',
    },
    {
      id: 'b7',
      stepNo: 7,
      phase: 'done',
      title: 'Báo cáo SLA & Doanh thu SaaS',
      subtitle: 'Truy vết nhật ký RequestLog /gw/*, tổng hợp SLA 99.9% & xuất Excel/PDF.',
      role: 'Quản lý',
      count: bi.totals?.requests ?? dash.requests24h ?? 0,
      countLabel: 'requests',
      status: 'ok',
      to: '/logs',
    },
  ]

  return (
    <>
      <VinaWorkflowMap
        title="Bản đồ quy trình làm việc với đối tác"
        subtitle="Từ Đăng ký KYC & Gói cước → Cấp API Key & Scope → Định tuyến /gw → Telemetry P95 → Webhook DLQ → Quota Overage → Báo cáo SLA."
        steps={workflowSteps}
        activeStepId={dlqCount > 0 ? 'b5' : 'b4'}
        onSelectStep={(step) => {
          const target = step?.route || step?.to
          if (target) navigate(target)
        }}
      />

      <div className="card" style={{ marginBottom: 18 }}>
        <div className="toolbar" style={{ marginBottom: 0 }}>
          <div style={{ flex: 1 }}>
            <h1 style={{ margin: 0, fontSize: 21 }}>
              Trung tâm điều hành cổng kết nối
              {cache && <span className="pill" style={{ marginLeft: 8, verticalAlign: 'middle' }}>cache: {cache}</span>}
            </h1>
            <div className="muted" style={{ marginTop: 4 }}>
              Giám sát lưu lượng cổng <code>/gw/*</code>, Scoped Rate-Limit, Webhook DLQ &amp; toàn bộ các phân hệ nghiệp vụ hợp nhất
            </div>
          </div>
          <Link to="/bi" className="btn ghost sm">Báo cáo tốc độ & hiệu năng</Link>
          <Link to="/gateway/policies" className="btn ghost sm">Scope &amp; DLQ ({ov.deadLetterWebhooks ?? 0})</Link>
          <Link to="/screens" className="btn ghost sm">Cổng SPA &amp; Email ĐT</Link>
          <TableExportButtons />
          <select value={days} onChange={e => setDays(Number(e.target.value))} style={{ width: 135 }}>
            <option value={1}>1 ngày qua</option>
            <option value={7}>7 ngày qua</option>
            <option value={30}>30 ngày qua</option>
            <option value={90}>90 ngày qua</option>
          </select>
          <button type="button" className="btn sm gray" onClick={() => loadAll(days)}>Làm mới</button>
        </div>
      </div>

      <div className="kpi-grid">
        <Link to="/routes" className="kpi">
          <div className="kpi-top">
            <span className="kpi-label">Tuyến Gateway Active</span>
            <span className="kpi-icon"><Icon name="gateway" size={16} /></span>
          </div>
          <div className="kpi-val">{dash.activeRoutes} <span className="muted" style={{ fontSize: 13 }}>/ {dash.routes}</span></div>
          <div className="kpi-sub">
            <span>Định tuyến /gw/&#123;prefix&#125;</span>
            <span className="delta-up">100% Fleet</span>
          </div>
        </Link>

        <Link to="/clients" className="kpi">
          <div className="kpi-top">
            <span className="kpi-label">API Clients &amp; Scopes</span>
            <span className="kpi-icon"><Icon name="key" size={16} /></span>
          </div>
          <div className="kpi-val">{dash.clients}</div>
          <div className="kpi-sub">
            <span>Scopes: {ov.routeScopes ?? 0} · Quota bật</span>
            <span className="delta-up">Lifecycle</span>
          </div>
        </Link>

        <Link to="/logs" className="kpi">
          <div className="kpi-top">
            <span className="kpi-label">Lưu lượng ({days} ngày)</span>
            <span className="kpi-icon"><Icon name="activity" size={16} /></span>
          </div>
          <div className="kpi-val">{fmtMoney(bi.totals?.requests ?? dash.requests24h)}</div>
          <div className="kpi-sub">
            <span>24h: {dash.requests24h} req</span>
            <span className={errRate > 15 ? 'delta-down' : 'delta-up'}>Lỗi {errRate}%</span>
          </div>
        </Link>

        <Link to="/bi" className="kpi">
          <div className="kpi-top">
            <span className="kpi-label">Độ trễ TB / P95</span>
            <span className="kpi-icon"><Icon name="chart" size={16} /></span>
          </div>
          <div className="kpi-val">{bi.totals?.avgLatencyMs ?? dash.avgLatency} / {bi.totals?.p95LatencyMs ?? 0} <span className="muted" style={{ fontSize: 12 }}>ms</span></div>
          <div className="kpi-sub">
            <span>5xx: {bi.totals?.serverErrors ?? 0} · DLQ: {ov.deadLetterWebhooks ?? 0}</span>
            <span className={(bi.totals?.serverErrors ?? 0) > 0 ? 'delta-down' : 'delta-up'}>SLA 99.9%</span>
          </div>
        </Link>

        <Link to="/inventory" className="kpi">
          <div className="kpi-top">
            <span className="kpi-label">Kho MobileGate</span>
            <span className="kpi-icon"><Icon name="warehouse" size={16} /></span>
          </div>
          <div className="kpi-val">{ov.invIns} / {ov.invOuts}</div>
          <div className="kpi-sub">
            <span>{ov.warehouses} kho · {ov.products} SP</span>
            <span className="pill">{ov.balances} tồn</span>
          </div>
        </Link>

        <Link to="/inbrand" className="kpi">
          <div className="kpi-top">
            <span className="kpi-label">Tem InBrand &amp; EQR</span>
            <span className="kpi-icon"><Icon name="qr" size={16} /></span>
          </div>
          <div className="kpi-val">{ov.stamps}</div>
          <div className="kpi-sub">
            <span>Thùng: {ov.boxMaps} · Block: {ov.blocks}</span>
            <span className="pill">{ov.genTimes} lô</span>
          </div>
        </Link>

        <Link to="/qcontract" className="kpi">
          <div className="kpi-top">
            <span className="kpi-label">DMS &amp; QContract</span>
            <span className="kpi-icon"><Icon name="order" size={16} /></span>
          </div>
          <div className="kpi-val">{ov.ordersSO + ov.ordersDL + ov.ordersSR} / {ov.contracts}</div>
          <div className="kpi-sub">
            <span>SO:{ov.ordersSO} · DL:{ov.ordersDL} · SR:{ov.ordersSR}</span>
            <span className="delta-up">Ký số ESign</span>
          </div>
        </Link>

        <Link to="/qinvoice" className="kpi">
          <div className="kpi-top">
            <span className="kpi-label">Hóa đơn &amp; CSKH iGoss</span>
            <span className="kpi-icon"><Icon name="finance" size={16} /></span>
          </div>
          <div className="kpi-val">{ov.invoices} / {ov.conversations}</div>
          <div className="kpi-sub">
            <span>HĐ vào: {ov.invoiceInputs} · Việc: {ov.works}</span>
            <span className="pill">{ov.nnts} NNT</span>
          </div>
        </Link>
      </div>

      <div className="charts-grid">
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <div>
              <h2 className="card-title">
                {chartMode === 'day' ? `Lưu lượng API theo ngày (${days} ngày)` : `Top tuyến dịch vụ theo lưu lượng (${days} ngày)`}
              </h2>
              <div className="muted">Dữ liệu thực từ RequestLog trung tâm</div>
            </div>
            <div className="tabs" style={{ marginBottom: 0 }}>
              <button type="button" className={`tab-btn ${chartMode === 'day' ? 'active' : ''}`} onClick={() => setChartMode('day')}>Theo ngày</button>
              <button type="button" className={`tab-btn ${chartMode === 'route' ? 'active' : ''}`} onClick={() => setChartMode('route')}>Theo tuyến</button>
            </div>
          </div>
          {(chartMode === 'day' ? dayBars : routeBars).length === 0 ? (
            <div className="muted" style={{ padding: '24px 0' }}>Chưa có dữ liệu lưu lượng qua /gw.</div>
          ) : (
            <EnterpriseBarChart
              data={chartMode === 'day' ? dayBars : routeBars}
              height={220}
              color="var(--accent)"
              valueFmt={v => `${fmtMoney(v)} req`}
            />
          )}
        </div>

        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <div>
              <h2 className="card-title">Phân bổ mã phản hồi HTTP</h2>
              <div className="muted">Tỷ trọng 2xx / 4xx / 5xx trong {days} ngày</div>
            </div>
            <Badge text={`${bi.totals?.requests ?? 0} req`} css="primary" />
          </div>
          <EnterpriseDonutChart slices={statusSlices} size={170} centerLabel="Tổng Request" />
        </div>
      </div>

      <div className="card" style={{ marginTop: 18 }}>
        <div className="card-header">
          <div>
            <h2 className="card-title">Lưới sức khỏe tuyến Fleet Live (Active Routes)</h2>
            <div className="muted">Hiển thị trạng thái định tuyến tới các dịch vụ trong hệ sinh thái VinaCore</div>
          </div>
          <div className="row" style={{ flex: 'none' }}>
            <Link to="/playground" className="btn sm primary">Thử nghiệm /gw</Link>
            <Link to="/routes" className="btn sm ghost">Quản lý tất cả ({routes.length})</Link>
          </div>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Tuyến dịch vụ</th>
                <th>Prefix</th>
                <th>Upstream Base URL</th>
                <th>Xác thực / Timeout</th>
                <th className="right">Lưu lượng</th>
                <th className="right">Trễ TB</th>
                <th>Trạng thái</th>
              </tr>
            </thead>
            <tbody>
              {routes.filter(r => r.isActive).slice(0, 12).map(r => {
                const stat = routeStatMap.get(r.name)
                return (
                  <tr key={r.id}>
                    <td style={{ fontWeight: 600 }}>{r.name}</td>
                    <td><code>/gw/{r.prefix}</code></td>
                    <td className="muted mono" style={{ fontSize: 12, maxWidth: 320, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }} title={r.upstreamBaseUrl}>
                      {r.upstreamBaseUrl}
                    </td>
                    <td>
                      {r.requireAuth ? <Badge text="X-Api-Key" css="warning" /> : <Badge text="Public" css="secondary" />}{' '}
                      <span className="muted tnum" style={{ marginLeft: 4 }}>{r.timeoutSeconds}s</span>
                    </td>
                    <td className="right tnum"><b>{stat?.count ?? 0}</b> req</td>
                    <td className="right tnum">{stat?.avgLatencyMs ?? 0} ms</td>
                    <td><Badge text={stat && stat.errors > 0 ? 'Degraded' : 'Healthy'} css={stat && stat.errors > 0 ? 'warning' : 'success'} /></td>
                  </tr>
                )
              })}
              {routes.filter(r => r.isActive).length === 0 && (
                <tr><td colSpan={7} className="muted">Chưa có tuyến nào đang bật.</td></tr>
              )}
            </tbody>
          </table>
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Chẩn đoán Cổng kết nối &amp; Toàn cảnh Phân hệ</h2>
            <div className="muted">Kiểm tra thông số xác thực phiên, Tenant hiện hành và độ sẵn sàng dịch vụ</div>
          </div>
          <div className="row" style={{ flex: 'none' }}>
            <Link to="/screens?tab=email" className="btn sm gray">Mẫu Email đối tác</Link>
          </div>
        </div>
        {diag && (
          <div className="dl">
            <div className="dl-item"><span className="k">Kiến trúc giao diện</span><span className="v">{diag.sourceView}</span></div>
            <div className="dl-item"><span className="k">Authorization Header</span><span className="v">{diag.hasAuthorization ? `Có (${diag.authorizationScheme})` : 'Sẵn sàng (Guest/Cookie)'}</span></div>
            <div className="dl-item"><span className="k">OrgId / NetworkId</span><span className="v mono">{diag.orgId} / {diag.networkId}</span></div>
            <div className="dl-item"><span className="k">Trạng thái phủ phân hệ</span><span className="v" style={{ color: 'var(--ok)' }}>{diag.coveragePct}% Sẵn sàng</span></div>
          </div>
        )}
        <div className="grid" style={{ gridTemplateColumns: 'repeat(auto-fit, minmax(210px, 1fr))' }}>
          <Link to="/inventory" className="kpi"><b>Kho &amp; Tồn kho</b><div className="sub">{ov.warehouses} kho · {ov.products} SP · {ov.balances} dòng tồn</div></Link>
          <Link to="/inbrand" className="kpi"><b>Tem InBrand &amp; Thùng</b><div className="sub">{ov.genTimes} lô sinh · {ov.brokenStamps} tem hỏng</div></Link>
          <Link to="/eqr-qrbrand" className="kpi"><b>EQR · QRBrand · ETemNN</b><div className="sub">{ov.sessions} phiên SX · {ov.frmOuts} lệnh xuất · {ov.events} sự kiện</div></Link>
          <Link to="/dms" className="kpi"><b>DMS &amp; LQDMS</b><div className="sub">{ov.promotions} KM · {ov.potentials} deal · {ov.payments} thanh toán</div></Link>
          <Link to="/qcontract" className="kpi"><b>QContract HĐĐT</b><div className="sub">{ov.contracts} hợp đồng · Ký số &amp; Email</div></Link>
          <Link to="/qinvoice" className="kpi"><b>Qinvoice HĐĐT</b><div className="sub">{ov.invoices} HĐ bán · {ov.invoiceInputs} HĐ mua</div></Link>
          <Link to="/approvals" className="kpi"><b>Approvals Trình ký</b><div className="sub">{ov.approvals} hồ sơ · {ov.templates} mẫu ký</div></Link>
          <Link to="/igoss" className="kpi"><b>iGoss CSKH &amp; Việc</b><div className="sub">{ov.conversations} hội thoại · {ov.works} việc · {ov.kbs} KB</div></Link>
          <Link to="/master-data" className="kpi"><b>NNT, Đại lý &amp; Người dùng</b><div className="sub">{ov.nnts} NNT · {ov.dealers} ĐL · {ov.sysUsers} tài khoản</div></Link>
        </div>
      </div>
    </>
  )
}
