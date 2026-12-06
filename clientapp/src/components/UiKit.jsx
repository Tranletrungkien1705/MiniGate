/**
 * UiKit.jsx — Bộ thành phần UI cơ bản dùng chung cho các trang nghiệp vụ MiniGate.
 */
import React, { useEffect, useState } from 'react'
import { statusCss } from '../api'

/**
 * Nhãn trạng thái tự động ánh xạ màu sắc theo mã nghiệp vụ hoặc HTTP status.
 * @param {{ text: string|number, css?: string }} props
 */
export function Badge({ text, css }) {
  const cls = css || statusCss(text)
  return <span className={`badge ${cls}`}>{String(text ?? '—')}</span>
}

/**
 * Hộp thông báo kết quả thao tác (thành công hoặc lỗi).
 * @param {{ msg: { ok: boolean, text: string }|null, onClose?: ()=>void }} props
 */
export function Flash({ msg, onClose }) {
  if (!msg) return null
  return (
    <div className={`flash ${msg.ok ? 'ok' : 'err'}`} role="alert">
      <span>{msg.text}</span>
      {onClose && <button type="button" className="btn xs gray" onClick={onClose}>Đóng</button>}
    </div>
  )
}

/**
 * Khung nhãn + điều khiển nhập liệu chuẩn hóa.
 * @param {{ label?: string, children: React.ReactNode, style?: object }} props
 */
export function Field({ label, children, style }) {
  return (
    <div style={style}>
      {label && <label>{label}</label>}
      {children}
    </div>
  )
}

/**
 * Hộp thoại nổi (Modal) chuẩn Enterprise Design System.
 * @param {{ title: string, onClose: ()=>void, size?: ''|'wide'|'xl', children: React.ReactNode }} props
 */
export function Modal({ title, onClose, size = '', children }) {
  return (
    <div className="modal-bg" onClick={onClose}>
      <div className={`modal ${size}`} onClick={e => e.stopPropagation()}>
        <div className="modal-head">
          <h2>{title}</h2>
          <button type="button" className="btn gray sm" style={{ flex: 'none' }} onClick={onClose}>Đóng</button>
        </div>
        <div className="modal-body">
          {children}
        </div>
      </div>
    </div>
  )
}

/**
 * Thanh phân trang danh sách.
 * @param {{ page: number, total: number, pageSize: number, onPage: (p:number)=>void }} props
 */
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

/**
 * Cắt trang danh sách trên client một cách an toàn.
 * @template T
 * @param {T[]} items
 * @param {number} page
 * @param {number} [pageSize=12]
 */
export function paginateList(items, page, pageSize = 12) {
  const total = items.length
  const maxPage = Math.max(1, Math.ceil(total / pageSize))
  const safePage = Math.min(Math.max(1, page), maxPage)
  const slice = items.slice((safePage - 1) * pageSize, safePage * pageSize)
  return { slice, total, safePage }
}

/**
 * Popup Picker Modal tái sử dụng cho mọi khóa ngoại (Kho, Sản phẩm, Khách hàng, NNT, Tài khoản, Tuyến, Client...).
 * @param {{ title: string, placeholder?: string, columns: Array<{label: string, key?: string, get?: (r:any)=>any, render?: (r:any)=>React.ReactNode}>, loadItems: (q:string)=>Promise<any[]>, onSelect: (r:any)=>void, onClose: ()=>void }} props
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

/**
 * Ô nhập liệu kèm nút mở hộp chọn nhanh từ danh mục.
 * @param {{ value: string, onChange: (v:string)=>void, placeholder?: string, onPick: ()=>void, disabled?: boolean }} props
 */
export function PickerInput({ value, onChange, placeholder, onPick, disabled }) {
  return (
    <div className="picker-field">
      <input value={value} onChange={e => onChange(e.target.value)} placeholder={placeholder} disabled={disabled} />
      <button type="button" className="btn sm ghost" onClick={onPick} title="Chọn từ danh mục">Chọn…</button>
    </div>
  )
}
