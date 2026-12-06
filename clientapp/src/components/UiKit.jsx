import React, { useEffect, useState } from 'react'
import { statusCss } from '../api'

export function Badge({ text, css }) {
  const cls = css || statusCss(text)
  return <span className={`badge ${cls}`}>{String(text ?? '—')}</span>
}

export function Flash({ msg, onClose }) {
  if (!msg) return null
  return (
    <div className={`flash ${msg.ok ? 'ok' : 'err'}`} role="alert">
      <span>{msg.text}</span>
      {onClose && <button type="button" className="btn xs gray" onClick={onClose}>Đóng</button>}
    </div>
  )
}

export function Field({ label, children, style }) {
  return (
    <div style={style}>
      {label && <label>{label}</label>}
      {children}
    </div>
  )
}

export function Modal({ title, onClose, size = '', children }) {
  return (
    <div className="modal-bg" onClick={onClose}>
      <div className={`modal ${size}`} onClick={e => e.stopPropagation()}>
        <div className="row" style={{ marginBottom: 14, alignItems: 'center' }}>
          <h2 style={{ flex: 1, margin: 0 }}>{title}</h2>
          <button type="button" className="btn gray sm" style={{ flex: 'none' }} onClick={onClose}>Đóng</button>
        </div>
        {children}
      </div>
    </div>
  )
}

export function Pagination({ page, total, pageSize, onPage }) {
  const totalPages = Math.max(1, Math.ceil(total / pageSize))
  if (totalPages <= 1) return <div className="muted" style={{ fontSize: 12, marginTop: 8 }}>Tổng: {total} bản ghi</div>
  return (
    <div className="pager">
      <span className="muted">Trang {page}/{totalPages} ({total} bản ghi)</span>
      <button type="button" className="btn sm gray" disabled={page <= 1} onClick={() => onPage(page - 1)}>Trước</button>
      <button type="button" className="btn sm gray" disabled={page >= totalPages} onClick={() => onPage(page + 1)}>Sau</button>
    </div>
  )
}

export function paginateList(items, page, pageSize = 12) {
  const total = items.length
  const maxPage = Math.max(1, Math.ceil(total / pageSize))
  const safePage = Math.min(Math.max(1, page), maxPage)
  const slice = items.slice((safePage - 1) * pageSize, safePage * pageSize)
  return { slice, total, safePage }
}

/**
 * Popup Picker Modal tái sử dụng cho mọi khóa ngoại (Kho, Sản phẩm, Khách hàng, NNT, Tài khoản, Tuyến, Client...).
 */
export function PopupPickerModal({ title, placeholder = 'Nhập từ khóa tìm kiếm...', columns, loadItems, onSelect, onClose }) {
  const [kw, setKw] = useState('')
  const [rows, setRows] = useState([])
  const [loading, setLoading] = useState(true)
  const [err, setErr] = useState('')

  const fetchRows = async (q) => {
    setLoading(true)
    setErr('')
    try {
      const list = await loadItems(q)
      setRows(Array.isArray(list) ? list : [])
    } catch (e) {
      setErr(e.message)
      setRows([])
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { fetchRows('') }, [])

  const filtered = rows.filter(r => {
    if (!kw.trim()) return true
    const needle = kw.trim().toLowerCase()
    return columns.some(c => String(c.get ? c.get(r) : r[c.key] ?? '').toLowerCase().includes(needle))
  })

  return (
    <Modal title={title} onClose={onClose} size="wide">
      <div className="toolbar" style={{ marginBottom: 10 }}>
        <input
          value={kw}
          onChange={e => setKw(e.target.value)}
          placeholder={placeholder}
          autoFocus
          style={{ flex: 1 }}
        />
        <button type="button" className="btn sm gray" onClick={() => fetchRows(kw)}>Tải lại</button>
      </div>
      {err && <Flash msg={{ ok: false, text: err }} />}
      <div className="table-wrap" style={{ maxHeight: 380, overflowY: 'auto' }}>
        <table>
          <thead>
            <tr>
              {columns.map(c => <th key={c.label}>{c.label}</th>)}
              <th className="right">Chọn</th>
            </tr>
          </thead>
          <tbody>
            {loading && <tr><td colSpan={columns.length + 1} className="muted">Đang tải danh mục…</td></tr>}
            {!loading && filtered.length === 0 && (
              <tr><td colSpan={columns.length + 1} className="muted">Không có dữ liệu phù hợp.</td></tr>
            )}
            {!loading && filtered.slice(0, 60).map((r, i) => (
              <tr key={i}>
                {columns.map(c => (
                  <td key={c.label}>
                    {c.render ? c.render(r) : (c.get ? c.get(r) : r[c.key] ?? '—')}
                  </td>
                ))}
                <td className="right">
                  <button
                    type="button"
                    className="btn sm"
                    onClick={() => onSelect(r)}
                  >
                    Chọn
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </Modal>
  )
}

export function PickerInput({ value, onChange, placeholder, onPick, disabled }) {
  return (
    <div className="picker-field">
      <input value={value} onChange={e => onChange(e.target.value)} placeholder={placeholder} disabled={disabled} />
      <button type="button" className="btn sm ghost" onClick={onPick} title="Chọn từ danh mục">Chọn…</button>
    </div>
  )
}
