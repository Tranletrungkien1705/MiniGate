import React, { useEffect, useState } from 'react'
import { api, fmtDateTime, fmtMoney, mgPost } from '../api'
import { Badge, Field, Flash, Modal, Pagination, PickerInput, PopupPickerModal, paginateList } from '../components/UiKit'

export function DmsPage() {
  const [tab, setTab] = useState('orders') // orders | promos | deals | payments
  const [kindFilter, setKindFilter] = useState('')
  const [statusFilter, setStatusFilter] = useState('')
  const [q, setQ] = useState('')
  const [page, setPage] = useState(1)
  const [msg, setMsg] = useState(null)

  const [ordersSO, setOrdersSO] = useState([])
  const [ordersDL, setOrdersDL] = useState([])
  const [ordersSR, setOrdersSR] = useState([])
  const [promos, setPromos] = useState([])
  const [prices, setPrices] = useState([])
  const [deals, setDeals] = useState([])
  const [payments, setPayments] = useState([])
  const [showOrderModal, setShowOrderModal] = useState(false)

  // Quick deal form
  const [dealCust, setDealCust] = useState('Công ty TNHH Thịnh Phát')
  const [dealVal, setDealVal] = useState(35000000)
  const [dealRemark, setDealRemark] = useState('Cơ hội mở mới từ SPA')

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
    ...ordersSO.map(o => ({ kind: 'SO', no: o.OrderSONoSys, cust: o.CustomerName || o.CustomerCodeSys, total: o.TotalValReceivables, paid: o.TotalValPmt, status: o.OrderStatus, created: o.CreateDTimeUTC })),
    ...ordersDL.map(o => ({ kind: 'DL', no: o.OrderDLNoSys, cust: o.CustomerName || o.CustomerCodeSys, total: o.TotalValReceivables, paid: o.TotalValPmt, status: o.OrderStatus, created: o.CreateDTimeUTC })),
    ...ordersSR.map(o => ({ kind: 'SR', no: o.OrderSRNoSys, cust: o.CustomerName || o.CustomerCodeSys, total: o.TotalValReceivables, paid: o.TotalValPmt, status: o.OrderStatus, created: o.CreateDTimeUTC }))
  ].filter(o => {
    if (kindFilter && o.kind !== kindFilter) return false
    if (statusFilter && o.status !== statusFilter) return false
    if (q.trim() && !`${o.no} ${o.cust}`.toLowerCase().includes(q.trim().toLowerCase())) return false
    return true
  })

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
  const { slice, total, safePage } = paginateList(activeList, page, 12)

  return (
    <>
      <div className="toolbar">
        <div style={{ flex: 1 }}>
          <h1 style={{ margin: 0 }}>DMS &amp; LQDMS — Đơn hàng SO/DL/SR, Khuyến mại &amp; Thanh toán</h1>
          <div className="muted" style={{ fontSize: 12.5 }}>34 action DMSController + 74 action LQDMSController</div>
        </div>
        <button type="button" className="btn" onClick={() => setShowOrderModal(true)}>+ Tạo đơn hàng mới (Multi-line)</button>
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
                  <tr key={`${o.kind}-${o.no}`}>
                    <td><Badge text={o.kind} css={o.kind === 'SO' ? 'primary' : o.kind === 'DL' ? 'info' : 'warning'} /></td>
                    <td><code>{o.no}</code></td>
                    <td style={{ fontWeight: 600 }}>{o.cust}</td>
                    <td className="right">{fmtMoney(o.total)}</td>
                    <td className="right" style={{ color: 'var(--success)' }}>{fmtMoney(o.paid)}</td>
                    <td><Badge text={o.status} /></td>
                    <td className="right nowrap">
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
              <thead><tr><th>Mã KM</th><th>Tên chương trình</th><th>Hiệu lực</th><th>Trạng thái</th></tr></thead>
              <tbody>
                {slice.map((p, i) => (
                  <tr key={i}><td><code>{p.PrmCode}</code></td><td style={{ fontWeight: 600 }}>{p.PrmName}</td><td className="muted">{p.DateStart} → {p.DateEnd}</td><td><Badge text={p.FlagActive === '1' ? 'ACTIVE' : 'OFF'} /></td></tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={4} className="muted">Chưa có khuyến mại.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'deals' && (
            <table>
              <thead><tr><th>DealCode</th><th>Khách hàng</th><th className="right">Giá trị dự kiến</th><th>Trạng thái</th><th>Ghi chú</th><th className="right">Thao tác</th></tr></thead>
              <tbody>
                {slice.map(d => (
                  <tr key={d.DealCode}>
                    <td><code>{d.DealCode}</code></td>
                    <td style={{ fontWeight: 600 }}>{d.mc_CustomerName}</td>
                    <td className="right">{fmtMoney(d.ValContractExpect)}</td>
                    <td><Badge text={d.DealStatus} /></td>
                    <td className="muted">{d.Remark}</td>
                    <td className="right nowrap">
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
                  <tr key={pm.PmtOrdNoSys}>
                    <td><code>{pm.PmtOrdNoSys}</code></td>
                    <td><code>{pm.OrderNoSys}</code></td>
                    <td className="right" style={{ fontWeight: 600 }}>{fmtMoney(pm.PmtVal)}</td>
                    <td><Badge text={pm.PmtStatus} /></td>
                    <td className="right">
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
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={12} onPage={setPage} /></div>
      </div>

      {showOrderModal && (
        <DmsOrderCreateModal onClose={() => setShowOrderModal(false)} onSaved={(t) => { setShowOrderModal(false); setMsg({ ok: true, text: t }); loadAll() }} />
      )}
    </>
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
  const [sendHists, setSendHists] = useState([])
  const [q, setQ] = useState('')
  const [status, setStatus] = useState('')
  const [page, setPage] = useState(1)
  const [showCreate, setShowCreate] = useState(false)
  const [emailPreview, setEmailPreview] = useState(null)
  const [msg, setMsg] = useState(null)

  const openPartnerEmail = async (contractCode) => {
    try {
      const res = await api.partnerEmailPreview(contractCode)
      setEmailPreview(res.data)
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const loadAll = async () => {
    try {
      const [c, h] = await Promise.all([
        mgPost('/QContract/WA_Contract_Contract_Get', { contractKeyword: q || undefined, contractStatus: status || undefined }),
        mgPost('/QContract/WA_Contract_SendHist_Get', {})
      ])
      setContracts(c?.Lst_Contract_Contract || [])
      setSendHists(h?.Lst_Contract_SendHist || [])
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }
  useEffect(() => { loadAll() }, [])

  const act = async (url, payload, text) => {
    try { await mgPost(url, payload); setMsg({ ok: true, text }); loadAll() } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const { slice, total, safePage } = paginateList(contracts, page, 12)

  return (
    <>
      <div className="toolbar">
        <div style={{ flex: 1 }}>
          <h1 style={{ margin: 0 }}>QContract — Hợp đồng điện tử, Kiểm duyệt &amp; Ký số</h1>
          <div className="muted" style={{ fontSize: 12.5 }}>24 action POST QContractController · port 1:1 GuiDoiTac.cshtml — Contract_Contract</div>
        </div>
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
              {slice.map(c => (
                <tr key={c.ContractCode}>
                  <td><code>{c.ContractCode}</code></td>
                  <td><b>{c.ContractNo}</b><div className="muted" style={{ fontSize: 12 }}>{c.ContractName}</div></td>
                  <td><span className="pill">{c.ContractType}</span></td>
                  <td className="right">{fmtMoney(c.ValContract)} {c.CurrencyCode}</td>
                  <td><Badge text={c.ContractStatus} /></td>
                  <td className="right nowrap">
                    {(c.ContractStatus === 'PENDING' || c.ContractStatus === 'WAITCHECK') && (
                      <button type="button" className="btn xs ghost" onClick={() => act('/QContract/WA_Contract_Checker_Accept', { Contract_Checker: { ContractCode: c.ContractCode, UserCode: 'kien' } }, `Đã duyệt kiểm tra ${c.ContractCode}`)}>Duyệt kiểm tra</button>
                    )}{' '}
                    {(c.ContractStatus === 'PENDING' || c.ContractStatus === 'WAITCHECK' || c.ContractStatus === 'APPROVED') && (
                      <button type="button" className="btn xs primary" onClick={() => act('/QContract/WA_Contract_Sign', { ContractModel: { ContractCode: c.ContractCode, ContractFileVersion: 'v2' } }, `Đã ký số ${c.ContractCode}`)}>Ký số</button>
                    )}{' '}
                    <button type="button" className="btn xs ghost" onClick={() => openPartnerEmail(c.ContractCode)}>Mẫu Email ĐT</button>{' '}
                    <button type="button" className="btn xs gray" onClick={() => act('/QContract/WA_Contract_SendMail', { contractCode: c.ContractCode }, `Đã gửi email thông báo ${c.ContractCode}`)}>Gửi mail</button>{' '}
                    {c.ContractStatus !== 'CANCEL' && c.ContractStatus !== 'SIGNED' && c.ContractStatus !== 'FINISHED' && (
                      <button type="button" className="btn xs danger" onClick={() => act('/QContract/WA_Contract_ContractParty_Cancel', { Contract_ContractParty: { ContractCode: c.ContractCode, PartyCode: 'PARTY_B', Remark: 'Hủy từ SPA' } }, `Đã hủy ${c.ContractCode}`)}>Hủy</button>
                    )}
                  </td>
                </tr>
              ))}
              {slice.length === 0 && <tr><td colSpan={6} className="muted">Chưa có hợp đồng.</td></tr>}
            </tbody>
          </table>
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={12} onPage={setPage} /></div>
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

      {showCreate && (
        <ContractCreateModal onClose={() => setShowCreate(false)} onSaved={t => { setShowCreate(false); setMsg({ ok: true, text: t }); loadAll() }} />
      )}

      {emailPreview && (
        <Modal title={`Mẫu Email gửi đối tác — ${emailPreview.contractNo || emailPreview.contractCode}`} size="wide" onClose={() => setEmailPreview(null)}>
          <div className="muted" style={{ marginBottom: 10, display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: 8 }}>
            <span>Nguồn: <code>port 1:1 GuiDoiTac.cshtml — Contract_Contract</code></span>
            <a href={`/EmailContent/GuiDoiTac?contractCode=${encodeURIComponent(emailPreview.contractCode)}`} target="_blank" rel="noreferrer" className="btn xs ghost">Mở trang Razor GuiDoiTac ↗</a>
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
  const [showCreate, setShowCreate] = useState(false)
  const [emailPreview, setEmailPreview] = useState(null)
  const [msg, setMsg] = useState(null)

  const openPartnerEmail = async (contractCode) => {
    try {
      const res = await api.partnerEmailPreview(contractCode)
      setEmailPreview(res.data)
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
  const { slice, total, safePage } = paginateList(activeList, page, 12)

  return (
    <>
      <div className="toolbar">
        <div style={{ flex: 1 }}>
          <h1 style={{ margin: 0 }}>Qinvoice — Hóa đơn điện tử &amp; Hóa đơn đầu vào</h1>
          <div className="muted" style={{ fontSize: 12.5 }}>14 action POST QinvoiceController</div>
        </div>
        <button type="button" className="btn" onClick={() => setShowCreate(true)}>+ Lập hóa đơn mới (Multi-line)</button>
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
                  <tr key={inv.InvoiceCode}>
                    <td><code>{inv.InvoiceCode}</code></td>
                    <td><b>{inv.InvoiceNo || '(Chưa cấp)'}</b> <span className="muted">{inv.FormNo} / {inv.Sign}</span></td>
                    <td>{inv.CustomerNNTName} <span className="muted">({inv.CustomerMST || '—'})</span></td>
                    <td className="right" style={{ fontWeight: 600 }}>{fmtMoney(inv.TotalValPmt)} {inv.CurrencyCode}</td>
                    <td><Badge text={inv.InvoiceStatus} /></td>
                    <td className="right nowrap">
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
              <thead><tr><th>InvoiceInputCode</th><th>Số HĐ / Ký hiệu</th><th>Nhà cung cấp</th><th className="right">Tổng TT</th><th>Trạng thái</th></tr></thead>
              <tbody>
                {slice.map((x, i) => (
                  <tr key={i}><td><code>{x.InvoiceInputCode}</code></td><td>{x.InvoiceNo} ({x.FormNo}/{x.Sign})</td><td>{x.SellerName} ({x.SellerMST})</td><td className="right">{fmtMoney(x.TotalValPmt)}</td><td><Badge text={x.InvoiceInputStatus} /></td></tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={5} className="muted">Chưa có hóa đơn đầu vào.</td></tr>}
              </tbody>
            </table>
          )}
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={12} onPage={setPage} /></div>
      </div>

      {showCreate && (
        <InvoiceCreateModal onClose={() => setShowCreate(false)} onSaved={t => { setShowCreate(false); setMsg({ ok: true, text: t }); loadAll() }} />
      )}
    </>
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
  const [q, setQ] = useState('')
  const [status, setStatus] = useState('')
  const [page, setPage] = useState(1)
  const [msg, setMsg] = useState(null)
  const [apName, setApName] = useState('Tờ trình phê duyệt cấp phát thiết bị')
  const [tplCode, setTplCode] = useState('TPL20260001')
  const [approver, setApprover] = useState('kien')
  const [apType, setApType] = useState('SEQUENTIAL')
  const [picker, setPicker] = useState(null)

  const loadAll = async () => {
    try {
      const r = await mgPost('/Approvals/WA_Apprv_Approval_Get', { strKeyword: q || undefined, strApprvStatus: status || undefined })
      setRows(r?.Lst_Apprv_Approval || [])
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }
  useEffect(() => { loadAll() }, [])

  const createApprv = async (e) => {
    e.preventDefault()
    try {
      await mgPost('/Approvals/WA_Apprv_Approval_Save', {
        Apprv_Approval: { ApprvName: apName, TplCodeSys: tplCode, ApprvDesc: 'Tạo từ React SPA' },
        Lst_Apprv_ApprovalWorkFlow: [{ Idx: 1, ApprovalType: apType }],
        Lst_Apprv_ApprovalWorkFlowUser: [{ Idx: 1, UserCodeInit: approver, UserCodeActual: approver }]
      })
      setMsg({ ok: true, text: 'Đã tạo hồ sơ trình ký mới.' }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const wfAction = async (url, code, label) => {
    try {
      await mgPost(url, { Apprv_ApprovalWorkFlowUser: { ApprvCodeSys: code, UserCodeActual: 'kien', Remark: 'Xử lý từ React SPA' } })
      setMsg({ ok: true, text: `${label}: ${code}` }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const { slice, total, safePage } = paginateList(rows, page, 12)

  return (
    <>
      <h1>Approvals — Hồ sơ Trình ký &amp; Quy trình Phê duyệt</h1>
      <Flash msg={msg} onClose={() => setMsg(null)} />

      <form onSubmit={createApprv} className="card">
        <h2>Tạo Hồ sơ Trình ký mới (WA_Apprv_Approval_Save)</h2>
        <div className="row">
          <Field label="Tên hồ sơ trình ký"><input value={apName} onChange={e => setApName(e.target.value)} /></Field>
          <Field label="Mẫu trình ký (Template)"><PickerInput value={tplCode} onChange={setTplCode} onPick={() => setPicker('tpl')} /></Field>
          <Field label="Loại quy trình"><PickerInput value={apType} onChange={setApType} onPick={() => setPicker('type')} /></Field>
          <Field label="Người duyệt"><PickerInput value={approver} onChange={setApprover} onPick={() => setPicker('user')} /></Field>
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
              {slice.map(a => (
                <tr key={a.ApprvCodeSys}>
                  <td><code>{a.ApprvCodeSys}</code></td>
                  <td><b>{a.ApprvCode}</b><div className="muted" style={{ fontSize: 12 }}>{a.ApprvName}</div></td>
                  <td><code>{a.TplCodeSys}</code></td>
                  <td>{a.CreateBy}</td>
                  <td><Badge text={a.ApprvStatus} /></td>
                  <td className="right nowrap">
                    {a.ApprvStatus === 'PENDING' && (
                      <>
                        <button type="button" className="btn xs" onClick={() => wfAction('/Approvals/WA_Apprv_ApprovalWorkFlowUser_Approve', a.ApprvCodeSys, 'Đã phê duyệt')}>Phê duyệt</button>{' '}
                        <button type="button" className="btn xs danger" onClick={() => wfAction('/Approvals/WA_Apprv_ApprovalWorkFlowUser_Reject', a.ApprvCodeSys, 'Đã từ chối')}>Từ chối</button>
                      </>
                    )}
                  </td>
                </tr>
              ))}
              {slice.length === 0 && <tr><td colSpan={6} className="muted">Chưa có hồ sơ trình ký.</td></tr>}
            </tbody>
          </table>
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={12} onPage={setPage} /></div>
      </div>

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
