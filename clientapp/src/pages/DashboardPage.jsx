/**
 * DashboardPage.jsx: trạm cổng trong mưa đêm chạy ngang đầu trang, dưới là nhịp gọi theo ngày và bảng dịch vụ.
 */
import React, { useEffect, useMemo, useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, downloadExportFile, fmtMoney } from '../api'
import { VinaWorkflowMap, useVinaPageExport } from '../vinacore-ui/index.js'
import { VinaScene } from '../scene/VinaScene.jsx'
import { Part, useSources } from './useSources.jsx'
import '@fontsource-variable/montserrat/wght.css'
import './dashboard.css'

const body = (p) => p.then((r) => r.data)
const VI = { Identity: 'Đăng nhập', 'Product Center': 'Sản phẩm', Warehouse: 'Kho hàng', 'E-Invoice': 'Hóa đơn', 'Anti-counterfeit Stamp': 'Tem chống giả', Traceability: 'Nguồn gốc', 'Car Service': 'Xưởng dịch vụ', Showroom: 'Bán xe', Insurance: 'Bảo hiểm', Contract: 'Hợp đồng', HR: 'Nhân sự', Reconcile: 'Đối soát', Promo: 'Khuyến mãi', Origin: 'Truy xuất lô', 'T-VAN': 'Truyền thuế', Sign: 'Ký số', Geo: 'Địa giới', Notify: 'Thông báo', Loyalty: 'Hội viên', CSKH: 'Chăm sóc khách', Payment: 'Thanh toán', Vehicle: 'Sổ xe', Booking: 'Đặt lịch', Sales: 'Bán hàng' }
const short = (s) => { const k = String(s || '').split('(')[0].trim(); return VI[k] || k }
const DAYS = [[7, '7 ngày'], [30, '30 ngày'], [90, '90 ngày']]
const STATUS = { '2xx': ['Thành công', 'ok'], '3xx': ['Chuyển hướng', 'ok'], '4xx': ['Bên gọi sai', 'warn'], '5xx': ['Dịch vụ lỗi', 'bad'] }
const MODULES = [
  ['/inventory', 'Kho', (o) => `${o.warehouses} kho, ${o.products} sản phẩm`],
  ['/inbrand', 'Tem in', (o) => `${o.genTimes} đợt sinh, ${o.brokenStamps} tem hỏng`],
  ['/eqr-qrbrand', 'QR sản xuất', (o) => `${o.sessions} phiên, ${o.events} sự kiện`],
  ['/dms', 'Bán hàng đại lý', (o) => `${o.ordersSO + o.ordersDL + o.ordersSR} đơn, ${o.payments} thanh toán`],
  ['/qcontract', 'Hợp đồng điện tử', (o) => `${o.contracts} hợp đồng`],
  ['/qinvoice', 'Hóa đơn', (o) => `${o.invoices} bán ra, ${o.invoiceInputs} mua vào`],
  ['/approvals', 'Trình ký', (o) => `${o.approvals} hồ sơ, ${o.templates} mẫu`],
  ['/igoss', 'Chăm sóc khách', (o) => `${o.conversations} hội thoại, ${o.works} việc`],
  ['/master-data', 'Danh mục', (o) => `${o.nnts} người nộp thuế, ${o.dealers} đại lý`],
]

export function DashboardPage() {
  const navigate = useNavigate()
  const [days, setDays] = useState(7)
  const span = useRef(7)
  const { data, part } = useSources(useMemo(() => ({
    dash: () => body(api.dashboard()),
    ov: () => body(api.overview()),
    bi: () => body(api.biSummary(span.current)),
    routes: () => body(api.routes()),
  }), []))
  const { dash, ov, bi } = data
  const routes = data.routes || []

  const first = useRef(true)
  useEffect(() => { if (first.current) { first.current = false; return } span.current = days; part('bi').retry() }, [days]) // eslint-disable-line react-hooks/exhaustive-deps
  useEffect(() => {
    const onRefresh = () => ['dash', 'ov', 'bi', 'routes'].forEach((k) => part(k).retry())
    window.addEventListener('vinacore:refresh', onRefresh)
    return () => window.removeEventListener('vinacore:refresh', onRefresh)
  }, []) // eslint-disable-line react-hooks/exhaustive-deps

  useVinaPageExport({
    title: 'Tổng quan cổng kết nối',
    onExportExcel: () => downloadExportFile('gateway.xlsx', 'minigate-gateway.xlsx'),
    onExportPdf: () => downloadExportFile('gateway.pdf', 'minigate-gateway-report.pdf')
  }, [])

  const apps = bi?.perApp || []
  const lanes = useMemo(() => bi && apps.slice(0, 6).map((x) => ({ name: short(x.app), count: Number(x.count) || 0, errors: Number(x.errors) || 0 })), [bi]) // eslint-disable-line react-hooks/exhaustive-deps
  const perDay = bi?.perDay || []
  const peak = Math.max(1, ...perDay.map((x) => Number(x.count) || 0))
  const dlqCount = ov?.deadLetterWebhooks ?? bi?.totals?.deadLetterWebhooks ?? 0
  const failing = apps.filter((x) => x.errors > 0)
  const byName = new Map(routes.map((r) => [r.name, r]))

  const workflowSteps = [
    {
      id: 'b1',
      stepNo: 1,
      phase: 'input',
      title: 'Đối tác và gói cước',
      subtitle: 'Hồ sơ đối tác, gói cước đang dùng.',
      role: 'Kinh doanh',
      count: bi?.totals?.activeClients ?? dash?.clients ?? 0,
      countLabel: 'đối tác',
      status: 'ok',
      to: '/orgs',
    },
    {
      id: 'b2',
      stepNo: 2,
      phase: 'input',
      title: 'Cấp khóa kết nối',
      subtitle: 'Khóa thử, khóa thật, dịch vụ được gọi.',
      role: 'Quản trị',
      count: ov?.routeScopes ?? dash?.clients ?? 0,
      countLabel: 'quyền gọi',
      status: 'ok',
      to: '/clients',
    },
    {
      id: 'b3',
      stepNo: 3,
      phase: 'process',
      title: 'Dịch vụ và giới hạn tốc độ',
      subtitle: 'Đường dẫn, thời gian chờ, số lượt mỗi phút.',
      role: 'Kỹ thuật',
      count: dash?.activeRoutes ?? 0,
      countLabel: 'dịch vụ bật',
      status: 'ok',
      to: '/routes',
    },
    {
      id: 'b4',
      stepNo: 4,
      phase: 'process',
      title: 'Theo dõi độ trễ và lỗi',
      subtitle: 'Độ trễ, tỷ lệ lỗi của từng dịch vụ.',
      role: 'SRE',
      count: bi?.totals?.p95LatencyMs ?? dash?.avgLatency ?? 0,
      countLabel: 'ms P95',
      status: (bi?.totals?.serverErrors ?? 0) > 0 ? 'warn' : 'ok',
      to: '/bi?tab=routes',
      passLabel: 'Ổn định, sang đối soát',
      passRoute: '/bi?tab=quotas',
      failLabel: 'Có lỗi, mở nhật ký',
      failRoute: '/logs',
    },
    {
      id: 'b5',
      stepNo: 5,
      phase: 'approve',
      title: 'Tin báo cho đối tác',
      subtitle: 'Tin gửi hỏng, gửi lại.',
      role: 'SRE',
      count: dlqCount,
      countLabel: 'tin hỏng',
      pendingCount: dlqCount,
      status: dlqCount > 0 ? 'danger' : 'ok',
      to: '/gateway/policies?tab=dlq',
      passLabel: 'Gửi xong, sang đối soát',
      passRoute: '/bi?tab=quotas',
      failLabel: 'Gửi hỏng, mở hàng chờ',
      failRoute: '/gateway/policies?tab=dlq',
    },
    {
      id: 'b6',
      stepNo: 6,
      phase: 'finance',
      title: 'Đối soát cước',
      subtitle: 'Lượt đã dùng so với gói cước.',
      role: 'Kế toán',
      count: bi?.perClient?.length ?? dash?.clients ?? 0,
      countLabel: 'bảng cước',
      status: 'ok',
      to: '/bi?tab=quotas',
    },
    {
      id: 'b7',
      stepNo: 7,
      phase: 'done',
      title: 'Báo cáo',
      subtitle: 'Nhật ký lượt gọi, xuất Excel và PDF.',
      role: 'Quản lý',
      count: bi?.totals?.requests ?? dash?.requests24h ?? 0,
      countLabel: 'lượt gọi',
      status: 'ok',
      to: '/logs',
    },
  ]

  return (
    <div className="gt" data-dash="dai-ngang">
      <div className="gt-night">
        <VinaScene className="gt-scene" load={() => import('../scene/barrier.js')} data={lanes} label="Trạm cổng, mỗi làn một dịch vụ" onPick={() => navigate('/logs')}
          items={(lanes || []).map((x) => ({ label: x.name, note: `${fmtMoney(x.count)} lượt gọi${x.errors ? `, ${x.errors} lỗi` : ''}` }))} />
        <div className="gt-band">
          <Part of={part('dash')} height={110}>
            <h1><b>{fmtMoney(dash?.requests24h)}</b><span>lượt gọi trong 24 giờ</span></h1>
            <dl>
              <div><dt>Độ trễ trung bình</dt><dd>{fmtMoney(dash?.avgLatency)} ms</dd></div>
              <div><dt>Khóa đang cấp</dt><dd>{fmtMoney(dash?.clients)}</dd></div>
            </dl>
          </Part>
          <Part of={part('ov')} height={60}>
            <button type="button" className={dlqCount ? 'hot' : ''} onClick={() => navigate('/gateway/policies?tab=dlq')}>{dlqCount ? <><b>{fmtMoney(dlqCount)}</b> tin báo gửi hỏng, cần gửi lại</> : 'Tin báo đã gửi đủ'}</button>
          </Part>
        </div>
      </div>

      <section className="gt-days">
        <header>
          <h2>Nhịp gọi</h2>
          <div role="group" aria-label="Khoảng thời gian">{DAYS.map(([n, label]) => <button type="button" key={n} aria-pressed={days === n} onClick={() => setDays(n)}>{label}</button>)}</div>
        </header>
        <Part of={part('bi')} height={220}>
          {perDay.length === 0 ? <p>Chưa có lượt gọi trong khoảng này.</p> : (
            <div className="gt-chart">{perDay.map((x) => <div key={x.day} title={`${x.day}: ${x.count} lượt, ${x.errors} lỗi`}><b>{fmtMoney(x.count)}</b><i style={{ height: `${(x.count / peak) * 150}px` }}>{x.errors > 0 && <u style={{ height: `${(x.errors / x.count) * 100}%` }} />}</i><span>{String(x.day || '').slice(8, 10)}/{String(x.day || '').slice(5, 7)}</span></div>)}</div>
          )}
          <ul className="gt-codes">{(bi?.perStatus || []).map((x) => <li key={x.klass} className={STATUS[x.klass]?.[1]}><b>{fmtMoney(x.count)}</b> {(STATUS[x.klass]?.[0] || x.klass).toLowerCase()}</li>)}<li className="bad"><b>{fmtMoney(bi?.totals?.p95LatencyMs)} ms</b> cho 5% lượt chậm nhất</li></ul>
        </Part>
      </section>

      <section className="gt-table">
        <header><h2>Dịch vụ qua cổng</h2><Link to="/routes">Quản lý dịch vụ</Link></header>
        <Part of={part('bi')} height={360}>
          {apps.length === 0 ? <p>Chưa có dịch vụ nào được gọi.</p> : (
            <div className="gt-wrap"><table data-no-row-detail="true">
              <thead><tr><th>Dịch vụ</th><th>Đường dẫn</th><th className="num">Lượt gọi</th><th className="num">Lỗi</th><th className="num">Trễ trung bình</th></tr></thead>
              <tbody>{[...failing, ...apps.filter((x) => !(x.errors > 0))].slice(0, 12).map((x) => {
                const r = byName.get(x.app)
                return <tr key={x.app}><td><strong>{x.app}</strong></td><td>{r ? `/gw/${r.prefix}` : 'Chưa khai'}</td><td className="num">{fmtMoney(x.count)}</td><td className={`num ${x.errors > 0 ? 'bad' : ''}`}>{x.errors > 0 ? fmtMoney(x.errors) : 'Không'}</td><td className="num">{fmtMoney(x.avgLatencyMs)} ms</td></tr>
              })}</tbody>
            </table></div>
          )}
        </Part>
      </section>

      <section className="gt-mods">
        <h2>Các phân hệ</h2>
        <Part of={part('ov')} height={140}>
          <ul>{ov && MODULES.map(([to, name, text]) => <li key={to}><Link to={to}>{name}<span>{text(ov)}</span></Link></li>)}</ul>
        </Part>
      </section>

      <VinaWorkflowMap title="Đưa một đối tác vào cổng" subtitle="" steps={dash && ov && bi ? workflowSteps : workflowSteps.map((s) => ({ ...s, count: '…' }))} activeStepId={dlqCount > 0 ? 'b5' : 'b4'} onSelectStep={(step) => (step?.route || step?.to) && navigate(step.route || step.to)} />
    </div>
  )
}
