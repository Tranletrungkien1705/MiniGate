import React, { useEffect, useState } from 'react'
import { api, exportCurrentTable, fmtDateTime, fmtMoney, mgPost } from '../api'
import { Badge, Field, Flash, Modal, Pagination, PickerInput, PopupPickerModal, TableExportButtons, paginateList } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'

export function InventoryPage() {
  const [tab, setTab] = useState('in') // in | out | audit | move | balance
  const [q, setQ] = useState('')
  const [invCode, setInvCode] = useState('')
  const [status, setStatus] = useState('')
  const [page, setPage] = useState(1)
  const [msg, setMsg] = useState(null)

  const [ins, setIns] = useState([])
  const [outs, setOuts] = useState([])
  const [audits, setAudits] = useState([])
  const [moves, setMoves] = useState([])
  const [balances, setBalances] = useState([])
  const [warehouses, setWarehouses] = useState([])
  const [outTypes, setOutTypes] = useState([])

  const [detailModal, setDetailModal] = useState(null)
  const [createMode, setCreateMode] = useState(null) // 'in' | 'out' | 'audit' | 'move'
  const [filterPicker, setFilterPicker] = useState(false)

  const loadMaster = async () => {
    try {
      const [w, ot] = await Promise.all([
        mgPost('/Inventory/WA_Mst_Inventory_Get', {}),
        mgPost('/Inventory/WA_Mst_InvOutType_Get', {})
      ])
      setWarehouses(w?.Lst_Mst_Inventory || [])
      setOutTypes(ot?.Lst_Mst_InvOutType || [])
    } catch { /* ignore */ }
  }

  const loadAll = async () => {
    try {
      const [rIn, rOut, rAud, rMo, rBal] = await Promise.all([
        api.invInList(q, status),
        api.invOutList(q, status, invCode),
        mgPost('/Inventory/WA_InvF_InvAudit_Get', { invCodeAudit: invCode || undefined, invAuditStatus: status || undefined, productKeyword: q || undefined }),
        mgPost('/Inventory/WA_InvF_MoveOrd_Get', { invCodeOut: invCode || undefined, mOStatus: status || undefined }),
        api.invBalance(invCode, q)
      ])
      const inList = (rIn.data || []).filter(x => !invCode || x.invCodeIn === invCode)
      setIns(inList)
      setOuts(rOut.data || [])
      setAudits(rAud?.Lst_InvF_InvAudit || [])
      setMoves(rMo?.Lst_InvF_MoveOrd || [])
      setBalances(rBal.data || [])
    } catch (e) {
      setMsg({ ok: false, text: e.message })
    }
  }

  useEffect(() => { loadMaster(); loadAll() }, [])

  const applyFilter = (e) => {
    e?.preventDefault()
    setPage(1)
    loadAll()
  }

  const resetFilter = () => {
    setQ(''); setInvCode(''); setStatus(''); setPage(1)
    setTimeout(loadAll, 0)
  }

  const runAction = async (url, payload, okText) => {
    try {
      await mgPost(url, payload)
      setMsg({ ok: true, text: okText })
      loadAll()
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  const openInDetail = async (no) => {
    try {
      const r = await api.invInDetail(no)
      setDetailModal({ kind: 'in', ...r.data })
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  const openOutDetail = async (no) => {
    try {
      const r = await api.invOutDetail(no)
      setDetailModal({ kind: 'out', ...r.data })
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  const openAuditDetail = async (a) => {
    try {
      const r = await mgPost('/Inventory/WA_InvF_InvAudit_Get', { invAudNo: a.IF_InvAudNo })
      setDetailModal({
        kind: 'audit',
        header: r?.Lst_InvF_InvAudit?.[0] || a,
        details: r?.Lst_InvF_InvAuditDtl || [],
        lots: r?.Lst_InvF_InvAuditInstLot || [],
        serials: r?.Lst_InvF_InvAuditInstSerial || []
      })
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  const openMoveDetail = async (m) => {
    try {
      const r = await mgPost('/Inventory/WA_InvF_MoveOrd_Get', { iFMONo: m.IF_MONo })
      setDetailModal({
        kind: 'move',
        header: r?.Lst_InvF_MoveOrd?.[0] || m,
        details: r?.Lst_InvF_MoveOrdDtl || [],
        lots: r?.Lst_InvF_MoveOrdInstLot || [],
        serials: r?.Lst_InvF_MoveOrdInstSerial || []
      })
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  const openBalanceDetail = async (b) => {
    try {
      const [lotRes, serRes] = await Promise.all([
        mgPost('/Inventory/WA_Inv_InventoryBalanceLot_Get', { invCode: b.invCode, productCode: b.productCode }),
        mgPost('/Inventory/WA_Inv_InventoryBalanceSerial_Get', { invCode: b.invCode, productCode: b.productCode })
      ])
      setDetailModal({
        kind: 'balance',
        header: b,
        lots: lotRes?.Lst_Inv_InventoryBalanceLot || [],
        serials: serRes?.Lst_Inv_InventoryBalanceSerial || []
      })
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  const [pageSize, setPageSize] = useState(15)
  const currentList = tab === 'in' ? ins : tab === 'out' ? outs : tab === 'audit' ? audits : tab === 'move' ? moves : balances
  const { slice, total, safePage } = paginateList(currentList, page, pageSize)

  useVinaPageExport({
    title: tab === 'in' ? 'Danh sách Phiếu Nhập Kho'
      : tab === 'out' ? 'Danh sách Phiếu Xuất Kho'
      : tab === 'audit' ? 'Danh sách Phiếu Kiểm Kho'
      : tab === 'move' ? 'Danh sách Lệnh Điều chuyển Kho'
      : 'Báo cáo Tồn kho Theo Sản phẩm & Kho',
    onExportExcel: () => {
      if (tab === 'in') return exportCurrentTable('xlsx', 'Danh sách Phiếu Nhập Kho', ['Số phiếu nhập', 'Kho nhập', 'Loại', 'NCC / KH', 'Tổng tiền', 'Trạng thái', 'Ghi chú', 'Ngày tạo'], ins.map(x => [x.iF_InvInNo, x.invCodeIn, x.invInType, x.customerCode || '—', x.totalValInAfterDesc || 0, x.iF_InvInStatus, x.remark || '', fmtDateTime(x.createDTimeUTC)]), 'PhieuNhapKho')
      if (tab === 'out') return exportCurrentTable('xlsx', 'Danh sách Phiếu Xuất Kho', ['Số phiếu xuất', 'Kho xuất', 'Loại xuất', 'Khách hàng', 'Tổng tiền', 'Trạng thái', 'Ghi chú'], outs.map(x => [x.iF_InvOutNo, x.invCodeOut, x.invOutType, x.customerName || x.customerCode || '—', x.totalValOutAfterDesc || 0, x.iF_InvOutStatus, x.remark || '']), 'PhieuXuatKho')
      if (tab === 'audit') return exportCurrentTable('xlsx', 'Danh sách Phiếu Kiểm Kho', ['Số kiểm kho', 'Kho kiểm', 'Trạng thái', 'Ghi chú', 'Ngày tạo'], audits.map(a => [a.IF_InvAudNo, a.InvCodeAudit, a.IF_InvAuditStatus, a.Remark || '', fmtDateTime(a.CreateDTimeUTC)]), 'KiemKho')
      if (tab === 'move') return exportCurrentTable('xlsx', 'Danh sách Lệnh Điều chuyển Kho', ['Số điều chuyển', 'Kho xuất', 'Kho nhập', 'Trạng thái', 'Ghi chú', 'Ngày tạo'], moves.map(m => [m.IF_MONo, m.InvCodeOut, m.InvCodeIn, m.IF_MOStatus, m.Remark || '', fmtDateTime(m.CreateDTimeUTC)]), 'DieuChuyenKho')
      return exportCurrentTable('xlsx', 'Báo cáo Tồn kho Theo Sản phẩm và Kho', ['Mã kho', 'Mã sản phẩm', 'Tồn tổng OK', 'Khả dụng OK', 'Tạm khóa', 'Tồn NG', 'Cập nhật'], balances.map(b => [b.invCode, b.productCode, b.qtyTotalOK, b.qtyAvailOK, b.qtyBlockOK, b.qtyTotalNG ?? 0, fmtDateTime(b.logLUDTimeUTC)]), 'TonKho')
    },
    onExportPdf: () => {
      if (tab === 'in') return exportCurrentTable('pdf', 'DANH SÁCH PHIẾU NHẬP KHO', ['Số phiếu', 'Kho nhập', 'Loại', 'NCC / KH', 'Tổng tiền', 'Trạng thái'], ins.map(x => [x.iF_InvInNo, x.invCodeIn, x.invInType, x.customerCode || '—', fmtMoney(x.totalValInAfterDesc), x.iF_InvInStatus]))
      if (tab === 'out') return exportCurrentTable('pdf', 'DANH SÁCH PHIẾU XUẤT KHO', ['Số phiếu', 'Kho xuất', 'Loại xuất', 'Khách hàng', 'Tổng tiền', 'Trạng thái'], outs.map(x => [x.iF_InvOutNo, x.invCodeOut, x.invOutType, x.customerName || x.customerCode || '—', fmtMoney(x.totalValOutAfterDesc), x.iF_InvOutStatus]))
      if (tab === 'audit') return exportCurrentTable('pdf', 'DANH SÁCH PHIẾU KIỂM KHO', ['Số kiểm kho', 'Kho kiểm', 'Trạng thái', 'Ghi chú', 'Ngày tạo'], audits.map(a => [a.IF_InvAudNo, a.InvCodeAudit, a.IF_InvAuditStatus, a.Remark || '', fmtDateTime(a.CreateDTimeUTC)]))
      if (tab === 'move') return exportCurrentTable('pdf', 'DANH SÁCH LỆNH ĐIỀU CHUYỂN KHO', ['Số điều chuyển', 'Kho xuất', 'Kho nhập', 'Trạng thái', 'Ngày tạo'], moves.map(m => [m.IF_MONo, m.InvCodeOut, m.InvCodeIn, m.IF_MOStatus, fmtDateTime(m.CreateDTimeUTC)]))
      return exportCurrentTable('pdf', 'BÁO CÁO TỒN KHO THEO SẢN PHẨM & KHO', ['Mã kho', 'Mã sản phẩm', 'Tổng OK', 'Khả dụng', 'Tạm khóa', 'Tồn NG'], balances.map(b => [b.invCode, b.productCode, b.qtyTotalOK, b.qtyAvailOK, b.qtyBlockOK, b.qtyTotalNG ?? 0]))
    }
  }, [tab, ins, outs, audits, moves, balances])

  return (
    <>
      <div className="toolbar">
        <div style={{ flex: 1 }}>
          <h1 style={{ margin: 0 }}>Quản lý Kho — Nhập / Xuất / Kiểm kho / Điều chuyển</h1>
          <div className="muted" style={{ fontSize: 12.5 }}>Điều hành nghiệp vụ nhập xuất kho, kiểm kê định kỳ, điều chuyển nội bộ và tồn kho theo lô/serial</div>
        </div>
        <TableExportButtons />
        <button type="button" className="btn" onClick={() => setCreateMode('in')}>+ Phiếu nhập kho</button>
        <button type="button" className="btn primary" onClick={() => setCreateMode('out')}>+ Phiếu xuất kho</button>
        <button type="button" className="btn ghost" onClick={() => setCreateMode('audit')}>+ Kiểm kho</button>
        <button type="button" className="btn gray" onClick={() => setCreateMode('move')}>+ Điều chuyển</button>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="grid kpis" style={{ marginBottom: 14 }}>
        <div className="kpi"><div className="v">{ins.length}</div><div className="l">Phiếu nhập</div></div>
        <div className="kpi"><div className="v">{outs.length}</div><div className="l">Phiếu xuất</div></div>
        <div className="kpi"><div className="v">{audits.length}</div><div className="l">Kiểm kho</div></div>
        <div className="kpi"><div className="v">{moves.length}</div><div className="l">Điều chuyển</div></div>
        <div className="kpi"><div className="v">{balances.length}</div><div className="l">Dòng tồn kho</div></div>
        <div className="kpi"><div className="v">{warehouses.length}</div><div className="l">Danh mục kho</div></div>
      </div>

      <form onSubmit={applyFilter} className="card">
        <div className="row">
          <Field label="Từ khóa (Số phiếu / Mã SP / Ghi chú)">
            <input value={q} onChange={e => setQ(e.target.value)} placeholder="IFIN..., IFOUT..., PRD001..." />
          </Field>
          <Field label="Mã kho (InvCode)">
            <PickerInput value={invCode} onChange={setInvCode} placeholder="-- Tất cả kho --" onPick={() => setFilterPicker(true)} />
          </Field>
          <Field label="Trạng thái" style={{ maxWidth: 180 }}>
            <select value={status} onChange={e => setStatus(e.target.value)}>
              <option value="">-- Tất cả --</option>
              <option value="PENDING">PENDING</option>
              <option value="APPROVE">APPROVE</option>
              <option value="FINISH">FINISH</option>
              <option value="CANCEL">CANCEL</option>
            </select>
          </Field>
          <div style={{ flex: 'none', display: 'flex', gap: 6 }}>
            <button type="submit" className="btn">Lọc</button>
            <button type="button" className="btn gray" onClick={resetFilter}>Xóa lọc</button>
          </div>
        </div>
      </form>

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'in' ? 'active' : ''}`} onClick={() => { setTab('in'); setPage(1) }}>Phiếu nhập ({ins.length})</button>
        <button type="button" className={`tab-btn ${tab === 'out' ? 'active' : ''}`} onClick={() => { setTab('out'); setPage(1) }}>Phiếu xuất ({outs.length})</button>
        <button type="button" className={`tab-btn ${tab === 'audit' ? 'active' : ''}`} onClick={() => { setTab('audit'); setPage(1) }}>Kiểm kho ({audits.length})</button>
        <button type="button" className={`tab-btn ${tab === 'move' ? 'active' : ''}`} onClick={() => { setTab('move'); setPage(1) }}>Điều chuyển ({moves.length})</button>
        <button type="button" className={`tab-btn ${tab === 'balance' ? 'active' : ''}`} onClick={() => { setTab('balance'); setPage(1) }}>Tồn kho ({balances.length})</button>
      </div>

      <div className="card" style={{ padding: 0 }}>
        <div className="table-wrap">
          {tab === 'in' && (
            <table>
              <thead><tr><th>Số phiếu nhập</th><th>Kho nhập</th><th>Loại</th><th>NCC / KH</th><th className="right">Tổng tiền</th><th>Trạng thái</th><th>Ghi chú</th><th>Ngày tạo</th><th className="right">Thao tác</th></tr></thead>
              <tbody>
                {slice.map(x => (
                  <tr key={x.iF_InvInNo || x.id} className="clickable" onClick={() => openInDetail(x.iF_InvInNo)}>
                    <td><code>{x.iF_InvInNo}</code></td>
                    <td>{x.invCodeIn}</td>
                    <td>{x.invInType}</td>
                    <td>{x.customerCode || '—'}</td>
                    <td className="right tnum">{fmtMoney(x.totalValInAfterDesc)}</td>
                    <td><Badge text={x.iF_InvInStatus} /></td>
                    <td className="muted" style={{ fontSize: 12.5 }}>{x.remark}</td>
                    <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(x.createDTimeUTC)}</td>
                    <td className="right nowrap" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => openInDetail(x.iF_InvInNo)}>Chi tiết</button>{' '}
                      {x.iF_InvInStatus === 'PENDING' && (
                        <>
                          <button type="button" className="btn xs" onClick={() => runAction('/Inventory/WA_InvF_InventoryIn_Appr', { invInNo: x.iF_InvInNo }, `Đã duyệt phiếu nhập ${x.iF_InvInNo}`)}>Duyệt</button>{' '}
                          <button type="button" className="btn xs danger" onClick={() => runAction('/Inventory/WA_InvF_InventoryIn_Cancel', { invInNo: x.iF_InvInNo }, `Đã hủy phiếu nhập ${x.iF_InvInNo}`)}>Hủy</button>
                        </>
                      )}
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={9} className="muted">Chưa có phiếu nhập kho.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'out' && (
            <table>
              <thead><tr><th>Số phiếu xuất</th><th>Kho xuất</th><th>Loại xuất</th><th>Khách hàng</th><th className="right">Tổng tiền</th><th>Hồ sơ</th><th>Trạng thái</th><th>Ghi chú</th><th className="right">Thao tác</th></tr></thead>
              <tbody>
                {slice.map(x => (
                  <tr key={x.iF_InvOutNo || x.id} className="clickable" onClick={() => openOutDetail(x.iF_InvOutNo)}>
                    <td><code>{x.iF_InvOutNo}</code></td>
                    <td>{x.invCodeOut}</td>
                    <td>{x.invOutType}</td>
                    <td>{x.customerName || x.customerCode || '—'}</td>
                    <td className="right tnum">{fmtMoney(x.totalValOutAfterDesc)}</td>
                    <td>{x.profileStatus || '—'}</td>
                    <td><Badge text={x.iF_InvOutStatus} /></td>
                    <td className="muted" style={{ fontSize: 12.5 }}>{x.remark}</td>
                    <td className="right nowrap" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => openOutDetail(x.iF_InvOutNo)}>Chi tiết</button>{' '}
                      {x.iF_InvOutStatus === 'PENDING' && (
                        <>
                          <button type="button" className="btn xs" onClick={() => runAction('/Inventory/WA_InvF_InventoryOut_Appr', { invOutNo: x.iF_InvOutNo }, `Đã duyệt phiếu xuất ${x.iF_InvOutNo}`)}>Duyệt</button>{' '}
                          <button type="button" className="btn xs danger" onClick={() => runAction('/Inventory/WA_InvF_InventoryOut_Cancel', { invOutNo: x.iF_InvOutNo }, `Đã hủy phiếu xuất ${x.iF_InvOutNo}`)}>Hủy</button>
                        </>
                      )}
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={9} className="muted">Chưa có phiếu xuất kho.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'audit' && (
            <table>
              <thead><tr><th>Số kiểm kho</th><th>Kho kiểm</th><th>Trạng thái</th><th>Ghi chú</th><th>Ngày tạo</th><th className="right">Thao tác</th></tr></thead>
              <tbody>
                {slice.map(a => (
                  <tr key={a.IF_InvAudNo} className="clickable" onClick={() => openAuditDetail(a)}>
                    <td><code>{a.IF_InvAudNo}</code></td>
                    <td>{a.InvCodeAudit}</td>
                    <td><Badge text={a.IF_InvAuditStatus} /></td>
                    <td className="muted">{a.Remark}</td>
                    <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(a.CreateDTimeUTC)}</td>
                    <td className="right nowrap" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => openAuditDetail(a)}>Chi tiết</button>{' '}
                      {a.IF_InvAuditStatus === 'PENDING' && (
                        <button type="button" className="btn xs ghost" onClick={() => runAction('/Inventory/WA_InvF_InvAudit_Finish', { invAudNo: a.IF_InvAudNo }, `Đã hoàn tất kiểm kê ${a.IF_InvAudNo}`)}>Hoàn tất</button>
                      )}{' '}
                      {(a.IF_InvAuditStatus === 'PENDING' || a.IF_InvAuditStatus === 'FINISH') && (
                        <>
                          <button type="button" className="btn xs" onClick={() => runAction('/Inventory/WA_InvF_InvAudit_Appr', { invAudNo: a.IF_InvAudNo }, `Đã duyệt kiểm kho ${a.IF_InvAudNo}`)}>Duyệt</button>{' '}
                          <button type="button" className="btn xs danger" onClick={() => runAction('/Inventory/WA_InvF_InvAudit_Cancel', { invAudNo: a.IF_InvAudNo }, `Đã hủy kiểm kho ${a.IF_InvAudNo}`)}>Hủy</button>
                        </>
                      )}
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={6} className="muted">Chưa có phiếu kiểm kho.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'move' && (
            <table>
              <thead><tr><th>Số điều chuyển</th><th>Kho xuất → Kho nhập</th><th>Trạng thái</th><th>Ghi chú</th><th>Ngày tạo</th><th className="right">Thao tác</th></tr></thead>
              <tbody>
                {slice.map(m => (
                  <tr key={m.IF_MONo} className="clickable" onClick={() => openMoveDetail(m)}>
                    <td><code>{m.IF_MONo}</code></td>
                    <td><code>{m.InvCodeOut}</code> → <code>{m.InvCodeIn}</code></td>
                    <td><Badge text={m.IF_MOStatus} /></td>
                    <td className="muted">{m.Remark}</td>
                    <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(m.CreateDTimeUTC)}</td>
                    <td className="right nowrap" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => openMoveDetail(m)}>Chi tiết</button>{' '}
                      {m.IF_MOStatus === 'PENDING' && (
                        <>
                          <button type="button" className="btn xs" onClick={() => runAction('/Inventory/WA_InvF_MoveOrd_Appr', { iFMONo: m.IF_MONo }, `Đã duyệt điều chuyển ${m.IF_MONo}`)}>Duyệt</button>{' '}
                          <button type="button" className="btn xs danger" onClick={() => runAction('/Inventory/WA_InvF_MoveOrd_Cancel', { iFMONo: m.IF_MONo }, `Đã hủy điều chuyển ${m.IF_MONo}`)}>Hủy</button>
                        </>
                      )}
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={6} className="muted">Chưa có phiếu điều chuyển.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'balance' && (
            <table>
              <thead><tr><th>Mã kho</th><th>Mã sản phẩm</th><th className="right">Tồn tổng OK</th><th className="right">Khả dụng OK</th><th className="right">Tạm khóa</th><th className="right">Tồn NG</th><th>Cập nhật</th><th className="right">Chi tiết</th></tr></thead>
              <tbody>
                {slice.map((b, idx) => (
                  <tr key={idx} className="clickable" onClick={() => openBalanceDetail(b)}>
                    <td><code>{b.invCode}</code></td>
                    <td><code>{b.productCode}</code></td>
                    <td className="right tnum" style={{ fontWeight: 700 }}>{b.qtyTotalOK}</td>
                    <td className="right tnum" style={{ color: 'var(--success)', fontWeight: 600 }}>{b.qtyAvailOK}</td>
                    <td className="right tnum">{b.qtyBlockOK}</td>
                    <td className="right tnum">{b.qtyTotalNG ?? 0}</td>
                    <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(b.logLUDTimeUTC)}</td>
                    <td className="right" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => openBalanceDetail(b)}>Chi tiết Lô/Serial</button>
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={8} className="muted">Không có dòng tồn kho.</td></tr>}
              </tbody>
            </table>
          )}
        </div>
        <div style={{ padding: '0 14px 12px' }}>
          <Pagination page={safePage} total={total} pageSize={pageSize} onPage={setPage} onPageSize={(sz) => { setPageSize(sz); setPage(1) }} />
        </div>
      </div>

      {filterPicker && (
        <PopupPickerModal
          title="Chọn Kho lọc"
          columns={[{ label: 'Mã kho', key: 'InvCode' }, { label: 'Tên kho', key: 'InvName' }, { label: 'Địa chỉ', key: 'InvAddress' }]}
          loadItems={async () => (await mgPost('/Inventory/WA_Mst_Inventory_Get', {}))?.Lst_Mst_Inventory || []}
          onSelect={w => { setInvCode(w.InvCode); setFilterPicker(false) }}
          onClose={() => setFilterPicker(false)}
        />
      )}

      {detailModal && (
        <InventoryDetailModal
          detail={detailModal}
          onClose={() => setDetailModal(null)}
          onAction={async (url, payload, okText) => {
            await runAction(url, payload, okText)
            setDetailModal(null)
          }}
        />
      )}

      {createMode && (
        <InventoryCreateModal
          mode={createMode}
          outTypes={outTypes}
          onClose={() => setCreateMode(null)}
          onSaved={(text) => { setCreateMode(null); setMsg({ ok: true, text }); loadAll() }}
        />
      )}
    </>
  )
}

function InventoryCreateModal({ mode, outTypes, onClose, onSaved }) {
  const [no, setNo] = useState('')
  const [invCode, setInvCode] = useState('KHO_TONG')
  const [invCodeDest, setInvCodeDest] = useState('KHO_HCM')
  const [invType, setInvType] = useState(mode === 'out' ? (outTypes[0]?.InvOutType || 'OUT_SALE') : 'IN_BUY')
  const [customerCode, setCustomerCode] = useState('CUS001')
  const [customerName, setCustomerName] = useState('')
  const [remark, setRemark] = useState('')
  const [lines, setLines] = useState([{ ProductCode: 'PRD001', ProductName: 'Lọc dầu động cơ Hyundai chính hãng', UnitCode: 'CAI', Qty: 5, Price: 185000 }])
  const [picker, setPicker] = useState(null) // { type: 'wh' | 'whDest' | 'cust' | 'prod', lineIdx?: number }
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const genSeq = async () => {
    try {
      const url = mode === 'in' ? '/Inventory/WA_InventoryInNo_GetSeq' : mode === 'out' ? '/Inventory/WA_InventoryOutNo_GetSeq' : '/Inventory/WA_InvF_MoveOrd_GetSeq'
      const d = await mgPost(url, {})
      const seq = d?.Lst_SeqCode?.[0] || d?.c_K_DT_Sys?.Lst_c_K_DT_SysInfo?.[0]?.Remark
      if (seq) setNo(seq)
    } catch (e) { setErr(e.message) }
  }

  const updateLine = (idx, key, val) => {
    setLines(ls => ls.map((l, i) => i === idx ? { ...l, [key]: val } : l))
  }

  const grandTotal = lines.reduce((s, l) => s + (Number(l.Qty) || 0) * (Number(l.Price) || 0), 0)

  const submit = async (e) => {
    e.preventDefault()
    if (!invCode.trim()) { setErr('Cần chọn mã kho.'); return }
    if (lines.length === 0 || lines.some(l => !l.ProductCode.trim() || Number(l.Qty) <= 0)) {
      setErr('Cần ít nhất 1 dòng sản phẩm hợp lệ (Mã SP & Số lượng > 0).')
      return
    }
    setSaving(true); setErr('')
    try {
      if (mode === 'in') {
        const res = await mgPost('/Inventory/WA_InvF_InventoryIn_Save', {
          InvF_InventoryIn: {
            IF_InvInNo: no.trim() || undefined,
            InvCodeIn: invCode.trim(),
            InvInType: invType,
            CustomerCode: customerCode.trim(),
            Remark: remark.trim() || 'Lập phiếu nhập kho',
            IF_InvInStatus: 'PENDING',
            TotalValIn: grandTotal,
            TotalValInAfterDesc: grandTotal
          },
          Lst_InvF_InventoryInDtl: lines.map(l => ({
            InvCodeInActual: invCode.trim(),
            ProductCode: l.ProductCode.trim(),
            mp_ProductName: l.ProductName,
            UnitCode: l.UnitCode || 'CAI',
            Qty: Number(l.Qty),
            UPIn: Number(l.Price),
            ValIn: Number(l.Qty) * Number(l.Price),
            ValInAfterDesc: Number(l.Qty) * Number(l.Price)
          }))
        })
        const savedNo = res?.Lst_InvF_InventoryIn?.[0]?.IF_InvInNo || 'mới'
        onSaved(`Đã tạo phiếu nhập kho ${savedNo}`)
      } else if (mode === 'out') {
        const res = await mgPost('/Inventory/WA_InvF_InventoryOut_Save', {
          InvF_InventoryOut: {
            IF_InvOutNo: no.trim() || undefined,
            InvCodeOut: invCode.trim(),
            InvOutType: invType,
            CustomerCode: customerCode.trim(),
            CustomerName: customerName.trim(),
            Remark: remark.trim() || 'Lập phiếu nhập kho',
            IF_InvOutStatus: 'PENDING',
            TotalValOut: grandTotal,
            TotalValOutAfterDesc: grandTotal
          },
          Lst_InvF_InventoryOutDtl: lines.map(l => ({
            InvCodeOutActual: invCode.trim(),
            ProductCode: l.ProductCode.trim(),
            UnitCode: l.UnitCode || 'CAI',
            Qty: Number(l.Qty),
            UPOut: Number(l.Price),
            ValOut: Number(l.Qty) * Number(l.Price),
            ValOutAfterDesc: Number(l.Qty) * Number(l.Price)
          }))
        })
        const savedNo = res?.Lst_InvF_InventoryOut?.[0]?.IF_InvOutNo || 'mới'
        onSaved(`Đã tạo phiếu xuất kho ${savedNo}`)
      } else if (mode === 'audit') {
        const res = await mgPost('/Inventory/WA_InvF_InvAudit_Save', {
          InvF_InvAudit: {
            IF_InvAudNo: no.trim() || undefined,
            InvCodeAudit: invCode.trim(),
            Remark: remark.trim() || 'Lập phiếu kiểm kho'
          },
          Lst_InvF_InvAuditDtl: lines.map(l => ({
            InvCodeActual: invCode.trim(),
            ProductCode: l.ProductCode.trim(),
            UnitCode: l.UnitCode || 'CAI',
            QtyInit: Number(l.Qty),
            QtyActual: Number(l.Qty)
          }))
        })
        const savedNo = res?.Lst_InvF_InvAudit?.[0]?.IF_InvAudNo || 'mới'
        onSaved(`Đã tạo phiếu kiểm kho ${savedNo}`)
      } else {
        if (!invCodeDest.trim() || invCodeDest.trim() === invCode.trim()) {
          setErr('Kho đích phải khác kho xuất.'); setSaving(false); return
        }
        const res = await mgPost('/Inventory/WA_InvF_MoveOrd_Save', {
          InvF_MoveOrd: {
            IF_MONo: no.trim() || undefined,
            InvCodeOut: invCode.trim(),
            InvCodeIn: invCodeDest.trim(),
            Remark: remark.trim() || 'Lập phiếu điều chuyển kho'
          },
          Lst_InvF_MoveOrdDtl: lines.map(l => ({
            ProductCode: l.ProductCode.trim(),
            UnitCode: l.UnitCode || 'CAI',
            Qty: Number(l.Qty)
          }))
        })
        const savedNo = res?.Lst_InvF_MoveOrd?.[0]?.IF_MONo || 'mới'
        onSaved(`Đã tạo phiếu điều chuyển ${savedNo}`)
      }
    } catch (ex) { setErr(ex.message) } finally { setSaving(false) }
  }

  const titleMap = {
    in: 'Lập Phiếu nhập kho',
    out: 'Lập Phiếu xuất kho',
    audit: 'Lập Phiếu kiểm kho',
    move: 'Lập Phiếu điều chuyển kho'
  }

  return (
    <Modal title={titleMap[mode]} size="xl" onClose={onClose}>
      {err && <Flash msg={{ ok: false, text: err }} />}
      <form onSubmit={submit}>
        <div className="row" style={{ marginBottom: 10 }}>
          <Field label="Số phiếu (để trống tự sinh)">
            <div className="picker-field">
              <input value={no} onChange={e => setNo(e.target.value)} placeholder="Tự động sinh Seq..." />
              {mode !== 'audit' && <button type="button" className="btn sm gray" onClick={genSeq}>Sinh Seq</button>}
            </div>
          </Field>
          <Field label={mode === 'out' || mode === 'move' ? 'Kho xuất (InvCodeOut)' : mode === 'audit' ? 'Kho kiểm kê' : 'Kho nhập (InvCodeIn)'}>
            <PickerInput value={invCode} onChange={setInvCode} onPick={() => setPicker({ type: 'wh' })} />
          </Field>
          {mode === 'move' && (
            <Field label="Kho nhận (InvCodeIn)">
              <PickerInput value={invCodeDest} onChange={setInvCodeDest} onPick={() => setPicker({ type: 'whDest' })} />
            </Field>
          )}
          {(mode === 'in' || mode === 'out') && (
            <Field label="Loại phiếu">
              {mode === 'out' && outTypes.length > 0 ? (
                <select value={invType} onChange={e => setInvType(e.target.value)}>
                  {outTypes.map(t => <option key={t.InvOutType} value={t.InvOutType}>{t.InvOutType} — {t.InvOutTypeName}</option>)}
                </select>
              ) : (
                <input value={invType} onChange={e => setInvType(e.target.value)} />
              )}
            </Field>
          )}
        </div>

        <div className="row" style={{ marginBottom: 12 }}>
          {(mode === 'in' || mode === 'out') && (
            <Field label="Khách hàng / NCC (CustomerCode)">
              <PickerInput value={customerCode} onChange={setCustomerCode} onPick={() => setPicker({ type: 'cust' })} />
            </Field>
          )}
          <Field label="Ghi chú phiếu">
            <input value={remark} onChange={e => setRemark(e.target.value)} placeholder="Nội dung nhập/xuất/kiểm/điều chuyển..." />
          </Field>
        </div>

        <div className="toolbar" style={{ marginBottom: 8 }}>
          <b style={{ flex: 1 }}>Chi tiết hàng hóa ({lines.length} dòng)</b>
          <button type="button" className="btn sm ghost" onClick={() => setLines([...lines, { ProductCode: '', ProductName: '', UnitCode: 'CAI', Qty: 1, Price: 100000 }])}>+ Thêm dòng hàng</button>
        </div>

        <div className="table-wrap" style={{ marginBottom: 12 }}>
          <table>
            <thead>
              <tr><th>Mã SP (Picker)</th><th>Tên sản phẩm</th><th>ĐVT</th><th style={{ width: 95 }}>Số lượng</th><th style={{ width: 130 }}>Đơn giá</th><th className="right">Thành tiền</th><th></th></tr>
            </thead>
            <tbody>
              {lines.map((l, idx) => (
                <tr key={idx}>
                  <td style={{ minWidth: 180 }}>
                    <PickerInput value={l.ProductCode} onChange={v => updateLine(idx, 'ProductCode', v)} placeholder="Mã SP" onPick={() => setPicker({ type: 'prod', lineIdx: idx })} />
                  </td>
                  <td><input value={l.ProductName} onChange={e => updateLine(idx, 'ProductName', e.target.value)} placeholder="Tên sản phẩm" /></td>
                  <td style={{ width: 80 }}><input value={l.UnitCode} onChange={e => updateLine(idx, 'UnitCode', e.target.value)} /></td>
                  <td><input type="number" min={1} value={l.Qty} onChange={e => updateLine(idx, 'Qty', e.target.value)} /></td>
                  <td><input type="number" min={0} value={l.Price} onChange={e => updateLine(idx, 'Price', e.target.value)} /></td>
                  <td className="right" style={{ fontWeight: 700 }}>{fmtMoney((Number(l.Qty) || 0) * (Number(l.Price) || 0))}</td>
                  <td className="right">
                    <button type="button" className="btn xs danger" disabled={lines.length <= 1} onClick={() => setLines(lines.filter((_, i) => i !== idx))}>Xóa</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="toolbar" style={{ marginBottom: 0 }}>
          <div style={{ flex: 1, fontSize: 15 }}>Tổng giá trị phiếu: <b>{fmtMoney(grandTotal)} đ</b></div>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu phiếu'}</button>
        </div>
      </form>

      {(picker?.type === 'wh' || picker?.type === 'whDest') && (
        <PopupPickerModal
          title="Chọn Kho từ danh mục (Mst_Inventory)"
          columns={[{ label: 'Mã kho', key: 'InvCode' }, { label: 'Tên kho', key: 'InvName' }, { label: 'Loại', key: 'InvType' }]}
          loadItems={async () => (await mgPost('/Inventory/WA_Mst_Inventory_Get', {}))?.Lst_Mst_Inventory || []}
          onSelect={w => {
            if (picker.type === 'wh') setInvCode(w.InvCode)
            else setInvCodeDest(w.InvCode)
            setPicker(null)
          }}
          onClose={() => setPicker(null)}
        />
      )}

      {picker?.type === 'cust' && (
        <PopupPickerModal
          title="Chọn Khách hàng / NCC (Mst_Customer)"
          columns={[{ label: 'Mã hệ thống', key: 'CustomerCodeSys' }, { label: 'Mã KH', key: 'CustomerCode' }, { label: 'Tên khách hàng', key: 'CustomerName' }, { label: 'SĐT', key: 'CustomerPhoneNo' }]}
          loadItems={async () => (await mgPost('/Inventory/WA_Mst_Customer_Get', {}))?.Lst_Mst_Customer || []}
          onSelect={c => {
            setCustomerCode(c.CustomerCode || c.CustomerCodeSys)
            setCustomerName(c.CustomerName || '')
            setPicker(null)
          }}
          onClose={() => setPicker(null)}
        />
      )}

      {picker?.type === 'prod' && (
        <PopupPickerModal
          title="Chọn Sản phẩm"
          columns={[{ label: 'Mã SP', key: 'ProductCode' }, { label: 'Tên sản phẩm', key: 'ProductName' }, { label: 'ĐVT', key: 'UnitCode' }, { label: 'Giá mua', key: 'UPBuy' }, { label: 'Giá bán', key: 'UPSell' }]}
          loadItems={async () => (await mgPost('/Inventory/WA_Mst_Product_Get', {}))?.Lst_Mst_Product || []}
          onSelect={p => {
            const idx = picker.lineIdx
            setLines(ls => ls.map((l, i) => i === idx ? {
              ...l,
              ProductCode: p.ProductCode,
              ProductName: p.ProductName || '',
              UnitCode: p.UnitCode || 'CAI',
              Price: mode === 'out' ? (p.UPSell || p.UPBuy || 100000) : (p.UPBuy || p.UPSell || 100000)
            } : l))
            setPicker(null)
          }}
          onClose={() => setPicker(null)}
        />
      )}
    </Modal>
  )
}

function InventoryDetailModal({ detail, onClose, onAction }) {
  const { kind, header, details = [], lots = [], serials = [], qrs = [] } = detail

  if (kind === 'in' || kind === 'out') {
    const isIn = kind === 'in'
    const no = isIn ? header?.iF_InvInNo : header?.iF_InvOutNo
    const st = isIn ? header?.iF_InvInStatus : header?.iF_InvOutStatus
    return (
      <Modal title={`Chi tiết phiếu ${isIn ? 'nhập' : 'xuất'} kho: ${no}`} size="wide" onClose={onClose}>
        <div className="dl">
          <div className="dl-item"><span className="k">Số phiếu</span><span className="v mono">{no}</span></div>
          <div className="dl-item"><span className="k">{isIn ? 'Kho nhập' : 'Kho xuất'}</span><span className="v mono">{isIn ? header?.invCodeIn : header?.invCodeOut}</span></div>
          <div className="dl-item"><span className="k">Khách hàng / NCC</span><span className="v">{header?.customerName || header?.customerCode || '—'}</span></div>
          <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={st} /></span></div>
          <div className="dl-item"><span className="k">Tổng giá trị</span><span className="v tnum">{fmtMoney(isIn ? header?.totalValInAfterDesc : header?.totalValOutAfterDesc)} đ</span></div>
          <div className="dl-item"><span className="k">Ghi chú</span><span className="v">{header?.remark || '—'}</span></div>
        </div>
        <div className="section-h">Chi tiết dòng hàng ({details.length})</div>
        <div className="table-wrap" style={{ marginBottom: 12 }}>
          <table>
            <thead><tr><th>Mã SP</th><th>Tên SP</th><th>ĐVT</th><th className="right">Số lượng</th><th className="right">Đơn giá</th><th className="right">Thành tiền</th></tr></thead>
            <tbody>
              {details.map((d, i) => (
                <tr key={i}>
                  <td><code>{d.productCode}</code></td>
                  <td>{d.mp_ProductName || '—'}</td>
                  <td>{d.unitCode}</td>
                  <td className="right tnum">{d.qty}</td>
                  <td className="right tnum">{fmtMoney(d.upIn ?? d.uPIn ?? d.upOut ?? d.uPOut)}</td>
                  <td className="right tnum" style={{ fontWeight: 600 }}>{fmtMoney(d.valInvIn ?? d.valInvOut ?? d.valInAfterDesc ?? d.valOutAfterDesc)}</td>
                </tr>
              ))}
              {details.length === 0 && <tr><td colSpan={6} className="muted">Không có dòng chi tiết.</td></tr>}
            </tbody>
          </table>
        </div>
        {(lots.length > 0 || serials.length > 0 || qrs.length > 0) && (
          <div className="dl">
            <div className="dl-item"><span className="k">Số dòng Lô (Lot)</span><span className="v tnum">{lots.length}</span></div>
            <div className="dl-item"><span className="k">Số dòng Serial</span><span className="v tnum">{serials.length}</span></div>
            <div className="dl-item"><span className="k">Số mã QR đính kèm</span><span className="v tnum">{qrs.length}</span></div>
          </div>
        )}
        {st === 'PENDING' && (
          <div className="modal-foot" style={{ margin: '12px -20px -18px' }}>
            <button type="button" className="btn danger sm" onClick={() => onAction(isIn ? '/Inventory/WA_InvF_InventoryIn_Cancel' : '/Inventory/WA_InvF_InventoryOut_Cancel', isIn ? { invInNo: no } : { invOutNo: no }, `Đã hủy phiếu ${no}`)}>Hủy phiếu</button>
            <button type="button" className="btn sm" onClick={() => onAction(isIn ? '/Inventory/WA_InvF_InventoryIn_Appr' : '/Inventory/WA_InvF_InventoryOut_Appr', isIn ? { invInNo: no } : { invOutNo: no }, `Đã duyệt phiếu ${no}`)}>Duyệt phiếu</button>
          </div>
        )}
      </Modal>
    )
  }

  if (kind === 'audit') {
    const no = header?.IF_InvAudNo
    const st = header?.IF_InvAuditStatus
    return (
      <Modal title={`Chi tiết phiếu kiểm kho: ${no}`} size="wide" onClose={onClose}>
        <div className="dl">
          <div className="dl-item"><span className="k">Số kiểm kho</span><span className="v mono">{no}</span></div>
          <div className="dl-item"><span className="k">Kho kiểm kê</span><span className="v mono">{header?.InvCodeAudit}</span></div>
          <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={st} /></span></div>
          <div className="dl-item"><span className="k">Người tạo / Ngày tạo</span><span className="v">{header?.CreateBy || '—'} · {fmtDateTime(header?.CreateDTimeUTC)}</span></div>
          <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Ghi chú kiểm kê</span><span className="v">{header?.Remark || '—'}</span></div>
        </div>
        <div className="section-h">Bảng đối soát chênh lệch tồn kho ({details.length} dòng)</div>
        <div className="table-wrap" style={{ marginBottom: 12 }}>
          <table>
            <thead><tr><th>Mã SP</th><th>Tên sản phẩm</th><th>ĐVT</th><th className="right">SL Sổ sách</th><th className="right">SL Thực tế</th><th className="right">Chênh lệch</th><th>Xử lý</th><th>Trạng thái</th></tr></thead>
            <tbody>
              {details.map((d, i) => {
                const diff = (Number(d.QtyActual) || 0) - (Number(d.QtyInit) || 0)
                return (
                  <tr key={i}>
                    <td><code>{d.ProductCode}</code></td>
                    <td>{d.mp_ProductName || '—'}</td>
                    <td>{d.UnitCode || 'CAI'}</td>
                    <td className="right tnum">{d.QtyInit}</td>
                    <td className="right tnum" style={{ fontWeight: 700 }}>{d.QtyActual}</td>
                    <td className="right tnum">
                      <Badge text={diff > 0 ? `+${diff}` : String(diff)} css={diff === 0 ? 'secondary' : diff > 0 ? 'success' : 'danger'} />
                    </td>
                    <td>{d.InventoryAction || '—'}</td>
                    <td><Badge text={d.IF_InvAuditStatusDtl || 'PENDING'} /></td>
                  </tr>
                )
              })}
              {details.length === 0 && <tr><td colSpan={8} className="muted">Chưa có chi tiết hàng hóa kiểm kê.</td></tr>}
            </tbody>
          </table>
        </div>
        {(lots.length > 0 || serials.length > 0) && (
          <div className="dl">
            <div className="dl-item"><span className="k">Chi tiết Lô kiểm kê</span><span className="v tnum">{lots.length} dòng</span></div>
            <div className="dl-item"><span className="k">Chi tiết Serial kiểm kê</span><span className="v tnum">{serials.length} dòng</span></div>
          </div>
        )}
        {(st === 'PENDING' || st === 'FINISH') && (
          <div className="modal-foot" style={{ margin: '12px -20px -18px' }}>
            {st === 'PENDING' && (
              <button type="button" className="btn ghost sm" onClick={() => onAction('/Inventory/WA_InvF_InvAudit_Finish', { invAudNo: no }, `Đã hoàn tất kiểm kê ${no}`)}>Hoàn tất kiểm kê</button>
            )}
            <button type="button" className="btn danger sm" onClick={() => onAction('/Inventory/WA_InvF_InvAudit_Cancel', { invAudNo: no }, `Đã hủy kiểm kho ${no}`)}>Hủy phiếu</button>
            <button type="button" className="btn sm" onClick={() => onAction('/Inventory/WA_InvF_InvAudit_Appr', { invAudNo: no }, `Đã duyệt kiểm kho ${no}`)}>Duyệt cân bằng kho</button>
          </div>
        )}
      </Modal>
    )
  }

  if (kind === 'move') {
    const no = header?.IF_MONo
    const st = header?.IF_MOStatus
    return (
      <Modal title={`Chi tiết phiếu điều chuyển: ${no}`} size="wide" onClose={onClose}>
        <div className="dl">
          <div className="dl-item"><span className="k">Số điều chuyển</span><span className="v mono">{no}</span></div>
          <div className="dl-item"><span className="k">Luồng điều chuyển</span><span className="v mono">{header?.InvCodeOut} → {header?.InvCodeIn}</span></div>
          <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={st} /></span></div>
          <div className="dl-item"><span className="k">Ngày tạo</span><span className="v">{fmtDateTime(header?.CreateDTimeUTC)}</span></div>
          <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Ghi chú điều chuyển</span><span className="v">{header?.Remark || '—'}</span></div>
        </div>
        <div className="section-h">Danh sách hàng hóa điều chuyển ({details.length} dòng)</div>
        <div className="table-wrap" style={{ marginBottom: 12 }}>
          <table>
            <thead><tr><th>Mã SP</th><th>Mã SP người dùng</th><th>Kho xuất → Kho nhập</th><th>ĐVT</th><th className="right">Số lượng</th><th>Trạng thái</th><th>Ghi chú</th></tr></thead>
            <tbody>
              {details.map((d, i) => (
                <tr key={i}>
                  <td><code>{d.ProductCode}</code></td>
                  <td className="muted">{d.mp_ProductCodeUser || '—'}</td>
                  <td><code>{d.InvCodeOut || header?.InvCodeOut}</code> → <code>{d.InvCodeIn || header?.InvCodeIn}</code></td>
                  <td>{d.UnitCode || 'CAI'}</td>
                  <td className="right tnum" style={{ fontWeight: 700 }}>{d.Qty}</td>
                  <td><Badge text={d.IF_MOStatusDtl || 'PENDING'} /></td>
                  <td className="muted">{d.Remark || '—'}</td>
                </tr>
              ))}
              {details.length === 0 && <tr><td colSpan={7} className="muted">Chưa có dòng hàng hóa điều chuyển.</td></tr>}
            </tbody>
          </table>
        </div>
        {(lots.length > 0 || serials.length > 0) && (
          <div className="dl">
            <div className="dl-item"><span className="k">Số lô đính kèm</span><span className="v tnum">{lots.length} dòng</span></div>
            <div className="dl-item"><span className="k">Số serial đính kèm</span><span className="v tnum">{serials.length} dòng</span></div>
          </div>
        )}
        {st === 'PENDING' && (
          <div className="modal-foot" style={{ margin: '12px -20px -18px' }}>
            <button type="button" className="btn danger sm" onClick={() => onAction('/Inventory/WA_InvF_MoveOrd_Cancel', { iFMONo: no }, `Đã hủy điều chuyển ${no}`)}>Hủy phiếu</button>
            <button type="button" className="btn sm" onClick={() => onAction('/Inventory/WA_InvF_MoveOrd_Appr', { iFMONo: no }, `Đã duyệt điều chuyển ${no}`)}>Duyệt điều chuyển</button>
          </div>
        )}
      </Modal>
    )
  }

  // balance detail
  return (
    <Modal title={`Chi tiết tồn kho: ${header?.invCode} · ${header?.productCode}`} size="wide" onClose={onClose}>
      <div className="dl">
        <div className="dl-item"><span className="k">Mã kho</span><span className="v mono">{header?.invCode}</span></div>
        <div className="dl-item"><span className="k">Mã sản phẩm</span><span className="v mono">{header?.productCode}</span></div>
        <div className="dl-item"><span className="k">Tồn tổng OK</span><span className="v tnum">{header?.qtyTotalOK}</span></div>
        <div className="dl-item"><span className="k">Khả dụng OK</span><span className="v tnum" style={{ color: 'var(--ok)' }}>{header?.qtyAvailOK}</span></div>
        <div className="dl-item"><span className="k">Đang tạm khóa</span><span className="v tnum">{header?.qtyBlockOK}</span></div>
        <div className="dl-item"><span className="k">Tồn hàng lỗi (NG)</span><span className="v tnum">{header?.qtyTotalNG ?? 0}</span></div>
      </div>

      <div className="section-h">Tồn kho theo Lô ({lots.length})</div>
      <div className="table-wrap" style={{ marginBottom: 14 }}>
        <table>
          <thead><tr><th>Số lô (Lot)</th><th className="right">Tổng OK</th><th className="right">Khả dụng</th><th className="right">Tạm khóa</th><th>Ngày SX</th><th>Hạn dùng</th></tr></thead>
          <tbody>
            {lots.map((l, i) => (
              <tr key={i}>
                <td><code>{l.ProductLotNo}</code></td>
                <td className="right tnum" style={{ fontWeight: 700 }}>{l.QtyTotalOK}</td>
                <td className="right tnum" style={{ color: 'var(--ok)' }}>{l.QtyAvailOK}</td>
                <td className="right tnum">{l.QtyBlockOK}</td>
                <td className="muted">{l.ProductionDate || '—'}</td>
                <td className="muted">{l.ExpiredDate || '—'}</td>
              </tr>
            ))}
            {lots.length === 0 && <tr><td colSpan={6} className="muted">Sản phẩm này không quản lý theo lô hoặc chưa có lô tồn.</td></tr>}
          </tbody>
        </table>
      </div>

      <div className="section-h">Danh sách Serial tồn kho ({serials.length})</div>
      <div className="table-wrap">
        <table>
          <thead><tr><th>Số Serial</th><th>Số lô</th><th>Trạng thái khóa</th><th>Trạng thái NG</th><th>Cập nhật</th></tr></thead>
          <tbody>
            {serials.slice(0, 50).map((s, i) => (
              <tr key={i}>
                <td><code>{s.SerialNo}</code></td>
                <td>{s.ProductLotNo || '—'}</td>
                <td><Badge text={s.BlockStatus === '1' ? 'Đang khóa' : 'Khả dụng'} css={s.BlockStatus === '1' ? 'warning' : 'success'} /></td>
                <td><Badge text={s.FlagNG === '1' ? 'NG' : 'OK'} css={s.FlagNG === '1' ? 'danger' : 'success'} /></td>
                <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(s.LogLUDTimeUTC)}</td>
              </tr>
            ))}
            {serials.length === 0 && <tr><td colSpan={5} className="muted">Không có Serial tồn kho.</td></tr>}
          </tbody>
        </table>
      </div>
    </Modal>
  )
}
