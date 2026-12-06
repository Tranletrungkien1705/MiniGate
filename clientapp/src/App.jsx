import React, { useEffect, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation } from 'react-router-dom'
import { api, getBearerToken, setBearerToken } from './api'
import { ClientsPage, DashboardPage, LogsPage, OrgsPage, PlaygroundPage, RoutesPage } from './pages/GatewayPages'
import { InventoryPage } from './pages/InventoryPage'
import { EqrTracePage, InBrandPage } from './pages/InBrandEqrPages'
import { ApprovalsPage, DmsPage, QContractPage, QinvoicePage } from './pages/CommercePages'
import { ApiHubPage, IgossPage, MasterDataPage } from './pages/CrmSystemPages'

const NAV_GROUPS = [
  {
    group: 'Cổng API & Hạ tầng',
    items: [
      { to: '/', label: 'Tổng quan & Fleet BI', tag: 'KPI', end: true },
      { to: '/routes', label: 'Tuyến định tuyến', tag: 'Routes' },
      { to: '/clients', label: 'API Client & Hạn mức', tag: 'Keys' },
      { to: '/logs', label: 'Nhật ký Request', tag: 'Logs' },
      { to: '/playground', label: 'Thử nghiệm /gw', tag: 'Proxy' },
      { to: '/orgs', label: 'Tổ chức (Tenant)', tag: 'Orgs' }
    ]
  },
  {
    group: 'Kho & Chuỗi cung ứng',
    items: [
      { to: '/inventory', label: 'Kho MobileGate', tag: '42 API' }
    ]
  },
  {
    group: 'Tem xác thực & Truy xuất',
    items: [
      { to: '/inbrand', label: 'Tem InBrand & Thùng', tag: '44 API' },
      { to: '/eqr-qrbrand', label: 'EQR · QRBrand · ETemNN', tag: '104 API' }
    ]
  },
  {
    group: 'Thương mại, HĐĐT & Trình ký',
    items: [
      { to: '/dms', label: 'DMS & LQDMS Bán hàng', tag: '108 API' },
      { to: '/qcontract', label: 'QContract Hợp đồngĐT', tag: '24 API' },
      { to: '/qinvoice', label: 'Qinvoice Hóa đơnĐT', tag: '14 API' },
      { to: '/approvals', label: 'Approvals Trình ký', tag: '10 API' }
    ]
  },
  {
    group: 'CSKH, Danh mục & Hệ thống',
    items: [
      { to: '/igoss', label: 'iGoss CSKH & Công việc', tag: '53 API' },
      { to: '/master-data', label: 'Danh mục & Tài khoản', tag: 'Mst/Sys' },
      { to: '/api-hub', label: 'MobileGate API Hub', tag: '80+ Ctrl' }
    ]
  }
]

function ShellLayout({ orgName }) {
  const [navFilter, setNavFilter] = useState('')
  const [token, setToken] = useState(getBearerToken())
  const loc = useLocation()

  const flatItems = NAV_GROUPS.flatMap(g => g.items)
  const activeItem = flatItems.find(x => (x.end ? loc.pathname === x.to : loc.pathname.startsWith(x.to))) || flatItems[0]

  const onTokenChange = (val) => {
    setToken(val)
    setBearerToken(val)
  }

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="sidebar-brand">
          <div className="logo">MG</div>
          <div>
            <div className="title">Mini<span>Gate</span></div>
            <div className="sub">Gateway &amp; MobileGate Hub</div>
          </div>
        </div>

        <div className="sidebar-search">
          <input
            value={navFilter}
            onChange={e => setNavFilter(e.target.value)}
            placeholder="Tìm phân hệ, chức năng..."
            aria-label="Tìm phân hệ"
          />
        </div>

        <nav className="sidebar-nav">
          {NAV_GROUPS.map(g => {
            const visible = g.items.filter(it => !navFilter.trim() || `${g.group} ${it.label} ${it.tag}`.toLowerCase().includes(navFilter.trim().toLowerCase()))
            if (visible.length === 0) return null
            return (
              <div className="nav-group" key={g.group}>
                <div className="nav-group-label">{g.group}</div>
                {visible.map(it => (
                  <NavLink key={it.to} to={it.to} end={it.end} className={({ isActive }) => `nav-item ${isActive ? 'active' : ''}`}>
                    <span>{it.label}</span>
                    <span className="nav-tag">{it.tag}</span>
                  </NavLink>
                ))}
              </div>
            )
          })}
        </nav>

        <div className="sidebar-foot">
          React 18 SPA · API Gateway · MobileGate
        </div>
      </aside>

      <div className="main-col">
        <header className="topbar">
          <div className="topbar-title">{activeItem?.label || 'MiniGate'}</div>
          <div className="topbar-pill" title="Tenant hiện tại">
            <span className="muted">Tenant:</span>
            <b>{orgName || 'Demo Gate'}</b>
          </div>
          <div className="topbar-pill" style={{ padding: '2px 8px' }}>
            <span className="muted">Token:</span>
            <input
              value={token}
              onChange={e => onTokenChange(e.target.value)}
              style={{ width: 175, border: 'none', padding: '3px 4px', background: 'transparent', fontSize: 12 }}
              title="Authorization Bearer token dùng cho MobileGate API"
            />
          </div>
          <a href="/swagger" target="_blank" rel="noreferrer" className="btn xs gray">Swagger</a>
        </header>

        <main className="wrap">
          <Outlet />
        </main>
      </div>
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
