import React, { useEffect, useState } from 'react'
import { api, exportCurrentTable, fmtDateTime, mgPost } from '../api'
import { Badge, Field, Flash, Modal, Pagination, PickerInput, PopupPickerModal, TableExportButtons, paginateList } from '../components/UiKit'
import { WorkflowStepper } from '../components/EnterprisePrimitives'
import { useVinaPageExport } from '../vinacore-ui'

export function InBrandPage() {
  const [tab, setTab] = useState('stamps') // stamps | boxes | blocks | broken
  const [q, setQ] = useState('')
  const [boxNo, setBoxNo] = useState('')
  const [page, setPage] = useState(1)
  const [msg, setMsg] = useState(null)

  const [stamps, setStamps] = useState([])
  const [boxes, setBoxes] = useState([])
  const [blkData, setBlkData] = useState({ blocks: [], inOuts: [] })
  const [genTimes, setGenTimes] = useState([])
  const [broken, setBroken] = useState([])
  const [detail, setDetail] = useState(null)
  const [extraDetail, setExtraDetail] = useState(null) // { kind: 'block' | 'broken', row }

  // Form states
  const [mapF, setMapF] = useState({ idNo: '', boxNo: 'BOX_NEW_01', invCode: 'KHO_TONG', productCode: 'PRD001' })
  const [mergeF, setMergeF] = useState({ boxNo: '', refBoxNo: '' })
  const [pinF, setPinF] = useState({ idNo: '', pin: '', phone: '0901234567', dealer: 'Đại lý Demo' })
  const [blkF, setBlkF] = useState({ boxNo: '', blockNo: '' })
  const [brkF, setBrkF] = useState({ workShopCode: 'XUONG_1', idNo: '' })
  const [picker, setPicker] = useState(null) // 'stampMap' | 'stampPin' | 'stampBrk' | 'whMap' | 'prdMap'

  const loadAll = async () => {
    try {
      const [rStamps, rBoxes, rBlks, rGen, rBrk] = await Promise.all([
        api.stamps(q, boxNo),
        api.boxes(q),
        api.blocks(),
        mgPost('/InBrand/WA_Inv_GenTimes_Get', {}),
        mgPost('/InBrand/WA_InvF_BrokenStamp_Get', {})
      ])
      const sList = rStamps.data || []
      setStamps(sList)
      setBoxes(rBoxes.data || [])
      setBlkData(rBlks.data || { blocks: [], inOuts: [] })
      setGenTimes(rGen?.Lst_Inv_GenTimes || [])
      setBroken(rBrk?.Lst_InvF_BrokenStamp || [])
      if (sList[0] && !mapF.idNo) {
        const unboxed = sList.find(x => !x.boxNo) || sList[0]
        const firstPin = sList.find(x => x.secretNo) || sList[0]
        setMapF(s => ({ ...s, idNo: unboxed.idNo || '', productCode: unboxed.productCode || 'PRD001' }))
        setPinF(s => ({ ...s, idNo: firstPin.idNo || '', pin: firstPin.secretNo || '' }))
      }
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  useEffect(() => { loadAll() }, [])

  const doMapBox = async (e) => {
    e.preventDefault()
    if (!mapF.idNo.trim() || !mapF.boxNo.trim()) { setMsg({ ok: false, text: 'Cần nhập IDNo và BoxNo.' }); return }
    try {
      await api.mapBoxRest({
        IDNo: mapF.idNo.trim(),
        BoxNo: mapF.boxNo.trim(),
        InvCode: mapF.invCode.trim() || 'KHO_TONG',
        ProductCode: mapF.productCode.trim() || 'PRD001'
      })
      setMsg({ ok: true, text: `Đã ghép tem ${mapF.idNo} vào thùng ${mapF.boxNo}.` })
      loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const doMergeBox = async (e) => {
    e.preventDefault()
    try {
      await mgPost('/InBrand/WA_Map_IDInBox_Merge', { BoxNo: mergeF.boxNo.trim(), RefBoxNo: mergeF.refBoxNo.trim() })
      setMsg({ ok: true, text: `Đã gộp thùng ${mergeF.refBoxNo} vào ${mergeF.boxNo}.` })
      loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const doActivatePin = async (e) => {
    e.preventDefault()
    try {
      await mgPost('/InBrand/WA_RptSv_InvID_UpdWarrantyDateStartFromPIN', {
        idNo: pinF.idNo.trim(),
        pin: pinF.pin.trim(),
        phoneNoUser: pinF.phone.trim(),
        dealerNameUser: pinF.dealer.trim()
      })
      setMsg({ ok: true, text: `Đã kích hoạt bảo hành PIN cho tem ${pinF.idNo}.` })
      loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const doAddBlock = async (e) => {
    e.preventDefault()
    try {
      await mgPost('/InBrand/WA_Map_Block_Add', {
        Map_Block: { BoxNo: blkF.boxNo.trim(), BlockNo: blkF.blockNo.trim() || undefined }
      })
      setMsg({ ok: true, text: `Đã tạo Block cho thùng ${blkF.boxNo}.` })
      loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const doBroken = async (e) => {
    e.preventDefault()
    try {
      await mgPost('/InBrand/WA_InvF_BrokenStamp_Save', {
        InvF_BrokenStamp: { WorkShopCode: brkF.workShopCode.trim() || 'XUONG_1' },
        Lst_IDNo: brkF.idNo.trim() ? [brkF.idNo.trim()] : []
      })
      setMsg({ ok: true, text: `Đã ghi nhận phiếu tem hỏng cho ${brkF.idNo || 'xưởng'}.` })
      loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const inspectStamp = async (idNo) => {
    try {
      const r = await api.stampDetail(idNo)
      setDetail(r.data)
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const [pageSize, setPageSize] = useState(15)
  const list = tab === 'stamps' ? stamps : tab === 'boxes' ? boxes : tab === 'blocks' ? (blkData.blocks || []) : broken
  const { slice, total, safePage } = paginateList(list, page, pageSize)

  useVinaPageExport({
    title: tab === 'stamps' ? 'Danh sách Tem Xác thực QR InBrand'
      : tab === 'boxes' ? 'Danh sách Ghép Thùng InBrand'
      : tab === 'blocks' ? 'Danh sách Map Block InBrand'
      : 'Danh sách Phiếu Tem Hỏng InBrand',
    onExportExcel: () => {
      if (tab === 'stamps') return exportCurrentTable('xlsx', 'Danh sách Tem Xác thực QR InBrand', ['IDNo', 'Mã SP', 'Tên sản phẩm', 'Kho', 'BoxNo', 'BlockNo', 'Trạng thái BH'], stamps.map(s => [s.idNo, s.productCode, s.mp_ProductName || '', s.invCode, s.boxNo || '—', s.blockNo || '—', s.phoneNoUser ? `${s.phoneNoUser} (${s.warrantyDateStart || ''})` : 'Chưa kích hoạt']), 'TemInBrand')
      if (tab === 'boxes') return exportCurrentTable('xlsx', 'Danh sách Ghép Thùng InBrand', ['BoxNo', 'IDNo', 'Kho', 'Mã SP', 'Thùng gốc', 'Thời gian quét'], boxes.map(m => [m.boxNo, m.idNo, m.invCode, m.productCode, m.refBoxNo || '—', fmtDateTime(m.mobileScanDTime)]), 'GhepThung')
      if (tab === 'blocks') return exportCurrentTable('xlsx', 'Danh sách Block InBrand', ['BlockNo', 'BoxNo', 'Kho', 'Trạng thái', 'Cập nhật'], (blkData.blocks || []).map(b => [b.blockNo, b.boxNo, b.invCode || '—', b.flagActive === '1' ? 'ACTIVE' : 'OFF', fmtDateTime(b.logLUDTimeUTC)]), 'MapBlock')
      return exportCurrentTable('xlsx', 'Danh sách Phiếu Tem Hỏng InBrand', ['Số phiếu hỏng', 'Xưởng', 'Trạng thái', 'Ngày tạo'], broken.map(b => [b.IF_BrokenStampNo || b.GenTimesNo, b.WorkShopCode, b.IF_BSStatus || 'SAVED', fmtDateTime(b.CreateDTimeUTC)]), 'TemHong')
    },
    onExportPdf: () => {
      if (tab === 'stamps') return exportCurrentTable('pdf', 'DANH SÁCH TEM XÁC THỰC QR INBRAND', ['IDNo', 'Sản phẩm', 'Kho', 'BoxNo', 'BlockNo', 'Bảo hành PIN'], stamps.map(s => [s.idNo, s.productCode, s.invCode, s.boxNo || '—', s.blockNo || '—', s.phoneNoUser ? s.phoneNoUser : 'Chưa kích hoạt']))
      if (tab === 'boxes') return exportCurrentTable('pdf', 'DANH SÁCH GHÉP THÙNG INBRAND', ['BoxNo', 'IDNo', 'Kho', 'Mã SP', 'Thùng gốc', 'Thời gian'], boxes.map(m => [m.boxNo, m.idNo, m.invCode, m.productCode, m.refBoxNo || '—', fmtDateTime(m.mobileScanDTime)]))
      if (tab === 'blocks') return exportCurrentTable('pdf', 'DANH SÁCH MAP BLOCK INBRAND', ['BlockNo', 'BoxNo', 'Kho', 'Trạng thái', 'Cập nhật'], (blkData.blocks || []).map(b => [b.blockNo, b.boxNo, b.invCode || '—', b.flagActive === '1' ? 'ACTIVE' : 'OFF', fmtDateTime(b.logLUDTimeUTC)]))
      return exportCurrentTable('pdf', 'DANH SÁCH PHIẾU TEM HỎNG INBRAND', ['Số phiếu hỏng', 'Xưởng', 'Trạng thái', 'Ngày tạo'], broken.map(b => [b.IF_BrokenStampNo || b.GenTimesNo, b.WorkShopCode, b.IF_BSStatus || 'SAVED', fmtDateTime(b.CreateDTimeUTC)]))
    }
  }, [tab, stamps, boxes, blkData, broken])

  return (
    <>
      <div className="toolbar">
        <div style={{ flex: 1 }}>
          <h1 style={{ margin: 0 }}>Tem InBrand — Xác thực QR, Ghép thùng, Block &amp; Bảo hành</h1>
          <div className="muted" style={{ fontSize: 12.5 }}>Tra cứu vòng đời tem QR, đóng gói thùng/block, kích hoạt bảo hành PIN và ghi nhận tem hỏng</div>
        </div>
        <TableExportButtons />
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="grid kpis" style={{ marginBottom: 14 }}>
        <div className="kpi"><div className="v">{stamps.length}</div><div className="l">Tem xác thực</div></div>
        <div className="kpi"><div className="v">{boxes.length}</div><div className="l">Ghép thùng (Box)</div></div>
        <div className="kpi"><div className="v">{(blkData.blocks || []).length}</div><div className="l">Map Block</div></div>
        <div className="kpi"><div className="v">{genTimes.length}</div><div className="l">Lô sinh tem</div></div>
        <div className="kpi"><div className="v">{broken.length}</div><div className="l">Phiếu tem hỏng</div></div>
      </div>

      <div className="card">
        <div className="row">
          <Field label="Tìm theo IDNo / BoxNo / Mã SP">
            <input value={q} onChange={e => setQ(e.target.value)} placeholder="ID..., BOX..., PRD001..." />
          </Field>
          <Field label="Mã thùng (BoxNo)" style={{ maxWidth: 220 }}>
            <input value={boxNo} onChange={e => setBoxNo(e.target.value)} placeholder="BOX001" />
          </Field>
          <div style={{ flex: 'none', display: 'flex', gap: 6 }}>
            <button type="button" className="btn" onClick={() => { setPage(1); loadAll() }}>Tìm kiếm</button>
            <button type="button" className="btn gray" onClick={() => { setQ(''); setBoxNo(''); setPage(1); setTimeout(loadAll, 0) }}>Xóa lọc</button>
          </div>
        </div>
      </div>

      <div className="grid" style={{ gridTemplateColumns: 'repeat(auto-fit, minmax(310px, 1fr))', marginBottom: 16 }}>
        <form onSubmit={doMapBox} className="card" style={{ marginBottom: 0 }}>
          <h2>1. Ghép tem vào thùng</h2>
          <div className="row" style={{ marginBottom: 8 }}>
            <Field label="Mã tem (IDNo)">
              <PickerInput value={mapF.idNo} onChange={v => setMapF({ ...mapF, idNo: v })} onPick={() => setPicker('stampMap')} />
            </Field>
            <Field label="Mã thùng (BoxNo)">
              <input value={mapF.boxNo} onChange={e => setMapF({ ...mapF, boxNo: e.target.value })} placeholder="BOX_NEW_01" />
            </Field>
          </div>
          <div className="row" style={{ marginBottom: 10 }}>
            <Field label="Kho">
              <PickerInput value={mapF.invCode} onChange={v => setMapF({ ...mapF, invCode: v })} onPick={() => setPicker('whMap')} />
            </Field>
            <Field label="Sản phẩm">
              <PickerInput value={mapF.productCode} onChange={v => setMapF({ ...mapF, productCode: v })} onPick={() => setPicker('prdMap')} />
            </Field>
          </div>
          <button type="submit" className="btn" style={{ width: '100%' }}>Ghép vào thùng</button>
        </form>

        <form onSubmit={doActivatePin} className="card" style={{ marginBottom: 0 }}>
          <h2>2. Kích hoạt bảo hành PIN</h2>
          <div className="row" style={{ marginBottom: 8 }}>
            <Field label="Mã tem (IDNo)">
              <PickerInput value={pinF.idNo} onChange={v => setPinF({ ...pinF, idNo: v })} onPick={() => setPicker('stampPin')} />
            </Field>
            <Field label="Mã PIN (SecretNo)">
              <input value={pinF.pin} onChange={e => setPinF({ ...pinF, pin: e.target.value })} placeholder="PIN..." />
            </Field>
          </div>
          <div className="row" style={{ marginBottom: 10 }}>
            <Field label="SĐT người dùng"><input value={pinF.phone} onChange={e => setPinF({ ...pinF, phone: e.target.value })} /></Field>
            <Field label="Đại lý"><input value={pinF.dealer} onChange={e => setPinF({ ...pinF, dealer: e.target.value })} /></Field>
          </div>
          <button type="submit" className="btn primary" style={{ width: '100%' }}>Kích hoạt bảo hành</button>
        </form>

        <div className="card" style={{ marginBottom: 0 }}>
          <h2>3. Gộp thùng / Block / Tem hỏng</h2>
          <form onSubmit={doMergeBox} className="row" style={{ marginBottom: 8 }}>
            <input value={mergeF.refBoxNo} onChange={e => setMergeF({ ...mergeF, refBoxNo: e.target.value })} placeholder="Thùng nguồn" />
            <input value={mergeF.boxNo} onChange={e => setMergeF({ ...mergeF, boxNo: e.target.value })} placeholder="Thùng đích" />
            <button type="submit" className="btn sm gray" style={{ flex: 'none' }}>Gộp thùng</button>
          </form>
          <form onSubmit={doAddBlock} className="row" style={{ marginBottom: 8 }}>
            <input value={blkF.boxNo} onChange={e => setBlkF({ ...blkF, boxNo: e.target.value })} placeholder="BoxNo tạo Block" />
            <input value={blkF.blockNo} onChange={e => setBlkF({ ...blkF, blockNo: e.target.value })} placeholder="BlockNo (tuỳ chọn)" />
            <button type="submit" className="btn sm ghost" style={{ flex: 'none' }}>Tạo Block</button>
          </form>
          <form onSubmit={doBroken} className="row">
            <input value={brkF.workShopCode} onChange={e => setBrkF({ ...brkF, workShopCode: e.target.value })} placeholder="Xưởng" style={{ maxWidth: 100 }} />
            <PickerInput value={brkF.idNo} onChange={v => setBrkF({ ...brkF, idNo: v })} placeholder="IDNo tem hỏng" onPick={() => setPicker('stampBrk')} />
            <button type="submit" className="btn sm danger" style={{ flex: 'none' }}>Báo hỏng</button>
          </form>
        </div>
      </div>

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'stamps' ? 'active' : ''}`} onClick={() => { setTab('stamps'); setPage(1) }}>Tem xác thực ({stamps.length})</button>
        <button type="button" className={`tab-btn ${tab === 'boxes' ? 'active' : ''}`} onClick={() => { setTab('boxes'); setPage(1) }}>Ghép thùng ({boxes.length})</button>
        <button type="button" className={`tab-btn ${tab === 'blocks' ? 'active' : ''}`} onClick={() => { setTab('blocks'); setPage(1) }}>Block &amp; Phiếu xuất ({(blkData.blocks || []).length})</button>
        <button type="button" className={`tab-btn ${tab === 'broken' ? 'active' : ''}`} onClick={() => { setTab('broken'); setPage(1) }}>Tem hỏng &amp; Lô sinh ({broken.length})</button>
      </div>

      <div className="card" style={{ padding: 0 }}>
        <div className="table-wrap">
          {tab === 'stamps' && (
            <table>
              <thead><tr><th>IDNo</th><th>Sản phẩm</th><th>Kho</th><th>Thùng (BoxNo)</th><th>Block</th><th>Nhập / Bán</th><th>Bảo hành PIN</th><th className="right">Thao tác</th></tr></thead>
              <tbody>
                {slice.map(s => (
                  <tr key={s.idNo || s.id} className="clickable" onClick={() => inspectStamp(s.idNo)}>
                    <td><code>{s.idNo}</code></td>
                    <td><code>{s.productCode}</code> <span className="muted" style={{ fontSize: 12 }}>{s.mp_ProductName}</span></td>
                    <td>{s.invCode}</td>
                    <td><code>{s.boxNo || '—'}</code></td>
                    <td><code>{s.blockNo || '—'}</code></td>
                    <td><Badge text={s.flagUI === '1' ? 'IN' : 'NEW'} css={s.flagUI === '1' ? 'success' : 'secondary'} /> <Badge text={s.flagSales === '1' ? 'OUT' : 'STOCK'} css={s.flagSales === '1' ? 'primary' : 'info'} /></td>
                    <td style={{ fontSize: 12 }}>{s.phoneNoUser ? `${s.phoneNoUser} (${s.warrantyDateStart || ''})` : 'Chưa kích hoạt'}</td>
                    <td className="right" onClick={e => e.stopPropagation()}><button type="button" className="btn xs gray" onClick={() => inspectStamp(s.idNo)}>Chi tiết QR</button></td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={8} className="muted">Chưa có dữ liệu tem.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'boxes' && (
            <table>
              <thead><tr><th>BoxNo</th><th>IDNo</th><th>Kho</th><th>Sản phẩm</th><th>Thùng gốc</th><th>Gộp</th><th>Thời gian quét</th><th className="right">Chi tiết</th></tr></thead>
              <tbody>
                {slice.map((m, i) => (
                  <tr key={i} className="clickable" onClick={() => m.idNo ? inspectStamp(m.idNo) : setExtraDetail({ kind: 'box', row: m })}>
                    <td><code>{m.boxNo}</code></td>
                    <td><code>{m.idNo}</code></td>
                    <td>{m.invCode}</td>
                    <td><code>{m.productCode}</code> {m.productName}</td>
                    <td>{m.refBoxNo || '—'}</td>
                    <td><Badge text={m.flagMerge === '1' ? 'Đã gộp' : 'Thường'} css={m.flagMerge === '1' ? 'info' : 'secondary'} /></td>
                    <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(m.mobileScanDTime)}</td>
                    <td className="right" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => m.idNo ? inspectStamp(m.idNo) : setExtraDetail({ kind: 'box', row: m })}>Xem</button>
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={8} className="muted">Chưa có dữ liệu ghép thùng.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'blocks' && (
            <table>
              <thead><tr><th>BlockNo</th><th>BoxNo</th><th>Kho</th><th>Trạng thái</th><th>Cập nhật</th><th className="right">Chi tiết</th></tr></thead>
              <tbody>
                {slice.map((b, i) => (
                  <tr key={i} className="clickable" onClick={() => setExtraDetail({ kind: 'block', row: b })}>
                    <td><code>{b.blockNo}</code></td>
                    <td><code>{b.boxNo}</code></td>
                    <td>{b.invCode || '—'}</td>
                    <td><Badge text={b.flagActive === '1' ? 'ACTIVE' : 'OFF'} /></td>
                    <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(b.logLUDTimeUTC)}</td>
                    <td className="right" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => setExtraDetail({ kind: 'block', row: b })}>Chi tiết</button>
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={6} className="muted">Chưa có dữ liệu Block.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'broken' && (
            <table>
              <thead><tr><th>Số phiếu hỏng</th><th>Xưởng</th><th>Trạng thái</th><th>Ngày tạo</th><th className="right">Chi tiết</th></tr></thead>
              <tbody>
                {slice.map((b, i) => (
                  <tr key={i} className="clickable" onClick={() => setExtraDetail({ kind: 'broken', row: b })}>
                    <td><code>{b.IF_BrokenStampNo || b.GenTimesNo}</code></td>
                    <td>{b.WorkShopCode}</td>
                    <td><Badge text={b.IF_BSStatus || 'SAVED'} /></td>
                    <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(b.CreateDTimeUTC)}</td>
                    <td className="right" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs gray" onClick={() => setExtraDetail({ kind: 'broken', row: b })}>Chi tiết</button>
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={5} className="muted">Chưa có phiếu tem hỏng.</td></tr>}
              </tbody>
            </table>
          )}
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={pageSize} onPage={setPage} onPageSize={(sz) => { setPageSize(sz); setPage(1) }} /></div>
      </div>

      {detail && <InBrandStampDetailModal detail={detail} onClose={() => setDetail(null)} />}

      {extraDetail && (
        <Modal
          title={extraDetail.kind === 'block' ? `Chi tiết Block ${extraDetail.row.blockNo}` : extraDetail.kind === 'box' ? `Chi tiết ghép thùng ${extraDetail.row.boxNo}` : `Chi tiết phiếu tem hỏng ${extraDetail.row.IF_BrokenStampNo || extraDetail.row.GenTimesNo}`}
          size="wide"
          onClose={() => setExtraDetail(null)}
        >
          {extraDetail.kind === 'block' && (
            <div className="dl">
              <div className="dl-item"><span className="k">Mã Block</span><span className="v mono">{extraDetail.row.blockNo}</span></div>
              <div className="dl-item"><span className="k">Mã thùng (BoxNo)</span><span className="v mono">{extraDetail.row.boxNo}</span></div>
              <div className="dl-item"><span className="k">Kho lưu trữ</span><span className="v mono">{extraDetail.row.invCode || '—'}</span></div>
              <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={extraDetail.row.flagActive === '1' ? 'ACTIVE' : 'OFF'} /></span></div>
              <div className="dl-item"><span className="k">Người cập nhật</span><span className="v">{extraDetail.row.logLUBy || '—'}</span></div>
              <div className="dl-item"><span className="k">Cập nhật cuối</span><span className="v">{fmtDateTime(extraDetail.row.logLUDTimeUTC)}</span></div>
            </div>
          )}
          {extraDetail.kind === 'box' && (
            <div className="dl">
              <div className="dl-item"><span className="k">Mã thùng</span><span className="v mono">{extraDetail.row.boxNo}</span></div>
              <div className="dl-item"><span className="k">Mã tem</span><span className="v mono">{extraDetail.row.idNo || '—'}</span></div>
              <div className="dl-item"><span className="k">Kho</span><span className="v mono">{extraDetail.row.invCode || '—'}</span></div>
              <div className="dl-item"><span className="k">Sản phẩm</span><span className="v">{extraDetail.row.productCode} {extraDetail.row.productName || ''}</span></div>
              <div className="dl-item"><span className="k">Thùng gốc</span><span className="v mono">{extraDetail.row.refBoxNo || '—'}</span></div>
              <div className="dl-item"><span className="k">Thời gian quét</span><span className="v">{fmtDateTime(extraDetail.row.mobileScanDTime)}</span></div>
            </div>
          )}
          {extraDetail.kind === 'broken' && (
            <div className="dl">
              <div className="dl-item"><span className="k">Số phiếu hỏng</span><span className="v mono">{extraDetail.row.IF_BrokenStampNo || extraDetail.row.GenTimesNo}</span></div>
              <div className="dl-item"><span className="k">Xưởng sản xuất</span><span className="v">{extraDetail.row.WorkShopCode || '—'}</span></div>
              <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={extraDetail.row.IF_BSStatus || 'SAVED'} /></span></div>
              <div className="dl-item"><span className="k">Ngày tạo</span><span className="v">{fmtDateTime(extraDetail.row.CreateDTimeUTC)}</span></div>
              <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Ghi chú</span><span className="v">{extraDetail.row.Remark || '—'}</span></div>
            </div>
          )}
        </Modal>
      )}

      {(picker === 'stampMap' || picker === 'stampPin' || picker === 'stampBrk') && (
        <PopupPickerModal
          title="Chọn Tem xác thực"
          columns={[{ label: 'IDNo', key: 'idNo' }, { label: 'Sản phẩm', key: 'productCode' }, { label: 'Thùng', key: 'boxNo' }, { label: 'PIN', key: 'secretNo' }]}
          loadItems={async () => (await api.stamps('', ''))?.data || []}
          onSelect={s => {
            if (picker === 'stampMap') setMapF(f => ({ ...f, idNo: s.idNo, productCode: s.productCode || f.productCode }))
            if (picker === 'stampPin') setPinF(f => ({ ...f, idNo: s.idNo, pin: s.secretNo || f.pin }))
            if (picker === 'stampBrk') setBrkF(f => ({ ...f, idNo: s.idNo }))
            setPicker(null)
          }}
          onClose={() => setPicker(null)}
        />
      )}
      {picker === 'whMap' && (
        <PopupPickerModal
          title="Chọn Kho"
          columns={[{ label: 'Mã kho', key: 'InvCode' }, { label: 'Tên kho', key: 'InvName' }]}
          loadItems={async () => (await mgPost('/Inventory/WA_Mst_Inventory_Get', {}))?.Lst_Mst_Inventory || []}
          onSelect={w => { setMapF(f => ({ ...f, invCode: w.InvCode })); setPicker(null) }}
          onClose={() => setPicker(null)}
        />
      )}
      {picker === 'prdMap' && (
        <PopupPickerModal
          title="Chọn Sản phẩm"
          columns={[{ label: 'Mã SP', key: 'ProductCode' }, { label: 'Tên SP', key: 'ProductName' }]}
          loadItems={async () => (await mgPost('/Inventory/WA_Mst_Product_Get', {}))?.Lst_Mst_Product || []}
          onSelect={p => { setMapF(f => ({ ...f, productCode: p.ProductCode })); setPicker(null) }}
          onClose={() => setPicker(null)}
        />
      )}
    </>
  )
}

function InBrandStampDetailModal({ detail, onClose }) {
  const s = detail.stamp || {}
  const mappings = detail.boxMappings || []
  const stepIdx = s.warrantyDateStart ? 4 : s.flagSales === '1' ? 3 : s.boxNo ? 2 : s.flagUI === '1' ? 1 : 0

  return (
    <Modal title={`Hồ sơ Tem QR: ${s.idNo || '—'}`} onClose={onClose} size="wide">
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: 10, marginBottom: 14, padding: '12px 14px', background: '#f8fafc', border: '1px solid var(--border)', borderRadius: 10 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 10, flexWrap: 'wrap' }}>
          <code style={{ fontSize: 14, fontWeight: 700 }}>{s.idNo}</code>
          <Badge text={s.flagUI === '1' ? 'Đã nhập kho' : 'Tem mới'} css={s.flagUI === '1' ? 'success' : 'secondary'} />
          <Badge text={s.flagSales === '1' ? 'Đã xuất bán' : 'Trong kho'} css={s.flagSales === '1' ? 'primary' : 'info'} />
          {s.flagNG === '1' && <Badge text="Tem hỏng (NG)" css="danger" />}
        </div>
        <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
          <span className="muted">Mã PIN:</span>
          <code>{s.secretNo || '—'}</code>
        </div>
      </div>

      <WorkflowStepper steps={['Khởi tạo', 'Nhập kho', 'Ghép thùng', 'Xuất bán', 'Kích hoạt BH']} currentIdx={stepIdx} />

      <div className="dl">
        <div className="dl-item"><span className="k">Sản phẩm</span><span className="v"><code>{s.productCode || '—'}</code> {s.mp_ProductName || ''}</span></div>
        <div className="dl-item"><span className="k">Kho lưu trữ</span><span className="v mono">{s.invCode || '—'}</span></div>
        <div className="dl-item"><span className="k">Thùng (BoxNo)</span><span className="v mono">{s.boxNo || 'Chưa ghép thùng'}</span></div>
        <div className="dl-item"><span className="k">Số lô / Can</span><span className="v">{s.productionLotNo || '—'} · Can: {s.canNo || '—'}</span></div>
        <div className="dl-item"><span className="k">Phiếu xuất bán</span><span className="v mono">{s.iF_InvOutNo || '—'}</span></div>
        <div className="dl-item"><span className="k">Khách hàng hiện tại</span><span className="v">{s.customerCodeCurr || s.customerCode || '—'}</span></div>
      </div>

      <div className="section-h">Thông tin Bảo hành điện tử PIN</div>
      <div className="dl">
        <div className="dl-item">
          <span className="k">Trạng thái bảo hành</span>
          <span className="v">
            <Badge text={s.warrantyDateStart ? 'Đã kích hoạt' : 'Chưa kích hoạt'} css={s.warrantyDateStart ? 'success' : 'warning'} />
          </span>
        </div>
        <div className="dl-item"><span className="k">Ngày kích hoạt</span><span className="v">{s.warrantyDateStart ? fmtDateTime(s.warrantyDateStart) : '—'}</span></div>
        <div className="dl-item"><span className="k">SĐT người dùng</span><span className="v mono">{s.phoneNoUser || '—'}</span></div>
        <div className="dl-item"><span className="k">Đại lý kích hoạt</span><span className="v">{s.dealerNameUser || '—'}</span></div>
      </div>

      <div className="section-h">Mốc thời gian vòng đời</div>
      <div className="dl">
        <div className="dl-item"><span className="k">Khởi tạo tem</span><span className="v">{fmtDateTime(s.createDTimeUTC)}</span></div>
        <div className="dl-item"><span className="k">Nhập kho</span><span className="v">{fmtDateTime(s.invInDTime)}</span></div>
        <div className="dl-item"><span className="k">Ghép thùng</span><span className="v">{fmtDateTime(s.mapBoxDTimeUTC)}</span></div>
        <div className="dl-item"><span className="k">Xuất bán</span><span className="v">{fmtDateTime(s.invOutDTime)}</span></div>
      </div>

      <div className="section-h">Lịch sử ghép thùng ({mappings.length})</div>
      <div className="table-wrap">
        <table>
          <thead><tr><th>Mã thùng (BoxNo)</th><th>Kho</th><th>Sản phẩm</th><th>Thùng gốc</th><th>Trạng thái gộp</th><th>Thời gian quét</th></tr></thead>
          <tbody>
            {mappings.map((m, i) => (
              <tr key={i}>
                <td><code>{m.boxNo}</code></td>
                <td>{m.invCode || '—'}</td>
                <td><code>{m.productCode}</code> {m.productName || ''}</td>
                <td>{m.refBoxNo || '—'}</td>
                <td><Badge text={m.flagMerge === '1' ? 'Đã gộp' : 'Thường'} css={m.flagMerge === '1' ? 'info' : 'secondary'} /></td>
                <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(m.mobileScanDTime)}</td>
              </tr>
            ))}
            {mappings.length === 0 && <tr><td colSpan={6} className="muted">Tem chưa được ghép vào thùng nào.</td></tr>}
          </tbody>
        </table>
      </div>
    </Modal>
  )
}

export function EqrTracePage() {
  const [tab, setTab] = useState('eqr') // eqr | qrbrand | etemnn
  const [msg, setMsg] = useState(null)
  const [blocks, setBlocks] = useState({ sameBlocks: [], mixBlocks: [], sessions: [], frmOuts: [] })
  const [qrData, setQrData] = useState({ storePoints: [], exchangePoints: [], productRatings: [], ratingTimes: [], etemLogs: [] })
  const [events, setEvents] = useState([])
  const [detail, setDetail] = useState(null) // { kind: 'same' | 'mix' | 'session' | 'frmout' | 'point' | 'rating' | 'event', row }

  // Forms
  const [blkF, setBlkF] = useState({ blockNo: '', productCode: 'PRD001', invCode: 'KHO_TONG', qty: 10 })
  const [mixF, setMixF] = useState({ blockMixNo: '', invCode: 'KHO_TONG', lotNo: 'LOT_2026_01', remark: 'Block hỗn hợp mới' })
  const [sessF, setSessF] = useState({ shiftCode: 'CA1', lotCode: 'LOT_2026_01', productCode: 'PRD001', qty: 20 })
  const [rateF, setRateF] = useState({ productCode: 'PRD001', score: 5, comment: 'Sản phẩm chính hãng, tem QR rõ nét' })
  const [evtF, setEvtF] = useState({ cteCode: 'RECEIVING', glnOrgName: 'Nhà máy Hà Nội', remark: 'Ghi nhận sự kiện truy xuất mới' })
  const [picker, setPicker] = useState(null)

  const loadAll = async () => {
    try {
      const [rBlk, rQr, rEvt] = await Promise.all([
        api.blocks(),
        api.qrBrandSummary(),
        mgPost('/ETemNN/WA_Event_Event_Search', {})
      ])
      setBlocks(rBlk.data || { sameBlocks: [], mixBlocks: [], sessions: [], frmOuts: [] })
      setQrData(rQr.data || { storePoints: [], exchangePoints: [], productRatings: [], ratingTimes: [], etemLogs: [] })
      setEvents(rEvt?.Lst_Event_Event || [])
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  useEffect(() => { loadAll() }, [])

  const addSameBlock = async (e) => {
    e.preventDefault()
    try {
      await mgPost('/EQR/WA_Pack_Block_SamePrd_Add', { Pack_Block_SamePrd: { BlockNo: blkF.blockNo.trim(), ProductCode: blkF.productCode, InvCode: blkF.invCode, Qty: Number(blkF.qty) || 10 } })
      setMsg({ ok: true, text: 'Đã tạo Block cùng sản phẩm.' }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const addMixBlock = async (e) => {
    e.preventDefault()
    try {
      await mgPost('/EQR/WA_Pack_Block_MixPrd_Add', { Pack_Block_MixPrd: { BlockMixNo: mixF.blockMixNo.trim(), InvCode: mixF.invCode, LotNo: mixF.lotNo, BlockType: 'MIX_PALLET', Remark: mixF.remark } })
      setMsg({ ok: true, text: 'Đã tạo Block hỗn hợp.' }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const addSession = async (e) => {
    e.preventDefault()
    try {
      await mgPost('/EQR/WA_InvF_ProductionSession_Add', { InvF_ProductionSession: { ShiftCode: sessF.shiftCode, LotCode: sessF.lotCode, ProductCode: sessF.productCode, QtyInput: Number(sessF.qty) || 10 } })
      setMsg({ ok: true, text: 'Đã mở phiên sản xuất mới.' }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const updateFrmOut = async (foNo, status) => {
    try {
      await mgPost('/EQR/WA_InvF_FrmOut_UpdateStatus', { IF_FONo: foNo, FOutStatus: status })
      setMsg({ ok: true, text: `Đã cập nhật lệnh xuất ${foNo} → ${status}` }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const addRating = async (e) => {
    e.preventDefault()
    try {
      await mgPost('/QRBrand/WA_RptSvND_RatingTimes_Add', {
        RptSvND_RatingTimes: { ProductCode: rateF.productCode, RatingScore: Number(rateF.score), Comment: rateF.comment, UserID: 'kien' }
      })
      setMsg({ ok: true, text: 'Đã gửi đánh giá sản phẩm.' }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const saveEvent = async (e) => {
    e.preventDefault()
    try {
      await mgPost('/ETemNN/WA_Event_Event_Save', {
        Event_Event: { CTECode: evtF.cteCode, GLNOrgName: evtF.glnOrgName, Remark: evtF.remark }
      })
      setMsg({ ok: true, text: 'Đã lưu sự kiện truy xuất nguồn gốc.' }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const sameBlocks = blocks.sameBlocks || []
  const mixBlocks = blocks.mixBlocks || []
  const sessions = blocks.sessions || []
  const frmOuts = blocks.frmOuts || []

  useVinaPageExport({
    title: tab === 'eqr' ? 'Truy xuất EQR Block & Phiên Sản xuất'
      : tab === 'qrbrand' ? 'QRBrand Tích điểm & Đánh giá Sản phẩm'
      : 'ETemNN Sự kiện Truy xuất Nguồn gốc CTE',
    onExportExcel: () => {
      if (tab === 'eqr') return exportCurrentTable('xlsx', 'Truy xuất EQR Block và Phiên Sản xuất', ['BlockNo / Mã', 'Loại', 'Kho / Lô', 'Sản phẩm', 'Số lượng'], [
        ...sameBlocks.map(b => [b.blockNo, 'Block cùng SP', b.invCode, b.productCode, b.qty || 0]),
        ...mixBlocks.map(b => [b.blockMixNo, 'Block hỗn hợp', b.invCode, b.lotNo || '—', 0]),
        ...sessions.map(s => [s.iF_PSNo, 'Phiên SX', s.shiftCode, s.productCode, `${s.qtyVerified}/${s.qtyInput}`])
      ], 'EQRBlocks')
      if (tab === 'qrbrand') return exportCurrentTable('xlsx', 'QRBrand Tích điểm và Đánh giá', ['UserID / Mã SP', 'Chương trình / Điểm TB', 'Điểm khả dụng / Lượt đánh giá'], [
        ...(qrData.storePoints || []).map(s => [`${s.userID} (${s.phoneNumber || ''})`, s.programNo, `${s.totalValPointAvail}/${s.totalValPoint}`]),
        ...(qrData.productRatings || []).map(r => [r.productCode, `${r.ratingScoreAvg} sao`, r.totalRatingTimes])
      ], 'QRBrand')
      return exportCurrentTable('xlsx', 'ETemNN Sự kiện Truy xuất Nguồn gốc', ['EventNo', 'CTE', 'Đơn vị GLN', 'Trạng thái', 'Ghi chú', 'Thời gian'], events.map(ev => [ev.EventNo, ev.CTECode, ev.GLNOrgName, ev.EventStatus || 'ACTIVE', ev.Remark || '', fmtDateTime(ev.CreateDTimeUTC)]), 'ETemNNEvents')
    },
    onExportPdf: () => {
      if (tab === 'eqr') return exportCurrentTable('pdf', 'TRUY XUẤT EQR BLOCK & PHIÊN SẢN XUẤT', ['Mã', 'Loại', 'Kho / Ca', 'Sản phẩm / Lô', 'Số lượng'], [
        ...sameBlocks.map(b => [b.blockNo, 'Block cùng SP', b.invCode, b.productCode, b.qty || 0]),
        ...mixBlocks.map(b => [b.blockMixNo, 'Block hỗn hợp', b.invCode, b.lotNo || '—', '—']),
        ...sessions.map(s => [s.iF_PSNo, 'Phiên SX', s.shiftCode, s.productCode, `${s.qtyVerified}/${s.qtyInput}`])
      ])
      if (tab === 'qrbrand') return exportCurrentTable('pdf', 'QRBRAND TÍCH ĐIỂM & ĐÁNH GIÁ SẢN PHẨM', ['Tài khoản / Mã SP', 'Chương trình / Điểm TB', 'Khả dụng / Lượt'], [
        ...(qrData.storePoints || []).map(s => [`${s.userID} (${s.phoneNumber || ''})`, s.programNo, `${s.totalValPointAvail}/${s.totalValPoint}`]),
        ...(qrData.productRatings || []).map(r => [r.productCode, `${r.ratingScoreAvg} sao`, r.totalRatingTimes])
      ])
      return exportCurrentTable('pdf', 'ETEMNN SỰ KIỆN TRUY XUẤT NGUỒN GỐC', ['EventNo', 'CTE', 'Đơn vị GLN', 'Trạng thái', 'Ghi chú', 'Thời gian'], events.map(ev => [ev.EventNo, ev.CTECode, ev.GLNOrgName, ev.EventStatus || 'ACTIVE', ev.Remark || '', fmtDateTime(ev.CreateDTimeUTC)]))
    }
  }, [tab, sameBlocks, mixBlocks, sessions, qrData, events])

  return (
    <>
      <h1>EQR · QRBrand Điểm thưởng · Truy xuất nguồn gốc ETemNN</h1>
      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'eqr' ? 'active' : ''}`} onClick={() => setTab('eqr')}>
          EQR Block &amp; Phiên SX ({sameBlocks.length + mixBlocks.length + sessions.length})
        </button>
        <button type="button" className={`tab-btn ${tab === 'qrbrand' ? 'active' : ''}`} onClick={() => setTab('qrbrand')}>
          QRBrand Tích điểm &amp; Đánh giá ({(qrData.storePoints || []).length})
        </button>
        <button type="button" className={`tab-btn ${tab === 'etemnn' ? 'active' : ''}`} onClick={() => setTab('etemnn')}>
          ETemNN Sự kiện CTE/KDE ({events.length})
        </button>
      </div>

      {tab === 'eqr' && (
        <>
          <div className="grid kpis" style={{ marginBottom: 14 }}>
            <div className="kpi"><div className="v">{sameBlocks.length}</div><div className="l">Block cùng sản phẩm</div></div>
            <div className="kpi"><div className="v">{mixBlocks.length}</div><div className="l">Block hỗn hợp</div></div>
            <div className="kpi"><div className="v">{sessions.length}</div><div className="l">Phiên sản xuất</div></div>
            <div className="kpi"><div className="v">{frmOuts.length}</div><div className="l">Lệnh xuất tem</div></div>
          </div>

          <div className="grid" style={{ gridTemplateColumns: 'repeat(auto-fit, minmax(290px, 1fr))', marginBottom: 16 }}>
            <form onSubmit={addSameBlock} className="card" style={{ marginBottom: 0 }}>
              <h2>Tạo Block cùng sản phẩm</h2>
              <div className="row" style={{ marginBottom: 10 }}>
                <Field label="BlockNo (trống tự sinh)"><input value={blkF.blockNo} onChange={e => setBlkF({ ...blkF, blockNo: e.target.value })} placeholder="BLKS..." /></Field>
                <Field label="Sản phẩm"><PickerInput value={blkF.productCode} onChange={v => setBlkF({ ...blkF, productCode: v })} onPick={() => setPicker('blkPrd')} /></Field>
                <Field label="SL" style={{ maxWidth: 85 }}><input type="number" value={blkF.qty} onChange={e => setBlkF({ ...blkF, qty: e.target.value })} /></Field>
              </div>
              <button type="submit" className="btn">Tạo Block SamePrd</button>
            </form>
            <form onSubmit={addMixBlock} className="card" style={{ marginBottom: 0 }}>
              <h2>Tạo Block hỗn hợp (MixPrd)</h2>
              <div className="row" style={{ marginBottom: 10 }}>
                <Field label="BlockMixNo (trống tự sinh)"><input value={mixF.blockMixNo} onChange={e => setMixF({ ...mixF, blockMixNo: e.target.value })} placeholder="BLKM..." /></Field>
                <Field label="Số lô"><input value={mixF.lotNo} onChange={e => setMixF({ ...mixF, lotNo: e.target.value })} /></Field>
                <Field label="Ghi chú"><input value={mixF.remark} onChange={e => setMixF({ ...mixF, remark: e.target.value })} /></Field>
              </div>
              <button type="submit" className="btn ghost">Tạo Block MixPrd</button>
            </form>
            <form onSubmit={addSession} className="card" style={{ marginBottom: 0 }}>
              <h2>Mở Phiên sản xuất mới</h2>
              <div className="row" style={{ marginBottom: 10 }}>
                <Field label="Ca SX"><input value={sessF.shiftCode} onChange={e => setSessF({ ...sessF, shiftCode: e.target.value })} /></Field>
                <Field label="Lô SX"><input value={sessF.lotCode} onChange={e => setSessF({ ...sessF, lotCode: e.target.value })} /></Field>
                <Field label="Sản phẩm"><PickerInput value={sessF.productCode} onChange={v => setSessF({ ...sessF, productCode: v })} onPick={() => setPicker('sessPrd')} /></Field>
              </div>
              <button type="submit" className="btn primary">Mở phiên sản xuất</button>
            </form>
          </div>

          <div className="card" style={{ padding: 0 }}>
            <h2 style={{ padding: '14px 16px 0' }}>Danh sách Block cùng sản phẩm ({sameBlocks.length})</h2>
            <div className="table-wrap">
              <table>
                <thead><tr><th>BlockNo</th><th>Sản phẩm</th><th>Loại</th><th>Kho</th><th>Số lô</th><th className="right">SL Đã quét / Chuẩn</th><th>Trạng thái</th><th className="right">Chi tiết</th></tr></thead>
                <tbody>
                  {sameBlocks.map((b, i) => (
                    <tr key={b.id || i} className="clickable" onClick={() => setDetail({ kind: 'same', row: b })}>
                      <td><code>{b.blockNo}</code></td>
                      <td><code>{b.productCode}</code> <span className="muted" style={{ fontSize: 12 }}>{b.mp_ProductName}</span></td>
                      <td>{b.blockType || '—'}</td>
                      <td>{b.invCode}</td>
                      <td className="muted">{b.lotNo || '—'}</td>
                      <td className="right tnum"><b>{b.qtySerial}</b> / {b.qty}</td>
                      <td><Badge text={b.flagActive === '1' ? 'ACTIVE' : 'OFF'} /></td>
                      <td className="right" onClick={e => e.stopPropagation()}><button type="button" className="btn xs gray" onClick={() => setDetail({ kind: 'same', row: b })}>Chi tiết</button></td>
                    </tr>
                  ))}
                  {sameBlocks.length === 0 && <tr><td colSpan={8} className="muted">Chưa có Block cùng sản phẩm.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>

          <div className="card" style={{ padding: 0 }}>
            <h2 style={{ padding: '14px 16px 0' }}>Danh sách Block hỗn hợp nhiều sản phẩm ({mixBlocks.length})</h2>
            <div className="table-wrap">
              <table>
                <thead><tr><th>BlockMixNo</th><th>Loại Block</th><th>Kho / Vị trí</th><th>Số lô</th><th>Ghi chú</th><th>Trạng thái</th><th className="right">Chi tiết</th></tr></thead>
                <tbody>
                  {mixBlocks.map((b, i) => (
                    <tr key={b.id || i} className="clickable" onClick={() => setDetail({ kind: 'mix', row: b })}>
                      <td><code>{b.blockMixNo}</code></td>
                      <td>{b.blockType || 'MIX_PALLET'}</td>
                      <td>{b.invCode} {b.invLocalCode ? `(${b.invLocalCode})` : ''}</td>
                      <td className="muted">{b.lotNo || '—'}</td>
                      <td className="muted">{b.remark || '—'}</td>
                      <td><Badge text={b.flagActive === '1' ? 'ACTIVE' : 'OFF'} /></td>
                      <td className="right" onClick={e => e.stopPropagation()}><button type="button" className="btn xs gray" onClick={() => setDetail({ kind: 'mix', row: b })}>Chi tiết</button></td>
                    </tr>
                  ))}
                  {mixBlocks.length === 0 && <tr><td colSpan={7} className="muted">Chưa có Block hỗn hợp.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>

          <div className="card" style={{ padding: 0 }}>
            <h2 style={{ padding: '14px 16px 0' }}>Phiên sản xuất ({sessions.length})</h2>
            <div className="table-wrap">
              <table>
                <thead><tr><th>Mã phiên (IF_PSNo)</th><th>Ca SX</th><th>Lô SX</th><th>Sản phẩm</th><th className="right">Đã xác thực / Đầu vào</th><th>Người tạo</th><th>Trạng thái</th><th className="right">Chi tiết</th></tr></thead>
                <tbody>
                  {sessions.map((s, i) => (
                    <tr key={s.id || i} className="clickable" onClick={() => setDetail({ kind: 'session', row: s })}>
                      <td><code>{s.iF_PSNo}</code></td>
                      <td>{s.shiftCode}</td>
                      <td><code>{s.lotCode}</code></td>
                      <td><code>{s.productCode}</code></td>
                      <td className="right tnum"><b>{s.qtyVerified}</b> / {s.qtyInput}</td>
                      <td className="muted">{s.createBy || '—'}</td>
                      <td><Badge text={s.flagActive === '1' ? 'ACTIVE' : 'OFF'} /></td>
                      <td className="right" onClick={e => e.stopPropagation()}><button type="button" className="btn xs gray" onClick={() => setDetail({ kind: 'session', row: s })}>Chi tiết</button></td>
                    </tr>
                  ))}
                  {sessions.length === 0 && <tr><td colSpan={8} className="muted">Chưa có phiên sản xuất.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>

          <div className="card" style={{ padding: 0 }}>
            <h2 style={{ padding: '14px 16px 0' }}>Lệnh xuất tem ({frmOuts.length})</h2>
            <div className="table-wrap">
              <table>
                <thead><tr><th>Số lệnh</th><th>Kho xuất</th><th>Khách hàng</th><th>Trạng thái</th><th>Ghi chú</th><th className="right">Thao tác</th></tr></thead>
                <tbody>
                  {frmOuts.map((f, i) => (
                    <tr key={f.id || i} className="clickable" onClick={() => setDetail({ kind: 'frmout', row: f })}>
                      <td><code>{f.iF_FONo}</code></td>
                      <td><code>{f.invCode || '—'}</code> <span className="muted">{f.invName || ''}</span></td>
                      <td>{f.customerName || f.customerCode || '—'}</td>
                      <td><Badge text={f.fOutStatus} /></td>
                      <td className="muted">{f.remark}</td>
                      <td className="right nowrap" onClick={e => e.stopPropagation()}>
                        <button type="button" className="btn xs gray" onClick={() => setDetail({ kind: 'frmout', row: f })}>Chi tiết</button>{' '}
                        {f.fOutStatus === 'PENDING' && (
                          <>
                            <button type="button" className="btn xs" onClick={() => updateFrmOut(f.iF_FONo, 'APPROVE')}>Duyệt</button>{' '}
                            <button type="button" className="btn xs danger" onClick={() => updateFrmOut(f.iF_FONo, 'CANCEL')}>Hủy</button>
                          </>
                        )}
                      </td>
                    </tr>
                  ))}
                  {frmOuts.length === 0 && <tr><td colSpan={6} className="muted">Chưa có lệnh xuất tem.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>
        </>
      )}

      {tab === 'qrbrand' && (
        <>
          <form onSubmit={addRating} className="card">
            <h2>Gửi Đánh giá sản phẩm</h2>
            <div className="row">
              <Field label="Sản phẩm"><PickerInput value={rateF.productCode} onChange={v => setRateF({ ...rateF, productCode: v })} onPick={() => setPicker('ratePrd')} /></Field>
              <Field label="Điểm (1-5)" style={{ maxWidth: 110 }}><input type="number" min={1} max={5} step="0.5" value={rateF.score} onChange={e => setRateF({ ...rateF, score: e.target.value })} /></Field>
              <Field label="Nhận xét"><input value={rateF.comment} onChange={e => setRateF({ ...rateF, comment: e.target.value })} /></Field>
              <button type="submit" className="btn" style={{ flex: 'none' }}>Gửi đánh giá</button>
            </div>
          </form>

          <div className="grid" style={{ gridTemplateColumns: '1fr 1fr' }}>
            <div className="card" style={{ padding: 0 }}>
              <h2 style={{ padding: '14px 16px 0' }}>Tích điểm StorePoint ({(qrData.storePoints || []).length})</h2>
              <div className="table-wrap">
                <table>
                  <thead><tr><th>UserID</th><th>Chương trình</th><th className="right">Điểm khả dụng / Tổng</th></tr></thead>
                  <tbody>
                    {(qrData.storePoints || []).map((s, i) => (
                      <tr key={i} className="clickable" onClick={() => setDetail({ kind: 'point', row: s })}>
                        <td>{s.userID} ({s.phoneNumber})</td><td><code>{s.programNo}</code></td><td className="right tnum"><b>{s.totalValPointAvail}</b> / {s.totalValPoint}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
            <div className="card" style={{ padding: 0 }}>
              <h2 style={{ padding: '14px 16px 0' }}>Đánh giá sản phẩm ({(qrData.productRatings || []).length})</h2>
              <div className="table-wrap">
                <table>
                  <thead><tr><th>Mã SP</th><th className="right">Điểm TB</th><th className="right">Lượt đánh giá</th></tr></thead>
                  <tbody>
                    {(qrData.productRatings || []).map((r, i) => (
                      <tr key={i} className="clickable" onClick={() => setDetail({ kind: 'rating', row: r })}>
                        <td><code>{r.productCode}</code></td><td className="right tnum"><b>{r.ratingScoreAvg}</b> ★</td><td className="right tnum">{r.totalRatingTimes}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        </>
      )}

      {tab === 'etemnn' && (
        <>
          <form onSubmit={saveEvent} className="card">
            <h2>Ghi nhận Sự kiện Truy xuất nguồn gốc</h2>
            <div className="row">
              <Field label="CTE Code" style={{ maxWidth: 180 }}><input value={evtF.cteCode} onChange={e => setEvtF({ ...evtF, cteCode: e.target.value })} /></Field>
              <Field label="Đơn vị GLN"><input value={evtF.glnOrgName} onChange={e => setEvtF({ ...evtF, glnOrgName: e.target.value })} /></Field>
              <Field label="Mô tả"><input value={evtF.remark} onChange={e => setEvtF({ ...evtF, remark: e.target.value })} /></Field>
              <button type="submit" className="btn" style={{ flex: 'none' }}>Lưu sự kiện</button>
            </div>
          </form>
          <div className="card" style={{ padding: 0 }}>
            <div className="table-wrap">
              <table>
                <thead><tr><th>EventNo</th><th>CTE</th><th>Đơn vị GLN</th><th>Trạng thái</th><th>Ghi chú</th><th>Thời gian</th></tr></thead>
                <tbody>
                  {events.map((ev, i) => (
                    <tr key={i} className="clickable" onClick={() => setDetail({ kind: 'event', row: ev })}>
                      <td><code>{ev.EventNo}</code></td>
                      <td><Badge text={ev.CTECode} css="info" /></td>
                      <td>{ev.GLNOrgName}</td>
                      <td><Badge text={ev.EventStatus || 'ACTIVE'} /></td>
                      <td className="muted">{ev.Remark}</td>
                      <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(ev.CreateDTimeUTC)}</td>
                    </tr>
                  ))}
                  {events.length === 0 && <tr><td colSpan={6} className="muted">Chưa có sự kiện truy xuất.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>
        </>
      )}

      {detail && <EqrDetailModal detail={detail} onClose={() => setDetail(null)} onUpdateFrmOut={async (no, st) => { await updateFrmOut(no, st); setDetail(null) }} />}

      {picker && (
        <PopupPickerModal
          title="Chọn Sản phẩm"
          columns={[{ label: 'Mã SP', key: 'ProductCode' }, { label: 'Tên SP', key: 'ProductName' }]}
          loadItems={async () => (await mgPost('/Inventory/WA_Mst_Product_Get', {}))?.Lst_Mst_Product || []}
          onSelect={p => {
            if (picker === 'blkPrd') setBlkF(f => ({ ...f, productCode: p.ProductCode }))
            if (picker === 'sessPrd') setSessF(f => ({ ...f, productCode: p.ProductCode }))
            if (picker === 'ratePrd') setRateF(f => ({ ...f, productCode: p.ProductCode }))
            setPicker(null)
          }}
          onClose={() => setPicker(null)}
        />
      )}
    </>
  )
}

function EqrDetailModal({ detail, onClose, onUpdateFrmOut }) {
  const { kind, row } = detail
  const titleMap = {
    same: `Chi tiết Block cùng SP: ${row.blockNo}`,
    mix: `Chi tiết Block hỗn hợp: ${row.blockMixNo}`,
    session: `Chi tiết Phiên sản xuất: ${row.iF_PSNo}`,
    frmout: `Chi tiết Lệnh xuất tem: ${row.iF_FONo}`,
    point: `Chi tiết Tích điểm: ${row.userID}`,
    rating: `Chi tiết Đánh giá SP: ${row.productCode}`,
    event: `Chi tiết Sự kiện Truy xuất: ${row.EventNo}`
  }

  return (
    <Modal title={titleMap[kind] || 'Chi tiết'} size="wide" onClose={onClose}>
      {kind === 'same' && (
        <div className="dl">
          <div className="dl-item"><span className="k">Mã Block</span><span className="v mono">{row.blockNo}</span></div>
          <div className="dl-item"><span className="k">Loại Block</span><span className="v">{row.blockType || '—'}</span></div>
          <div className="dl-item"><span className="k">Sản phẩm</span><span className="v"><code>{row.productCode}</code> {row.mp_ProductName || ''}</span></div>
          <div className="dl-item"><span className="k">Kho / Vị trí</span><span className="v">{row.invCode} {row.invLocalCode ? `(${row.invLocalCode})` : ''}</span></div>
          <div className="dl-item"><span className="k">Số lô SX</span><span className="v mono">{row.lotNo || '—'}</span></div>
          <div className="dl-item"><span className="k">SL đã quét / Quy chuẩn</span><span className="v tnum">{row.qtySerial} / {row.qty}</span></div>
          <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={row.flagActive === '1' ? 'ACTIVE' : 'OFF'} /></span></div>
          <div className="dl-item"><span className="k">Ngày tạo</span><span className="v">{fmtDateTime(row.createDTime)}</span></div>
        </div>
      )}
      {kind === 'mix' && (
        <div className="dl">
          <div className="dl-item"><span className="k">Mã Block hỗn hợp</span><span className="v mono">{row.blockMixNo}</span></div>
          <div className="dl-item"><span className="k">Loại Block</span><span className="v">{row.blockType || 'MIX_PALLET'}</span></div>
          <div className="dl-item"><span className="k">Kho / Vị trí</span><span className="v">{row.invCode} {row.invLocalCode ? `(${row.invLocalCode})` : ''}</span></div>
          <div className="dl-item"><span className="k">Số lô</span><span className="v mono">{row.lotNo || '—'}</span></div>
          <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={row.flagActive === '1' ? 'ACTIVE' : 'OFF'} /></span></div>
          <div className="dl-item"><span className="k">Người tạo</span><span className="v">{row.createBy || '—'} · {fmtDateTime(row.createDTime)}</span></div>
          <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Ghi chú</span><span className="v">{row.remark || '—'}</span></div>
        </div>
      )}
      {kind === 'session' && (
        <div className="dl">
          <div className="dl-item"><span className="k">Mã phiên sản xuất</span><span className="v mono">{row.iF_PSNo}</span></div>
          <div className="dl-item"><span className="k">Ca sản xuất</span><span className="v">{row.shiftCode}</span></div>
          <div className="dl-item"><span className="k">Mã lô sản xuất</span><span className="v mono">{row.lotCode}</span></div>
          <div className="dl-item"><span className="k">Mã sản phẩm</span><span className="v mono">{row.productCode}</span></div>
          <div className="dl-item"><span className="k">SL đã xác thực / Đầu vào</span><span className="v tnum">{row.qtyVerified} / {row.qtyInput}</span></div>
          <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={row.flagActive === '1' ? 'ACTIVE' : 'OFF'} /></span></div>
          <div className="dl-item"><span className="k">Người tạo</span><span className="v">{row.createBy || '—'}</span></div>
          <div className="dl-item"><span className="k">Thời gian tạo</span><span className="v">{fmtDateTime(row.createDTimeUTC)}</span></div>
        </div>
      )}
      {kind === 'frmout' && (
        <>
          <div className="dl">
            <div className="dl-item"><span className="k">Số lệnh xuất</span><span className="v mono">{row.iF_FONo}</span></div>
            <div className="dl-item"><span className="k">Kho xuất</span><span className="v">{row.invCode} {row.invName ? `— ${row.invName}` : ''}</span></div>
            <div className="dl-item"><span className="k">Khách hàng / Đại lý</span><span className="v">{row.customerName || row.customerCode || '—'}</span></div>
            <div className="dl-item"><span className="k">Vận chuyển / Biển số</span><span className="v">{row.transportType || '—'} {row.licensePlates ? `(${row.licensePlates})` : ''}</span></div>
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={row.fOutStatus} /></span></div>
            <div className="dl-item"><span className="k">Ghi chú</span><span className="v">{row.remark || '—'}</span></div>
          </div>
          {row.fOutStatus === 'PENDING' && (
            <div className="modal-foot" style={{ margin: '12px -20px -18px' }}>
              <button type="button" className="btn danger sm" onClick={() => onUpdateFrmOut(row.iF_FONo, 'CANCEL')}>Hủy lệnh xuất</button>
              <button type="button" className="btn sm" onClick={() => onUpdateFrmOut(row.iF_FONo, 'APPROVE')}>Duyệt lệnh xuất</button>
            </div>
          )}
        </>
      )}
      {kind === 'point' && (
        <div className="dl">
          <div className="dl-item"><span className="k">Người dùng</span><span className="v">{row.userID}</span></div>
          <div className="dl-item"><span className="k">Số điện thoại</span><span className="v mono">{row.phoneNumber || '—'}</span></div>
          <div className="dl-item"><span className="k">Chương trình tích điểm</span><span className="v mono">{row.programNo}</span></div>
          <div className="dl-item"><span className="k">Điểm khả dụng / Tổng điểm</span><span className="v tnum">{row.totalValPointAvail} / {row.totalValPoint}</span></div>
        </div>
      )}
      {kind === 'rating' && (
        <div className="dl">
          <div className="dl-item"><span className="k">Mã sản phẩm</span><span className="v mono">{row.productCode}</span></div>
          <div className="dl-item"><span className="k">Điểm đánh giá trung bình</span><span className="v tnum">{row.ratingScoreAvg} ★</span></div>
          <div className="dl-item"><span className="k">Tổng lượt đánh giá</span><span className="v tnum">{row.totalRatingTimes}</span></div>
        </div>
      )}
      {kind === 'event' && (
        <div className="dl">
          <div className="dl-item"><span className="k">Mã sự kiện</span><span className="v mono">{row.EventNo}</span></div>
          <div className="dl-item"><span className="k">Sự kiện CTE</span><span className="v"><Badge text={row.CTECode} css="info" /></span></div>
          <div className="dl-item"><span className="k">Đơn vị GLN</span><span className="v">{row.GLNOrgName || '—'}</span></div>
          <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><Badge text={row.EventStatus || 'ACTIVE'} /></span></div>
          <div className="dl-item"><span className="k">Thời gian ghi nhận</span><span className="v">{fmtDateTime(row.CreateDTimeUTC)}</span></div>
          <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Mô tả sự kiện</span><span className="v">{row.Remark || '—'}</span></div>
        </div>
      )}
    </Modal>
  )
}
