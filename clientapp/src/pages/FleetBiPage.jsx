/**
 * FleetBiPage.jsx — Trung tâm BI & Telemetry cho VinaCore API Gateway (/bi).
 * Thay thế giao diện cũ bằng React SPA thuần.
 * - P50 / P95 / P99 Latency Percentiles + Lỗi 5xx + Dead-Letter Webhooks
 * - Biểu đồ lưu lượng theo ngày / tuyến + Phân bổ trạng thái HTTP
 * - Bảng hiệu năng từng tuyến & Bảng hạn mức Đối tác (Partner Quota Utilization) với phân trang 15/25/50 + Xuất Excel/PDF.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api, exportCurrentTable, fmtDateTime, fmtMoney } from '../api'
import { Badge, Field, Flash, Pagination, TableExportButtons, paginateList } from '../components/UiKit'
import { EnterpriseBarChart, EnterpriseDonutChart, Icon } from '../components/EnterprisePrimitives'
import { useVinaPageExport } from '../vinacore-ui'

export function FleetBiPage() {
  const [sp] = useSearchParams()
  const initTab = sp.get('tab') || 'routes'
  const [days, setDays] = useState(7)
  const [bi, setBi] = useState(null)
  const [telemetry, setTelemetry] = useState(null)
  const [tab, setTab] = useState(['routes', 'quotas'].includes(initTab) ? initTab : 'routes') // routes | quotas

  useEffect(() => {
    const t = sp.get('tab')
    if (t && ['routes', 'quotas'].includes(t)) setTab(t)
  }, [sp])
  const [q, setQ] = useState('')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [err, setErr] = useState('')
  const [loading, setLoading] = useState(true)

  const load = async (d) => {
    setLoading(true)
    setErr('')
    try {
      const [rBi, rTel] = await Promise.all([api.biSummary(d), api.telemetry(d)])
      setBi(rBi.data)
      setTelemetry(rTel.data)
    } catch (e) {
      setErr(e.message)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { load(days) }, [days])

  const dayBars = useMemo(() => (bi?.perDay || []).map(x => ({
    label: String(x.day || '').slice(5),
    value: Number(x.count) || 0,
    color: x.errors > 0 ? '#3b82f6' : '#1e293b'
  })), [bi])

  const statusSlices = useMemo(() => {
    const colorMap = { '2xx': '#059669', '3xx': '#0284c7', '4xx': '#d97706', '5xx': '#dc2626' }
    const list = bi?.perStatus || []
    if (!list.length) {
      return [
        { label: '2xx Thành công', value: 0, color: '#059669' },
        { label: '4xx Lỗi Client', value: 0, color: '#d97706' },
        { label: '5xx Lỗi Server', value: 0, color: '#dc2626' }
      ]
    }
    return list.map(x => ({
      label: x.klass === '2xx' ? '2xx Thành công' : x.klass === '4xx' ? '4xx Lỗi Client' : x.klass === '5xx' ? '5xx Lỗi Server' : `${x.klass}`,
      value: Number(x.count) || 0,
      color: colorMap[x.klass] || '#64748b'
    }))
  }, [bi])

  const routeRows = useMemo(() => {
    const kw = q.trim().toLowerCase()
    return (telemetry?.perRoute || []).filter(r => !kw || r.route.toLowerCase().includes(kw))
  }, [telemetry, q])

  const quotaRows = useMemo(() => {
    const kw = q.trim().toLowerCase()
    return (telemetry?.partnerQuotas || bi?.perClient || []).filter(c =>
      !kw || `${c.name} ${c.partnerName} ${c.planCode} ${c.allowedScopes || ''}`.toLowerCase().includes(kw)
    )
  }, [telemetry, bi, q])

  const activeList = tab === 'routes' ? routeRows : quotaRows
  const { slice, total, safePage } = paginateList(activeList, page, pageSize)

  useVinaPageExport({
    title: tab === 'routes'
      ? `Thống kê Telemetry & Latency P95 (${days} ngày)`
      : 'Đo đếm Quota & Đối soát Đối tác',
    onExportExcel: () => tab === 'routes'
      ? exportCurrentTable(
          'xlsx',
          `Thống kê Telemetry P95 theo Tuyến ${days} ngày`,
          ['Tuyến / Dịch vụ', 'Tổng Calls', 'Số lỗi >=400', 'Tỷ lệ lỗi (%)', 'TB (ms)', 'P50 (ms)', 'P95 (ms)', 'P99 (ms)', 'Max (ms)'],
          routeRows.map(r => [r.route, r.requests, r.errors, r.errorRatePct, r.avgLatencyMs, r.p50Ms, r.p95Ms, r.p99Ms, r.maxLatencyMs]),
          'TelemetryP95'
        )
      : exportCurrentTable(
          'xlsx',
          'Đo đếm Quota và Đối soát Đối tác',
          ['Đối tác / Client', 'Gói cước', 'Trạng thái', 'Scopes', 'Rate Limit/phút', 'Daily Quota', 'Đã dùng', 'Gọi gần nhất'],
          quotaRows.map(c => [c.partnerName || c.name, c.planCode, c.status, c.allowedScopes || '*', c.rateLimitPerMin, c.dailyQuota, c.dailyUsed, fmtDateTime(c.lastAt)]),
          'PartnerQuota'
        ),
    onExportPdf: () => tab === 'routes'
      ? exportCurrentTable(
          'pdf',
          `THỐNG KÊ TELEMETRY & LATENCY P95 (${days} NGÀY)`,
          ['Tuyến / Dịch vụ', 'Tổng Calls', 'Lỗi', 'Tỷ lệ lỗi %', 'TB (ms)', 'P50 (ms)', 'P95 (ms)', 'P99 (ms)'],
          routeRows.map(r => [r.route, r.requests, r.errors, `${r.errorRatePct}%`, r.avgLatencyMs, r.p50Ms, r.p95Ms, r.p99Ms])
        )
      : exportCurrentTable(
          'pdf',
          'ĐO ĐẾM QUOTA & ĐỐI SOÁT ĐỐI TÁC',
          ['Đối tác / Client', 'Gói cước', 'Trạng thái', 'Rate/phút', 'Daily Quota', 'Đã dùng'],
          quotaRows.map(c => [c.partnerName || c.name, c.planCode, c.status, c.rateLimitPerMin, c.dailyQuota, c.dailyUsed])
        )
  }, [tab, days, routeRows, quotaRows])

  if (loading && !bi) {
    return (
      <div className="card">
        <div className="skel" style={{ width: '40%', marginBottom: 12 }} />
        <div className="skel" style={{ width: '100%', height: 120 }} />
      </div>
    )
  }

  const t = bi?.totals || {}
  const tel = telemetry || {}

  return (
    <>
      <div className="toolbar">
        <div style={{ flex: 1 }}>
          <h1 style={{ margin: 0 }}>Fleet BI &amp; Latency Telemetry (P50 / P95 / P99)</h1>
          <div className="muted">Giám sát độ trễ theo phân vị SLA, tỷ lệ lỗi toàn hệ sinh thái và mức tiêu thụ Quota đối tác</div>
        </div>
        <TableExportButtons />
        <select value={days} onChange={e => { setDays(Number(e.target.value)); setPage(1) }} style={{ width: 135 }}>
          <option value={1}>1 ngày qua</option>
          <option value={7}>7 ngày qua</option>
          <option value={30}>30 ngày qua</option>
          <option value={90}>90 ngày qua</option>
        </select>
        <button type="button" className="btn sm gray" onClick={() => load(days)}>Làm mới</button>
      </div>

      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

      <div className="kpi-grid">
        <div className="kpi">
          <div className="kpi-top">
            <span className="kpi-label">Lưu lượng ({days} ngày)</span>
            <span className="kpi-icon"><Icon name="activity" size={16} /></span>
          </div>
          <div className="kpi-val">{fmtMoney(t.requests ?? tel.totalRequests ?? 0)}</div>
          <div className="kpi-sub">
            <span>Lỗi HTTP: {t.errors ?? tel.errorCount ?? 0}</span>
            <span className={(t.errorRatePct ?? 0) > 10 ? 'delta-down' : 'delta-up'}>{t.errorRatePct ?? 0}% err</span>
          </div>
        </div>

        <div className="kpi">
          <div className="kpi-top">
            <span className="kpi-label">Độ trễ P50 / Trung bình</span>
            <span className="kpi-icon"><Icon name="chart" size={16} /></span>
          </div>
          <div className="kpi-val">{t.p50LatencyMs ?? tel.p50Ms ?? 0} <span className="muted" style={{ fontSize: 13 }}>ms</span></div>
          <div className="kpi-sub">
            <span>TB: {t.avgLatencyMs ?? tel.avgLatencyMs ?? 0} ms</span>
            <span className="pill">Median SLA</span>
          </div>
        </div>

        <div className="kpi">
          <div className="kpi-top">
            <span className="kpi-label">Độ trễ P95 / P99</span>
            <span className="kpi-icon"><Icon name="gateway" size={16} /></span>
          </div>
          <div className="kpi-val">{t.p95LatencyMs ?? tel.p95Ms ?? 0} / {t.p99LatencyMs ?? tel.p99Ms ?? 0} <span className="muted" style={{ fontSize: 12 }}>ms</span></div>
          <div className="kpi-sub">
            <span>Max: {t.maxLatencyMs ?? tel.maxLatencyMs ?? 0} ms</span>
            <span className={(t.p95LatencyMs ?? 0) > 300 ? 'delta-down' : 'delta-up'}>Tail Latency</span>
          </div>
        </div>

        <Link to="/gateway/policies" className="kpi">
          <div className="kpi-top">
            <span className="kpi-label">Webhook Dead-Letter</span>
            <span className="kpi-icon"><Icon name="shield" size={16} /></span>
          </div>
          <div className="kpi-val">{tel.deadLetterCount ?? t.deadLetterWebhooks ?? 0}</div>
          <div className="kpi-sub">
            <span>Đang Retry: {tel.retryingCount ?? 0}</span>
            <span className={(tel.deadLetterCount ?? 0) > 0 ? 'delta-down' : 'delta-up'}>DLQ Replay</span>
          </div>
        </Link>
      </div>

      <div className="charts-grid">
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <div>
              <h2 className="card-title">Xu hướng lưu lượng qua Gateway ({days} ngày)</h2>
              <div className="muted">Cập nhật lúc {fmtDateTime(bi?.generatedAt)}</div>
            </div>
          </div>
          <EnterpriseBarChart data={dayBars} height={220} color="var(--accent)" valueFmt={v => `${fmtMoney(v)} req`} />
        </div>
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <div>
              <h2 className="card-title">Tỷ trọng HTTP Response</h2>
              <div className="muted">2xx / 3xx / 4xx / 5xx</div>
            </div>
            <Badge text={`${t.requests ?? 0} req`} css="primary" />
          </div>
          <EnterpriseDonutChart slices={statusSlices} size={170} centerLabel="Requests" />
        </div>
      </div>

      <div className="card" style={{ marginTop: 18 }}>
        <div className="toolbar" style={{ marginBottom: 10 }}>
          <div className="tabs" style={{ marginBottom: 0 }}>
            <button type="button" className={`tab-btn ${tab === 'routes' ? 'active' : ''}`} onClick={() => { setTab('routes'); setPage(1) }}>
              Hiệu năng Tuyến P50/P95/P99 ({routeRows.length})
            </button>
            <button type="button" className={`tab-btn ${tab === 'quotas' ? 'active' : ''}`} onClick={() => { setTab('quotas'); setPage(1) }}>
              Hạn mức Đối tác Partner Quota ({quotaRows.length})
            </button>
          </div>
          <div className="sp" />
          <Field style={{ maxWidth: 300 }}>
            <input value={q} onChange={e => { setQ(e.target.value); setPage(1) }} placeholder="Lọc tuyến, đối tác, gói..." />
          </Field>
        </div>

        <div className="table-wrap">
          {tab === 'routes' ? (
            <table>
              <thead>
                <tr>
                  <th>Tuyến / Dịch vụ</th>
                  <th className="right">Tổng Calls</th>
                  <th className="right">Lỗi &gt;=400</th>
                  <th className="right">Tỷ lệ lỗi</th>
                  <th className="right">TB (ms)</th>
                  <th className="right">P50 (ms)</th>
                  <th className="right">P95 (ms)</th>
                  <th className="right">P99 (ms)</th>
                  <th className="right">Max (ms)</th>
                </tr>
              </thead>
              <tbody>
                {slice.map((r, i) => (
                  <tr key={i}>
                    <td style={{ fontWeight: 600 }}>{r.route}</td>
                    <td className="right tnum"><b>{fmtMoney(r.requests)}</b></td>
                    <td className="right tnum">{r.errors}</td>
                    <td className="right"><Badge text={`${r.errorRatePct}%`} css={r.errorRatePct > 10 ? 'danger' : r.errorRatePct > 0 ? 'warning' : 'success'} /></td>
                    <td className="right tnum">{r.avgLatencyMs}</td>
                    <td className="right tnum">{r.p50Ms}</td>
                    <td className="right tnum" style={{ fontWeight: 600 }}>{r.p95Ms}</td>
                    <td className="right tnum">{r.p99Ms}</td>
                    <td className="right tnum muted">{r.maxLatencyMs}</td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={9} className="muted">Chưa có dữ liệu lưu lượng trong khoảng thời gian đã chọn.</td></tr>}
              </tbody>
            </table>
          ) : (
            <table>
              <thead>
                <tr>
                  <th>Đối tác / Client</th>
                  <th>Gói cước</th>
                  <th>Trạng thái</th>
                  <th>Scopes được phép</th>
                  <th className="right">Rate Limit</th>
                  <th style={{ minWidth: 190 }}>Daily Quota &amp; Tiêu thụ</th>
                  <th>Gọi gần nhất</th>
                </tr>
              </thead>
              <tbody>
                {slice.map(c => {
                  const pct = Math.min(100, Number(c.utilizationPct ?? 0))
                  return (
                    <tr key={c.clientId}>
                      <td>
                        <div style={{ fontWeight: 600 }}>{c.partnerName || c.name}</div>
                        <div className="muted" style={{ fontSize: 11.5 }}>{c.name}</div>
                      </td>
                      <td><span className="pill">{c.planCode || 'STANDARD'}</span></td>
                      <td><Badge text={c.status || 'ACTIVE'} /></td>
                      <td><code>{c.allowedScopes || '*'}</code></td>
                      <td className="right tnum">{c.rateLimitPerMin}/phút</td>
                      <td>
                        <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11.5, marginBottom: 4 }}>
                          <span className="tnum"><b>{fmtMoney(c.dailyUsed)}</b> / {fmtMoney(c.dailyQuota)}</span>
                          <span className="tnum muted">{pct}%</span>
                        </div>
                        <div style={{ height: 6, background: '#e2e8f0', borderRadius: 99, overflow: 'hidden' }}>
                          <div style={{ width: `${pct}%`, height: '100%', background: pct > 85 ? '#dc2626' : pct > 60 ? '#d97706' : '#059669' }} />
                        </div>
                      </td>
                      <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(c.lastUsedAt)}</td>
                    </tr>
                  )
                })}
                {slice.length === 0 && <tr><td colSpan={7} className="muted">Chưa có dữ liệu hạn mức đối tác.</td></tr>}
              </tbody>
            </table>
          )}
        </div>
        <Pagination page={safePage} total={total} pageSize={pageSize} onPage={setPage} onPageSize={(sz) => { setPageSize(sz); setPage(1) }} />
      </div>
    </>
  )
}
