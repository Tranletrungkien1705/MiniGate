import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, exportCurrentTable, fmtDateTime, fmtMoney, mgPost } from '../api'
import { Badge, Field, Flash, Modal, Pagination, PickerInput, PopupPickerModal, TableExportButtons, paginateList } from '../components/UiKit'
import { WorkflowStepper } from '../components/EnterprisePrimitives'
import { useVinaPageExport } from '../vinacore-ui'

export function DmsPage() {
  const [tab, setTab] = useState('orders') // orders | promos | deals | payments
  const [kindFilter, setKindFilter] = useState('')
  const [statusFilter, setStatusFilter] = useState('')
  const [q, setQ] = useState('')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [msg, setMsg] = useState(null)

  const [ordersSO, setOrdersSO] = useState([])
  const [ordersDL, setOrdersDL] = useState([])
  const [ordersSR, setOrdersSR] = useState([])
  const [promos, setPromos] = useState([])
  const [prices, setPrices] = useState([])
  const [deals, setDeals] = useState([])
  const [payments, setPayments] = useState([])
  const [showOrderModal, setShowOrderModal] = useState(false)
  const [showPaymentModal, setShowPaymentModal] = useState(false)
  const [detailModal, setDetailModal] = useState(null) // { kind: 'order'|'promo'|'deal'|'payment', data }

  // Quick deal form
  const [dealCust, setDealCust] = useState('Công ty TNHH Thịnh Phát')
  const [dealVal, setDealVal] = useState(35000000)
  const [dealRemark, setDealRemark] = useState('Cơ hội mở mới')

  const loadAll = async () => {
    try {
      const [so, dl, sr, prm, prc, pot, pmt] = await Promise.all([
        mgPost('/DMS/WA_Ord_OrderSO_Get', {}),
        mgPost('/DMS/WA_Ord_OrderDL_Get', {}),
        mgPost('/DMS/WA_Ord_OrderSR_Get', {}),
        mgPost('/DMS/WA_Prm_Promotion_Get', {}),
        mgPost('/DMS/WA_Mst_PrdPrice_Get', {}),
        mgPost('/LQDMS/WA_Mst_Customer_Potential_Search', {}),
        mgPost('/DMS/WA_Pmt_PaymentOrder_Get', {})
      ])
      setOrdersSO(so?.Lst_Ord_OrderSO || [])
      setOrdersDL(dl?.Lst_Ord_OrderDL || [])
      setOrdersSR(sr?.Lst_Ord_OrderSR || [])
      setPromos(prm?.Lst_Prm_Promotion || [])
      setPrices(prc?.Lst_Mst_PrdPrice || [])
      setDeals(pot?.Lst_Mst_Customer_Potential || [])
      setPayments(pmt?.Lst_Pmt_PaymentOrder || [])
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  useEffect(() => { loadAll() }, [])

  const allOrders = [
    ...ordersSO.map(o => ({ kind: 'SO', no: o.OrderSONoSys, cust: o.CustomerName || o.CustomerCodeSys, total: o.TotalValReceivables, paid: o.TotalValPmt, status: o.OrderStatus, created: o.CreateDTimeUTC, raw: o })),
    ...ordersDL.map(o => ({ kind: 'DL', no: o.OrderDLNoSys, cust: o.CustomerName || o.CustomerCodeSys, total: o.TotalValReceivables, paid: o.TotalValPmt, status: o.OrderStatus, created: o.CreateDTimeUTC, raw: o })),
    ...ordersSR.map(o => ({ kind: 'SR', no: o.OrderSRNoSys, cust: o.CustomerName || o.CustomerCodeSys, total: o.TotalValReceivables, paid: o.TotalValPmt, status: o.OrderStatus, created: o.CreateDTimeUTC, raw: o }))
  ].filter(o => {
    if (kindFilter && o.kind !== kindFilter) return false
    if (statusFilter && o.status !== statusFilter) return false
    if (q.trim() && !`${o.no} ${o.cust}`.toLowerCase().includes(q.trim().toLowerCase())) return false
    return true
  })

  const openOrderDetail = async (o) => {
    try {
      if (o.kind === 'SO') {
        const r = await mgPost('/DMS/WA_Ord_OrderSO_Get', { orderSONoSys: o.no })
        setDetailModal({ kind: 'order', orderKind: 'SO', header: r?.Lst_Ord_OrderSO?.[0] || o.raw, no: o.no, details: r?.Lst_Ord_OrderSODtl || [] })
      } else if (o.kind === 'DL') {
        const r = await mgPost('/DMS/WA_Ord_OrderDL_Get', { orderDLNoSys: o.no })
        setDetailModal({ kind: 'order', orderKind: 'DL', header: r?.Lst_Ord_OrderDL?.[0] || o.raw, no: o.no, details: r?.Lst_Ord_OrderDLDtl || [] })
      } else {
        const r = await mgPost('/DMS/WA_Ord_OrderSR_Get', { orderSRNoSys: o.no })
        setDetailModal({ kind: 'order', orderKind: 'SR', header: r?.Lst_Ord_OrderSR?.[0] || o.raw, no: o.no, details: r?.Lst_Ord_OrderSRDtl || [] })
      }
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const apprOrder = async (kind, no, appr) => {
    const map = {
      SO: ['/DMS/WA_Ord_OrderSO_Approve', 'orderSONoSys'],
      DL: ['/DMS/WA_Ord_OrderDL_Approve', 'orderDLNoSys'],
      SR: ['/DMS/WA_Ord_OrderSR_Approve', 'orderSRNoSys']
    }
    const [url, field] = map[kind]
    try {
      await mgPost(url, { [field]: no, FlagAppr: appr })
      setMsg({ ok: true, text: `Đã ${appr === '1' ? 'duyệt' : 'hủy'} đơn ${no}.` })
      loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const createDeal = async (e) => {
    e.preventDefault()
    try {
      await mgPost('/LQDMS/WA_Mst_Customer_Potential_Save', {
        Mst_Customer_Potential: { mc_CustomerName: dealCust, ValContractExpect: Number(dealVal) || 0, Remark: dealRemark, DealStatus: 'PENDING' }
      })
      setMsg({ ok: true, text: 'Đã tạo cơ hội kinh doanh mới.' }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const dealAction = async (url, dealCode, label) => {
    try {
      await mgPost(url, { Mst_Customer_Potential: { DealCode: dealCode }, dealCode })
      setMsg({ ok: true, text: `${label}: ${dealCode}` }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const processPayment = async (pmtNo) => {
    try {
      await mgPost('/DMS/WA_Pmt_PaymentOrder_Process', { pmtOrdNoSys: pmtNo })
      setMsg({ ok: true, text: `Đã xử lý thanh toán ${pmtNo}.` }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const activeList = tab === 'orders' ? allOrders : tab === 'promos' ? promos : tab === 'deals' ? deals : payments
  const { slice, total, safePage } = paginateList(activeList, page, pageSize)

  useVinaPageExport({
    title: tab === 'orders' ? 'Đơn hàng DMS & LQDMS (SO/DL/SR)'
      : tab === 'promos' ? 'Chương trình Khuyến mại DMS'
      : tab === 'deals' ? 'Cơ hội Kinh doanh LQDMS'
      : 'Lệnh Thanh toán DMS',
    onExportExcel: () => {
      if (tab === 'orders') return exportCurrentTable('xlsx', 'Đơn hàng DMS SO DL SR', ['Loại', 'Mã đơn hệ thống', 'Khách hàng', 'Phải thu', 'Đã thanh toán', 'Trạng thái'], allOrders.map(o => [o.kind, o.no, o.cust, o.total || 0, o.paid || 0, o.status]), 'DonHangDMS')
      if (tab === 'promos') return exportCurrentTable('xlsx', 'Chương trình Khuyến mại DMS', ['Mã KM', 'Tên chương trình', 'Từ ngày', 'Đến ngày', 'Trạng thái'], promos.map(p => [p.PrmCode, p.PrmName, p.DateStart, p.DateEnd, p.FlagActive === '1' ? 'ACTIVE' : 'OFF']), 'KhuyenMaiDMS')
      if (tab === 'deals') return exportCurrentTable('xlsx', 'Cơ hội Kinh doanh LQDMS', ['DealCode', 'Khách hàng', 'Giá trị dự kiến', 'Trạng thái', 'Ghi chú'], deals.map(d => [d.DealCode, d.mc_CustomerName, d.ValContractExpect || 0, d.DealStatus, d.Remark || '']), 'CoHoiLQDMS')
      return exportCurrentTable('xlsx', 'Lệnh Thanh toán DMS', ['Mã TT', 'Đơn hàng', 'Số tiền', 'Trạng thái'], payments.map(pm => [pm.PmtOrdNoSys, pm.OrderNoSys, pm.PmtVal || 0, pm.PmtStatus]), 'ThanhToanDMS')
    },
    onExportPdf: () => {
      if (tab === 'orders') return exportCurrentTable('pdf', 'ĐƠN HÀNG DMS & LQDMS (SO / DL / SR)', ['Loại', 'Mã đơn', 'Khách hàng', 'Phải thu', 'Đã TT', 'Trạng thái'], allOrders.map(o => [o.kind, o.no, o.cust, fmtMoney(o.total), fmtMoney(o.paid), o.status]))
      if (tab === 'promos') return exportCurrentTable('pdf', 'CHƯƠNG TRÌNH KHUYẾN MẠI DMS', ['Mã KM', 'Tên chương trình', 'Hiệu lực', 'Trạng thái'], promos.map(p => [p.PrmCode, p.PrmName, `${p.DateStart} -> ${p.DateEnd}`, p.FlagActive === '1' ? 'ACTIVE' : 'OFF']))
      if (tab === 'deals') return exportCurrentTable('pdf', 'CƠ HỘI KINH DOANH LQDMS', ['DealCode', 'Khách hàng', 'Giá trị dự kiến', 'Trạng thái', 'Ghi chú'], deals.map(d => [d.DealCode, d.mc_CustomerName, fmtMoney(d.ValContractExpect), d.DealStatus, d.Remark || '']))
      return exportCurrentTable('pdf', 'LỆNH THANH TOÁN DMS', ['Mã TT', 'Đơn hàng', 'Số tiền', 'Trạng thái'], payments.map(pm => [pm.PmtOrdNoSys, pm.OrderNoSys, fmtMoney(pm.PmtVal), pm.PmtStatus]))
    }
  }, [tab, allOrders, promos, deals, payments])

  return (
    <>
      <div className="toolbar">
        <div style={{ flex: 1 }}>
          <h1 style={{ margin: 0 }}>DMS &amp; LQDMS — Đơn hàng SO/DL/SR, Khuyến mại &amp; Thanh toán</h1>
          <div className="muted" style={{ fontSize: 12.5 }}>Quản lý đơn bán hàng, đại lý, trả hàng, chính sách khuyến mại, cơ hội kinh doanh và lệnh thanh toán</div>
        </div>
        <TableExportButtons />
        <button type="button" className="btn ghost" onClick={() => setShowPaymentModal(true)}>+ Tạo lệnh thanh toán</button>
        <button type="button" className="btn" onClick={() => setShowOrderModal(true)}>+ Tạo đơn hàng mới</button>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="grid kpis" style={{ marginBottom: 14 }}>
        <div className="kpi"><div className="v">{ordersSO.length} / {ordersDL.length} / {ordersSR.length}</div><div className="l">Đơn SO / DL / SR</div></div>
        <div className="kpi"><div className="v">{promos.length}</div><div className="l">Chương trình KM</div></div>
        <div className="kpi"><div className="v">{prices.length}</div><div className="l">Bảng giá sản phẩm</div></div>
        <div className="kpi"><div className="v">{deals.length}</div><div className="l">Cơ hội LQDMS</div></div>
        <div className="kpi"><div className="v">{payments.length}</div><div className="l">Lệnh thanh toán</div></div>
      </div>

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'orders' ? 'active' : ''}`} onClick={() => { setTab('orders'); setPage(1) }}>Đơn hàng ({allOrders.length})</button>
        <button type="button" className={`tab-btn ${tab === 'promos' ? 'active' : ''}`} onClick={() => { setTab('promos'); setPage(1) }}>Khuyến mại &amp; Bảng giá ({promos.length})</button>
        <button type="button" className={`tab-btn ${tab === 'deals' ? 'active' : ''}`} onClick={() => { setTab('deals'); setPage(1) }}>Cơ hội Deal ({deals.length})</button>
        <button type="button" className={`tab-btn ${tab === 'payments' ? 'active' : ''}`} onClick={() => { setTab('payments'); setPage(1) }}>Thanh toán ({payments.length})</button>
      </div>

      {tab === 'orders' && (
        <div className="card">
          <div className="row">
            <Field label="Tìm mã đơn / khách hàng"><input value={q} onChange={e => { setQ(e.target.value); setPage(1) }} placeholder="SO..., DL..., Tên KH..." /></Field>
            <Field label="Loại đơn" style={{ maxWidth: 160 }}>
              <select value={kindFilter} onChange={e => { setKindFilter(e.target.value); setPage(1) }}>
                <option value="">-- Tất cả --</option><option value="SO">SO</option><option value="DL">DL</option><option value="SR">SR</option>
              </select>
            </Field>
            <Field label="Trạng thái" style={{ maxWidth: 180 }}>
              <select value={statusFilter} onChange={e => { setStatusFilter(e.target.value); setPage(1) }}>
                <option value="">-- Tất cả --</option><option value="PENDING">PENDING</option><option value="APPROVE">APPROVE</option><option value="CANCEL">CANCEL</option>
              </select>
            </Field>
          </div>
        </div>
      )}

      {tab === 'deals' && (
        <form onSubmit={createDeal} className="card">
          <h2>Tạo Cơ hội Khách hàng tiềm năng (LQDMS)</h2>
          <div className="row">
            <Field label="Tên khách hàng"><input value={dealCust} onChange={e => setDealCust(e.target.value)} /></Field>
            <Field label="Giá trị dự kiến" style={{ maxWidth: 180 }}><input type="number" value={dealVal} onChange={e => setDealVal(e.target.value)} /></Field>
            <Field label="Ghi chú"><input value={dealRemark} onChange={e => setDealRemark(e.target.value)} /></Field>
            <button type="submit" className="btn" style={{ flex: 'none' }}>+ Tạo Deal</button>
          </div>
        </form>
      )}

      <div className="card" style={{ padding: 0 }}>
        <div className="table-wrap">
          {tab === 'orders' && (
            <table>
              <thead><tr><th>Loại</th><th>Mã đơn hệ thống</th><th>Khách hàng</th><th className="right">Phải thu</th><th className="right">Đã thanh toán</th><th>Trạng thái</th><th className="right">Thao tác</th></tr></thead>
              <tbody>
                {slice.map(o => (
                  <tr key={`${o.kind}-${o.no}`} className="clickable" onClick={() => openOrderDetail(o)}>
                    <td><Badge text={o.kind} css={o.kind === 'SO' ? 'primary' : o.kind === 'DL' ? 'info' : 'warning'} /></td>
                    <td><code>{o.no}</code></td>
                    <td style={{ fontWeight: 600 }}>{o.cust}</td>
                    <td className="right tnum">{fmtMoney(o.total)}</td>
                    <td className="right tnum" style={{ color: 'var(--success)' }}>{fmtMoney(o.paid)}</td>
                    <td><Badge text={o.status} /></td>
                    <td className="right nowrap" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => openOrderDetail(o)}>Chi tiết</button>{' '}
                      {o.status === 'PENDING' && (
                        <>
                          <button type="button" className="btn xs" onClick={() => apprOrder(o.kind, o.no, '1')}>Duyệt</button>{' '}
                          <button type="button" className="btn xs danger" onClick={() => apprOrder(o.kind, o.no, '0')}>Hủy</button>
                        </>
                      )}
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={7} className="muted">Chưa có đơn hàng.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'promos' && (
            <table>
              <thead><tr><th>Mã KM</th><th>Tên chương trình</th><th>Hiệu lực</th><th>Trạng thái</th><th className="right">Chi tiết</th></tr></thead>
              <tbody>
                {slice.map((p, i) => (
                  <tr key={i} className="clickable" onClick={() => setDetailModal({ kind: 'promo', data: p })}>
                    <td><code>{p.PrmCode}</code></td>
                    <td style={{ fontWeight: 600 }}>{p.PrmName}</td>
                    <td className="muted">{p.DateStart} → {p.DateEnd}</td>
                    <td><Badge text={p.FlagActive === '1' ? 'ACTIVE' : 'OFF'} /></td>
                    <td className="right" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => setDetailModal({ kind: 'promo', data: p })}>Chi tiết</button>
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={5} className="muted">Chưa có khuyến mại.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'deals' && (
            <table>
              <thead><tr><th>DealCode</th><th>Khách hàng</th><th className="right">Giá trị dự kiến</th><th>Trạng thái</th><th>Ghi chú</th><th className="right">Thao tác</th></tr></thead>
              <tbody>
                {slice.map(d => (
                  <tr key={d.DealCode} className="clickable" onClick={() => setDetailModal({ kind: 'deal', data: d })}>
                    <td><code>{d.DealCode}</code></td>
                    <td style={{ fontWeight: 600 }}>{d.mc_CustomerName}</td>
                    <td className="right tnum">{fmtMoney(d.ValContractExpect)}</td>
                    <td><Badge text={d.DealStatus} /></td>
                    <td className="muted">{d.Remark}</td>
                    <td className="right nowrap" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => setDetailModal({ kind: 'deal', data: d })}>Chi tiết</button>{' '}
                      {d.DealStatus === 'PENDING' && (
                        <>
                          <button type="button" className="btn xs" onClick={() => dealAction('/LQDMS/WA_Mst_Customer_Potential_Confirmed', d.DealCode, 'Đã xác nhận')}>Xác nhận</button>{' '}
                          <button type="button" className="btn xs danger" onClick={() => dealAction('/LQDMS/WA_Mst_Customer_Potential_Rejected', d.DealCode, 'Đã từ chối')}>Từ chối</button>
                        </>
                      )}
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={6} className="muted">Chưa có cơ hội kinh doanh.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'payments' && (
            <table>
              <thead><tr><th>Mã TT</th><th>Đơn hàng</th><th className="right">Số tiền</th><th>Trạng thái</th><th className="right">Thao tác</th></tr></thead>
              <tbody>
                {slice.map(pm => (
                  <tr key={pm.PmtOrdNoSys} className="clickable" onClick={() => setDetailModal({ kind: 'payment', data: pm })}>
                    <td><code>{pm.PmtOrdNoSys}</code></td>
                    <td><code>{pm.OrderNoSys}</code></td>
                    <td className="right tnum" style={{ fontWeight: 600 }}>{fmtMoney(pm.PmtVal)}</td>
                    <td><Badge text={pm.PmtStatus} /></td>
                    <td className="right nowrap" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => setDetailModal({ kind: 'payment', data: pm })}>Chi tiết</button>{' '}
                      {pm.PmtStatus === 'PENDING' && (
                        <button type="button" className="btn xs primary" onClick={() => processPayment(pm.PmtOrdNoSys)}>Xử lý TT</button>
                      )}
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={5} className="muted">Chưa có phiếu thanh toán.</td></tr>}
              </tbody>
            </table>
          )}
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={pageSize} onPage={setPage} onPageSize={(sz) => { setPageSize(sz); setPage(1) }} /></div>
      </div>

      {detailModal && (
        <DmsDetailModal
          detail={detailModal}
          prices={prices}
          onClose={() => setDetailModal(null)}
          onApproveOrder={async (kind, no, appr) => { await apprOrder(kind, no, appr); setDetailModal(null) }}
          onDealAction={async (url, code, lbl) => { await dealAction(url, code, lbl); setDetailModal(null) }}
          onProcessPayment={async (no) => { await processPayment(no); setDetailModal(null) }}
        />
      )}

      {showPaymentModal && (
        <DmsPaymentCreateModal
          orders={allOrders}
          onClose={() => setShowPaymentModal(false)}
          onSaved={(t) => { setShowPaymentModal(false); setMsg({ ok: true, text: t }); loadAll() }}
        />
      )}

      {showOrderModal && (
        <DmsOrderCreateModal onClose={() => setShowOrderModal(false)} onSaved={(t) => { setShowOrderModal(false); setMsg({ ok: true, text: t }); loadAll() }} />
      )}
    </>
  )
}

function DmsDetailModal({ detail, prices, onClose, onApproveOrder, onDealAction, onProcessPayment }) {
  if (detail.kind === 'order') {
    const h = detail.header || {}
    const details = detail.details || []
    return (
      <Modal title={`Chi tiết đơn hàng ${detail.orderKind}: ${detail.no}`} size="wide" onClose={onClose}>
        <div className="dl">
          <div className="dl-item"><span className="k">Mã đơn hàng</span><span className="v mono">{detail.no}</span></div>
          <div className="dl-item"><span className="k">Loại đơn</span><span className="v"><Badge text={detail.orderKind} css="info" /></span></div>
          <div className="dl-item"><span className="k">Khách hàng</span><span className="v">{h.CustomerName || h.CustomerCodeSys || '—'}</span></div>
          <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={h.OrderStatus} /></span></div>
          <div className="dl-item"><span className="k">Phải thu</span><span className="v tnum">{fmtMoney(h.TotalValReceivables)} đ</span></div>
          <div className="dl-item"><span className="k">Đã thanh toán</span><span className="v tnum" style={{ color: 'var(--ok)' }}>{fmtMoney(h.TotalValPmt)} đ</span></div>
        </div>
        <div className="section-h">Chi tiết dòng hàng ({details.length})</div>
        <div className="table-wrap" style={{ marginBottom: 12 }}>
          <table>
            <thead><tr><th>Mã SP</th><th>Tên sản phẩm</th><th>ĐVT</th><th className="right">SL đặt</th><th className="right">SL duyệt</th><th className="right">Đơn giá</th><th className="right">VAT %</th><th className="right">Thành tiền</th></tr></thead>
            <tbody>
              {details.map((d, i) => {
                const qty = Number(d.QtyAppr ?? d.QtyOrd) || 0
                const price = Number(d.UPAppr ?? d.UPOrd) || 0
                const vat = Number(d.VATRate) || 0
                const amt = Number(d.ValAfterDesc) || Math.round(qty * price * (1 + vat / 100))
                return (
                  <tr key={i}>
                    <td><code>{d.ProductCode}</code></td>
                    <td>{d.ProductName || d.mp_ProductName || '—'}</td>
                    <td>{d.UnitCode || 'CAI'}</td>
                    <td className="right tnum">{d.QtyOrd}</td>
                    <td className="right tnum">{d.QtyAppr ?? d.QtyOrd}</td>
                    <td className="right tnum">{fmtMoney(price)}</td>
                    <td className="right tnum">{vat}%</td>
                    <td className="right tnum" style={{ fontWeight: 600 }}>{fmtMoney(amt)}</td>
                  </tr>
                )
              })}
              {details.length === 0 && <tr><td colSpan={8} className="muted">Chưa có dòng sản phẩm.</td></tr>}
            </tbody>
          </table>
        </div>
        {h.OrderStatus === 'PENDING' && (
          <div className="modal-foot" style={{ margin: '12px -20px -18px' }}>
            <button type="button" className="btn danger sm" onClick={() => onApproveOrder(detail.orderKind, detail.no, '0')}>Hủy đơn</button>
            <button type="button" className="btn sm" onClick={() => onApproveOrder(detail.orderKind, detail.no, '1')}>Duyệt đơn hàng</button>
          </div>
        )}
      </Modal>
    )
  }

  if (detail.kind === 'promo') {
    const p = detail.data
    return (
      <Modal title={`Chi tiết khuyến mại: ${p.PrmCode}`} size="wide" onClose={onClose}>
        <div className="dl">
          <div className="dl-item"><span className="k">Mã chương trình</span><span className="v mono">{p.PrmCode}</span></div>
          <div className="dl-item"><span className="k">Tên chương trình</span><span className="v">{p.PrmName}</span></div>
          <div className="dl-item"><span className="k">Thời gian áp dụng</span><span className="v">{p.DateStart} → {p.DateEnd}</span></div>
          <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={p.FlagActive === '1' ? 'ACTIVE' : 'OFF'} /></span></div>
          <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Mô tả</span><span className="v">{p.PrmDesc || p.Remark || '—'}</span></div>
        </div>
        <div className="section-h">Bảng giá sản phẩm áp dụng ({prices.length})</div>
        <div className="table-wrap">
          <table>
            <thead><tr><th>Mã bảng giá</th><th>Tên bảng giá</th><th>Sản phẩm</th><th className="right">Đơn giá</th></tr></thead>
            <tbody>
              {prices.slice(0, 12).map((pr, i) => (
                <tr key={i}><td><code>{pr.PrdPriceCode || pr.PriceCode}</code></td><td>{pr.PrdPriceName || '—'}</td><td><code>{pr.ProductCode || '—'}</code></td><td className="right tnum">{fmtMoney(pr.UP || pr.UPSell || 0)}</td></tr>
              ))}
              {prices.length === 0 && <tr><td colSpan={4} className="muted">Chưa có dòng bảng giá.</td></tr>}
            </tbody>
          </table>
        </div>
      </Modal>
    )
  }

  if (detail.kind === 'deal') {
    const d = detail.data
    return (
      <Modal title={`Chi tiết Cơ hội kinh doanh: ${d.DealCode}`} size="wide" onClose={onClose}>
        <div className="dl">
          <div className="dl-item"><span className="k">Mã cơ hội</span><span className="v mono">{d.DealCode}</span></div>
          <div className="dl-item"><span className="k">Khách hàng tiềm năng</span><span className="v">{d.mc_CustomerName}</span></div>
          <div className="dl-item"><span className="k">Giá trị dự kiến</span><span className="v tnum">{fmtMoney(d.ValContractExpect)} đ</span></div>
          <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={d.DealStatus} /></span></div>
          <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Ghi chú</span><span className="v">{d.Remark || '—'}</span></div>
        </div>
        {d.DealStatus === 'PENDING' && (
          <div className="modal-foot" style={{ margin: '12px -20px -18px' }}>
            <button type="button" className="btn danger sm" onClick={() => onDealAction('/LQDMS/WA_Mst_Customer_Potential_Rejected', d.DealCode, 'Đã từ chối')}>Từ chối</button>
            <button type="button" className="btn sm" onClick={() => onDealAction('/LQDMS/WA_Mst_Customer_Potential_Confirmed', d.DealCode, 'Đã xác nhận')}>Xác nhận cơ hội</button>
          </div>
        )}
      </Modal>
    )
  }

  const pm = detail.data
  return (
    <Modal title={`Chi tiết Lệnh thanh toán: ${pm.PmtOrdNoSys}`} onClose={onClose}>
      <div className="dl">
        <div className="dl-item"><span className="k">Mã thanh toán</span><span className="v mono">{pm.PmtOrdNoSys}</span></div>
        <div className="dl-item"><span className="k">Đơn hàng tham chiếu</span><span className="v mono">{pm.OrderNoSys}</span></div>
        <div className="dl-item"><span className="k">Số tiền thanh toán</span><span className="v tnum">{fmtMoney(pm.PmtVal)} đ</span></div>
        <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={pm.PmtStatus} /></span></div>
        <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Ghi chú</span><span className="v">{pm.Remark || '—'}</span></div>
      </div>
      {pm.PmtStatus === 'PENDING' && (
        <div className="modal-foot" style={{ margin: '12px -20px -18px' }}>
          <button type="button" className="btn primary sm" onClick={() => onProcessPayment(pm.PmtOrdNoSys)}>Xác nhận xử lý thanh toán</button>
        </div>
      )}
    </Modal>
  )
}

function DmsPaymentCreateModal({ orders, onClose, onSaved }) {
  const [orderNo, setOrderNo] = useState(orders[0]?.no || '')
  const [amount, setAmount] = useState(orders[0]?.total || 1000000)
  const [remark, setRemark] = useState('Thanh toán đơn hàng')
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (e) => {
    e.preventDefault()
    if (!orderNo.trim() || Number(amount) <= 0) { setErr('Cần nhập mã đơn hàng và số tiền > 0.'); return }
    setSaving(true); setErr('')
    try {
      const r = await mgPost('/DMS/WA_Pmt_PaymentOrder_Save', {
        Pmt_PaymentOrder: { OrderNoSys: orderNo.trim(), PmtVal: Number(amount), PmtStatus: 'PENDING', Remark: remark.trim() }
      })
      onSaved(`Đã tạo lệnh thanh toán ${r?.Lst_Pmt_PaymentOrder?.[0]?.PmtOrdNoSys || ''}`)
    } catch (ex) { setErr(ex.message) } finally { setSaving(false) }
  }

  return (
    <Modal title="Tạo Lệnh thanh toán mới" onClose={onClose}>
      {err && <Flash msg={{ ok: false, text: err }} />}
      <form onSubmit={submit}>
        <Field label="Mã đơn hàng hệ thống" style={{ marginBottom: 10 }}>
          {orders.length > 0 ? (
            <select value={orderNo} onChange={e => {
              setOrderNo(e.target.value)
              const found = orders.find(o => o.no === e.target.value)
              if (found) setAmount(found.total || 1000000)
            }}>
              {orders.map(o => <option key={o.no} value={o.no}>{o.no} — {o.cust} ({fmtMoney(o.total)} đ)</option>)}
            </select>
          ) : (
            <input value={orderNo} onChange={e => setOrderNo(e.target.value)} placeholder="SO..." />
          )}
        </Field>
        <Field label="Số tiền thanh toán (VNĐ)" style={{ marginBottom: 10 }}>
          <input type="number" min={1} value={amount} onChange={e => setAmount(e.target.value)} />
        </Field>
        <Field label="Ghi chú" style={{ marginBottom: 12 }}>
          <input value={remark} onChange={e => setRemark(e.target.value)} />
        </Field>
        <div className="modal-foot" style={{ margin: '12px -20px -18px' }}>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Tạo lệnh thanh toán'}</button>
        </div>
      </form>
    </Modal>
  )
}

function DmsOrderCreateModal({ onClose, onSaved }) {
  const [kind, setKind] = useState('SO')
  const [custCode, setCustCode] = useState('CUS001')
  const [custName, setCustName] = useState('Gara Ô tô Thành Công')
  const [lines, setLines] = useState([{ ProductCode: 'PRD001', ProductName: 'Lọc dầu động cơ Hyundai chính hãng', UnitCode: 'CAI', Qty: 3, Price: 185000, VATRate: 10 }])
  const [prmResult, setPrmResult] = useState(null)
  const [picker, setPicker] = useState(null) // { type: 'cust' | 'prod', idx?: number }
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const calcPrm = async () => {
    try {
      const r = await mgPost('/DMS/WA_Ord_Order_CalcPrm', {
        Ord_Order: { CustomerCodeSys: custCode, OrderType: kind },
        Lst_Ord_OrderDtl: lines.map(l => ({ ProductCode: l.ProductCode, Qty: Number(l.Qty), UnitPrice: Number(l.Price), VATRate: Number(l.VATRate) }))
      })
      setPrmResult(r)
    } catch (ex) { setErr(ex.message) }
  }

  const save = async (e) => {
    e.preventDefault()
    setSaving(true); setErr('')
    try {
      if (kind === 'SO') {
        const res = await mgPost('/DMS/WA_Ord_OrderSO_Save', {
          Ord_OrderSO: { CustomerCodeSys: custCode, CustomerName: custName, OrderType: 'SO', OrderStatus: 'PENDING' },
          Lst_Ord_OrderSODtl: lines.map(l => ({ ProductCode: l.ProductCode, ProductName: l.ProductName, UnitCode: l.UnitCode, QtyOrd: Number(l.Qty), QtyAppr: Number(l.Qty), UPOrd: Number(l.Price), UPAppr: Number(l.Price), VATRate: Number(l.VATRate) }))
        })
        onSaved(`Đã lưu đơn SO ${res?.Lst_Ord_OrderSO?.[0]?.OrderSONoSys || ''}`)
      } else if (kind === 'DL') {
        const res = await mgPost('/DMS/WA_Ord_OrderDL_Save', {
          Ord_OrderDL: { CustomerCodeSys: custCode, CustomerName: custName, OrderType: 'DL', OrderStatus: 'PENDING' },
          Lst_Ord_OrderDLDtl: lines.map(l => ({ ProductCode: l.ProductCode, ProductName: l.ProductName, UnitCode: l.UnitCode, QtyOrd: Number(l.Qty), QtyAppr: Number(l.Qty), UPOrd: Number(l.Price), UPAppr: Number(l.Price), VATRate: Number(l.VATRate) }))
        })
        onSaved(`Đã lưu đơn DL ${res?.Lst_Ord_OrderDL?.[0]?.OrderDLNoSys || ''}`)
      } else {
        const res = await mgPost('/DMS/WA_Ord_OrderSR_Save', {
          Ord_OrderSR: { CustomerCodeSys: custCode, CustomerName: custName, OrderType: 'SR', OrderStatus: 'PENDING' },
          Lst_Ord_OrderSRDtl: lines.map(l => ({ ProductCode: l.ProductCode, ProductName: l.ProductName, UnitCode: l.UnitCode, QtyOrd: Number(l.Qty), QtyAppr: Number(l.Qty), UPOrd: Number(l.Price), UPAppr: Number(l.Price), VATRate: Number(l.VATRate) }))
        })
        onSaved(`Đã lưu đơn SR ${res?.Lst_Ord_OrderSR?.[0]?.OrderSRNoSys || ''}`)
      }
    } catch (ex) { setErr(ex.message) } finally { setSaving(false) }
  }

  const total = lines.reduce((s, l) => s + (Number(l.Qty) || 0) * (Number(l.Price) || 0) * (1 + (Number(l.VATRate) || 0) / 100), 0)

  return (
    <Modal title="Lập Đơn hàng DMS (Multi-line + Picker + Tính KM)" size="xl" onClose={onClose}>
      {err && <Flash msg={{ ok: false, text: err }} />}
      <form onSubmit={save}>
        <div className="row" style={{ marginBottom: 12 }}>
          <Field label="Loại đơn hàng" style={{ maxWidth: 160 }}>
            <select value={kind} onChange={e => setKind(e.target.value)}>
              <option value="SO">SO — Đơn bán</option>
              <option value="DL">DL — Đơn đại lý</option>
              <option value="SR">SR — Đơn trả hàng</option>
            </select>
          </Field>
          <Field label="Khách hàng (Picker)">
            <PickerInput value={custCode} onChange={setCustCode} onPick={() => setPicker({ type: 'cust' })} />
          </Field>
          <Field label="Tên khách hàng">
            <input value={custName} onChange={e => setCustName(e.target.value)} />
          </Field>
        </div>

        <div className="toolbar" style={{ marginBottom: 8 }}>
          <b style={{ flex: 1 }}>Dòng hàng hóa</b>
          <button type="button" className="btn sm gray" onClick={calcPrm}>Tính khuyến mại (CalcPrm)</button>
          <button type="button" className="btn sm ghost" onClick={() => setLines([...lines, { ProductCode: '', ProductName: '', UnitCode: 'CAI', Qty: 1, Price: 100000, VATRate: 10 }])}>+ Thêm dòng</button>
        </div>
        <div className="table-wrap" style={{ marginBottom: 12 }}>
          <table>
            <thead><tr><th>Mã SP (Picker)</th><th>Tên sản phẩm</th><th style={{ width: 90 }}>SL</th><th style={{ width: 120 }}>Đơn giá</th><th style={{ width: 80 }}>VAT %</th><th className="right">Thành tiền</th><th></th></tr></thead>
            <tbody>
              {lines.map((l, i) => (
                <tr key={i}>
                  <td style={{ minWidth: 170 }}><PickerInput value={l.ProductCode} onChange={v => setLines(ls => ls.map((x, idx) => idx === i ? { ...x, ProductCode: v } : x))} onPick={() => setPicker({ type: 'prod', idx: i })} /></td>
                  <td><input value={l.ProductName} onChange={e => setLines(ls => ls.map((x, idx) => idx === i ? { ...x, ProductName: e.target.value } : x))} /></td>
                  <td><input type="number" min={1} value={l.Qty} onChange={e => setLines(ls => ls.map((x, idx) => idx === i ? { ...x, Qty: e.target.value } : x))} /></td>
                  <td><input type="number" min={0} value={l.Price} onChange={e => setLines(ls => ls.map((x, idx) => idx === i ? { ...x, Price: e.target.value } : x))} /></td>
                  <td><input type="number" min={0} value={l.VATRate} onChange={e => setLines(ls => ls.map((x, idx) => idx === i ? { ...x, VATRate: e.target.value } : x))} /></td>
                  <td className="right"><b>{fmtMoney(Number(l.Qty) * Number(l.Price) * (1 + Number(l.VATRate) / 100))}</b></td>
                  <td><button type="button" className="btn xs danger" disabled={lines.length <= 1} onClick={() => setLines(lines.filter((_, idx) => idx !== i))}>Xóa</button></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        {prmResult && <Flash msg={{ ok: true, text: `Kết quả CalcPrm: ${JSON.stringify(prmResult).slice(0, 220)}` }} />}
        <div className="toolbar" style={{ marginBottom: 0 }}>
          <div style={{ flex: 1 }}>Tổng thanh toán dự kiến: <b>{fmtMoney(Math.round(total))} đ</b></div>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu đơn hàng'}</button>
        </div>
      </form>

      {picker?.type === 'cust' && (
        <PopupPickerModal
          title="Chọn Khách hàng DMS"
          columns={[{ label: 'Mã hệ thống', key: 'CustomerCodeSys' }, { label: 'Tên khách hàng', key: 'CustomerName' }, { label: 'SĐT', key: 'CustomerPhoneNo' }]}
          loadItems={async () => (await mgPost('/DMS/WA_Mst_Customer_Get', {}))?.Lst_Mst_Customer || []}
          onSelect={c => { setCustCode(c.CustomerCodeSys || c.CustomerCode); setCustName(c.CustomerName || ''); setPicker(null) }}
          onClose={() => setPicker(null)}
        />
      )}
      {picker?.type === 'prod' && (
        <PopupPickerModal
          title="Chọn Sản phẩm"
          columns={[{ label: 'Mã SP', key: 'ProductCode' }, { label: 'Tên sản phẩm', key: 'ProductName' }, { label: 'Giá bán', key: 'UPSell' }]}
          loadItems={async () => (await mgPost('/Inventory/WA_Mst_Product_Get', {}))?.Lst_Mst_Product || []}
          onSelect={p => {
            setLines(ls => ls.map((x, idx) => idx === picker.idx ? { ...x, ProductCode: p.ProductCode, ProductName: p.ProductName, Price: p.UPSell || p.UPBuy || 100000 } : x))
            setPicker(null)
          }}
          onClose={() => setPicker(null)}
        />
      )}
    </Modal>
  )
}

export function QContractPage() {
  const [contracts, setContracts] = useState([])
  const [partiesMap, setPartiesMap] = useState({})
  const [sendHists, setSendHists] = useState([])
  const [q, setQ] = useState('')
  const [status, setStatus] = useState('')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [showCreate, setShowCreate] = useState(false)
  const [detailModal, setDetailModal] = useState(null)
  const [emailPreview, setEmailPreview] = useState(null)
  const [msg, setMsg] = useState(null)

  const openPartnerEmail = async (contractCode) => {
    try {
      const res = await api.partnerEmailPreview(contractCode)
      setEmailPreview(res.data)
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const openContractDetail = async (c) => {
    try {
      const r = await mgPost('/QContract/WA_Contract_Contract_Get', { contractCode: c.ContractCode })
      setDetailModal({
        contract: r?.Lst_Contract_Contract?.[0] || c,
        details: r?.Lst_Contract_ContractDtl || [],
        parties: r?.Lst_Contract_ContractParty || [],
        checkers: r?.Lst_Contract_Checker || [],
        files: r?.Lst_Contract_ContractFiles || [],
        tbodies: r?.Lst_Contract_ContractTBody || [],
        hists: r?.Lst_Contract_Contract_HistAction || []
      })
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const loadAll = async () => {
    try {
      const [c, h] = await Promise.all([
        mgPost('/QContract/WA_Contract_Contract_Get', { contractKeyword: q || undefined, contractStatus: status || undefined }),
        mgPost('/QContract/WA_Contract_SendHist_Get', {})
      ])
      setContracts(c?.Lst_Contract_Contract || [])
      const map = {}
      for (const p of (c?.Lst_Contract_ContractParty || [])) {
        if (!map[p.ContractCode]) map[p.ContractCode] = []
        map[p.ContractCode].push(p)
      }
      setPartiesMap(map)
      setSendHists(h?.Lst_Contract_SendHist || [])
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }
  useEffect(() => { loadAll() }, [])

  const act = async (url, payload, text) => {
    try { await mgPost(url, payload); setMsg({ ok: true, text }); loadAll() } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const { slice, total, safePage } = paginateList(contracts, page, pageSize)

  useVinaPageExport({
    title: 'Danh sách Hợp đồng Điện tử QContract',
    onExportExcel: () => exportCurrentTable('xlsx', 'Danh sách Hợp đồng Điện tử QContract', ['Mã HĐ', 'Số hiệu', 'Tên hợp đồng', 'Loại', 'Giá trị', 'Tiền tệ', 'Trạng thái'], contracts.map(c => [c.ContractCode, c.ContractNo, c.ContractName, c.ContractType, c.ValContract || 0, c.CurrencyCode || 'VND', c.ContractStatus]), 'HopDongQContract'),
    onExportPdf: () => exportCurrentTable('pdf', 'DANH SÁCH HỢP ĐỒNG ĐIỆN TỬ QCONTRACT', ['Mã HĐ', 'Số hiệu', 'Tên hợp đồng', 'Loại', 'Giá trị', 'Trạng thái'], contracts.map(c => [c.ContractCode, c.ContractNo, c.ContractName, c.ContractType, fmtMoney(c.ValContract), c.ContractStatus]))
  }, [contracts])

  return (
    <>
      <div className="toolbar">
        <div style={{ flex: 1 }}>
          <h1 style={{ margin: 0 }}>QContract — Hợp đồng điện tử, Kiểm duyệt &amp; Ký số</h1>
          <div className="muted" style={{ fontSize: 12.5 }}>Quản lý vòng đời hợp đồng điện tử, kiểm duyệt nội dung, ký số đối tác và lịch sử gửi thông báo</div>
        </div>
        <TableExportButtons />
        <Link to="/screens?tab=email" className="btn ghost">Mẫu Email Đối tác</Link>
        <button type="button" className="btn" onClick={() => setShowCreate(true)}>+ Lập hợp đồng mới</button>
      </div>
      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="card">
        <div className="row">
          <Field label="Tìm mã / số / tên hợp đồng"><input value={q} onChange={e => setQ(e.target.value)} placeholder="HD2026..." /></Field>
          <Field label="Trạng thái" style={{ maxWidth: 190 }}>
            <select value={status} onChange={e => setStatus(e.target.value)}>
              <option value="">-- Tất cả --</option>
              <option value="PENDING">PENDING</option>
              <option value="WAITCHECK">WAITCHECK</option>
              <option value="APPROVED">APPROVED</option>
              <option value="SIGNED">SIGNED</option>
              <option value="FINISHED">FINISHED</option>
              <option value="CANCEL">CANCEL</option>
            </select>
          </Field>
          <button type="button" className="btn" style={{ flex: 'none' }} onClick={() => { setPage(1); loadAll() }}>Lọc</button>
        </div>
      </div>

      <div className="card" style={{ padding: 0 }}>
        <div className="table-wrap">
          <table>
            <thead><tr><th>Mã HĐ</th><th>Số hiệu / Tên hợp đồng</th><th>Loại</th><th className="right">Giá trị</th><th>Trạng thái</th><th className="right">Quy trình ESign</th></tr></thead>
            <tbody>
              {slice.map(c => {
                const defaultPartyCode = partiesMap[c.ContractCode]?.[0]?.PartyCode || 'PARTY_B'
                return (
                  <tr key={c.ContractCode} className="clickable" onClick={() => openContractDetail(c)}>
                    <td><code>{c.ContractCode}</code></td>
                    <td><b>{c.ContractNo}</b><div className="muted" style={{ fontSize: 12 }}>{c.ContractName}</div></td>
                    <td><span className="pill">{c.ContractType}</span></td>
                    <td className="right tnum">{fmtMoney(c.ValContract)} {c.CurrencyCode}</td>
                    <td><Badge text={c.ContractStatus} /></td>
                    <td className="right nowrap" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => openContractDetail(c)}>Chi tiết</button>{' '}
                      {(c.ContractStatus === 'PENDING' || c.ContractStatus === 'WAITCHECK') && (
                        <button type="button" className="btn xs ghost" onClick={() => act('/QContract/WA_Contract_Checker_Accept', { Contract_Checker: { ContractCode: c.ContractCode, UserCode: c.UserCodeCreate || 'kien' } }, `Đã duyệt kiểm tra ${c.ContractCode}`)}>Duyệt kiểm tra</button>
                      )}{' '}
                      {(c.ContractStatus === 'PENDING' || c.ContractStatus === 'WAITCHECK' || c.ContractStatus === 'APPROVED') && (
                        <button type="button" className="btn xs primary" onClick={() => act('/QContract/WA_Contract_Sign', { ContractModel: { ContractCode: c.ContractCode, ContractFileVersion: c.ContractFileVersion || 'v2' } }, `Đã ký số ${c.ContractCode}`)}>Ký số</button>
                      )}{' '}
                      <button type="button" className="btn xs ghost" onClick={() => openPartnerEmail(c.ContractCode)}>Mẫu Email ĐT</button>{' '}
                      <button type="button" className="btn xs gray" onClick={() => act('/QContract/WA_Contract_SendMail', { contractCode: c.ContractCode }, `Đã gửi email thông báo ${c.ContractCode}`)}>Gửi mail</button>{' '}
                      {c.ContractStatus !== 'CANCEL' && c.ContractStatus !== 'SIGNED' && c.ContractStatus !== 'FINISHED' && (
                        <button type="button" className="btn xs danger" onClick={() => act('/QContract/WA_Contract_ContractParty_Cancel', { Contract_ContractParty: { ContractCode: c.ContractCode, PartyCode: defaultPartyCode, Remark: 'Hủy hợp đồng' } }, `Đã hủy ${c.ContractCode}`)}>Hủy</button>
                      )}
                    </td>
                  </tr>
                )
              })}
              {slice.length === 0 && <tr><td colSpan={6} className="muted">Chưa có hợp đồng.</td></tr>}
            </tbody>
          </table>
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={pageSize} onPage={setPage} onPageSize={(sz) => { setPageSize(sz); setPage(1) }} /></div>
      </div>

      {sendHists.length > 0 && (
        <div className="card" style={{ padding: 0 }}>
          <h2 style={{ padding: '14px 16px 0' }}>Lịch sử gửi thông báo hợp đồng ({sendHists.length})</h2>
          <div className="table-wrap">
            <table>
              <thead><tr><th>ContractCode</th><th>Bên nhận</th><th>Kênh</th><th>Địa chỉ nhận</th><th>Thời gian</th></tr></thead>
              <tbody>
                {sendHists.slice(0, 10).map((h, i) => (
                  <tr key={i}><td><code>{h.ContractCode}</code></td><td>{h.PartyName} ({h.PartyCode})</td><td><Badge text={h.ChannelType} css="info" /></td><td>{h.InfoReceive}</td><td className="muted">{h.DTimeSend}</td></tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {detailModal && (
        <ContractDetailModal
          data={detailModal}
          onClose={() => setDetailModal(null)}
          onAction={async (url, payload, text) => {
            await act(url, payload, text)
            openContractDetail(detailModal.contract)
          }}
          onOpenEmail={(code) => { setDetailModal(null); openPartnerEmail(code) }}
        />
      )}

      {showCreate && (
        <ContractCreateModal onClose={() => setShowCreate(false)} onSaved={t => { setShowCreate(false); setMsg({ ok: true, text: t }); loadAll() }} />
      )}

      {emailPreview && (
        <Modal title={`Mẫu Email gửi đối tác — ${emailPreview.contractNo || emailPreview.contractCode}`} size="wide" onClose={() => setEmailPreview(null)}>
          <div className="muted" style={{ marginBottom: 10, display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: 8 }}>
            <span>Xem trước nội dung email hướng dẫn nhận và ký hợp đồng gửi đối tác (React SPA)</span>
            <div style={{ display: 'flex', gap: 8 }}>
              <Link to={`/screens?tab=email&contractCode=${encodeURIComponent(emailPreview.contractCode)}`} onClick={() => setEmailPreview(null)} className="btn xs ghost">Mở trong Cổng SPA ↗</Link>
            </div>
          </div>
          <div className="dl">
            <div className="dl-item"><span className="k">Đối tác nhận</span><span className="v">{emailPreview.customerName}</span></div>
            <div className="dl-item"><span className="k">Email đối tác</span><span className="v">{emailPreview.partnerEmail || '—'}</span></div>
            <div className="dl-item"><span className="k">Tiêu đề Email</span><span className="v">{emailPreview.subject}</span></div>
          </div>
          <div style={{ border: '1px solid var(--border)', borderRadius: 10, overflow: 'hidden', marginBottom: 14 }}
            dangerouslySetInnerHTML={{ __html: emailPreview.htmlBody }} />
          <div className="right" style={{ display: 'flex', justifyContent: 'flex-end', gap: 8 }}>
            <button type="button" className="btn gray" onClick={() => setEmailPreview(null)}>Đóng</button>
            <button type="button" className="btn primary" onClick={async () => {
              await act('/QContract/WA_Contract_SendMail', { contractCode: emailPreview.contractCode }, `Đã gửi Email đối tác (${emailPreview.contractCode})`)
              setEmailPreview(null)
            }}>Gửi Email đối tác ngay</button>
          </div>
        </Modal>
      )}
    </>
  )
}

function ContractDetailModal({ data, onClose, onAction, onOpenEmail }) {
  const { contract: c, parties = [], checkers = [], files = [], tbodies = [], hists = [] } = data
  const stepIdx = c.ContractStatus === 'FINISHED' ? 4 : c.ContractStatus === 'SIGNED' ? 3 : c.ContractStatus === 'APPROVED' ? 2 : c.ContractStatus === 'WAITCHECK' ? 1 : 0

  return (
    <Modal title={`Hợp đồng điện tử: ${c.ContractNo || c.ContractCode}`} size="xl" onClose={onClose}>
      <WorkflowStepper steps={['Khởi tạo', 'Chờ kiểm tra', 'Đã duyệt', 'Đã ký số', 'Hoàn tất']} currentIdx={stepIdx} />

      <div className="dl">
        <div className="dl-item"><span className="k">Mã hợp đồng</span><span className="v mono">{c.ContractCode}</span></div>
        <div className="dl-item"><span className="k">Số hiệu HĐ</span><span className="v">{c.ContractNo || '—'}</span></div>
        <div className="dl-item"><span className="k">Tên hợp đồng</span><span className="v">{c.ContractName}</span></div>
        <div className="dl-item"><span className="k">Loại &amp; Giá trị</span><span className="v tnum">{c.ContractType} · {fmtMoney(c.ValContract)} {c.CurrencyCode}</span></div>
        <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={c.ContractStatus} /></span></div>
        <div className="dl-item"><span className="k">Người tạo / Ngày tạo</span><span className="v">{c.UserCodeCreate || c.CreateBy || '—'} · {fmtDateTime(c.CreateDTimeUTC)}</span></div>
      </div>

      <div className="section-h">Các bên ký kết ({parties.length})</div>
      <div className="table-wrap" style={{ marginBottom: 12 }}>
        <table>
          <thead><tr><th>Mã bên</th><th>Tên đối tác</th><th>Email</th><th>Trạng thái ký</th><th>Thời gian ký</th><th className="right">Thao tác</th></tr></thead>
          <tbody>
            {parties.map((p, i) => (
              <tr key={i}>
                <td><code>{p.PartyCode}</code></td>
                <td style={{ fontWeight: 600 }}>{p.CustomerName || '—'}</td>
                <td className="muted">{p.CustomerEmail || '—'}</td>
                <td><Badge text={p.ContractPartyStatus || 'PENDING'} /></td>
                <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(p.SignDTimeUTC)}</td>
                <td className="right">
                  {c.ContractStatus !== 'CANCEL' && c.ContractStatus !== 'SIGNED' && c.ContractStatus !== 'FINISHED' && (
                    <button type="button" className="btn xs danger" onClick={() => onAction('/QContract/WA_Contract_ContractParty_Cancel', { Contract_ContractParty: { ContractCode: c.ContractCode, PartyCode: p.PartyCode, Remark: 'Hủy bên ký' } }, `Đã hủy bên ${p.PartyCode}`)}>Hủy bên này</button>
                  )}
                </td>
              </tr>
            ))}
            {parties.length === 0 && <tr><td colSpan={6} className="muted">Chưa có bên ký nào được khai báo.</td></tr>}
          </tbody>
        </table>
      </div>

      <div className="grid" style={{ gridTemplateColumns: '1fr 1fr', marginBottom: 12 }}>
        <div>
          <div className="section-h" style={{ marginTop: 0 }}>Người kiểm duyệt ({checkers.length})</div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>STT</th><th>Tài khoản</th><th>Trạng thái</th><th>Thời gian</th></tr></thead>
              <tbody>
                {checkers.map((ch, i) => (
                  <tr key={i}>
                    <td>{ch.Idx || i + 1}</td>
                    <td><code>{ch.UserCode}</code></td>
                    <td><Badge text={ch.FlagCheck === '1' ? 'Đã duyệt' : 'Chờ duyệt'} css={ch.FlagCheck === '1' ? 'success' : 'warning'} /></td>
                    <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(ch.CheckDTimeUTC)}</td>
                  </tr>
                ))}
                {checkers.length === 0 && <tr><td colSpan={4} className="muted">Không có người kiểm duyệt.</td></tr>}
              </tbody>
            </table>
          </div>
        </div>
        <div>
          <div className="section-h" style={{ marginTop: 0 }}>Tài liệu &amp; Tệp đính kèm ({files.length + tbodies.length})</div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Tên tài liệu / Phiên bản</th><th>Loại</th><th>Đường dẫn</th></tr></thead>
              <tbody>
                {files.map((f, i) => (
                  <tr key={`f-${i}`}><td>{f.ContractFileName || f.FileName || 'Tài liệu HĐ'}</td><td><Badge text={f.FileType || 'PDF'} css="info" /></td><td className="muted mono" style={{ fontSize: 11.5 }}>{f.ContractFilePath || f.FilePath || '—'}</td></tr>
                ))}
                {tbodies.map((t, i) => (
                  <tr key={`t-${i}`}><td>Nội dung văn bản ({t.Version || 'v1'})</td><td><Badge text="HTML/PDF" css="secondary" /></td><td className="muted">{String(t.TBody || '').slice(0, 50) || '—'}</td></tr>
                ))}
                {files.length === 0 && tbodies.length === 0 && <tr><td colSpan={3} className="muted">Chưa có tệp PDF đính kèm.</td></tr>}
              </tbody>
            </table>
          </div>
        </div>
      </div>

      {hists.length > 0 && (
        <>
          <div className="section-h">Lịch sử thao tác ({hists.length})</div>
          <div className="table-wrap" style={{ marginBottom: 12 }}>
            <table>
              <thead><tr><th>Phiên bản</th><th>Người thực hiện</th><th>Hành động</th><th>Mô tả</th><th>Thời gian</th></tr></thead>
              <tbody>
                {hists.slice(0, 10).map((h, i) => (
                  <tr key={i}><td>{h.Version || 'v1'}</td><td>{h.UserName || h.UserCode}</td><td><Badge text={h.FunctionActionType || 'LOG'} css="info" /></td><td>{h.Description}</td><td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(h.LogLUDTimeUTC)}</td></tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}

      <div className="modal-foot" style={{ margin: '12px -20px -18px' }}>
        <button type="button" className="btn ghost sm" onClick={() => onOpenEmail(c.ContractCode)}>Mẫu Email Đối tác</button>
        <button type="button" className="btn gray sm" onClick={() => onAction('/QContract/WA_Contract_SendMail', { contractCode: c.ContractCode }, `Đã gửi email thông báo ${c.ContractCode}`)}>Gửi mail</button>
        {(c.ContractStatus === 'PENDING' || c.ContractStatus === 'WAITCHECK') && (
          <button type="button" className="btn ghost sm" onClick={() => onAction('/QContract/WA_Contract_Checker_Accept', { Contract_Checker: { ContractCode: c.ContractCode, UserCode: checkers[0]?.UserCode || c.UserCodeCreate || 'kien' } }, `Đã duyệt kiểm tra ${c.ContractCode}`)}>Duyệt kiểm tra</button>
        )}
        {(c.ContractStatus === 'PENDING' || c.ContractStatus === 'WAITCHECK' || c.ContractStatus === 'APPROVED') && (
          <button type="button" className="btn primary sm" onClick={() => onAction('/QContract/WA_Contract_Sign', { ContractModel: { ContractCode: c.ContractCode, ContractFileVersion: c.ContractFileVersion || 'v2' } }, `Đã ký số ${c.ContractCode}`)}>Ký số ngay</button>
        )}
      </div>
    </Modal>
  )
}

function ContractCreateModal({ onClose, onSaved }) {
  const [f, setF] = useState({ ContractNo: '', ContractName: 'Hợp đồng cung cấp giải pháp phần mềm 2026', ContractType: 'SALES', CurrencyCode: 'VND', ValContract: 50000000, CheckerUser: 'kien', PartyName: 'Công ty Đối tác B', PartyEmail: 'partner@vinacore.vn' })
  const [picker, setPicker] = useState(null)
  const [err, setErr] = useState('')

  const save = async (e) => {
    e.preventDefault()
    if (!f.ContractName.trim()) { setErr('Cần nhập tên hợp đồng.'); return }
    try {
      const val = Number(f.ValContract) || 0
      const r = await mgPost('/QContract/WA_Contract_Contract_Save', {
        Contract_Contract: { ContractNo: f.ContractNo.trim() || undefined, ContractName: f.ContractName.trim(), ContractType: f.ContractType, CurrencyCode: f.CurrencyCode, ContractStatus: 'WAITCHECK', ValContract: val, ValExchange: val, ValRemain: val },
        Lst_Contract_Checker: [{ UserCode: f.CheckerUser || 'kien', Idx: 1, FlagChecker: '1', FlagCheck: '0' }],
        Lst_Contract_ContractParty: [{ PartyCode: 'PARTY_B', CustomerName: f.PartyName, CustomerEmail: f.PartyEmail }]
      })
      onSaved(`Đã tạo hợp đồng ${r?.Lst_Contract_Contract?.[0]?.ContractCode || ''}`)
    } catch (ex) { setErr(ex.message) }
  }

  return (
    <Modal title="Lập Hợp đồng điện tử mới (QContract)" size="wide" onClose={onClose}>
      {err && <Flash msg={{ ok: false, text: err }} />}
      <form onSubmit={save}>
        <div className="row" style={{ marginBottom: 10 }}>
          <Field label="Số hiệu HĐ"><input value={f.ContractNo} onChange={e => setF({ ...f, ContractNo: e.target.value })} placeholder="01/2026/HĐMB" /></Field>
          <Field label="Tên hợp đồng"><input value={f.ContractName} onChange={e => setF({ ...f, ContractName: e.target.value })} /></Field>
        </div>
        <div className="row" style={{ marginBottom: 10 }}>
          <Field label="Loại hợp đồng"><PickerInput value={f.ContractType} onChange={v => setF({ ...f, ContractType: v })} onPick={() => setPicker('type')} /></Field>
          <Field label="Tiền tệ"><PickerInput value={f.CurrencyCode} onChange={v => setF({ ...f, CurrencyCode: v })} onPick={() => setPicker('cur')} /></Field>
          <Field label="Giá trị hợp đồng"><input type="number" value={f.ValContract} onChange={e => setF({ ...f, ValContract: e.target.value })} /></Field>
        </div>
        <div className="row" style={{ marginBottom: 12 }}>
          <Field label="Người kiểm duyệt (Checker)"><PickerInput value={f.CheckerUser} onChange={v => setF({ ...f, CheckerUser: v })} onPick={() => setPicker('user')} /></Field>
          <Field label="Đối tác ký (Party B)"><PickerInput value={f.PartyName} onChange={v => setF({ ...f, PartyName: v })} onPick={() => setPicker('nnt')} /></Field>
          <Field label="Email đối tác"><input value={f.PartyEmail} onChange={e => setF({ ...f, PartyEmail: e.target.value })} /></Field>
        </div>
        <div className="right"><button type="submit" className="btn">Lưu hợp đồng</button></div>
      </form>
      {picker === 'type' && (
        <PopupPickerModal title="Chọn Loại hợp đồng" columns={[{ label: 'Mã', key: 'ContractType' }, { label: 'Tên loại', key: 'ContractTypeName' }]}
          loadItems={async () => (await mgPost('/QContract/WA_Mst_ContractType_Get', {}))?.Lst_Mst_ContractType || []}
          onSelect={x => { setF({ ...f, ContractType: x.ContractType }); setPicker(null) }} onClose={() => setPicker(null)} />
      )}
      {picker === 'cur' && (
        <PopupPickerModal title="Chọn Tiền tệ" columns={[{ label: 'Mã', key: 'CurrencyCode' }, { label: 'Tên', key: 'CurrencyName' }, { label: 'Tỷ giá', key: 'SellRate' }]}
          loadItems={async () => (await mgPost('/QContract/WA_Mst_CurrencyEx_Get', {}))?.Lst_Mst_CurrencyEx || []}
          onSelect={x => { setF({ ...f, CurrencyCode: x.CurrencyCode }); setPicker(null) }} onClose={() => setPicker(null)} />
      )}
      {picker === 'user' && (
        <PopupPickerModal title="Chọn Người kiểm duyệt" columns={[{ label: 'UserCode', key: 'UserCode' }, { label: 'Họ tên', key: 'UserName' }, { label: 'Email', key: 'EMail' }]}
          loadItems={async () => (await mgPost('/SysUser/WA_Sys_User_Get', {}))?.Lst_Sys_User || []}
          onSelect={x => { setF({ ...f, CheckerUser: x.UserCode }); setPicker(null) }} onClose={() => setPicker(null)} />
      )}
      {picker === 'nnt' && (
        <PopupPickerModal title="Chọn Doanh nghiệp NNT đối tác" columns={[{ label: 'MST', key: 'MST' }, { label: 'Tên doanh nghiệp', key: 'NNTFullName' }, { label: 'Email', key: 'ContactEmail' }]}
          loadItems={async () => (await mgPost('/MstNNT/WA_Mst_NNT_Get', {}))?.Lst_Mst_NNT || []}
          onSelect={x => { setF({ ...f, PartyName: x.NNTFullName, PartyEmail: x.ContactEmail || f.PartyEmail }); setPicker(null) }} onClose={() => setPicker(null)} />
      )}
    </Modal>
  )
}

export function QinvoicePage() {
  const [tab, setTab] = useState('out') // out | in
  const [invoices, setInvoices] = useState([])
  const [inputs, setInputs] = useState([])
  const [q, setQ] = useState('')
  const [status, setStatus] = useState('')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [showCreate, setShowCreate] = useState(false)
  const [detailModal, setDetailModal] = useState(null) // { kind: 'out'|'in', header, details }
  const [msg, setMsg] = useState(null)

  const openOutDetail = async (inv) => {
    try {
      const r = await mgPost('/Qinvoice/WA_MobileGate_Invoice_Invoice_Get', { invoiceCode: inv.InvoiceCode })
      setDetailModal({ kind: 'out', header: r?.Lst_Invoice_Invoice?.[0] || inv, details: r?.Lst_Invoice_InvoiceDtl || [] })
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const openInDetail = async (inv) => {
    try {
      const r = await mgPost('/Qinvoice/WA_MobileGate_Invoice_InvoiceInput_Get', { invoiceCode: inv.InvoiceCode })
      setDetailModal({ kind: 'in', header: r?.Lst_Invoice_InvoiceInput?.[0] || inv, details: r?.Lst_Invoice_InvoiceInputDtl || [] })
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const loadAll = async () => {
    try {
      const [rOut, rIn] = await Promise.all([
        mgPost('/Qinvoice/WA_MobileGate_Invoice_Invoice_Get', { invoiceNo: q || undefined, invoiceStatus: status || undefined }),
        mgPost('/Qinvoice/WA_MobileGate_Invoice_InvoiceInput_Get', {})
      ])
      setInvoices(rOut?.Lst_Invoice_Invoice || [])
      setInputs(rIn?.Lst_Invoice_InvoiceInput || [])
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }
  useEffect(() => { loadAll() }, [])

  const act = async (url, code, label) => {
    try { await mgPost(url, { Invoice_Invoice: { InvoiceCode: code } }); setMsg({ ok: true, text: `${label}: ${code}` }); loadAll() } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const filteredOut = invoices.filter(x => !q.trim() || `${x.InvoiceCode} ${x.InvoiceNo} ${x.CustomerNNTName} ${x.CustomerMST}`.toLowerCase().includes(q.trim().toLowerCase()))
  const activeList = tab === 'out' ? filteredOut : inputs
  const { slice, total, safePage } = paginateList(activeList, page, pageSize)

  useVinaPageExport({
    title: tab === 'out' ? 'Danh sách Hóa đơn Đầu ra Qinvoice' : 'Danh sách Hóa đơn Đầu vào Qinvoice',
    onExportExcel: () => exportCurrentTable(
      'xlsx',
      tab === 'out' ? 'Danh sách Hóa đơn Đầu ra Qinvoice' : 'Danh sách Hóa đơn Đầu vào Qinvoice',
      ['Mã tra cứu', 'Số HĐ', 'Mẫu / Ký hiệu', 'Khách hàng / NCC', 'MST', 'Tổng thanh toán', 'Trạng thái'],
      activeList.map(inv => [inv.InvoiceCode, inv.InvoiceNo || '(Chưa cấp)', `${inv.FormNo || ''}/${inv.Sign || ''}`, inv.CustomerNNTName || inv.NNTFullName || '—', inv.CustomerMST || inv.MST || '—', inv.TotalValPmt || 0, inv.InvoiceStatus]),
      tab === 'out' ? 'HoaDonDauRa' : 'HoaDonDauVao'
    ),
    onExportPdf: () => exportCurrentTable(
      'pdf',
      tab === 'out' ? 'DANH SÁCH HÓA ĐƠN ĐẦU RA QINVOICE' : 'DANH SÁCH HÓA ĐƠN ĐẦU VÀO QINVOICE',
      ['Mã tra cứu', 'Số HĐ', 'Khách hàng / NCC', 'MST', 'Tổng TT', 'Trạng thái'],
      activeList.map(inv => [inv.InvoiceCode, inv.InvoiceNo || '(Chưa cấp)', inv.CustomerNNTName || inv.NNTFullName || '—', inv.CustomerMST || inv.MST || '—', fmtMoney(inv.TotalValPmt), inv.InvoiceStatus])
    )
  }, [tab, activeList])

  return (
    <>
      <div className="toolbar">
        <div style={{ flex: 1 }}>
          <h1 style={{ margin: 0 }}>Qinvoice — Hóa đơn điện tử &amp; Hóa đơn đầu vào</h1>
          <div className="muted" style={{ fontSize: 12.5 }}>Quản lý lập hóa đơn điện tử, cấp số, phát hành hóa đơn đầu ra và đối chiếu hóa đơn đầu vào</div>
        </div>
        <TableExportButtons />
        <button type="button" className="btn" onClick={() => setShowCreate(true)}>+ Lập hóa đơn mới</button>
      </div>
      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'out' ? 'active' : ''}`} onClick={() => { setTab('out'); setPage(1) }}>HĐ đầu ra ({filteredOut.length})</button>
        <button type="button" className={`tab-btn ${tab === 'in' ? 'active' : ''}`} onClick={() => { setTab('in'); setPage(1) }}>HĐ đầu vào ({inputs.length})</button>
      </div>

      {tab === 'out' && (
        <div className="card">
          <div className="row">
            <Field label="Mã tra cứu / Số HĐ / Khách hàng / MST"><input value={q} onChange={e => { setQ(e.target.value); setPage(1) }} placeholder="INV..., 0101234567..." /></Field>
            <Field label="Trạng thái" style={{ maxWidth: 180 }}>
              <select value={status} onChange={e => setStatus(e.target.value)}>
                <option value="">-- Tất cả --</option><option value="PENDING">PENDING</option><option value="ALLOCATED">ALLOCATED</option><option value="ISSUED">ISSUED</option><option value="CANCELED">CANCELED</option>
              </select>
            </Field>
            <button type="button" className="btn" style={{ flex: 'none' }} onClick={() => { setPage(1); loadAll() }}>Tải lại</button>
          </div>
        </div>
      )}

      <div className="card" style={{ padding: 0 }}>
        <div className="table-wrap">
          {tab === 'out' ? (
            <table>
              <thead><tr><th>Mã tra cứu</th><th>Số HĐ / Mẫu - Ký hiệu</th><th>Khách hàng</th><th className="right">Tổng TT</th><th>Trạng thái</th><th className="right">Nghiệp vụ HĐĐT</th></tr></thead>
              <tbody>
                {slice.map(inv => (
                  <tr key={inv.InvoiceCode} className="clickable" onClick={() => openOutDetail(inv)}>
                    <td><code>{inv.InvoiceCode}</code></td>
                    <td><b>{inv.InvoiceNo || '(Chưa cấp)'}</b> <span className="muted">{inv.FormNo} / {inv.Sign}</span></td>
                    <td>{inv.CustomerNNTName} <span className="muted">({inv.CustomerMST || '—'})</span></td>
                    <td className="right tnum" style={{ fontWeight: 600 }}>{fmtMoney(inv.TotalValPmt)} {inv.CurrencyCode}</td>
                    <td><Badge text={inv.InvoiceStatus} /></td>
                    <td className="right nowrap" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => openOutDetail(inv)}>Chi tiết</button>{' '}
                      {inv.InvoiceStatus === 'PENDING' && (
                        <button type="button" className="btn xs ghost" onClick={() => act('/Qinvoice/WA_MobileGate_Invoice_Invoice_AllocatedInv', inv.InvoiceCode, 'Đã cấp số HĐ')}>Cấp số</button>
                      )}{' '}
                      {(inv.InvoiceStatus === 'PENDING' || inv.InvoiceStatus === 'ALLOCATED' || inv.InvoiceStatus === 'APPROVED') && (
                        <button type="button" className="btn xs primary" onClick={() => act('/Qinvoice/WA_MobileGate_Invoice_Invoice_Issued', inv.InvoiceCode, 'Đã phát hành HĐ')}>Phát hành</button>
                      )}{' '}
                      {(inv.InvoiceStatus === 'PENDING' || inv.InvoiceStatus === 'APPROVED') && (
                        <button type="button" className="btn xs danger" onClick={() => act('/Qinvoice/WA_MobileGate_Invoice_Invoice_Cancel', inv.InvoiceCode, 'Đã hủy HĐ')}>Hủy</button>
                      )}
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={6} className="muted">Chưa có hóa đơn.</td></tr>}
              </tbody>
            </table>
          ) : (
            <table>
              <thead><tr><th>Mã tra cứu</th><th>Số HĐ / Ký hiệu</th><th>Nhà cung cấp / Đơn vị</th><th className="right">Tổng TT</th><th>Trạng thái</th><th className="right">Chi tiết</th></tr></thead>
              <tbody>
                {slice.map((x, i) => (
                  <tr key={x.InvoiceCode || i} className="clickable" onClick={() => openInDetail(x)}>
                    <td><code>{x.InvoiceCode}</code></td>
                    <td><b>{x.InvoiceNo || '—'}</b> <span className="muted">({x.FormNo}/{x.Sign})</span></td>
                    <td>{x.CustomerNNTName || x.NNTFullName || '—'} <span className="muted">({x.CustomerMST || x.MST || '—'})</span></td>
                    <td className="right tnum" style={{ fontWeight: 600 }}>{fmtMoney(x.TotalValPmt)} {x.CurrencyCode || 'VND'}</td>
                    <td><Badge text={x.InvoiceStatus} /></td>
                    <td className="right" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => openInDetail(x)}>Chi tiết</button>
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={6} className="muted">Chưa có hóa đơn đầu vào.</td></tr>}
              </tbody>
            </table>
          )}
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={pageSize} onPage={setPage} onPageSize={(sz) => { setPageSize(sz); setPage(1) }} /></div>
      </div>

      {detailModal && (
        <InvoiceDetailModal
          detail={detailModal}
          onClose={() => setDetailModal(null)}
          onAction={async (url, code, label) => {
            await act(url, code, label)
            setDetailModal(null)
          }}
        />
      )}

      {showCreate && (
        <InvoiceCreateModal onClose={() => setShowCreate(false)} onSaved={t => { setShowCreate(false); setMsg({ ok: true, text: t }); loadAll() }} />
      )}
    </>
  )
}

function InvoiceDetailModal({ detail, onClose, onAction }) {
  const { kind, header: h, details = [] } = detail
  const isOut = kind === 'out'
  return (
    <Modal title={`Chi tiết Hóa đơn ${isOut ? 'đầu ra' : 'đầu vào'}: ${h.InvoiceCode}`} size="xl" onClose={onClose}>
      <div className="dl">
        <div className="dl-item"><span className="k">Mã tra cứu</span><span className="v mono">{h.InvoiceCode}</span></div>
        <div className="dl-item"><span className="k">Số HĐ / Mẫu - Ký hiệu</span><span className="v">{h.InvoiceNo || '(Chưa cấp)'} · {h.FormNo} / {h.Sign}</span></div>
        <div className="dl-item"><span className="k">{isOut ? 'Khách hàng' : 'Nhà cung cấp'}</span><span className="v">{h.CustomerNNTName || h.NNTFullName || '—'}</span></div>
        <div className="dl-item"><span className="k">MST đối tác</span><span className="v mono">{h.CustomerMST || h.MST || '—'}</span></div>
        <div className="dl-item"><span className="k">Tiền hàng / Thuế VAT</span><span className="v tnum">{fmtMoney(h.TotalValInvoice)} / {fmtMoney(h.TotalValVAT)}</span></div>
        <div className="dl-item"><span className="k">Tổng thanh toán</span><span className="v tnum" style={{ color: 'var(--brand)' }}>{fmtMoney(h.TotalValPmt)} {h.CurrencyCode || 'VND'}</span></div>
        <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={h.InvoiceStatus} /></span></div>
        <div className="dl-item"><span className="k">Ngày lập</span><span className="v">{fmtDateTime(h.InvoiceDateUTC || h.CreateDTimeUTC)}</span></div>
      </div>

      <div className="section-h">Chi tiết hàng hóa dịch vụ ({details.length} dòng)</div>
      <div className="table-wrap" style={{ marginBottom: 12 }}>
        <table>
          <thead><tr><th>STT</th><th>Mã hàng</th><th>Tên hàng hóa / dịch vụ</th><th>ĐVT</th><th className="right">SL</th><th className="right">Đơn giá</th><th className="right">Thuế %</th><th className="right">Thành tiền</th><th className="right">Tiền thuế</th></tr></thead>
          <tbody>
            {details.map((d, i) => (
              <tr key={i}>
                <td>{d.Idx || i + 1}</td>
                <td><code>{d.SpecCode || '—'}</code></td>
                <td>{d.SpecName || d.ProductName || '—'}</td>
                <td>{d.UnitCode || 'CAI'}</td>
                <td className="right tnum">{d.Qty}</td>
                <td className="right tnum">{fmtMoney(d.UnitPrice)}</td>
                <td className="right tnum">{d.VATRate}%</td>
                <td className="right tnum" style={{ fontWeight: 600 }}>{fmtMoney(d.ValInvoice)}</td>
                <td className="right tnum">{fmtMoney(d.ValTax)}</td>
              </tr>
            ))}
            {details.length === 0 && <tr><td colSpan={9} className="muted">Chưa có dòng chi tiết hàng hóa.</td></tr>}
          </tbody>
        </table>
      </div>

      {isOut && (
        <div className="modal-foot" style={{ margin: '12px -20px -18px' }}>
          {h.InvoiceStatus === 'PENDING' && (
            <button type="button" className="btn ghost sm" onClick={() => onAction('/Qinvoice/WA_MobileGate_Invoice_Invoice_AllocatedInv', h.InvoiceCode, 'Đã cấp số HĐ')}>Cấp số HĐ</button>
          )}
          {(h.InvoiceStatus === 'PENDING' || h.InvoiceStatus === 'ALLOCATED' || h.InvoiceStatus === 'APPROVED') && (
            <button type="button" className="btn primary sm" onClick={() => onAction('/Qinvoice/WA_MobileGate_Invoice_Invoice_Issued', h.InvoiceCode, 'Đã phát hành HĐ')}>Phát hành HĐ</button>
          )}
          {(h.InvoiceStatus === 'PENDING' || h.InvoiceStatus === 'APPROVED') && (
            <button type="button" className="btn danger sm" onClick={() => onAction('/Qinvoice/WA_MobileGate_Invoice_Invoice_Cancel', h.InvoiceCode, 'Đã hủy HĐ')}>Hủy HĐ</button>
          )}
        </div>
      )}
    </Modal>
  )
}

function InvoiceCreateModal({ onClose, onSaved }) {
  const [mst, setMst] = useState('0101234567')
  const [formNo, setFormNo] = useState('1')
  const [sign, setSign] = useState('C26TAA')
  const [custName, setCustName] = useState('Công ty TNHH Minh Phát')
  const [custMst, setCustMst] = useState('0309998887')
  const [lines, setLines] = useState([{ SpecCode: 'PRD001', SpecName: 'Hàng hóa dịch vụ chính hãng', UnitCode: 'CAI', Qty: 2, UnitPrice: 500000, VATRate: 10 }])
  const [picker, setPicker] = useState(null)
  const [err, setErr] = useState('')

  const sumNet = lines.reduce((s, l) => s + (Number(l.Qty) || 0) * (Number(l.UnitPrice) || 0), 0)
  const sumVat = lines.reduce((s, l) => s + Math.round((Number(l.Qty) || 0) * (Number(l.UnitPrice) || 0) * (Number(l.VATRate) || 0) / 100), 0)
  const sumTotal = sumNet + sumVat

  const save = async (e) => {
    e.preventDefault()
    try {
      const r = await mgPost('/Qinvoice/WA_MobileGate_Invoice_Invoice_Save', {
        Invoice_Invoice: { MST: mst, FormNo: formNo, Sign: sign, CustomerNNTName: custName, CustomerMST: custMst, CurrencyCode: 'VND', TotalValInvoice: sumNet, TotalValVAT: sumVat, TotalValPmt: sumTotal },
        Lst_Invoice_InvoiceDtl: lines.map((l, i) => ({
          Idx: i + 1, SpecCode: l.SpecCode, SpecName: l.SpecName, UnitCode: l.UnitCode, Qty: Number(l.Qty), UnitPrice: Number(l.UnitPrice),
          ValInvoice: Number(l.Qty) * Number(l.UnitPrice), VATRate: Number(l.VATRate), ValTax: Math.round(Number(l.Qty) * Number(l.UnitPrice) * Number(l.VATRate) / 100)
        }))
      })
      onSaved(`Đã lập hóa đơn ${r?.Lst_Invoice_Invoice?.[0]?.InvoiceCode || ''}`)
    } catch (ex) { setErr(ex.message) }
  }

  return (
    <Modal title="Lập Hóa đơn điện tử mới (Multi-line)" size="xl" onClose={onClose}>
      {err && <Flash msg={{ ok: false, text: err }} />}
      <form onSubmit={save}>
        <div className="row" style={{ marginBottom: 10 }}>
          <Field label="MST Đơn vị phát hành"><PickerInput value={mst} onChange={setMst} onPick={() => setPicker({ type: 'seller' })} /></Field>
          <Field label="Mẫu số" style={{ maxWidth: 90 }}><input value={formNo} onChange={e => setFormNo(e.target.value)} /></Field>
          <Field label="Ký hiệu" style={{ maxWidth: 120 }}><input value={sign} onChange={e => setSign(e.target.value)} /></Field>
          <Field label="Khách hàng"><PickerInput value={custName} onChange={setCustName} onPick={() => setPicker({ type: 'buyer' })} /></Field>
          <Field label="MST người mua" style={{ maxWidth: 150 }}><input value={custMst} onChange={e => setCustMst(e.target.value)} /></Field>
        </div>
        <div className="toolbar" style={{ marginBottom: 8 }}>
          <b style={{ flex: 1 }}>Chi tiết hàng hóa dịch vụ</b>
          <button type="button" className="btn sm ghost" onClick={() => setLines([...lines, { SpecCode: '', SpecName: '', UnitCode: 'CAI', Qty: 1, UnitPrice: 100000, VATRate: 10 }])}>+ Thêm dòng</button>
        </div>
        <div className="table-wrap" style={{ marginBottom: 12 }}>
          <table>
            <thead><tr><th>Mã hàng (Picker)</th><th>Tên hàng hóa / dịch vụ</th><th style={{ width: 85 }}>SL</th><th style={{ width: 120 }}>Đơn giá</th><th style={{ width: 80 }}>VAT%</th><th className="right">Thành tiền</th><th></th></tr></thead>
            <tbody>
              {lines.map((l, i) => (
                <tr key={i}>
                  <td style={{ minWidth: 160 }}><PickerInput value={l.SpecCode} onChange={v => setLines(ls => ls.map((x, idx) => idx === i ? { ...x, SpecCode: v } : x))} onPick={() => setPicker({ type: 'prod', idx: i })} /></td>
                  <td><input value={l.SpecName} onChange={e => setLines(ls => ls.map((x, idx) => idx === i ? { ...x, SpecName: e.target.value } : x))} /></td>
                  <td><input type="number" min={1} value={l.Qty} onChange={e => setLines(ls => ls.map((x, idx) => idx === i ? { ...x, Qty: e.target.value } : x))} /></td>
                  <td><input type="number" min={0} value={l.UnitPrice} onChange={e => setLines(ls => ls.map((x, idx) => idx === i ? { ...x, UnitPrice: e.target.value } : x))} /></td>
                  <td><input type="number" min={0} value={l.VATRate} onChange={e => setLines(ls => ls.map((x, idx) => idx === i ? { ...x, VATRate: e.target.value } : x))} /></td>
                  <td className="right"><b>{fmtMoney(Number(l.Qty) * Number(l.UnitPrice))}</b></td>
                  <td><button type="button" className="btn xs danger" disabled={lines.length <= 1} onClick={() => setLines(lines.filter((_, idx) => idx !== i))}>Xóa</button></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <div className="toolbar" style={{ marginBottom: 0 }}>
          <div style={{ flex: 1 }}>Tiền hàng: <b>{fmtMoney(sumNet)}</b> · VAT: <b>{fmtMoney(sumVat)}</b> · Tổng TT: <b>{fmtMoney(sumTotal)} đ</b></div>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" className="btn">Lưu hóa đơn</button>
        </div>
      </form>
      {(picker?.type === 'seller' || picker?.type === 'buyer') && (
        <PopupPickerModal title="Chọn Doanh nghiệp NNT" columns={[{ label: 'MST', key: 'MST' }, { label: 'Tên doanh nghiệp', key: 'NNTFullName' }]}
          loadItems={async () => (await mgPost('/Qinvoice/WA_Mst_NNT_Get', {}))?.Lst_Mst_NNT || []}
          onSelect={x => {
            if (picker.type === 'seller') setMst(x.MST)
            else { setCustName(x.NNTFullName); setCustMst(x.MST) }
            setPicker(null)
          }} onClose={() => setPicker(null)} />
      )}
      {picker?.type === 'prod' && (
        <PopupPickerModal title="Chọn Hàng hóa" columns={[{ label: 'Mã SP', key: 'ProductCode' }, { label: 'Tên sản phẩm', key: 'ProductName' }, { label: 'Đơn giá', key: 'UPSell' }]}
          loadItems={async () => (await mgPost('/Inventory/WA_Mst_Product_Get', {}))?.Lst_Mst_Product || []}
          onSelect={p => {
            setLines(ls => ls.map((x, idx) => idx === picker.idx ? { ...x, SpecCode: p.ProductCode, SpecName: p.ProductName, UnitPrice: p.UPSell || p.UPBuy || 100000 } : x))
            setPicker(null)
          }} onClose={() => setPicker(null)} />
      )}
    </Modal>
  )
}

export function ApprovalsPage() {
  const [rows, setRows] = useState([])
  const [wfUsersMap, setWfUsersMap] = useState({})
  const [q, setQ] = useState('')
  const [status, setStatus] = useState('')
  const [page, setPage] = useState(1)
  const [msg, setMsg] = useState(null)
  const [apName, setApName] = useState('Tờ trình phê duyệt cấp phát thiết bị')
  const [tplCode, setTplCode] = useState('')
  const [approver, setApprover] = useState('')
  const [pageSize, setPageSize] = useState(15)
  const [apType, setApType] = useState('SEQUENTIAL')
  const [detailModal, setDetailModal] = useState(null)
  const [picker, setPicker] = useState(null)

  const loadDefaults = async () => {
    try {
      const [tRes, typeRes, usrRes] = await Promise.all([
        mgPost('/Approvals/WA_Mst_Template_Get', {}),
        mgPost('/Approvals/WA_Mst_ApprovalType_Get', {}),
        mgPost('/Approvals/WA_Sys_User_Get', {})
      ])
      if (tRes?.Lst_Mst_Template?.[0]?.TplCodeSys) setTplCode(v => v || tRes.Lst_Mst_Template[0].TplCodeSys)
      if (typeRes?.Lst_Mst_ApprovalType?.[0]?.ApprovalType) setApType(v => v || typeRes.Lst_Mst_ApprovalType[0].ApprovalType)
      if (usrRes?.Lst_Sys_User?.[0]?.UserCode) setApprover(v => v || usrRes.Lst_Sys_User[0].UserCode)
    } catch { /* ignore */ }
  }

  const loadAll = async () => {
    try {
      const r = await mgPost('/Approvals/WA_Apprv_Approval_Get', { strKeyword: q || undefined, strApprvStatus: status || undefined })
      setRows(r?.Lst_Apprv_Approval || [])
      const uMap = {}
      for (const u of (r?.Lst_Apprv_ApprovalWorkFlowUser || [])) {
        if (!uMap[u.ApprvCodeSys]) uMap[u.ApprvCodeSys] = []
        uMap[u.ApprvCodeSys].push(u)
      }
      setWfUsersMap(uMap)
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }
  useEffect(() => { loadDefaults(); loadAll() }, [])

  const openApprovalDetail = async (a) => {
    try {
      const r = await mgPost('/Approvals/WA_Apprv_Approval_Get', { strApprvCodeSys: a.ApprvCodeSys })
      setDetailModal({
        approval: r?.Lst_Apprv_Approval?.[0] || a,
        dynamicFields: r?.Lst_Apprv_ApprovalDynamicField || [],
        workflows: r?.Lst_Apprv_ApprovalWorkFlow || [],
        wfUsers: r?.Lst_Apprv_ApprovalWorkFlowUser || [],
        files: r?.Lst_Apprv_ApprovalAttachFile || []
      })
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const createApprv = async (e) => {
    e.preventDefault()
    if (!apName.trim()) { setMsg({ ok: false, text: 'Cần nhập tên hồ sơ trình ký.' }); return }
    try {
      await mgPost('/Approvals/WA_Apprv_Approval_Save', {
        Apprv_Approval: { ApprvName: apName.trim(), TplCodeSys: tplCode || 'TPL20260001', ApprvDesc: 'Khởi tạo hồ sơ trình ký' },
        Lst_Apprv_ApprovalWorkFlow: [{ Idx: 1, ApprovalType: apType || 'SEQUENTIAL' }],
        Lst_Apprv_ApprovalWorkFlowUser: [{ Idx: 1, UserCodeInit: approver || 'kien', UserCodeActual: approver || 'kien' }]
      })
      setMsg({ ok: true, text: 'Đã tạo hồ sơ trình ký mới.' }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const wfAction = async (url, code, label, userActual, remarkText) => {
    const actor = userActual || wfUsersMap[code]?.[0]?.UserCodeInit || approver || 'kien'
    try {
      await mgPost(url, { Apprv_ApprovalWorkFlowUser: { ApprvCodeSys: code, UserCodeActual: actor, Remark: remarkText || `${label} bởi ${actor}` } })
      setMsg({ ok: true, text: `${label}: ${code}` }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const { slice, total, safePage } = paginateList(rows, page, pageSize)

  useVinaPageExport({
    title: 'Danh sách Hồ sơ Trình ký & Phê duyệt',
    onExportExcel: () => exportCurrentTable('xlsx', 'Danh sách Hồ sơ Trình ký Approvals', ['Mã hệ thống', 'Số hồ sơ', 'Tên hồ sơ', 'Mẫu', 'Người tạo', 'Trạng thái'], rows.map(a => [a.ApprvCodeSys, a.ApprvCode, a.ApprvName, a.TplCodeSys, a.CreateBy, a.ApprvStatus]), 'Approvals'),
    onExportPdf: () => exportCurrentTable('pdf', 'DANH SÁCH HỒ SƠ TRÌNH KÝ APPROVALS', ['Mã hệ thống', 'Số / Tên hồ sơ', 'Mẫu', 'Người tạo', 'Trạng thái'], rows.map(a => [a.ApprvCodeSys, `${a.ApprvCode} - ${a.ApprvName}`, a.TplCodeSys, a.CreateBy, a.ApprvStatus]))
  }, [rows])

  return (
    <>
      <div className="toolbar">
        <h1 style={{ margin: 0, flex: 1 }}>Approvals — Hồ sơ Trình ký &amp; Quy trình Phê duyệt</h1>
        <TableExportButtons />
      </div>
      <Flash msg={msg} onClose={() => setMsg(null)} />

      <form onSubmit={createApprv} className="card">
        <h2>Tạo Hồ sơ Trình ký mới</h2>
        <div className="row">
          <Field label="Tên hồ sơ trình ký"><input value={apName} onChange={e => setApName(e.target.value)} /></Field>
          <Field label="Mẫu trình ký"><PickerInput value={tplCode} onChange={setTplCode} placeholder="Chọn mẫu..." onPick={() => setPicker('tpl')} /></Field>
          <Field label="Loại quy trình"><PickerInput value={apType} onChange={setApType} onPick={() => setPicker('type')} /></Field>
          <Field label="Người duyệt"><PickerInput value={approver} onChange={setApprover} placeholder="Chọn người duyệt..." onPick={() => setPicker('user')} /></Field>
          <button type="submit" className="btn" style={{ flex: 'none' }}>+ Tạo hồ sơ</button>
        </div>
      </form>

      <div className="card">
        <div className="row">
          <Field label="Tìm mã / tên hồ sơ"><input value={q} onChange={e => setQ(e.target.value)} placeholder="APV..., Tờ trình..." /></Field>
          <Field label="Trạng thái" style={{ maxWidth: 180 }}>
            <select value={status} onChange={e => setStatus(e.target.value)}>
              <option value="">-- Tất cả --</option><option value="PENDING">PENDING</option><option value="APPROVE">APPROVE</option><option value="REJECT">REJECT</option><option value="CANCEL">CANCEL</option>
            </select>
          </Field>
          <button type="button" className="btn" style={{ flex: 'none' }} onClick={() => { setPage(1); loadAll() }}>Lọc</button>
        </div>
      </div>

      <div className="card" style={{ padding: 0 }}>
        <div className="table-wrap">
          <table>
            <thead><tr><th>Mã hệ thống</th><th>Số / Tên hồ sơ</th><th>Mẫu</th><th>Người tạo</th><th>Trạng thái</th><th className="right">Thao tác duyệt</th></tr></thead>
            <tbody>
              {slice.map(a => {
                const stepActor = wfUsersMap[a.ApprvCodeSys]?.[0]?.UserCodeInit || a.CreateBy || approver || 'kien'
                return (
                  <tr key={a.ApprvCodeSys} className="clickable" onClick={() => openApprovalDetail(a)}>
                    <td><code>{a.ApprvCodeSys}</code></td>
                    <td><b>{a.ApprvCode}</b><div className="muted" style={{ fontSize: 12 }}>{a.ApprvName}</div></td>
                    <td><code>{a.TplCodeSys}</code></td>
                    <td>{a.CreateBy}</td>
                    <td><Badge text={a.ApprvStatus} /></td>
                    <td className="right nowrap" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => openApprovalDetail(a)}>Chi tiết</button>{' '}
                      {a.ApprvStatus === 'PENDING' && (
                        <>
                          <button type="button" className="btn xs" onClick={() => wfAction('/Approvals/WA_Apprv_ApprovalWorkFlowUser_Approve', a.ApprvCodeSys, 'Đã phê duyệt', stepActor)}>Phê duyệt</button>{' '}
                          <button type="button" className="btn xs danger" onClick={() => wfAction('/Approvals/WA_Apprv_ApprovalWorkFlowUser_Reject', a.ApprvCodeSys, 'Đã từ chối', stepActor)}>Từ chối</button>
                        </>
                      )}
                    </td>
                  </tr>
                )
              })}
              {slice.length === 0 && <tr><td colSpan={6} className="muted">Chưa có hồ sơ trình ký.</td></tr>}
            </tbody>
          </table>
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={pageSize} onPage={setPage} onPageSize={(sz) => { setPageSize(sz); setPage(1) }} /></div>
      </div>

      {detailModal && (
        <ApprovalDetailModal
          data={detailModal}
          onClose={() => setDetailModal(null)}
          onAction={async (url, code, label, actor, remarkText) => {
            await wfAction(url, code, label, actor, remarkText)
            setDetailModal(null)
          }}
        />
      )}

      {picker === 'tpl' && (
        <PopupPickerModal title="Chọn Mẫu trình ký" columns={[{ label: 'Mã mẫu', key: 'TplCodeSys' }, { label: 'Tên mẫu', key: 'TplName' }]}
          loadItems={async () => (await mgPost('/Approvals/WA_Mst_Template_Get', {}))?.Lst_Mst_Template || []}
          onSelect={x => { setTplCode(x.TplCodeSys); setPicker(null) }} onClose={() => setPicker(null)} />
      )}
      {picker === 'type' && (
        <PopupPickerModal title="Chọn Loại duyệt" columns={[{ label: 'Mã loại', key: 'ApprovalType' }, { label: 'Mô tả', key: 'ApprovalTypeName' }]}
          loadItems={async () => (await mgPost('/Approvals/WA_Mst_ApprovalType_Get', {}))?.Lst_Mst_ApprovalType || []}
          onSelect={x => { setApType(x.ApprovalType); setPicker(null) }} onClose={() => setPicker(null)} />
      )}
      {picker === 'user' && (
        <PopupPickerModal title="Chọn Người duyệt" columns={[{ label: 'UserCode', key: 'UserCode' }, { label: 'Họ tên', key: 'UserName' }]}
          loadItems={async () => (await mgPost('/Approvals/WA_Sys_User_Get', {}))?.Lst_Sys_User || []}
          onSelect={x => { setApprover(x.UserCode); setPicker(null) }} onClose={() => setPicker(null)} />
      )}
    </>
  )
}

function ApprovalDetailModal({ data, onClose, onAction }) {
  const { approval: a, dynamicFields = [], workflows = [], wfUsers = [], files = [] } = data
  const defaultActor = wfUsers[0]?.UserCodeActual || wfUsers[0]?.UserCodeInit || a.CreateBy || 'kien'
  const [actor, setActor] = useState(defaultActor)
  const [remarkText, setRemarkText] = useState('')
  const stepIdx = a.ApprvStatus === 'APPROVE' ? 2 : a.ApprvStatus === 'REJECT' ? 1 : 1

  return (
    <Modal title={`Hồ sơ trình ký: ${a.ApprvCode || a.ApprvCodeSys}`} size="wide" onClose={onClose}>
      <WorkflowStepper steps={['Khởi tạo hồ sơ', 'Chờ phê duyệt', a.ApprvStatus === 'REJECT' ? 'Đã từ chối' : 'Hoàn tất phê duyệt']} currentIdx={stepIdx} />

      <div className="dl">
        <div className="dl-item"><span className="k">Mã hệ thống</span><span className="v mono">{a.ApprvCodeSys}</span></div>
        <div className="dl-item"><span className="k">Số hồ sơ</span><span className="v">{a.ApprvCode || '—'}</span></div>
        <div className="dl-item"><span className="k">Tên hồ sơ</span><span className="v">{a.ApprvName}</span></div>
        <div className="dl-item"><span className="k">Mẫu trình ký</span><span className="v"><code>{a.TplCodeSys}</code> {a.mtpl_TplName || ''}</span></div>
        <div className="dl-item"><span className="k">Người tạo / Ngày tạo</span><span className="v">{a.CreateBy} · {fmtDateTime(a.CreateDTimeUTC)}</span></div>
        <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={a.ApprvStatus} /></span></div>
        {a.ApprvDesc && <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Mô tả hồ sơ</span><span className="v">{a.ApprvDesc}</span></div>}
      </div>

      {dynamicFields.length > 0 && (
        <>
          <div className="section-h">Thông tin biểu mẫu động ({dynamicFields.length})</div>
          <div className="dl">
            {dynamicFields.map((df, i) => (
              <div key={i} className="dl-item"><span className="k">{df.FieldName || df.FieldCode}</span><span className="v">{df.FieldValue || '—'}</span></div>
            ))}
          </div>
        </>
      )}

      <div className="section-h">Lộ trình &amp; Lịch sử Phê duyệt ({wfUsers.length || workflows.length} bước)</div>
      <div className="table-wrap" style={{ marginBottom: 12 }}>
        <table>
          <thead><tr><th>Bước</th><th>Loại quy trình</th><th>Người duyệt dự kiến</th><th>Người duyệt thực tế</th><th>Trạng thái</th><th>Thời gian</th><th>Ghi chú</th></tr></thead>
          <tbody>
            {wfUsers.map((u, i) => {
              const wf = workflows.find(w => w.Idx === u.Idx) || workflows[i]
              return (
                <tr key={i}>
                  <td>Bước {u.Idx || i + 1}</td>
                  <td><Badge text={wf?.ApprovalType || 'SEQUENTIAL'} css="info" /></td>
                  <td><code>{u.UserCodeInit || '—'}</code></td>
                  <td><code>{u.UserCodeActual || '—'}</code></td>
                  <td><Badge text={u.WorkFlowStatus || u.Status || a.ApprvStatus} /></td>
                  <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(u.ApprDTimeUTC || u.LogLUDTimeUTC)}</td>
                  <td className="muted">{u.Remark || '—'}</td>
                </tr>
              )
            })}
            {wfUsers.length === 0 && <tr><td colSpan={7} className="muted">Chưa có bước phê duyệt nào.</td></tr>}
          </tbody>
        </table>
      </div>

      {files.length > 0 && (
        <>
          <div className="section-h">Tệp đính kèm ({files.length})</div>
          <div className="table-wrap" style={{ marginBottom: 12 }}>
            <table>
              <thead><tr><th>Tên tệp</th><th>Đường dẫn</th></tr></thead>
              <tbody>{files.map((f, i) => <tr key={i}><td>{f.FileName}</td><td className="mono muted">{f.FilePath}</td></tr>)}</tbody>
            </table>
          </div>
        </>
      )}

      {a.ApprvStatus === 'PENDING' && (
        <div className="card" style={{ marginBottom: 0, background: '#f8fafc' }}>
          <div className="row" style={{ marginBottom: 10 }}>
            <Field label="Người xử lý duyệt" style={{ maxWidth: 190 }}><input value={actor} onChange={e => setActor(e.target.value)} /></Field>
            <Field label="Ý kiến / Ghi chú xử lý"><input value={remarkText} onChange={e => setRemarkText(e.target.value)} placeholder="Nhập ý kiến phê duyệt hoặc lý do từ chối..." /></Field>
          </div>
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8 }}>
            <button type="button" className="btn danger sm" onClick={() => onAction('/Approvals/WA_Apprv_ApprovalWorkFlowUser_Reject', a.ApprvCodeSys, 'Đã từ chối', actor, remarkText)}>Từ chối hồ sơ</button>
            <button type="button" className="btn sm" onClick={() => onAction('/Approvals/WA_Apprv_ApprovalWorkFlowUser_Approve', a.ApprvCodeSys, 'Đã phê duyệt', actor, remarkText)}>Phê duyệt hồ sơ</button>
          </div>
        </div>
      )}
    </Modal>
  )
}
