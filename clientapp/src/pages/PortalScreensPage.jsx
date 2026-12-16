/**
 * PortalScreensPage.jsx — Trung tâm Điều hướng Màn hình Hợp nhất & Mẫu Email Đối tác (/screens).
 * Giao diện React SPA thuần phục vụ điều hướng và xem trước mẫu email gửi đối tác.
 */
import React, { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api, exportCurrentTable, mgPost } from '../api'
import { Badge, Field, Flash, Pagination, TableExportButtons, paginateList } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'

const SPA_SCREENS = [
  { group: 'Tổng quan & BI', title: 'Trung tâm điều hành Gateway', route: '/', desc: 'KPI, lưu lượng live, lưới sức khỏe 29 tuyến' },
  { group: 'Tổng quan & BI', title: 'Báo cáo tốc độ & hiệu năng', route: '/bi', desc: 'Độ trễ P50/P95/P99 & Partner Quota' },
  { group: 'Tổng quan & BI', title: 'Nhật ký lưu lượng /gw', route: '/logs', desc: 'Tra cứu RequestLog & Correlation ID' },
  { group: 'Cổng kết nối', title: 'Tuyến định tuyến Gateway', route: '/routes', desc: 'CRUD tuyến /gw/{prefix} tới upstream' },
  { group: 'Cổng kết nối', title: 'API Client & Vòng đời Key', route: '/clients', desc: 'SANDBOX/ACTIVE/ROTATING/SUSPENDED/REVOKED & Quota' },
  { group: 'Cổng kết nối', title: 'Route Scopes & Webhook DLQ', route: '/gateway/policies', desc: 'Rate-limit theo tuyến, HMAC webhook & Replay DLQ' },
  { group: 'Cổng kết nối', title: 'Thử kết nối', route: '/playground', desc: 'Kiểm tra gọi trực tiếp /gw & X-RateLimit headers' },
  { group: 'Cổng kết nối', title: 'Trung tâm API Nghiệp vụ', route: '/api-hub', desc: 'Danh mục 18+ REST endpoints hệ sinh thái' },
  { group: 'Kho & Tem', title: 'Kho & Tồn kho MobileGate', route: '/inventory', desc: 'Phiếu nhập/xuất, kiểm kê, điều chuyển & tồn kho' },
  { group: 'Kho & Tem', title: 'Tem InBrand & Ghép Thùng', route: '/inbrand', desc: 'Sinh lô tem QR, đối soát & tem hỏng' },
  { group: 'Kho & Tem', title: 'EQR · QRBrand · ETemNN', route: '/eqr-qrbrand', desc: 'Truy xuất GS1, đổi điểm & đánh giá sản phẩm' },
  { group: 'Kho & Tem', title: 'Mobile Catalog & Sync', route: '/mobile-catalog', desc: 'Model, Spec, Bảng giá, Serial ProductID & Sync Mobile' },
  { group: 'Thương mại', title: 'DMS & LQDMS Bán hàng', route: '/dms', desc: 'Đơn đại lý, khuyến mãi, công nợ & giá bán' },
  { group: 'Thương mại', title: 'QContract Hợp đồngĐT', route: '/qcontract', desc: 'Kiểm duyệt, ký số ESign & Email đối tác' },
  { group: 'Thương mại', title: 'Qinvoice Hóa đơnĐT', route: '/qinvoice', desc: 'Lập hóa đơn, cấp số, phát hành & HĐ đầu vào' },
  { group: 'Thương mại', title: 'Approvals Trình ký', route: '/approvals', desc: 'Quy trình phê duyệt & biểu mẫu động' },
  { group: 'Quản trị', title: 'iGoss CSKH & Công việc', route: '/igoss', desc: 'Hội thoại đa kênh, task & KB nội bộ' },
  { group: 'Quản trị', title: 'Danh mục & Tài khoản', route: '/master-data', desc: 'NNT, đại lý, người dùng & danh mục hành chính' },
  { group: 'Quản trị', title: 'Tổ chức Multi-Tenant', route: '/orgs', desc: 'Cô lập dữ liệu theo OrgId & API Key' }
]

export function PortalScreensPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const [tab, setTab] = useState(searchParams.get('tab') === 'email' ? 'email' : 'screens')
  const [diag, setDiag] = useState(null)
  const [q, setQ] = useState('')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [contractCode, setContractCode] = useState(searchParams.get('contractCode') || 'HD20260001')
  const [emailPreview, setEmailPreview] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    api.homeDiagnostics().then(r => setDiag(r.data)).catch(() => {})
  }, [])

  const loadEmail = async (code) => {
    setBusy(true)
    try {
      const r = await api.partnerEmailPreview(code || contractCode)
      setEmailPreview(r.data)
    } catch (e) {
      setMsg({ ok: false, text: e.message })
    } finally {
      setBusy(false)
    }
  }

  useEffect(() => {
    if (tab === 'email') loadEmail(contractCode)
  }, [tab])

  const switchTab = (next) => {
    setTab(next)
    setSearchParams(next === 'email' ? { tab: 'email', contractCode } : {})
  }

  const filtered = SPA_SCREENS.filter(s =>
    !q.trim() || `${s.group} ${s.title} ${s.route} ${s.desc}`.toLowerCase().includes(q.trim().toLowerCase())
  )
  const { slice, total, safePage } = paginateList(filtered, page, pageSize)

  useVinaPageExport({
    title: tab === 'email' ? 'Mẫu Email Gửi Đối tác Hợp đồng' : 'Danh mục Màn hình SPA Hợp nhất',
    onExportExcel: () => tab === 'email'
      ? exportCurrentTable(
          'xlsx',
          'Mẫu Email Gửi Đối tác Hợp đồng',
          ['Trường thông tin', 'Nội dung'],
          [
            ['Mã hợp đồng', emailPreview?.contractCode || contractCode],
            ['Đối tác nhận', emailPreview?.customerName || '—'],
            ['Email đối tác', emailPreview?.partnerEmail || '—'],
            ['Tiêu đề Email', emailPreview?.subject || '—']
          ],
          'MauEmailDoiTac'
        )
      : exportCurrentTable(
          'xlsx',
          'Danh mục Màn hình SPA MiniGate',
          ['Phân hệ', 'Chức năng', 'Đường dẫn SPA', 'Mô tả nghiệp vụ'],
          filtered.map(s => [s.group, s.title, s.route, s.desc]),
          'ManHinhSPA'
        ),
    onExportPdf: () => tab === 'email'
      ? exportCurrentTable(
          'pdf',
          'MẪU EMAIL GỬI ĐỐI TÁC HỢP ĐỒNG',
          ['Trường thông tin', 'Nội dung'],
          [
            ['Mã hợp đồng', emailPreview?.contractCode || contractCode],
            ['Đối tác nhận', emailPreview?.customerName || '—'],
            ['Email đối tác', emailPreview?.partnerEmail || '—'],
            ['Tiêu đề Email', emailPreview?.subject || '—']
          ]
        )
      : exportCurrentTable(
          'pdf',
          'DANH MỤC MÀN HÌNH SPA HỢP NHẤT MINIGATE',
          ['Phân hệ', 'Chức năng', 'Đường dẫn SPA', 'Mô tả nghiệp vụ'],
          filtered.map(s => [s.group, s.title, s.route, s.desc])
        )
  }, [tab, filtered, emailPreview, contractCode])

  return (
    <>
      <div className="toolbar">
        <div style={{ flex: 1 }}>
          <h1 style={{ margin: 0 }}>Cổng Điều hướng SPA &amp; Mẫu Email Đối tác</h1>
          <div className="muted">100% React SPA — toàn bộ phân hệ định tuyến và mẫu thông báo đối tác chuẩn VinaCore</div>
        </div>
        <TableExportButtons />
      </div>

      {msg && <Flash msg={msg} onClose={() => setMsg(null)} />}

      {diag && (
        <div className="dl" style={{ marginBottom: 16 }}>
          <div className="dl-item"><span className="k">Kiến trúc giao diện</span><span className="v">{diag.sourceView}</span></div>
          <div className="dl-item"><span className="k">OrgId / NetworkId</span><span className="v mono">{diag.orgId} / {diag.networkId}</span></div>
          <div className="dl-item"><span className="k">Tuyến đang bật</span><span className="v tnum">{diag.activeRoutes} / {diag.totalRoutes}</span></div>
          <div className="dl-item"><span className="k">Mức độ hoàn thiện</span><span className="v" style={{ color: 'var(--ok)' }}>{diag.coveragePct}% React SPA</span></div>
        </div>
      )}

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'screens' ? 'active' : ''}`} onClick={() => switchTab('screens')}>
          Danh mục Màn hình SPA ({SPA_SCREENS.length})
        </button>
        <button type="button" className={`tab-btn ${tab === 'email' ? 'active' : ''}`} onClick={() => switchTab('email')}>
          Xem trước Mẫu Email GuiDoiTac
        </button>
      </div>

      {tab === 'screens' ? (
        <div className="card">
          <div className="toolbar">
            <Field label="Tìm nhanh phân hệ hoặc đường dẫn" style={{ flex: 1 }}>
              <input value={q} onChange={e => { setQ(e.target.value); setPage(1) }} placeholder="/bi, /clients, /qcontract, /inventory..." />
            </Field>
          </div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr><th>Phân hệ</th><th>Chức năng</th><th>Đường dẫn SPA</th><th>Mô tả nghiệp vụ</th><th className="right">Điều hướng</th></tr>
              </thead>
              <tbody>
                {slice.map(s => (
                  <tr key={s.route}>
                    <td><Badge text={s.group} css="primary" /></td>
                    <td style={{ fontWeight: 600 }}>{s.title}</td>
                    <td><code>{s.route}</code></td>
                    <td className="muted">{s.desc}</td>
                    <td className="right">
                      <Link to={s.route} className="btn xs ghost">Mở trang →</Link>
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={5} className="muted">Không tìm thấy màn hình phù hợp.</td></tr>}
              </tbody>
            </table>
          </div>
          <Pagination page={safePage} total={total} pageSize={pageSize} onPage={setPage} onPageSize={(sz) => { setPageSize(sz); setPage(1) }} />
        </div>
      ) : (
        <div className="card">
          <div className="toolbar">
            <Field label="Mã hợp đồng" style={{ maxWidth: 260 }}>
              <input value={contractCode} onChange={e => setContractCode(e.target.value)} placeholder="HD20260001" />
            </Field>
            <button type="button" className="btn sm" disabled={busy} onClick={() => loadEmail(contractCode)}>
              {busy ? 'Đang tải...' : 'Tải bản xem trước'}
            </button>
            <button type="button" className="btn sm primary" disabled={!emailPreview} onClick={async () => {
              try {
                await mgPost('/QContract/WA_Contract_SendMail', { contractCode: emailPreview.contractCode })
                setMsg({ ok: true, text: `Đã gửi email hướng dẫn đối tác cho hợp đồng ${emailPreview.contractCode}.` })
              } catch (ex) { setMsg({ ok: false, text: ex.message }) }
            }}>
              Gửi Email đối tác ngay
            </button>
          </div>

          {emailPreview && (
            <>
              <div className="dl">
                <div className="dl-item"><span className="k">Đối tác nhận</span><span className="v">{emailPreview.customerName}</span></div>
                <div className="dl-item"><span className="k">Email đối tác</span><span className="v">{emailPreview.partnerEmail || '—'}</span></div>
                <div className="dl-item"><span className="k">Tiêu đề Email</span><span className="v">{emailPreview.subject}</span></div>
              </div>
              <iframe
                title={`Xem trước email đối tác ${emailPreview.contractNo || emailPreview.contractCode || ''}`}
                srcDoc={emailPreview.htmlBody || ''}
                sandbox=""
                style={{ width: '100%', minHeight: 340, border: '1px solid var(--border, #e2e8f0)', borderRadius: 10, background: '#fff', display: 'block' }}
              />
            </>
          )}
        </div>
      )}
    </>
  )
}
