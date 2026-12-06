/**
 * App.jsx — Khung ứng dụng SPA Enterprise cho idocNet API Gateway & Hub (MiniGate).
 * Bao gồm: Thanh điều hướng bên trái có Icon SVG, Tìm kiếm phân hệ, Topbar cố định kèm Breadcrumb động,
 * Hộp tìm nhanh toàn cục Ctrl+K (CommandPalette) và quản lý Tenant/Bearer Token.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { api, getBearerToken, setBearerToken } from './api'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
import { DashboardPage } from './pages/DashboardPage'
import { ClientsPage, LogsPage, OrgsPage, PlaygroundPage, RoutesPage } from './pages/GatewayPages'
import { InventoryPage } from './pages/InventoryPage'
import { EqrTracePage, InBrandPage } from './pages/InBrandEqrPages'
import { ApprovalsPage, DmsPage, QContractPage, QinvoicePage } from './pages/CommercePages'
import { ApiHubPage, IgossPage, MasterDataPage } from './pages/CrmSystemPages'

const NAV_GROUPS = [
  {
    group: 'Cổng API & Hạ tầng',
    items: [
      { to: '/', label: 'Tổng quan & Fleet BI', tag: 'KPI', icon: 'dashboard', end: true },
      { to: '/routes', label: 'Tuyến định tuyến', tag: 'Routes', icon: 'gateway' },
      { to: '/clients', label: 'API Client & Hạn mức', tag: 'Keys', icon: 'key' },
      { to: '/logs', label: 'Nhật ký lưu lượng', tag: 'Logs', icon: 'activity' },
      { to: '/playground', label: 'Thử nghiệm /gw', tag: 'Proxy', icon: 'terminal' },
      { to: '/orgs', label: 'Tổ chức (Tenant)', tag: 'Orgs', icon: 'building' }
    ]
  },
  {
    group: 'Kho & Chuỗi cung ứng',
    items: [
      { to: '/inventory', label: 'Kho MobileGate', tag: '42 API', icon: 'warehouse' }
    ]
  },
  {
    group: 'Tem xác thực & Truy xuất',
    items: [
      { to: '/inbrand', label: 'Tem InBrand & Thùng', tag: '44 API', icon: 'qr' },
      { to: '/eqr-qrbrand', label: 'EQR · QRBrand · ETemNN', tag: '104 API', icon: 'layers' }
    ]
  },
  {
    group: 'Thương mại, HĐĐT & Trình ký',
    items: [
      { to: '/dms', label: 'DMS & LQDMS Bán hàng', tag: '108 API', icon: 'order' },
      { to: '/qcontract', label: 'QContract Hợp đồngĐT', tag: '24 API', icon: 'shield' },
      { to: '/qinvoice', label: 'Qinvoice Hóa đơnĐT', tag: '14 API', icon: 'finance' },
      { to: '/approvals', label: 'Approvals Trình ký', tag: '10 API', icon: 'wrench' }
    ]
  },
  {
    group: 'CSKH, Danh mục & Hệ thống',
    items: [
      { to: '/igoss', label: 'iGoss CSKH & Công việc', tag: '53 API', icon: 'users' },
      { to: '/master-data', label: 'Danh mục & Tài khoản', tag: 'Mst/Sys', icon: 'settings' },
      { to: '/api-hub', label: 'MobileGate API Hub', tag: '80+ Ctrl', icon: 'globe' }
    ]
  }
]

/**
 * Bố cục khung chính (Sidebar + Topbar + Breadcrumb + Command Palette + Nội dung).
 * @param {{ orgName: string }} props
 */
function ShellLayout({ orgName }) {
  const [navFilter, setNavFilter] = useState('')
  const [collapsed, setCollapsed] = useState({})
  const [cmdOpen, setCmdOpen] = useState(false)
  const [token, setToken] = useState(getBearerToken())
  const loc = useLocation()
  const navigate = useNavigate()

  const flatItems = useMemo(
    () => NAV_GROUPS.flatMap(g => g.items.map(it => ({ ...it, group: g.group, path: it.to }))),
    []
  )
  const activeItem = flatItems.find(x => (x.end ? loc.pathname === x.to : loc.pathname.startsWith(x.to))) || flatItems[0]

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

  const toggleGroup = (grp) => {
    setCollapsed(s => ({ ...s, [grp]: !s[grp] }))
  }

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="sidebar-brand">
          <div className="brand-mark">MG</div>
          <div className="brand-info">
            <div className="brand-title">idocNet API Gateway &amp; Hub</div>
            <div className="brand-sub">Slate Gateway · MobileGate 1:1</div>
          </div>
        </div>

        <div className="sidebar-search">
          <input
            value={navFilter}
            onChange={e => setNavFilter(e.target.value)}
            placeholder="Lọc phân hệ, chức năng..."
            aria-label="Lọc phân hệ"
          />
        </div>

        <nav className="sidebar-nav">
          {NAV_GROUPS.map(g => {
            const visible = g.items.filter(it => !navFilter.trim() || `${g.group} ${it.label} ${it.tag}`.toLowerCase().includes(navFilter.trim().toLowerCase()))
            if (visible.length === 0) return null
            const isCollapsed = !!collapsed[g.group] && !navFilter.trim()
            return (
              <div className="nav-group" key={g.group}>
                <button type="button" className="nav-group-btn" onClick={() => toggleGroup(g.group)}>
                  <span>{g.group}</span>
                  <span>{isCollapsed ? '+' : '−'}</span>
                </button>
                {!isCollapsed && visible.map(it => (
                  <NavLink key={it.to} to={it.to} end={it.end} className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
                    <Icon name={it.icon} size={15} />
                    <span>{it.label}</span>
                    <span className="nav-badge">{it.tag}</span>
                  </NavLink>
                ))}
              </div>
            )
          })}
        </nav>

        <div className="sidebar-footer">
          <span>MiniGate Enterprise v2.0</span>
          <span className="mono" style={{ fontSize: 10.5, color: '#60a5fa' }}>100% 1:1</span>
        </div>
      </aside>

      <div className="main-area">
        <header className="topbar">
          <div className="topbar-left">
            <div className="breadcrumb">
              <span>idocNet API Gateway</span>
              <span>›</span>
              <span>{activeItem?.group || 'Hệ thống'}</span>
              <span>›</span>
              <strong>{activeItem?.label || 'MiniGate'}</strong>
            </div>
          </div>

          <div className="topbar-right">
            <button type="button" className="cmd-trigger" onClick={() => setCmdOpen(true)} title="Tìm nhanh chức năng (Ctrl+K)">
              <Icon name="search" size={14} />
              <span>Tìm nhanh...</span>
              <span className="kbd">Ctrl+K</span>
            </button>
            <div className="topbar-pill" title="Tenant đang hoạt động">
              <span className="muted">Tenant:</span>
              <b>{orgName || 'Demo Gate'}</b>
            </div>
            <div className="topbar-pill" style={{ padding: '2px 8px' }}>
              <span className="muted">Token:</span>
              <input
                value={token}
                onChange={e => onTokenChange(e.target.value)}
                style={{ width: 165, border: 'none', padding: '3px 4px', background: 'transparent', fontSize: 12, boxShadow: 'none' }}
                title="Authorization Bearer token dùng cho MobileGate API"
              />
            </div>
            <a href="/swagger" target="_blank" rel="noreferrer" className="btn xs ghost">Swagger</a>
          </div>
        </header>

        <main className="content-body">
          <Outlet />
        </main>
      </div>

      <CommandPalette
        open={cmdOpen}
        onClose={() => setCmdOpen(false)}
        items={flatItems}
        onNavigate={(p) => navigate(p)}
      />
    </div>
  )
}

/**
 * Thành phần gốc định tuyến toàn bộ SPA MiniGate.
 */
export default function App() {
  const [orgName, setOrgName] = useState('Demo Gate')

  useEffect(() => {
    api.orgs().then(r => { if (r.data?.currentName) setOrgName(r.data.currentName) }).catch(() => {})
  }, [])

  return (
    <Routes>
      <Route path="/" element={<ShellLayout orgName={orgName} />}>
        <Route index element={<DashboardPage />} />
        <Route path="routes" element={<RoutesPage />} />
        <Route path="clients" element={<ClientsPage />} />
        <Route path="logs" element={<LogsPage />} />
        <Route path="playground" element={<PlaygroundPage />} />
        <Route path="orgs" element={<OrgsPage onOrgChanged={setOrgName} />} />
        <Route path="inventory" element={<InventoryPage />} />
        <Route path="inbrand" element={<InBrandPage />} />
        <Route path="eqr-qrbrand" element={<EqrTracePage />} />
        <Route path="dms" element={<DmsPage />} />
        <Route path="qcontract" element={<QContractPage />} />
        <Route path="qinvoice" element={<QinvoicePage />} />
        <Route path="approvals" element={<ApprovalsPage />} />
        <Route path="igoss" element={<IgossPage />} />
        <Route path="master-data" element={<MasterDataPage />} />
        <Route path="api-hub" element={<ApiHubPage />} />
      </Route>
    </Routes>
  )
}
