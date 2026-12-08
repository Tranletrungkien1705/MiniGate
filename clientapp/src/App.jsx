/**
 * App.jsx — Khung ứng dụng điều hành 2 tầng cho VinaCore API Gateway & Hub (MiniGate).
 * Kiến trúc 2 tầng chuẩn Enterprise:
 * - Thanh đỉnh 56px (.mg-topbar) màu Slate Enterprise (#1e293b) với 5 phân hệ cấp 1, Excel/PDF, Ctrl+K và Portal.
 * - Thanh bên trái nền trắng (.mg-sidebar) có thể thu gọn, chỉ hiển thị màn hình con thuộc phân hệ đang chọn.
 * - Thanh ngữ cảnh (.mg-subbar) chứa Breadcrumb động, Tenant và Token xác thực phiên.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { Link, NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { api, downloadExportFile, getBearerToken, setBearerToken } from './api'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
import { DashboardPage } from './pages/DashboardPage'
import { ClientsPage, LogsPage, OrgsPage, PlaygroundPage, RoutesPage } from './pages/GatewayPages'
import { FleetBiPage } from './pages/FleetBiPage'
import { PortalScreensPage } from './pages/PortalScreensPage'
import { GatewayPolicyWebhooksPage } from './pages/GatewayPolicyWebhooksPage'
import { InventoryPage } from './pages/InventoryPage'
import { EqrTracePage, InBrandPage } from './pages/InBrandEqrPages'
import { MobileCatalogPage } from './pages/MobileCatalogPage'
import { ApprovalsPage, DmsPage, QContractPage, QinvoicePage } from './pages/CommercePages'
import { ApiHubPage, IgossPage, MasterDataPage } from './pages/CrmSystemPages'
import './vinacore-ui/styles/vinacore-responsive.css'
import { VinaCopilotDrawer, VinaConsentCheckbox, submitVinaConsent } from './vinacore-ui'

const MODULES = [
  {
    id: 'overview',
    label: 'Tổng quan',
    icon: 'dashboard',
    items: [
      { to: '/', label: 'Tổng quan & Điều hành', tag: 'KPI', icon: 'dashboard', end: true },
      { to: '/bi', label: 'Fleet BI & Telemetry P95', tag: 'BI', icon: 'chart' },
      { to: '/logs', label: 'Nhật ký lưu lượng /gw', tag: 'Logs', icon: 'activity' }
    ]
  },
  {
    id: 'gateway',
    label: 'Cổng kết nối',
    icon: 'gateway',
    items: [
      { to: '/routes', label: 'Tuyến định tuyến', tag: 'Routes', icon: 'gateway' },
      { to: '/clients', label: 'API Client & Key Lifecycle', tag: 'Keys', icon: 'key' },
      { to: '/gateway/policies', label: 'Scope & Webhook DLQ', tag: 'Policy', icon: 'shield' },
      { to: '/playground', label: 'Thử nghiệm /gw', tag: 'Proxy', icon: 'terminal' },
      { to: '/api-hub', label: 'Trung tâm API Nghiệp vụ', tag: 'Hub', icon: 'globe' }
    ]
  },
  {
    id: 'supply',
    label: 'Kho & Tem',
    icon: 'warehouse',
    items: [
      { to: '/inventory', label: 'Kho & Tồn kho', tag: 'Kho', icon: 'warehouse' },
      { to: '/inbrand', label: 'Tem InBrand & Thùng', tag: 'QR', icon: 'qr' },
      { to: '/eqr-qrbrand', label: 'EQR · QRBrand · ETemNN', tag: 'Truy xuất', icon: 'layers' },
      { to: '/mobile-catalog', label: 'Mobile Catalog & Sync', tag: 'PIM', icon: 'layers' }
    ]
  },
  {
    id: 'commerce',
    label: 'Thương mại',
    icon: 'order',
    items: [
      { to: '/dms', label: 'DMS & LQDMS Bán hàng', tag: 'Đơn hàng', icon: 'order' },
      { to: '/qcontract', label: 'QContract Hợp đồngĐT', tag: 'ESign', icon: 'shield' },
      { to: '/qinvoice', label: 'Qinvoice Hóa đơnĐT', tag: 'HĐĐT', icon: 'finance' },
      { to: '/approvals', label: 'Approvals Trình ký', tag: 'Duyệt', icon: 'wrench' }
    ]
  },
  {
    id: 'admin',
    label: 'Quản trị',
    icon: 'settings',
    items: [
      { to: '/igoss', label: 'iGoss CSKH & Công việc', tag: 'CSKH', icon: 'users' },
      { to: '/master-data', label: 'Danh mục & Tài khoản', tag: 'Danh mục', icon: 'settings' },
      { to: '/orgs', label: 'Tổ chức (Tenant)', tag: 'Orgs', icon: 'building' },
      { to: '/screens', label: 'Cổng SPA & Mẫu Email', tag: 'Portal', icon: 'globe' }
    ]
  }
]

function matchItem(item, pathname) {
  return item.end ? pathname === item.to : pathname === item.to || pathname.startsWith(item.to + '/')
}

function ShellLayout({ orgName }) {
  const [navFilter, setNavFilter] = useState('')
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false)
  const [mobileNavOpen, setMobileNavOpen] = useState(false)
  const [cmdOpen, setCmdOpen] = useState(false)
  const [exporting, setExporting] = useState('')
  const [token, setToken] = useState(getBearerToken())
  const [consentOpen, setConsentOpen] = useState(false)
  const [consentEmail, setConsentEmail] = useState('devops@minigate.vn')
  const [consentName, setConsentName] = useState('Quản trị viên Gateway')
  const [consentVal, setConsentVal] = useState({ consentProfileAndLogin: false, consentPreferencesAndAiHistory: true })
  const [consentMsg, setConsentMsg] = useState('')
  const loc = useLocation()
  const navigate = useNavigate()

  useEffect(() => { setMobileNavOpen(false) }, [loc.pathname])

  const flatItems = useMemo(
    () => MODULES.flatMap(m => m.items.map(it => ({ ...it, group: m.label, moduleId: m.id, path: it.to }))),
    []
  )

  const activeModule = useMemo(
    () => MODULES.find(m => m.items.some(it => matchItem(it, loc.pathname))) || MODULES[0],
    [loc.pathname]
  )

  const activeItem = useMemo(
    () => flatItems.find(it => matchItem(it, loc.pathname)) || activeModule.items[0],
    [flatItems, activeModule, loc.pathname]
  )

  const visibleSubItems = useMemo(() => {
    const q = navFilter.trim().toLowerCase()
    if (!q) return activeModule.items
    return activeModule.items.filter(it => `${it.label} ${it.tag} ${it.to}`.toLowerCase().includes(q))
  }, [activeModule, navFilter])

  useEffect(() => {
    const onKeyDown = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCmdOpen(v => !v)
      } else if (e.key === 'Escape') {
        setCmdOpen(false)
      }
    }
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [])

  const onTokenChange = (val) => {
    setToken(val)
    setBearerToken(val)
  }

  const handleExport = async (type) => {
    if (exporting) return
    setExporting(type)
    try {
      if (type === 'xlsx') {
        await downloadExportFile('gateway.xlsx', 'minigate-gateway.xlsx')
      } else {
        await downloadExportFile('gateway.pdf', 'minigate-gateway-report.pdf')
      }
    } catch (err) {
      alert(err?.message || 'Không thể xuất báo cáo')
    } finally {
      setExporting('')
    }
  }

  const handleModuleSelect = (mod) => {
    setNavFilter('')
    const alreadyInMod = mod.items.some(it => matchItem(it, loc.pathname))
    if (!alreadyInMod && mod.items[0]) {
      navigate(mod.items[0].to)
    }
  }

  return (
    <div className="mg-shell">
      <header className="mg-topbar">
        <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexShrink: 0 }}>
          <button type="button" className="mg-mobile-toggle" onClick={() => setMobileNavOpen(o => !o)} aria-label="Mở menu">
            <Icon name="menu" size={18} />
          </button>
          <Link to="/" className="mg-brand">
            <div className="mg-brand-mark">MG</div>
            <div>
              <div className="mg-brand-name">MiniGate</div>
              <div className="mg-brand-sub">API Gateway</div>
            </div>
          </Link>
        </div>

        <nav className="mg-top-tabs" aria-label="Phân hệ chính">
          {MODULES.map(mod => {
            const isActive = mod.id === activeModule.id
            return (
              <button
                key={mod.id}
                type="button"
                className={`mg-top-tab ${isActive ? 'active' : ''}`}
                onClick={() => handleModuleSelect(mod)}
                aria-current={isActive ? 'page' : undefined}
              >
                <Icon name={mod.icon} size={14} />
                <span>{mod.label}</span>
              </button>
            )
          })}
        </nav>

        <div className="mg-top-right">
          <button
            type="button"
            className="mg-top-btn"
            style={{ background: '#0f766e', borderColor: '#14b8a6' }}
            disabled={!!exporting}
            onClick={() => handleExport('xlsx')}
            title="Xuất báo cáo Gateway & Fleet Health ra Excel (.xlsx)"
          >
            <span>{exporting === 'xlsx' ? 'Đang xuất...' : 'Xuất Excel (.xlsx)'}</span>
          </button>
          <button
            type="button"
            className="mg-top-btn"
            style={{ background: '#0369a1', borderColor: '#38bdf8' }}
            disabled={!!exporting}
            onClick={() => handleExport('pdf')}
            title="In / Tải báo cáo Hạ tầng API Gateway (PDF)"
          >
            <span>{exporting === 'pdf' ? 'Đang tạo...' : 'In / Tải PDF'}</span>
          </button>
          <button
            type="button"
            className="mg-top-btn"
            onClick={() => setCmdOpen(true)}
            title="Tìm nhanh chức năng (Ctrl+K)"
          >
            <Icon name="search" size={14} />
            <span>Tìm nhanh</span>
            <span className="mg-kbd">Ctrl+K</span>
          </button>
          <a
            href="https://minisso.onrender.com/portal"
            target="_blank"
            rel="noreferrer"
            className="mg-top-btn"
            title="Mở MiniSSO Portal"
          >
            <span>Portal</span>
            <Icon name="external" size={13} />
          </a>
        </div>
      </header>

      <div className="mg-body">
        {mobileNavOpen && <div className="mobile-nav-backdrop" onClick={() => setMobileNavOpen(false)} />}
        <aside className={`mg-sidebar ${sidebarCollapsed ? 'collapsed' : ''} ${mobileNavOpen ? 'mobile-open' : ''}`} aria-label="Menu phân hệ con">
          <div className="mg-sidebar-head">
            <span className="mg-sidebar-title" title={activeModule.label}>{activeModule.label}</span>
            <button
              type="button"
              className="mg-collapse-btn"
              onClick={() => setSidebarCollapsed(v => !v)}
              title={sidebarCollapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}
              aria-label={sidebarCollapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}
            >
              <Icon name={sidebarCollapsed ? 'chevron-right' : 'chevron-left'} size={15} />
            </button>
          </div>

          <div className="mg-sidebar-search">
            <input
              value={navFilter}
              onChange={e => setNavFilter(e.target.value)}
              placeholder={`Lọc trong ${activeModule.label}...`}
              aria-label="Lọc chức năng con"
            />
          </div>

          <nav className="mg-subnav">
            {visibleSubItems.map(it => (
              <NavLink
                key={it.to}
                to={it.to}
                end={it.end}
                title={it.label}
                onClick={() => setMobileNavOpen(false)}
                className={({ isActive }) => `mg-sublink ${isActive ? 'active' : ''}`}
              >
                <Icon name={it.icon} size={15} />
                <span>{it.label}</span>
                {it.tag && <span className="mg-sub-badge">{it.tag}</span>}
              </NavLink>
            ))}
            {visibleSubItems.length === 0 && (
              <div className="muted" style={{ padding: '12px 10px', fontSize: 12 }}>
                Không tìm thấy mục khớp. Nhấn <code>Ctrl+K</code> để tìm toàn hệ thống.
              </div>
            )}
          </nav>

          <div className="mg-sidebar-foot">
            <span>MiniGate v2.1</span>
            <span className="mono" style={{ fontSize: 10.5, color: 'var(--brand)' }}>VinaCore</span>
          </div>
        </aside>

        <div className="mg-main">
          <div className="mg-subbar">
            <div className="breadcrumb">
              <span>MiniGate</span>
              <span>›</span>
              <span>{activeModule.label}</span>
              <span>›</span>
              <strong>{activeItem?.label || 'Tổng quan'}</strong>
            </div>

            <div className="subbar-right">
              <div className="topbar-pill" title="Tenant đang hoạt động">
                <span className="muted">Tenant:</span>
                <b>{orgName || 'Demo Gate'}</b>
              </div>
              <div className="topbar-pill" style={{ padding: '2px 8px' }}>
                <span className="muted">Token:</span>
                <input
                  value={token}
                  onChange={e => onTokenChange(e.target.value)}
                  style={{ width: 155, border: 'none', padding: '3px 4px', background: 'transparent', fontSize: 12, boxShadow: 'none' }}
                  title="Authorization Bearer token dùng cho hệ thống API"
                  aria-label="Authorization Bearer token"
                />
              </div>
              <button
                type="button"
                className="btn ghost xs"
                onClick={() => { setConsentMsg(''); setConsentOpen(true) }}
              >
                NĐ 13/2023
              </button>
            </div>
          </div>

          <main className="content-body">
            <Outlet />
          </main>
        </div>
      </div>

      {consentOpen && (
        <div className="modal-bg top" onClick={() => setConsentOpen(false)}>
          <div className="modal" role="dialog" aria-modal="true" aria-label="Đồng thuận dữ liệu cá nhân NĐ 13/2023" onClick={e => e.stopPropagation()}>
            <div className="modal-head">
              <h2>Đồng thuận Bảo vệ Dữ liệu Cá nhân (NĐ 13/2023)</h2>
              <button type="button" className="btn gray sm" onClick={() => setConsentOpen(false)}>Đóng</button>
            </div>
            <div className="modal-body" style={{ display: 'grid', gap: 12 }}>
              <div className="form-grid">
                <div>
                  <label>Họ tên quản trị viên *</label>
                  <input value={consentName} onChange={e => setConsentName(e.target.value)} required />
                </div>
                <div>
                  <label>Email công việc *</label>
                  <input type="email" value={consentEmail} onChange={e => setConsentEmail(e.target.value)} required />
                </div>
              </div>
              {consentMsg && <div className="flash ok" role="status"><span>{consentMsg}</span></div>}
              <VinaConsentCheckbox
                consentProfileAndLogin={consentVal.consentProfileAndLogin}
                consentPreferencesAndAiHistory={consentVal.consentPreferencesAndAiHistory}
                onChange={setConsentVal}
              />
            </div>
            <div className="modal-foot">
              <button type="button" className="btn gray sm" onClick={() => setConsentOpen(false)}>Đóng</button>
              <button
                type="button"
                className="btn sm"
                disabled={!consentVal.consentProfileAndLogin || !consentEmail.trim() || !consentName.trim()}
                onClick={async () => {
                  try {
                    await submitVinaConsent('', {
                      userId: consentEmail.trim(),
                      email: consentEmail.trim(),
                      fullName: consentName.trim(),
                      role: 'DevOps',
                      systemCode: 'MiniGate',
                      consentProfileAndLogin: consentVal.consentProfileAndLogin,
                      consentPreferencesAndAiHistory: consentVal.consentPreferencesAndAiHistory
                    })
                    setConsentMsg('Đã lưu xác nhận đồng thuận NĐ 13/2023.')
                  } catch (ex) {
                    setConsentMsg(ex?.message || 'Lỗi lưu đồng thuận.')
                  }
                }}
              >
                Lưu đồng thuận
              </button>
            </div>
          </div>
        </div>
      )}

      <VinaCopilotDrawer
        key={token}
        botName="GatewayCopilot"
        roleLabel="DevOps · Tích hợp API"
        authToken={token.replace(/^Bearer\s+/i, '').trim()}
      />

      <CommandPalette
        open={cmdOpen}
        onClose={() => setCmdOpen(false)}
        items={flatItems}
        onNavigate={(p) => navigate(p)}
      />
    </div>
  )
}

export default function App() {
  const [orgName, setOrgName] = useState('Demo Gate')

  useEffect(() => {
    api.orgs().then(r => { if (r.data?.currentName) setOrgName(r.data.currentName) }).catch(() => {})
  }, [])

  return (
    <Routes>
      <Route path="/" element={<ShellLayout orgName={orgName} />}>
        <Route index element={<DashboardPage />} />
        <Route path="bi" element={<FleetBiPage />} />
        <Route path="screens" element={<PortalScreensPage />} />
        <Route path="routes" element={<RoutesPage />} />
        <Route path="clients" element={<ClientsPage />} />
        <Route path="gateway/policies" element={<GatewayPolicyWebhooksPage />} />
        <Route path="logs" element={<LogsPage />} />
        <Route path="playground" element={<PlaygroundPage />} />
        <Route path="orgs" element={<OrgsPage onOrgChanged={setOrgName} />} />
        <Route path="inventory" element={<InventoryPage />} />
        <Route path="inbrand" element={<InBrandPage />} />
        <Route path="eqr-qrbrand" element={<EqrTracePage />} />
        <Route path="mobile-catalog" element={<MobileCatalogPage />} />
        <Route path="dms" element={<DmsPage />} />
        <Route path="qcontract" element={<QContractPage />} />
        <Route path="qinvoice" element={<QinvoicePage />} />
        <Route path="approvals" element={<ApprovalsPage />} />
        <Route path="igoss" element={<IgossPage />} />
        <Route path="master-data" element={<MasterDataPage />} />
        <Route path="api-hub" element={<ApiHubPage />} />
        <Route path="*" element={<DashboardPage />} />
      </Route>
    </Routes>
  )
}
