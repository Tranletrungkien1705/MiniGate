/**
 * UiKit.jsx — Bộ thành phần UI dùng chung cho các trang nghiệp vụ MiniGate.
 */
import React, { useEffect, useState } from 'react'
import { downloadExportFile, statusCss } from '../api'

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
 * Bộ nút Xuất Excel (.xlsx) và In / Tải PDF tái sử dụng trên thanh công cụ từng bảng/màn hình.
 * @param {{ labelSuffix?: string }} props
 */
export function TableExportButtons({ labelSuffix = '' }) {
  const [busy, setBusy] = useState('')
  const run = async (type) => {
    if (busy) return
    setBusy(type)
    try {
      if (type === 'xlsx') await downloadExportFile('gateway.xlsx', 'minigate-gateway.xlsx')
      else await downloadExportFile('gateway.pdf', 'minigate-gateway-report.pdf')
    } catch (err) {
      alert(err?.message || 'Không thể xuất file')
    } finally {
      setBusy('')
    }
  }
  return (
    <div style={{ display: 'inline-flex', gap: 6, flexShrink: 0 }}>
      <button type="button" className="btn sm" style={{ background: '#0f766e', borderColor: '#0f766e' }} disabled={!!busy} onClick={() => run('xlsx')}>
        {busy === 'xlsx' ? 'Đang xuất...' : `Xuất Excel (.xlsx)${labelSuffix}`}
      </button>
      <button type="button" className="btn sm" style={{ background: '#0369a1', borderColor: '#0369a1' }} disabled={!!busy} onClick={() => run('pdf')}>
        {busy === 'pdf' ? 'Đang tạo...' : 'In / Tải PDF'}
      </button>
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
 * Thanh phân trang danh sách chuẩn 15 / 25 / 50 bản ghi mỗi trang.
 * @param {{ page: number, total: number, pageSize: number, onPage: (p:number)=>void, onPageSize?: (s:number)=>void }} props
 */
export function Pagination({ page, total, pageSize = 15, onPage, onPageSize }) {
  const totalPages = Math.max(1, Math.ceil(total / pageSize))
  return (
    <div className="pager">
      <div style={{ display: 'flex', alignItems: 'center', gap: 10, flexWrap: 'wrap' }}>
        <span className="muted">Trang <b>{page}</b> / {totalPages} · Tổng <b>{total}</b> bản ghi</span>
        {onPageSize && (
          <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, margin: 0, fontSize: 12, fontWeight: 500, textTransform: 'none', color: 'var(--text-muted)' }}>
            <span>Hiển thị</span>
            <select
              value={pageSize}
              onChange={e => onPageSize(Number(e.target.value))}
              style={{ width: 'auto', minWidth: 68, padding: '3px 8px', fontSize: 12 }}
              aria-label="Số dòng mỗi trang"
            >
              <option value={15}>15</option>
              <option value={25}>25</option>
              <option value={50}>50</option>
            </select>
            <span>dòng/trang</span>
          </label>
        )}
      </div>
      <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
        <button type="button" className="btn sm gray" disabled={page <= 1} onClick={() => onPage(page - 1)}>Trước</button>
        <button type="button" className="btn sm gray" disabled={page >= totalPages} onClick={() => onPage(page + 1)}>Sau</button>
      </div>
    </div>
  )
}

/**
 * Cắt trang danh sách trên client một cách an toàn.
 * @template T
 * @param {T[]} items
 * @param {number} page
 * @param {number} [pageSize=15]
 */
export function paginateList(items, page, pageSize = 15) {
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

/**
 * Ô nhập liệu kèm nút mở hộp chọn nhanh từ danh mục.
 */
export function PickerInput({ value, onChange, placeholder, onPick, disabled }) {
  return (
    <div className="picker-field">
      <input value={value} onChange={e => onChange(e.target.value)} placeholder={placeholder} disabled={disabled} />
      <button type="button" className="btn sm ghost" onClick={onPick} title="Chọn từ danh mục">Chọn…</button>
    </div>
  )
}
