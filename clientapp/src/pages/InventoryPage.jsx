import React, { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, exportCurrentTable, fmtDateTime, fmtMoney, mgPost } from '../api'
import { Badge, Field, Flash, Modal, Pagination, PickerInput, PopupPickerModal, TableExportButtons, paginateList } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'

export function InventoryPage() {
  const navigate = useNavigate()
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

  const [balanceDetail, setBalanceDetail] = useState(null)
  const [filterPicker, setFilterPicker] = useState(false)

  const loadMaster = async () => {
    try {
      const w = await mgPost('/Inventory/WA_Mst_Inventory_Get', {})
      setWarehouses(w?.Lst_Mst_Inventory || [])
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

  const openInDetail = (no) => { if (no) navigate(`/inventory/in/${encodeURIComponent(no)}`) }
  const openOutDetail = (no) => { if (no) navigate(`/inventory/out/${encodeURIComponent(no)}`) }
  const openAuditDetail = (a) => { if (a?.IF_InvAudNo) navigate(`/inventory/audit/${encodeURIComponent(a.IF_InvAudNo)}`) }
  const openMoveDetail = (m) => { if (m?.IF_MONo) navigate(`/inventory/move/${encodeURIComponent(m.IF_MONo)}`) }

  const openBalanceDetail = async (b) => {
    try {
      const [lotRes, serRes] = await Promise.all([
        mgPost('/Inventory/WA_Inv_InventoryBalanceLot_Get', { invCode: b.invCode, productCode: b.productCode }),
        mgPost('/Inventory/WA_Inv_InventoryBalanceSerial_Get', { invCode: b.invCode, productCode: b.productCode })
      ])
      setBalanceDetail({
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
        <button type="button" className="btn" onClick={() => navigate('/inventory/in/new')}>+ Phiếu nhập kho</button>
        <button type="button" className="btn primary" onClick={() => navigate('/inventory/out/new')}>+ Phiếu xuất kho</button>
        <button type="button" className="btn ghost" onClick={() => navigate('/inventory/audit/new')}>+ Kiểm kho</button>
        <button type="button" className="btn gray" onClick={() => navigate('/inventory/move/new')}>+ Điều chuyển</button>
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
          <Field label="Mã kho">
            <PickerInput value={invCode} onChange={setInvCode} placeholder="-- Tất cả kho --" onPick={() => setFilterPicker(true)} />
          </Field>
          <Field label="Trạng thái" style={{ maxWidth: 180 }}>
            <select value={status} onChange={e => setStatus(e.target.value)}>
              <option value="">-- Tất cả --</option>
              <option value="PENDING">Chờ duyệt</option>
              <option value="APPROVE">Đã duyệt</option>
              <option value="FINISH">Hoàn thành</option>
              <option value="CANCEL">Đã hủy</option>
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
            <table data-no-row-detail="true">
              <thead><tr><th>Số phiếu nhập</th><th>Kho nhập</th><th>Loại</th><th>NCC / KH</th><th className="right">Tổng tiền</th><th>Trạng thái</th><th>Ghi chú</th><th>Ngày tạo</th><th className="right">Thao tác</th></tr></thead>
              <tbody>
                {slice.map(x => (
                  <tr key={x.iF_InvInNo || x.id} data-no-row-detail="true" className="clickable" onClick={() => openInDetail(x.iF_InvInNo)}>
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
            <table data-no-row-detail="true">
              <thead><tr><th>Số phiếu xuất</th><th>Kho xuất</th><th>Loại xuất</th><th>Khách hàng</th><th className="right">Tổng tiền</th><th>Hồ sơ</th><th>Trạng thái</th><th>Ghi chú</th><th className="right">Thao tác</th></tr></thead>
              <tbody>
                {slice.map(x => (
                  <tr key={x.iF_InvOutNo || x.id} data-no-row-detail="true" className="clickable" onClick={() => openOutDetail(x.iF_InvOutNo)}>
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
            <table data-no-row-detail="true">
              <thead><tr><th>Số kiểm kho</th><th>Kho kiểm</th><th>Trạng thái</th><th>Ghi chú</th><th>Ngày tạo</th><th className="right">Thao tác</th></tr></thead>
              <tbody>
                {slice.map(a => (
                  <tr key={a.IF_InvAudNo} data-no-row-detail="true" className="clickable" onClick={() => openAuditDetail(a)}>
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
            <table data-no-row-detail="true">
              <thead><tr><th>Số điều chuyển</th><th>Kho xuất → Kho nhập</th><th>Trạng thái</th><th>Ghi chú</th><th>Ngày tạo</th><th className="right">Thao tác</th></tr></thead>
              <tbody>
                {slice.map(m => (
                  <tr key={m.IF_MONo} data-no-row-detail="true" className="clickable" onClick={() => openMoveDetail(m)}>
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

      {balanceDetail && (
        <Modal title={`Chi tiết tồn kho: ${balanceDetail.header?.invCode} · ${balanceDetail.header?.productCode}`} size="wide" onClose={() => setBalanceDetail(null)}>
          <div className="dl">
            <div className="dl-item"><span className="k">Mã kho</span><span className="v mono">{balanceDetail.header?.invCode}</span></div>
            <div className="dl-item"><span className="k">Mã sản phẩm</span><span className="v mono">{balanceDetail.header?.productCode}</span></div>
            <div className="dl-item"><span className="k">Tồn tổng OK</span><span className="v tnum">{balanceDetail.header?.qtyTotalOK}</span></div>
            <div className="dl-item"><span className="k">Khả dụng OK</span><span className="v tnum" style={{ color: 'var(--ok)' }}>{balanceDetail.header?.qtyAvailOK}</span></div>
            <div className="dl-item"><span className="k">Đang tạm khóa</span><span className="v tnum">{balanceDetail.header?.qtyBlockOK}</span></div>
            <div className="dl-item"><span className="k">Tồn hàng lỗi (NG)</span><span className="v tnum">{balanceDetail.header?.qtyTotalNG ?? 0}</span></div>
          </div>

          <div className="section-h">Tồn kho theo Lô ({(balanceDetail.lots || []).length})</div>
          <div className="table-wrap" style={{ marginBottom: 14 }}>
            <table>
              <thead><tr><th>Số lô (Lot)</th><th className="right">Tổng OK</th><th className="right">Khả dụng</th><th className="right">Tạm khóa</th><th>Ngày SX</th><th>Hạn dùng</th></tr></thead>
              <tbody>
                {(balanceDetail.lots || []).map((l, i) => (
                  <tr key={i}>
                    <td><code>{l.ProductLotNo}</code></td>
                    <td className="right tnum" style={{ fontWeight: 700 }}>{l.QtyTotalOK}</td>
                    <td className="right tnum" style={{ color: 'var(--ok)' }}>{l.QtyAvailOK}</td>
                    <td className="right tnum">{l.QtyBlockOK}</td>
                    <td className="muted">{l.ProductionDate || '—'}</td>
                    <td className="muted">{l.ExpiredDate || '—'}</td>
                  </tr>
                ))}
                {(balanceDetail.lots || []).length === 0 && <tr><td colSpan={6} className="muted">Sản phẩm này không quản lý theo lô hoặc chưa có lô tồn.</td></tr>}
              </tbody>
            </table>
          </div>

          <div className="section-h">Danh sách Serial tồn kho ({(balanceDetail.serials || []).length})</div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Số Serial</th><th>Số lô</th><th>Trạng thái khóa</th><th>Trạng thái NG</th><th>Cập nhật</th></tr></thead>
              <tbody>
                {(balanceDetail.serials || []).slice(0, 50).map((s, i) => (
                  <tr key={i}>
                    <td><code>{s.SerialNo}</code></td>
                    <td>{s.ProductLotNo || '—'}</td>
                    <td><Badge text={s.BlockStatus === '1' ? 'Đang khóa' : 'Khả dụng'} css={s.BlockStatus === '1' ? 'warning' : 'success'} /></td>
                    <td><Badge text={s.FlagNG === '1' ? 'NG' : 'OK'} css={s.FlagNG === '1' ? 'danger' : 'success'} /></td>
                    <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(s.LogLUDTimeUTC)}</td>
                  </tr>
                ))}
                {(balanceDetail.serials || []).length === 0 && <tr><td colSpan={5} className="muted">Không có Serial tồn kho.</td></tr>}
              </tbody>
            </table>
          </div>
        </Modal>
      )}
    </>
  )
}
