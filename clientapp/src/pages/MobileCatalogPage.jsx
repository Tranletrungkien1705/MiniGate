import React, { useEffect, useState } from 'react'
import { api, exportCurrentTable, mgPost } from '../api'
import { Badge, Field, Flash, Modal, Pagination, TableExportButtons, paginateList } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'
import { MEDIA_ACCEPT, uploadVinaMedia } from '../vinacore-ui/media/vinaMedia.js'

const MEDIA_URL_SPLIT_RE = /(?:\r?\n|;\s*(?=https?:|data:|\/)|(?<!base64),\s*(?=https?:|data:|\/))/i

function splitMediaUrls(raw) {
  return String(raw || '')
    .split(MEDIA_URL_SPLIT_RE)
    .map(s => s.trim())
    .filter(Boolean)
}

function classifyMediaUrl(url) {
  const u = String(url || '').trim()
  if (/^data:video\//i.test(u) || /\.(mp4|webm|ogg|mov)(?:[?#].*)?$/i.test(u)) return 'video'
  if (/^data:application\/pdf/i.test(u) || /\.pdf(?:[?#].*)?$/i.test(u)) return 'pdf'
  return 'image'
}

function buildCatalogSvgDataUrl(code = 'SP', sub = 'MiniGate') {
  const safeCode = String(code || 'SP').slice(0, 16).replace(/[<>&"']/g, '')
  const safeSub = String(sub || 'PIM').slice(0, 16).replace(/[<>&"']/g, '')
  const svg =
    `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 120 76">` +
    `<rect width="120" height="76" rx="8" fill="#f1f5f9"/>` +
    `<rect x="14" y="14" width="92" height="48" rx="6" fill="#0f766e" opacity="0.12" stroke="#0f766e"/>` +
    `<text x="60" y="36" text-anchor="middle" font-family="Arial,sans-serif" font-size="10.5" font-weight="700" fill="#0f172a">${safeCode}</text>` +
    `<text x="60" y="52" text-anchor="middle" font-family="Arial,sans-serif" font-size="8.5" fill="#475569">${safeSub}</text>` +
    `</svg>`
  return `data:image/svg+xml;utf8,${encodeURIComponent(svg)}`
}

// Bản cũ chỉ lưu ảnh trong trình duyệt: vẫn hiện để người dùng bấm Lưu và đưa lên máy chủ.
const oldBrowserMedia = (kind, code) => { try { return localStorage.getItem(`minigate_cat_media_${kind}_${code}`) || '' } catch { return '' } }

function CatalogMediaPreview({ value, code, sub, compact = false }) {
  const items = splitMediaUrls(value)
  const fallback = buildCatalogSvgDataUrl(code, sub)
  const list = items.length > 0 ? items : [fallback]
  return (
    <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6, alignItems: 'center' }}>
      {list.map((url, idx) => {
        const kind = classifyMediaUrl(url)
        if (kind === 'video') {
          return (
            <video
              key={`${idx}-v`}
              src={url}
              controls
              preload="metadata"
              style={{ width: compact ? 130 : 220, maxHeight: compact ? 76 : 140, borderRadius: 6, border: '1px solid #cbd5e1', background: '#0f172a' }}
            />
          )
        }
        if (kind === 'pdf') {
          return (
            <a key={`${idx}-p`} href={url} target="_blank" rel="noopener noreferrer" className="btn xs ghost">
              PDF #{idx + 1} ↗
            </a>
          )
        }
        return (
          <img
            key={`${idx}-i`}
            src={url || fallback}
            alt={code || 'Catalog'}
            style={{ width: compact ? 48 : 80, height: compact ? 32 : 52, objectFit: 'cover', borderRadius: 6, border: '1px solid #cbd5e1', display: 'block' }}
            onError={(e) => {
              if (e.currentTarget.src !== fallback) {
                e.currentTarget.onerror = null
                e.currentTarget.src = fallback
              }
            }}
          />
        )
      })}
    </div>
  )
}

function CatalogMediaPicker({ value = '', onChange, code = 'SP', sub = 'MiniGate' }) {
  const [urlInput, setUrlInput] = useState('')
  const [busy, setBusy] = useState(null)
  const [err, setErr] = useState('')
  const items = splitMediaUrls(value)
  const append = (entry) => {
    const parts = splitMediaUrls(entry)
    if (!parts.length) return
    const next = [...items]
    parts.forEach(p => { if (!next.includes(p)) next.push(p) })
    onChange?.(next.join('\n'))
  }
  return (
    <div style={{ display: 'grid', gap: 8, marginTop: 10, padding: 10, borderRadius: 8, border: '1px solid var(--border)', background: '#f8fafc' }}>
      <div style={{ fontSize: 12.5, fontWeight: 600 }}>Ảnh, video, PDF đính kèm</div>
      <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'center' }}>
        <input
          type="text"
          style={{ flex: 1, minWidth: 200 }}
          value={urlInput}
          onChange={e => setUrlInput(e.target.value)}
          placeholder="Dán địa chỉ https://..."
        />
        <button type="button" className="btn ghost xs" onClick={() => { if (urlInput.trim()) { append(urlInput); setUrlInput('') } }}>
          + Thêm URL
        </button>
        <input
          type="file"
          accept={MEDIA_ACCEPT}
          aria-label="Chọn tệp ảnh, video hoặc PDF"
          disabled={busy !== null}
          onChange={async e => {
            const f = e.target.files?.[0]
            e.target.value = ''
            if (!f) return
            setErr(''); setBusy(0)
            try { append((await uploadVinaMedia(f, { title: code, onProgress: setBusy })).url) }
            catch (ex) { setErr(ex.message) }
            finally { setBusy(null) }
          }}
        />
        {items.length > 0 && (
          <button type="button" className="btn danger xs" onClick={() => onChange?.('')}>Xóa media</button>
        )}
      </div>
      {busy !== null && <div role="status">Đang tải tệp: {busy}%</div>}
      {err && <div role="alert" style={{ color: '#b91c1c' }}>{err}</div>}
      <CatalogMediaPreview value={value} code={code} sub={sub} />
    </div>
  )
}

export function MobileCatalogPage() {
  const [tab, setTab] = useState('spec') // spec | model | price | pid | sync
  const [rows, setRows] = useState([])
  const [syncInfo, setSyncInfo] = useState(null)
  const [q, setQ] = useState('')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [msg, setMsg] = useState(null)

  const [modelF, setModelF] = useState({ ModelCode: '', ModelName: '', BrandCode: 'BR-VINACORE', MediaUrls: '' })
  const [specF, setSpecF] = useState({ SpecCode: '', SpecName: '', ModelCode: 'MDL-PDA-ZEBRA', DefaultUnitCode: 'CAI', MediaUrls: '' })
  const [priceF, setPriceF] = useState({ SpecCode: 'SPEC-TC21-WIFI', UnitCode: 'CAI', BuyPrice: 11200000, SellPrice: 13900000 })
  const [pidF, setPidF] = useState({ ProductID: '', SpecCode: 'SPEC-TC21-WIFI', LOTNo: 'LOT-2603', Buyer: '' })
  const [deviceCode, setDeviceCode] = useState('PDA01')
  const [mediaModal, setMediaModal] = useState(null) // { kind, code, sub, value }

  const loadTab = async (t = tab) => {
    setPage(1)
    try {
      if (t === 'model') setRows((await mgPost('/MstModel/WA_Mst_Model_Get', {}))?.Lst_Mst_Model || [])
      else if (t === 'spec') setRows((await mgPost('/MstSpec/WA_Mst_Spec_Get', {}))?.Lst_Mst_Spec || [])
      else if (t === 'price') setRows((await mgPost('/MstSpecPrice/WA_Mst_SpecPrice_Get', {}))?.Lst_Mst_SpecPrice || [])
      else if (t === 'pid') setRows((await mgPost('/PrdProductID/WA_Prd_ProductID_Get', {}))?.Lst_Prd_ProductID || [])
      else if (t === 'sync') {
        const res = await api.mobileCatalogSyncLogs()
        setRows(res?.data?.Data?.Lst_SyncLog || res?.data?.Lst_SyncLog || [])
      }
    } catch (e) {
      setMsg({ ok: false, text: e.message })
      setRows([])
    }
  }

  useEffect(() => { loadTab(tab) }, [tab])

  const createModel = async (e) => {
    e.preventDefault()
    if (!modelF.ModelCode.trim() || !modelF.ModelName.trim()) return
    try {
      await mgPost('/MstModel/WA_Mst_Model_Create', { Mst_Model: { ...modelF, FlagActive: '1' } })
      setModelF({ ModelCode: '', ModelName: '', BrandCode: 'BR-VINACORE', MediaUrls: '' })
      setMsg({ ok: true, text: 'Đã thêm Model sản phẩm mới.' })
      loadTab('model')
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const createSpec = async (e) => {
    e.preventDefault()
    if (!specF.SpecCode.trim() || !specF.SpecName.trim()) return
    try {
      await mgPost('/MstSpec/WA_Mst_Spec_Add', { Mst_Spec: { ...specF, StandardUnitCode: specF.DefaultUnitCode, FlagActive: '1' } })
      setSpecF({ SpecCode: '', SpecName: '', ModelCode: 'MDL-PDA-ZEBRA', DefaultUnitCode: 'CAI', MediaUrls: '' })
      setMsg({ ok: true, text: 'Đã thêm Đặc tả hàng hóa.' })
      loadTab('spec')
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const savePrice = async (e) => {
    e.preventDefault()
    if (!priceF.SpecCode.trim()) return
    try {
      await mgPost('/MstSpecPrice/WA_Mst_SpecPrice_Create', {
        Mst_SpecPrice: { ...priceF, BuyPrice: Number(priceF.BuyPrice), SellPrice: Number(priceF.SellPrice), CurrencyCode: 'VND', VATRateCode: 'VAT10', FlagActive: '1' }
      })
      setMsg({ ok: true, text: `Đã cập nhật giá đặc tả ${priceF.SpecCode}.` })
      loadTab('price')
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const createPid = async (e) => {
    e.preventDefault()
    if (!pidF.ProductID.trim() || !pidF.SpecCode.trim()) return
    try {
      await mgPost('/PrdProductID/WA_Prd_ProductID_Create', { Prd_ProductID: { ...pidF, ProductIDStatus: 'ACTIVE' } })
      setPidF({ ProductID: '', SpecCode: 'SPEC-TC21-WIFI', LOTNo: 'LOT-2603', Buyer: '' })
      setMsg({ ok: true, text: 'Đã cấp mã Serial / ProductID mới.' })
      loadTab('pid')
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const triggerSync = async () => {
    try {
      const r = await api.syncMobileCatalog('', deviceCode)
      const payload = r?.data?.Data || r?.data
      setSyncInfo(payload)
      setMsg({ ok: true, text: `Đồng bộ Catalog MobileGate thành công (${payload?.Counts?.Specs || 0} specs, checksum ${String(payload?.ChecksumSha256 || '').slice(0, 12)}...).` })
      loadTab('sync')
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const filtered = rows.filter(r => !q.trim() || JSON.stringify(r).toLowerCase().includes(q.trim().toLowerCase()))
  const { slice, total, safePage } = paginateList(filtered, page, pageSize)

  useVinaPageExport({
    title: tab === 'model' ? 'Danh mục Dòng Sản phẩm'
      : tab === 'spec' ? 'Danh mục Đặc tả Hàng hóa'
      : tab === 'price' ? 'Bảng giá Đặc tả'
      : tab === 'pid' ? 'Danh sách Serial / ProductID'
      : 'Nhật ký Đồng bộ Mobile Catalog',
    onExportExcel: () => {
      if (tab === 'model') return exportCurrentTable('xlsx', 'Danh mục Dòng Sản phẩm MstModel', ['ModelCode', 'Tên Model', 'Brand', 'Trạng thái'], filtered.map(r => [r.ModelCode, r.ModelName, r.BrandCode, r.FlagActive === '1' ? 'ACTIVE' : 'OFF']), 'MstModel')
      if (tab === 'spec') return exportCurrentTable('xlsx', 'Danh mục Đặc tả Hàng hóa MstSpec', ['SpecCode', 'Tên Đặc tả', 'Model', 'ĐVT', 'Trạng thái'], filtered.map(r => [r.SpecCode, r.SpecName, r.ModelCode, r.DefaultUnitCode, r.FlagActive === '1' ? 'ACTIVE' : 'OFF']), 'MstSpec')
      if (tab === 'price') return exportCurrentTable('xlsx', 'Bảng giá Đặc tả MstSpecPrice', ['SpecCode', 'ĐVT', 'Giá nhập', 'Giá bán', 'VAT', 'Hiệu lực'], filtered.map(r => [r.SpecCode, r.UnitCode, r.BuyPrice || 0, r.SellPrice || 0, r.VATRateCode || '', `${r.EffectDTimeStart || ''} -> ${r.EffectDTimeEnd || ''}`]), 'MstSpecPrice')
      if (tab === 'pid') return exportCurrentTable('xlsx', 'Danh sách Serial ProductID', ['ProductID', 'SpecCode', 'Số LOT', 'Khách hàng', 'Trạng thái'], filtered.map(r => [r.ProductID, r.SpecCode, r.LOTNo, r.Buyer || '—', r.ProductIDStatus]), 'ProductID')
      return exportCurrentTable('xlsx', 'Nhật ký Đồng bộ Mobile Catalog', ['Device', 'Cursor', 'Models', 'Specs', 'Prices', 'PIDs', 'Checksum', 'Thời gian UTC'], filtered.map(r => [r.DeviceCode, r.SyncCursorUtc || 'FULL', r.SyncedModels, r.SyncedSpecs, r.SyncedPrices, r.SyncedProductIds, r.ChecksumSha256 || '', r.SyncedAtUtc]), 'SyncLogs')
    },
    onExportPdf: () => {
      if (tab === 'model') return exportCurrentTable('pdf', 'DANH MỤC DÒNG SẢN PHẨM (MSTMODEL)', ['ModelCode', 'Tên Model', 'Brand', 'Trạng thái'], filtered.map(r => [r.ModelCode, r.ModelName, r.BrandCode, r.FlagActive === '1' ? 'ACTIVE' : 'OFF']))
      if (tab === 'spec') return exportCurrentTable('pdf', 'DANH MỤC ĐẶC TẢ HÀNG HÓA (MSTSPEC)', ['SpecCode', 'Tên Đặc tả', 'Model', 'ĐVT', 'Trạng thái'], filtered.map(r => [r.SpecCode, r.SpecName, r.ModelCode, r.DefaultUnitCode, r.FlagActive === '1' ? 'ACTIVE' : 'OFF']))
      if (tab === 'price') return exportCurrentTable('pdf', 'BẢNG GIÁ ĐẶC TẢ (MSTSPECPRICE)', ['SpecCode', 'ĐVT', 'Giá nhập', 'Giá bán', 'VAT'], filtered.map(r => [r.SpecCode, r.UnitCode, Number(r.BuyPrice || 0).toLocaleString('vi-VN'), Number(r.SellPrice || 0).toLocaleString('vi-VN'), r.VATRateCode || '']))
      if (tab === 'pid') return exportCurrentTable('pdf', 'DANH SÁCH SERIAL / PRODUCTID', ['ProductID', 'SpecCode', 'Số LOT', 'Khách hàng', 'Trạng thái'], filtered.map(r => [r.ProductID, r.SpecCode, r.LOTNo, r.Buyer || '—', r.ProductIDStatus]))
      return exportCurrentTable('pdf', 'NHẬT KÝ ĐỒNG BỘ MOBILE CATALOG', ['Device', 'Cursor', 'Models', 'Specs', 'Prices', 'PIDs', 'Thời gian'], filtered.map(r => [r.DeviceCode, r.SyncCursorUtc || 'FULL', r.SyncedModels, r.SyncedSpecs, r.SyncedPrices, r.SyncedProductIds, r.SyncedAtUtc]))
    }
  }, [tab, filtered])

  return (
    <>
      <div className="toolbar">
        <div style={{ flex: 1 }}>
          <h1 style={{ margin: 0 }}>Mobile Catalog &amp; Đồng bộ Danh mục (Model / Spec / Price / ProductID)</h1>
          <div className="muted">Quản trị dòng sản phẩm, đặc tả, bảng giá theo ĐVT, serial đơn chiếc và đồng bộ thiết bị di động PDA</div>
        </div>
        <TableExportButtons />
      </div>
      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'spec' ? 'active' : ''}`} onClick={() => setTab('spec')}>Đặc tả</button>
        <button type="button" className={`tab-btn ${tab === 'model' ? 'active' : ''}`} onClick={() => setTab('model')}>Dòng SP</button>
        <button type="button" className={`tab-btn ${tab === 'price' ? 'active' : ''}`} onClick={() => setTab('price')}>Bảng giá</button>
        <button type="button" className={`tab-btn ${tab === 'pid' ? 'active' : ''}`} onClick={() => setTab('pid')}>Serial / ProductID</button>
        <button type="button" className={`tab-btn ${tab === 'sync' ? 'active' : ''}`} onClick={() => setTab('sync')}>Đồng bộ Catalog Mobile</button>
      </div>

      {tab === 'model' && (
        <form onSubmit={createModel} className="card">
          <div className="row">
            <Field label="Mã Model"><input value={modelF.ModelCode} onChange={e => setModelF({ ...modelF, ModelCode: e.target.value })} placeholder="MDL-PDA-NEW" /></Field>
            <Field label="Tên Dòng sản phẩm"><input value={modelF.ModelName} onChange={e => setModelF({ ...modelF, ModelName: e.target.value })} placeholder="Thiết bị kiểm kho..." /></Field>
            <Field label="Mã Thương hiệu"><input value={modelF.BrandCode} onChange={e => setModelF({ ...modelF, BrandCode: e.target.value })} /></Field>
            <button type="submit" className="btn" style={{ flex: 'none' }}>+ Thêm Model</button>
          </div>
          <CatalogMediaPicker value={modelF.MediaUrls} code={modelF.ModelCode || 'MODEL'} sub={modelF.BrandCode} onChange={v => setModelF({ ...modelF, MediaUrls: v })} />
        </form>
      )}

      {tab === 'spec' && (
        <form onSubmit={createSpec} className="card">
          <div className="row">
            <Field label="Mã Spec"><input value={specF.SpecCode} onChange={e => setSpecF({ ...specF, SpecCode: e.target.value })} placeholder="SPEC-NEW-01" /></Field>
            <Field label="Tên Đặc tả"><input value={specF.SpecName} onChange={e => setSpecF({ ...specF, SpecName: e.target.value })} placeholder="Tên quy cách sản phẩm..." /></Field>
            <Field label="ModelCode"><input value={specF.ModelCode} onChange={e => setSpecF({ ...specF, ModelCode: e.target.value })} /></Field>
            <Field label="ĐVT"><input value={specF.DefaultUnitCode} onChange={e => setSpecF({ ...specF, DefaultUnitCode: e.target.value })} /></Field>
            <button type="submit" className="btn" style={{ flex: 'none' }}>+ Thêm Spec</button>
          </div>
          <CatalogMediaPicker value={specF.MediaUrls} code={specF.SpecCode || 'SPEC'} sub={specF.ModelCode} onChange={v => setSpecF({ ...specF, MediaUrls: v })} />
        </form>
      )}

      {tab === 'price' && (
        <form onSubmit={savePrice} className="card">
          <div className="row">
            <Field label="SpecCode"><input value={priceF.SpecCode} onChange={e => setPriceF({ ...priceF, SpecCode: e.target.value })} /></Field>
            <Field label="ĐVT"><input value={priceF.UnitCode} onChange={e => setPriceF({ ...priceF, UnitCode: e.target.value })} /></Field>
            <Field label="Giá nhập (VNĐ)"><input type="number" value={priceF.BuyPrice} onChange={e => setPriceF({ ...priceF, BuyPrice: e.target.value })} /></Field>
            <Field label="Giá bán (VNĐ)"><input type="number" value={priceF.SellPrice} onChange={e => setPriceF({ ...priceF, SellPrice: e.target.value })} /></Field>
            <button type="submit" className="btn" style={{ flex: 'none' }}>Lưu Bảng giá</button>
          </div>
        </form>
      )}

      {tab === 'pid' && (
        <form onSubmit={createPid} className="card">
          <div className="row">
            <Field label="Serial / ProductID"><input value={pidF.ProductID} onChange={e => setPidF({ ...pidF, ProductID: e.target.value })} placeholder="PID-TC21-260999" /></Field>
            <Field label="SpecCode"><input value={pidF.SpecCode} onChange={e => setPidF({ ...pidF, SpecCode: e.target.value })} /></Field>
            <Field label="Số lô (LOT)"><input value={pidF.LOTNo} onChange={e => setPidF({ ...pidF, LOTNo: e.target.value })} /></Field>
            <Field label="Đơn vị nhận"><input value={pidF.Buyer} onChange={e => setPidF({ ...pidF, Buyer: e.target.value })} placeholder="Đại lý..." /></Field>
            <button type="submit" className="btn" style={{ flex: 'none' }}>+ Cấp ProductID</button>
          </div>
        </form>
      )}

      {tab === 'sync' && (
        <div className="card">
          <div className="row">
            <Field label="Mã Thiết bị Đồng bộ"><input value={deviceCode} onChange={e => setDeviceCode(e.target.value)} /></Field>
            <button type="button" className="btn primary" style={{ flex: 'none' }} onClick={triggerSync}>Chạy Đồng bộ Mobile Catalog ngay</button>
          </div>
          {syncInfo && (
            <div className="muted" style={{ marginTop: 10, fontSize: 12.5 }}>
              Sync lúc <b>{syncInfo.SyncTimestampUtc}</b> · Checksum: <code>{syncInfo.ChecksumSha256}</code> · Brands: {syncInfo.Counts?.Brands}, Models: {syncInfo.Counts?.Models}, Specs: {syncInfo.Counts?.Specs}, SpecPrices: {syncInfo.Counts?.SpecPrices}, ProductIDs: {syncInfo.Counts?.ProductIDs}
            </div>
          )}
        </div>
      )}

      <div className="card">
        <Field label="Tìm kiếm nhanh">
          <input value={q} onChange={e => { setQ(e.target.value); setPage(1) }} placeholder="Nhập mã hoặc tên để lọc..." />
        </Field>
      </div>

      <div className="card" style={{ padding: 0 }}>
        <div className="table-wrap">
          <table>
            <thead>
              {tab === 'model' && <tr><th>Ảnh / Media</th><th>ModelCode</th><th>Tên Model</th><th>Brand</th><th>Trạng thái</th><th className="right">Thao tác</th></tr>}
              {tab === 'spec' && <tr><th>Ảnh / Media</th><th>SpecCode</th><th>Tên Đặc tả</th><th>Model</th><th>Màu / ĐVT</th><th>Trạng thái</th><th className="right">Thao tác</th></tr>}
              {tab === 'price' && <tr><th>SpecCode</th><th>ĐVT</th><th className="right">Giá nhập</th><th className="right">Giá bán</th><th>VAT</th><th>Hiệu lực</th></tr>}
              {tab === 'pid' && <tr><th>ProductID</th><th>SpecCode</th><th>Số LOT</th><th>Khách hàng</th><th>Trạng thái</th><th className="right">Thao tác</th></tr>}
              {tab === 'sync' && <tr><th>Device</th><th>Cursor</th><th>Models</th><th>Specs</th><th>Prices</th><th>PIDs</th><th>Checksum</th><th>Thời gian UTC</th></tr>}
            </thead>
            <tbody>
              {slice.map((r, i) => {
                if (tab === 'model') {
                  const mediaVal = r.MediaUrls || oldBrowserMedia('model', r.ModelCode)
                  return (
                  <tr key={i}>
                    <td><CatalogMediaPreview value={mediaVal} code={r.ModelCode} sub={r.BrandCode} compact /></td>
                    <td><code>{r.ModelCode}</code></td><td style={{ fontWeight: 600 }}>{r.ModelName}</td><td>{r.BrandCode}</td>
                    <td><Badge text={r.FlagActive === '1' ? 'ACTIVE' : 'OFF'} /></td>
                    <td className="right">
                      <button type="button" className="btn xs ghost" style={{ marginRight: 4 }} onClick={() => setMediaModal({ kind: 'model', code: r.ModelCode, sub: r.BrandCode, value: mediaVal })}>Media</button>
                      <button type="button" className="btn xs danger" onClick={async () => { await mgPost('/MstModel/WA_Mst_Model_Delete', { modelCode: r.ModelCode }); loadTab('model') }}>Xóa</button>
                    </td>
                  </tr>
                  )
                }
                if (tab === 'spec') {
                  const mediaVal = r.MediaUrls || oldBrowserMedia('spec', r.SpecCode) || r.CustomField1 || ''
                  return (
                  <tr key={i}>
                    <td><CatalogMediaPreview value={mediaVal} code={r.SpecCode} sub={r.ModelCode} compact /></td>
                    <td><code>{r.SpecCode}</code></td><td style={{ fontWeight: 600 }}>{r.SpecName}<div className="muted" style={{ fontSize: 11.5 }}>{r.SpecDesc}</div></td>
                    <td>{r.ModelCode}</td><td>{r.Color || '—'} / {r.DefaultUnitCode}</td>
                    <td><Badge text={r.FlagActive === '1' ? 'ACTIVE' : 'OFF'} /></td>
                    <td className="right">
                      <button type="button" className="btn xs ghost" style={{ marginRight: 4 }} onClick={() => setMediaModal({ kind: 'spec', code: r.SpecCode, sub: r.ModelCode, value: mediaVal })}>Media</button>
                      <button type="button" className="btn xs danger" onClick={async () => { await mgPost('/MstSpec/WA_Mst_Spec_Del', { specCode: r.SpecCode }); loadTab('spec') }}>Xóa</button>
                    </td>
                  </tr>
                  )
                }
                if (tab === 'price') return (
                  <tr key={i}>
                    <td><code>{r.SpecCode}</code></td><td>{r.UnitCode}</td>
                    <td className="right tnum">{Number(r.BuyPrice || 0).toLocaleString('vi-VN')}đ</td>
                    <td className="right tnum" style={{ fontWeight: 600 }}>{Number(r.SellPrice || 0).toLocaleString('vi-VN')}đ</td>
                    <td>{r.VATRateCode}</td><td>{r.EffectDTimeStart} → {r.EffectDTimeEnd}</td>
                  </tr>
                )
                if (tab === 'pid') return (
                  <tr key={i}>
                    <td><code>{r.ProductID}</code></td><td>{r.SpecCode}</td><td>{r.LOTNo}</td><td>{r.Buyer || '—'}</td>
                    <td><Badge text={r.ProductIDStatus} css="info" /></td>
                    <td className="right"><button type="button" className="btn xs danger" onClick={async () => { await mgPost('/PrdProductID/WA_Prd_ProductID_Delete', { productID: r.ProductID }); loadTab('pid') }}>Xóa</button></td>
                  </tr>
                )
                return (
                  <tr key={i}>
                    <td><code>{r.DeviceCode}</code></td><td>{r.SyncCursorUtc || 'FULL'}</td>
                    <td className="tnum">{r.SyncedModels}</td><td className="tnum">{r.SyncedSpecs}</td>
                    <td className="tnum">{r.SyncedPrices}</td><td className="tnum">{r.SyncedProductIds}</td>
                    <td><code>{String(r.ChecksumSha256 || '').slice(0, 12)}</code></td><td>{r.SyncedAtUtc}</td>
                  </tr>
                )
              })}
              {slice.length === 0 && <tr><td colSpan={8} className="muted">Chưa có dữ liệu trong mục này.</td></tr>}
            </tbody>
          </table>
        </div>
        <div style={{ padding: '0 14px 12px' }}>
          <Pagination page={safePage} total={total} pageSize={pageSize} onPage={setPage} onPageSize={(sz) => { setPageSize(sz); setPage(1) }} />
        </div>
      </div>
      {mediaModal && (
        <Modal
          title={`Media sản phẩm (${mediaModal.code})`}
          onClose={() => setMediaModal(null)}
          footer={
            <>
              <button type="button" className="btn ghost sm" onClick={() => setMediaModal(null)}>Đóng</button>
              <button type="button" className="btn sm" onClick={async () => {
                const { kind, code, value: MediaUrls } = mediaModal
                try {
                  if (kind === 'model') await mgPost('/MstModel/WA_Mst_Model_Update', { Mst_Model: { ModelCode: code, MediaUrls }, Ft_Cols_Upd: 'Mst_Model.MediaUrls' })
                  else await mgPost('/MstSpec/WA_Mst_Spec_Upd', { Mst_Spec: { SpecCode: code, MediaUrls }, Ft_Cols_Upd: 'Mst_Spec.MediaUrls' })
                  setMsg({ ok: true, text: `Đã lưu ảnh cho ${code}.` })
                  setMediaModal(null)
                  loadTab()
                } catch (ex) { setMsg({ ok: false, text: ex.message }) }
              }}>Lưu Media</button>
            </>
          }
        >
          <CatalogMediaPicker
            value={mediaModal.value}
            code={mediaModal.code}
            sub={mediaModal.sub}
            onChange={v => setMediaModal(prev => prev ? ({ ...prev, value: v }) : null)}
          />
        </Modal>
      )}
    </>
  )
}
