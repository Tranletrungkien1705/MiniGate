/**
 * App.jsx — Khung ứng dụng điều hành chuẩn VinaCore UI/UX Pro Max cho MiniGate.
 * Kiến trúc 1-Sidebar + Topbar Hub thống nhất với MiniSSO:
 * - Thanh đỉnh 56px nền trắng (.mg-topbar) với VinaAppSwitcherButton, Ctrl+K, VinaNotifBell, VinaLanguageSwitcher.
 * - Thanh bên trái duy nhất nền trắng (.mg-sidebar) thu gọn mặc định theo nhóm, có thể đóng/mở linh hoạt.
 * - Thanh ngữ cảnh (.mg-subbar) chứa Breadcrumb động, Doanh nghiệp và Token xác thực phiên.
 */
import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Link, NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { api, getBearerToken, setBearerToken } from './api'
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
import {
  GateClientDetailPage,
  GateInventoryDetailPage,
  GateQinvoiceDetailPage,
  GateRouteDetailPage,
} from './pages/GateDetailPages'
import './vinacore-ui/styles/vinacore-responsive.css'
import {
  VinaAppSwitcherButton,
  VinaCopilotDrawer,
  VinaConsentCheckbox,
  VinaLanguageSwitcher,
  VinaNotifBell,
  VinaPageExportProvider,
  VinaRowDetailHost,
  submitVinaConsent,
  useVinaPageExportContext
} from './vinacore-ui'

const MODULES = [
  {
    id: 'overview',
    label: 'Tổng quan',
    icon: 'dashboard',
    defaultTo: '/',
  },
  {
    id: 'tier1',
    tierNo: 1,
    phase: 'input',
    label: 'Đối tác & Khóa truy cập',
    tierTitle: 'Đối tác & Cấp khóa truy cập',
    icon: 'key',
    defaultTo: '/orgs',
    items: [
      { to: '/', label: 'Tổng quan & Điều hành', tag: 'KPI', icon: 'dashboard', end: true },
      { to: '/orgs', label: 'Đối tác & Doanh nghiệp', tag: 'Orgs', icon: 'building' },
      { to: '/clients', label: 'Ứng dụng kết nối & Khóa truy cập', tag: 'Keys', icon: 'key' },
      { to: '/gateway/policies?tab=scopes', label: 'Phân quyền truy cập', tag: 'Scope', icon: 'shield' },
      { to: '/screens', label: 'Cổng SPA & Mẫu Email', tag: 'Portal', icon: 'globe' },
    ],
  },
  {
    id: 'tier2',
    tierNo: 2,
    phase: 'process',
    label: 'Kết nối & Kho hàng',
    tierTitle: 'Kết nối hệ thống & Kho hàng',
    icon: 'gateway',
    defaultTo: '/routes',
    items: [
      { to: '/routes', label: 'Đường kết nối dữ liệu', tag: 'Routes', icon: 'gateway' },
      { to: '/playground', label: 'Thử kết nối', tag: 'Proxy', icon: 'terminal' },
      { to: '/api-hub', label: 'Trung tâm API Nghiệp vụ', tag: 'Hub', icon: 'globe' },
      { to: '/mobile-catalog', label: 'Danh mục sản phẩm di động', tag: 'PIM', icon: 'layers' },
      { to: '/inventory', label: 'Kho & Tồn kho', tag: 'Kho', icon: 'warehouse' },
      { to: '/inbrand', label: 'Tem InBrand & Thùng', tag: 'QR', icon: 'qr' },
      { to: '/eqr-qrbrand', label: 'EQR · QRBrand · ETemNN', tag: 'Truy xuất', icon: 'layers' },
    ],
  },
  {
    id: 'tier3',
    tierNo: 3,
    phase: 'approve',
    label: 'Giám sát & Phê duyệt',
    tierTitle: 'Giám sát, Cảnh báo & Phê duyệt',
    icon: 'shield',
    defaultTo: '/bi?tab=routes',
    items: [
      { to: '/bi?tab=routes', label: 'Tốc độ phản hồi hệ thống', tag: 'P95', icon: 'chart' },
      { to: '/gateway/policies?tab=subs', label: 'Đăng ký nhận thông báo tự động', tag: 'Hook', icon: 'shield' },
      { to: '/gateway/policies?tab=dlq', label: 'Thông báo gửi lỗi', tag: 'DLQ', icon: 'activity' },
      { to: '/approvals', label: 'Phê duyệt & Trình ký', tag: 'Duyệt', icon: 'wrench' },
      { to: '/dms', label: 'DMS & LQDMS Bán hàng', tag: 'Đơn hàng', icon: 'order' },
      { to: '/qcontract', label: 'QContract Hợp đồngĐT', tag: 'ESign', icon: 'shield' },
    ],
  },
  {
    id: 'tier4',
    tierNo: 4,
    phase: 'done',
    label: 'Hạn mức & Báo cáo',
    tierTitle: 'Hạn mức, Cước phí & Báo cáo',
    icon: 'chart',
    defaultTo: '/bi?tab=quotas',
    items: [
      { to: '/bi?tab=quotas', label: 'Theo dõi hạn mức & Đối soát', tag: 'Quota', icon: 'finance' },
      { to: '/qinvoice', label: 'Qinvoice Hóa đơnĐT', tag: 'HĐĐT', icon: 'finance' },
      { to: '/logs', label: 'Nhật ký truy cập', tag: 'Logs', icon: 'activity' },
      { to: '/igoss', label: 'iGoss CSKH & Công việc', tag: 'CSKH', icon: 'users' },
      { to: '/master-data', label: 'Danh mục & Tài khoản', tag: 'Master', icon: 'settings' },
    ],
  },
]

const PROCESS_TIERS = MODULES.filter(m => m.tierNo)

function matchItem(item, loc) {
  const [p, qs] = item.to.split('?')
  if (qs) {
    if (loc.pathname !== p) return false
    const targetSp = new URLSearchParams(qs)
    const curSp = new URLSearchParams(loc.search)
    for (const [k, v] of targetSp.entries()) {
      if (curSp.get(k) !== v) return false
    }
    return true
  }
  if (item.end) return loc.pathname === p
  return loc.pathname === p || loc.pathname.startsWith(p + '/')
}

// Màn hình không dạng bảng/báo cáo: tuyệt đối không hiển thị nút xuất.
const NON_EXPORT_PATHS = ['/', '/playground', '/screens', '/bi', '/gateway/policies', '/api-hub', '/mobile-catalog', '/master-data']

function ShellLayout({ orgName }) {
  const [navFilter, setNavFilter] = useState('')
  const [openGroups, setOpenGroups] = useState({})
  const [ssoError] = useState(() => {
    try { return new URLSearchParams(window.location.search).get('sso_error') || '' } catch { return '' }
  })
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
  const [session, setSession] = useState({
    authenticated: false,
    checked: false,
    name: null,
    email: null,
    tenant: null,
    roles: [],
    ssoLoginUrl: '/api/auth/sso/login',
    ssoRegisterUrl: 'https://minisso-pw2f.onrender.com/register',
    ssoPortalUrl: 'https://minisso-pw2f.onrender.com/portal'
  })
  const consentDownOnBackdrop = useRef(false)
  const { exportConfig } = useVinaPageExportContext()
  const loc = useLocation()
  const navigate = useNavigate()

  useEffect(() => { setMobileNavOpen(false) }, [loc.pathname])

  useEffect(() => {
    try {
      const sp = new URLSearchParams(window.location.search)
      if (sp.has('sso_error')) {
        sp.delete('sso_error')
        const qs = sp.toString()
        window.history.replaceState(null, '', window.location.pathname + (qs ? `?${qs}` : '') + window.location.hash)
      }
    } catch { /* ignore */ }
  }, [])

  const fetchSession = useCallback(async () => {
    try {
      const r = await fetch('/api/auth/session', { credentials: 'same-origin' })
      if (r.ok) {
        const data = await r.json()
        setSession(prev => ({ ...prev, ...data, checked: true }))
        return
      }
    } catch { /* ignore */ }
    setSession(prev => ({ ...prev, checked: true }))
  }, [])

  useEffect(() => { fetchSession() }, [fetchSession])

  const startSsoLogin = useCallback(() => {
    const returnTo = `${window.location.pathname}${window.location.search}${window.location.hash}`
    const base = session?.ssoLoginUrl || '/api/auth/sso/login'
    window.location.assign(`${base}?returnTo=${encodeURIComponent(returnTo)}`)
  }, [session?.ssoLoginUrl])

  const handleLogout = async () => {
    let ssoLogoutUrl = null
    try {
      const res = await fetch('/api/auth/logout', { method: 'POST', credentials: 'same-origin' })
      const data = await res.json().catch(() => ({}))
      ssoLogoutUrl = data?.ssoLogoutUrl || null
    } catch { /* ignore */ }
    setSession(prev => ({ ...prev, authenticated: false, name: null, email: null, tenant: null, roles: [] }))
    if (ssoLogoutUrl) window.location.assign(ssoLogoutUrl)
  }

  const flatItems = useMemo(
    () => PROCESS_TIERS.flatMap(m => m.items.map(it => ({ ...it, group: m.tierTitle, moduleId: m.id, path: it.to }))),
    []
  )

  const activeModule = useMemo(() => {
    if (loc.pathname === '/') return MODULES[0]
    const matchedTier = PROCESS_TIERS.find(m => m.items.some(it => it.to !== '/' && matchItem(it, loc)))
    if (matchedTier) return matchedTier
    if (loc.pathname.startsWith('/bi')) return PROCESS_TIERS[2]
    if (loc.pathname.startsWith('/gateway/policies')) return PROCESS_TIERS[0]
    return MODULES[0]
  }, [loc])

  const activeItem = useMemo(
    () => flatItems.find(it => matchItem(it, loc)) || flatItems[0],
    [flatItems, loc]
  )

  const q = navFilter.trim().toLowerCase()

  const ssoRetrying = Boolean(
    ssoError &&
      (() => {
        try {
          return sessionStorage.getItem('vc_sso_retried') !== '1'
        } catch {
          return false
        }
      })()
  )

  useEffect(() => {
    if (session.authenticated) {
      try { sessionStorage.removeItem('vc_sso_retried') } catch {}
      return
    }
    if (!session.checked) return
    if (!ssoError) {
      startSsoLogin()
      return
    }
    try {
      if (sessionStorage.getItem('vc_sso_retried') !== '1') {
        const t = setTimeout(() => {
          try { sessionStorage.setItem('vc_sso_retried', '1') } catch {}
          startSsoLogin()
        }, 1200)
        return () => clearTimeout(t)
      }
    } catch {}
  }, [session.checked, session.authenticated, ssoError, startSsoLogin])

  const filterItems = (items) => {
    if (!q) return items
    return items.filter(it => `${it.label} ${it.tag} ${it.to}`.toLowerCase().includes(q))
  }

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
      const handler = type === 'xlsx' ? exportConfig?.onExportExcel : exportConfig?.onExportPdf
      if (typeof handler === 'function') await handler()
    } catch (err) {
      alert(err?.message || 'Không thể xuất báo cáo')
    } finally {
      setExporting('')
    }
  }

  const exportAllowed = !NON_EXPORT_PATHS.includes(loc.pathname)
  const canExcel = exportAllowed && typeof exportConfig?.onExportExcel === 'function'
  const canPdf = exportAllowed && typeof exportConfig?.onExportPdf === 'function'

  if (!session.checked || (!session.authenticated && (!ssoError || ssoRetrying))) {
    return (
      <div style={{ minHeight: '100dvh', display: 'grid', placeItems: 'center', background: '#0f172a', color: '#e2e8f0', padding: 24, textAlign: 'center' }}>
        <div>Đang đồng bộ phiên đăng nhập tập trung MiniSSO...</div>
      </div>
    )
  }

  if (!session.authenticated) {
    return (
      <div style={{ minHeight: '100dvh', display: 'grid', placeItems: 'center', background: '#0f172a', padding: 24 }}>
        <div className="card" style={{ maxWidth: 420, width: '100%', textAlign: 'center', display: 'grid', gap: 12 }}>
          <h2 style={{ margin: 0 }}>MiniGate · Cổng kết nối</h2>
          <div className="muted">Không thể xác thực phiên đăng nhập ({ssoError}). Vui lòng thử lại.</div>
          <button type="button" className="btn" onClick={startSsoLogin}>Đăng nhập qua MiniSSO</button>
        </div>
      </div>
    )
  }

  return (
    <div className="mg-shell">
      <VinaRowDetailHost />
      <header className="mg-topbar">
        <div className="mg-top-left">
          <button type="button" className="mg-mobile-toggle" onClick={() => setMobileNavOpen(o => !o)} aria-label="Mở menu" aria-expanded={mobileNavOpen}>
            <Icon name="menu" size={18} />
          </button>
          <button
            type="button"
            className="vc-tb-btn vc-tb-icon mg-desktop-toggle"
            onClick={() => setSidebarCollapsed(v => !v)}
            title={sidebarCollapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}
            aria-label={sidebarCollapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}
          >
            <Icon name={sidebarCollapsed ? 'panel-open' : 'panel-close'} size={17} />
          </button>
          <VinaAppSwitcherButton />
          <Link to="/" className="mg-brand">
            <div className="mg-brand-mark">MG</div>
            <div>
              <div className="mg-brand-name">MiniGate</div>
              <div className="mg-brand-sub">Cổng kết nối</div>
            </div>
          </Link>
        </div>

        <div className="mg-top-context">
          <span>{activeModule.label}</span>
          <span style={{ opacity: 0.45 }}>/</span>
          <strong>{activeItem?.label || 'Tổng quan'}</strong>
        </div>

        <div className="mg-top-right">
          <button
            type="button"
            className="mg-top-btn mg-search-trigger"
            onClick={() => setCmdOpen(true)}
            title="Tìm nhanh chức năng (Ctrl+K)"
            aria-label="Tìm nhanh chức năng"
          >
            <Icon name="search" size={14} />
            <span className="mg-hide-sm">Tìm nhanh</span>
            <span className="mg-kbd">Ctrl+K</span>
          </button>
          <VinaNotifBell />
          <VinaLanguageSwitcher />
          <span className="mg-top-btn mg-user-pill" title={`${session.tenant ? `[${session.tenant}] ` : ''}${session.name || session.email || 'Tài khoản'}`}>
            {session.tenant ? `[${session.tenant}] ` : ''}{session.name || session.email || 'Tài khoản'}
          </span>
          <button type="button" className="mg-top-btn" onClick={handleLogout} title="Đăng xuất">
            <Icon name="logout" size={14} />
            <span className="mg-hide-xs">Đăng xuất</span>
          </button>
        </div>
      </header>

      <div className="mg-body">
        {mobileNavOpen && <div className="mobile-nav-backdrop" onClick={() => setMobileNavOpen(false)} />}
        <aside className={`mg-sidebar ${sidebarCollapsed ? 'collapsed' : ''} ${mobileNavOpen ? 'mobile-open' : ''}`} aria-label="Menu phân hệ con">
          <div className="mg-sidebar-head">
            <span className="mg-sidebar-title">Danh mục chức năng</span>
            <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
              {mobileNavOpen && (
                <button
                  type="button"
                  className="mg-collapse-btn"
                  onClick={() => setMobileNavOpen(false)}
                  aria-label="Đóng menu"
                >
                  <Icon name="x" size={15} />
                </button>
              )}
            </div>
          </div>

          <div className="mg-sidebar-search">
            <input
              value={navFilter}
              onChange={e => setNavFilter(e.target.value)}
              placeholder="Tìm chức năng..."
              aria-label="Lọc chức năng con"
            />
          </div>

          <nav className="mg-subnav">
            {PROCESS_TIERS.map(tier => {
              const visible = filterItems(tier.items)
              if (visible.length === 0) return null
              const isTierActive = activeModule.id === tier.id
              const isOpen = !!q || !!openGroups[tier.id]
              return (
                <div key={tier.id} className={`mg-tier-block ${isTierActive ? 'tier-active' : ''}`}>
                  <button
                    type="button"
                    aria-expanded={isOpen}
                    className={`mg-tier-head mg-tier-toggle tier-phase-${tier.phase}`}
                    title={tier.tierTitle}
                    onClick={() => setOpenGroups(prev => ({ ...prev, [tier.id]: !prev[tier.id] }))}
                  >
                    <span className="mg-tier-label">
                      <Icon name={tier.icon} size={15} />
                      <span className="mg-tier-name">{tier.tierTitle}</span>
                    </span>
                    <span className="mg-tier-chev" aria-hidden="true">
                      <Icon name={isOpen ? 'chevron-down' : 'chevron-right'} size={15} />
                    </span>
                  </button>
                  {isOpen && visible.map(it => {
                    const active = matchItem(it, loc)
                    return (
                      <NavLink
                        key={it.to}
                        to={it.to}
                        end={it.end}
                        title={it.label}
                        onClick={() => setMobileNavOpen(false)}
                        className={() => `mg-sublink ${active ? 'active' : ''}`}
                      >
                        <Icon name={it.icon} size={15} />
                        <span>{it.label}</span>
                        {it.tag && <span className="mg-sub-badge">{it.tag}</span>}
                      </NavLink>
                    )
                  })}
                </div>
              )
            })}
            {PROCESS_TIERS.every(tier => filterItems(tier.items).length === 0) && (
              <div className="muted" style={{ padding: '12px 10px', fontSize: 12 }}>
                Không tìm thấy mục khớp. Nhấn <code>Ctrl+K</code> để tìm toàn hệ thống.
              </div>
            )}
          </nav>

          <div className="mg-sidebar-foot">
            <span>MiniGate v2.1</span>
            <span className="mono" style={{ fontSize: 10.5, color: 'var(--brand)', fontWeight: 700 }}>VinaCore</span>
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
              <div className="topbar-pill" title="Doanh nghiệp đang hoạt động">
                <span className="muted">Doanh nghiệp:</span>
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
            {(canExcel || canPdf) && (
              <div className="toolbar no-print" style={{ justifyContent: 'flex-end' }}>
                {canExcel && (
                  <button type="button" className="btn success sm" disabled={!!exporting} onClick={() => handleExport('xlsx')}>
                    {exporting === 'xlsx' ? 'Đang xuất...' : 'Xuất Excel (.xlsx)'}
                  </button>
                )}
                {canPdf && (
                  <button type="button" className="btn primary sm" disabled={!!exporting} onClick={() => handleExport('pdf')}>
                    {exporting === 'pdf' ? 'Đang tạo...' : 'In / Tải PDF'}
                  </button>
                )}
              </div>
            )}
            <Outlet />
          </main>
        </div>
      </div>

      {consentOpen && (
        <div
          className="modal-bg top"
          onMouseDown={e => { consentDownOnBackdrop.current = e.target === e.currentTarget }}
          onClick={e => {
            if (consentDownOnBackdrop.current && e.target === e.currentTarget) setConsentOpen(false)
            consentDownOnBackdrop.current = false
          }}
        >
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
        key={session?.email || token}
        botName="GatewayCopilot"
        roleLabel={(session?.roles && session.roles.join(', ')) || 'DevOps · Tích hợp API'}
        providerLabel="Gemini 3.5 Flash"
        ssoLoginUrl="/api/auth/sso/login"
        authToken={token.replace(/^Bearer\s+/i, '').trim()}
        onActionConfirmed={() => window.dispatchEvent(new CustomEvent('vinacore:refresh'))}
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
    <VinaPageExportProvider>
      <Routes>
        <Route path="/" element={<ShellLayout orgName={orgName} />}>
          <Route index element={<DashboardPage />} />
          <Route path="bi" element={<FleetBiPage />} />
          <Route path="screens" element={<PortalScreensPage />} />
          <Route path="routes" element={<RoutesPage />} />
          <Route path="routes/:id" element={<GateRouteDetailPage />} />
          <Route path="clients" element={<ClientsPage />} />
          <Route path="clients/:id" element={<GateClientDetailPage />} />
          <Route path="gateway/policies" element={<GatewayPolicyWebhooksPage />} />
          <Route path="logs" element={<LogsPage />} />
          <Route path="playground" element={<PlaygroundPage />} />
          <Route path="orgs" element={<OrgsPage onOrgChanged={setOrgName} />} />
          <Route path="inventory" element={<InventoryPage />} />
          <Route path="inventory/:kind/:no" element={<GateInventoryDetailPage />} />
          <Route path="inbrand" element={<InBrandPage />} />
          <Route path="eqr-qrbrand" element={<EqrTracePage />} />
          <Route path="mobile-catalog" element={<MobileCatalogPage />} />
          <Route path="dms" element={<DmsPage />} />
          <Route path="qcontract" element={<QContractPage />} />
          <Route path="qinvoice" element={<QinvoicePage />} />
          <Route path="qinvoice/:code" element={<GateQinvoiceDetailPage />} />
          <Route path="approvals" element={<ApprovalsPage />} />
          <Route path="igoss" element={<IgossPage />} />
          <Route path="master-data" element={<MasterDataPage />} />
          <Route path="api-hub" element={<ApiHubPage />} />
          <Route path="*" element={<DashboardPage />} />
        </Route>
      </Routes>
    </VinaPageExportProvider>
  )
}
