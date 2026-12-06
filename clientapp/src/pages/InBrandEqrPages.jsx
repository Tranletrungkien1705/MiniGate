import React, { useEffect, useState } from 'react'
import { api, fmtDateTime, fmtMoney, mgPost } from '../api'
import { Badge, Field, Flash, Modal, Pagination, PickerInput, PopupPickerModal, paginateList } from '../components/UiKit'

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

  const list = tab === 'stamps' ? stamps : tab === 'boxes' ? boxes : tab === 'blocks' ? (blkData.blocks || []) : broken
  const { slice, total, safePage } = paginateList(list, page, 12)

  return (
    <>
      <div className="toolbar">
        <div style={{ flex: 1 }}>
          <h1 style={{ margin: 0 }}>Tem InBrand — Xác thực QR, Ghép thùng, Block &amp; Bảo hành</h1>
          <div className="muted" style={{ fontSize: 12.5 }}>44 action POST InBrandController &amp; /api/v1/inbrand/*</div>
        </div>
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
          <h2>1. Ghép tem vào thùng (Map_IDInBox)</h2>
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
                  <tr key={s.idNo || s.id}>
                    <td><code>{s.idNo}</code></td>
                    <td><code>{s.productCode}</code> <span className="muted" style={{ fontSize: 12 }}>{s.mp_ProductName}</span></td>
                    <td>{s.invCode}</td>
                    <td><code>{s.boxNo || '—'}</code></td>
                    <td><code>{s.blockNo || '—'}</code></td>
                    <td><Badge text={s.flagUI === '1' ? 'IN' : 'NEW'} css={s.flagUI === '1' ? 'success' : 'secondary'} /> <Badge text={s.flagSales === '1' ? 'OUT' : 'STOCK'} css={s.flagSales === '1' ? 'primary' : 'info'} /></td>
                    <td style={{ fontSize: 12 }}>{s.phoneNoUser ? `${s.phoneNoUser} (${s.warrantyDateStart || ''})` : 'Chưa kích hoạt'}</td>
                    <td className="right"><button type="button" className="btn xs gray" onClick={() => inspectStamp(s.idNo)}>Chi tiết QR</button></td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={8} className="muted">Chưa có dữ liệu tem.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'boxes' && (
            <table>
              <thead><tr><th>BoxNo</th><th>IDNo</th><th>Kho</th><th>Sản phẩm</th><th>Thùng gốc</th><th>Gộp</th><th>Thời gian quét</th></tr></thead>
              <tbody>
                {slice.map((m, i) => (
                  <tr key={i}>
                    <td><code>{m.boxNo}</code></td>
                    <td><code>{m.idNo}</code></td>
                    <td>{m.invCode}</td>
                    <td><code>{m.productCode}</code> {m.productName}</td>
                    <td>{m.refBoxNo || '—'}</td>
                    <td><Badge text={m.flagMerge === '1' ? 'Đã gộp' : 'Thường'} css={m.flagMerge === '1' ? 'info' : 'secondary'} /></td>
                    <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(m.mobileScanDTime)}</td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={7} className="muted">Chưa có dữ liệu ghép thùng.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'blocks' && (
            <table>
              <thead><tr><th>BlockNo</th><th>BoxNo</th><th>Kho</th><th>Trạng thái</th><th>Cập nhật</th></tr></thead>
              <tbody>
                {slice.map((b, i) => (
                  <tr key={i}>
                    <td><code>{b.blockNo}</code></td>
                    <td><code>{b.boxNo}</code></td>
                    <td>{b.invCode || '—'}</td>
                    <td><Badge text={b.flagActive === '1' ? 'ACTIVE' : 'OFF'} /></td>
                    <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(b.logLUDTimeUTC)}</td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={5} className="muted">Chưa có dữ liệu Block.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'broken' && (
            <table>
              <thead><tr><th>Số phiếu hỏng</th><th>Xưởng</th><th>Trạng thái</th><th>Ngày tạo</th></tr></thead>
              <tbody>
                {slice.map((b, i) => (
                  <tr key={i}>
                    <td><code>{b.IF_BrokenStampNo || b.GenTimesNo}</code></td>
                    <td>{b.WorkShopCode}</td>
                    <td><Badge text={b.IF_BSStatus || 'SAVED'} /></td>
                    <td className="muted" style={{ fontSize: 12 }}>{fmtDateTime(b.CreateDTimeUTC)}</td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={4} className="muted">Chưa có phiếu tem hỏng.</td></tr>}
              </tbody>
            </table>
          )}
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={12} onPage={setPage} /></div>
      </div>

      {detail && (
        <Modal title={`Chi tiết tem ${detail.stamp?.idNo}`} onClose={() => setDetail(null)} size="wide">
          <div className="row" style={{ marginBottom: 12 }}>
            <div><b>Sản phẩm:</b> {detail.stamp?.productCode} — {detail.stamp?.mp_ProductName}</div>
            <div><b>Thùng:</b> <code>{detail.stamp?.boxNo || '—'}</code></div>
            <div><b>PIN:</b> <code>{detail.stamp?.secretNo || '—'}</code></div>
          </div>
          <pre className="json">{JSON.stringify(detail, null, 2)}</pre>
        </Modal>
      )}

      {(picker === 'stampMap' || picker === 'stampPin' || picker === 'stampBrk') && (
        <PopupPickerModal
          title="Chọn Tem xác thực (Inv_InventoryVerifiedID)"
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

export function EqrTracePage() {
  const [tab, setTab] = useState('eqr') // eqr | qrbrand | etemnn
  const [msg, setMsg] = useState(null)
  const [blocks, setBlocks] = useState({ sameBlocks: [], mixBlocks: [], sessions: [], frmOuts: [] })
  const [qrData, setQrData] = useState({ storePoints: [], exchangePoints: [], productRatings: [], ratingTimes: [], etemLogs: [] })
  const [events, setEvents] = useState([])

  // Forms
  const [blkF, setBlkF] = useState({ blockNo: '', productCode: 'PRD001', invCode: 'KHO_TONG', qty: 10 })
  const [sessF, setSessF] = useState({ shiftCode: 'CA1', lotCode: 'LOT_2026_01', productCode: 'PRD001', qty: 20 })
  const [rateF, setRateF] = useState({ productCode: 'PRD001', score: 5, comment: 'Sản phẩm chính hãng, tem QR rõ nét' })
  const [evtF, setEvtF] = useState({ cteCode: 'RECEIVING', glnOrgName: 'Nhà máy Hà Nội', remark: 'Ghi nhận sự kiện từ React SPA' })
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
      setMsg({ ok: true, text: 'Đã tạo Block SamePrd.' }); loadAll()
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
      setMsg({ ok: true, text: 'Đã lưu sự kiện truy xuất ETemNN.' }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  return (
    <>
      <h1>EQR · QRBrand Điểm thưởng · Truy xuất nguồn gốc ETemNN</h1>
      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'eqr' ? 'active' : ''}`} onClick={() => setTab('eqr')}>EQR Block DVP &amp; Phiên SX ({(blocks.sameBlocks || []).length + (blocks.sessions || []).length})</button>
        <button type="button" className={`tab-btn ${tab === 'qrbrand' ? 'active' : ''}`} onClick={() => setTab('qrbrand')}>QRBrand Tích điểm &amp; Đánh giá ({(qrData.storePoints || []).length})</button>
        <button type="button" className={`tab-btn ${tab === 'etemnn' ? 'active' : ''}`} onClick={() => setTab('etemnn')}>ETemNN Sự kiện CTE/KDE ({events.length})</button>
      </div>

      {tab === 'eqr' && (
        <>
          <div className="grid" style={{ gridTemplateColumns: 'repeat(auto-fit, minmax(320px, 1fr))', marginBottom: 16 }}>
            <form onSubmit={addSameBlock} className="card" style={{ marginBottom: 0 }}>
              <h2>Tạo Block SamePrd (EQR)</h2>
              <div className="row" style={{ marginBottom: 10 }}>
                <Field label="BlockNo (trống tự sinh)"><input value={blkF.blockNo} onChange={e => setBlkF({ ...blkF, blockNo: e.target.value })} placeholder="BLKS..." /></Field>
                <Field label="Sản phẩm"><PickerInput value={blkF.productCode} onChange={v => setBlkF({ ...blkF, productCode: v })} onPick={() => setPicker('blkPrd')} /></Field>
                <Field label="SL" style={{ maxWidth: 90 }}><input type="number" value={blkF.qty} onChange={e => setBlkF({ ...blkF, qty: e.target.value })} /></Field>
              </div>
              <button type="submit" className="btn">Tạo Block SamePrd</button>
            </form>
            <form onSubmit={addSession} className="card" style={{ marginBottom: 0 }}>
              <h2>Tạo Phiên sản xuất (ProductionSession)</h2>
              <div className="row" style={{ marginBottom: 10 }}>
                <Field label="Ca SX"><input value={sessF.shiftCode} onChange={e => setSessF({ ...sessF, shiftCode: e.target.value })} /></Field>
                <Field label="Lô SX"><input value={sessF.lotCode} onChange={e => setSessF({ ...sessF, lotCode: e.target.value })} /></Field>
                <Field label="Sản phẩm"><PickerInput value={sessF.productCode} onChange={v => setSessF({ ...sessF, productCode: v })} onPick={() => setPicker('sessPrd')} /></Field>
              </div>
              <button type="submit" className="btn primary">Mở phiên sản xuất</button>
            </form>
          </div>

          <div className="card" style={{ padding: 0 }}>
            <h2 style={{ padding: '14px 16px 0' }}>Lệnh xuất tem FrmOut ({(blocks.frmOuts || []).length})</h2>
            <div className="table-wrap">
              <table>
                <thead><tr><th>Số lệnh (IF_FONo)</th><th>Kho xuất</th><th>Trạng thái</th><th>Ghi chú</th><th className="right">Thao tác</th></tr></thead>
                <tbody>
                  {(blocks.frmOuts || []).map((f, i) => (
                    <tr key={i}>
                      <td><code>{f.iF_FONo}</code></td>
                      <td>{f.invCodeOut}</td>
                      <td><Badge text={f.fOutStatus} /></td>
                      <td className="muted">{f.remark}</td>
                      <td className="right nowrap">
                        {f.fOutStatus === 'PENDING' && (
                          <>
                            <button type="button" className="btn xs" onClick={() => updateFrmOut(f.iF_FONo, 'APPROVE')}>Duyệt</button>{' '}
                            <button type="button" className="btn xs danger" onClick={() => updateFrmOut(f.iF_FONo, 'CANCEL')}>Hủy</button>
                          </>
                        )}
                      </td>
                    </tr>
                  ))}
                  {(blocks.frmOuts || []).length === 0 && <tr><td colSpan={5} className="muted">Chưa có lệnh xuất FrmOut.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>
        </>
      )}

      {tab === 'qrbrand' && (
        <>
          <form onSubmit={addRating} className="card">
            <h2>Gửi Đánh giá sản phẩm (WA_RptSvND_RatingTimes_Add)</h2>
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
                      <tr key={i}><td>{s.userID} ({s.phoneNumber})</td><td><code>{s.programNo}</code></td><td className="right"><b>{s.totalValPointAvail}</b> / {s.totalValPoint}</td></tr>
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
                      <tr key={i}><td><code>{r.productCode}</code></td><td className="right"><b>{r.ratingScoreAvg}</b> ★</td><td className="right">{r.totalRatingTimes}</td></tr>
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
            <h2>Ghi nhận Sự kiện Truy xuất nguồn gốc (WA_Event_Event_Save)</h2>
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
                    <tr key={i}>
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
