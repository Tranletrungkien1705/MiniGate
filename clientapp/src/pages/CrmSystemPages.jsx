import React, { useEffect, useState } from 'react'
import { api, exportCurrentTable, fmtDateTime, mgPost } from '../api'
import { Badge, Field, Flash, Modal, Pagination, PickerInput, PopupPickerModal, TableExportButtons, paginateList } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'

export function IgossPage() {
  const [tab, setTab] = useState('conv') // conv | work | kb
  const [convs, setConvs] = useState([])
  const [works, setWorks] = useState([])
  const [kbs, setKbs] = useState([])
  const [statuses, setStatuses] = useState([])
  const [customers, setCustomers] = useState([])
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [msg, setMsg] = useState(null)

  const [convTitle, setConvTitle] = useState('Hỗ trợ khách hàng kiểm tra đơn')
  const [convCustId, setConvCustId] = useState(1)
  const [convCustName, setConvCustName] = useState('')
  const [workName, setWorkName] = useState('Xác minh bảo hành tem QR')
  const [kbTitle, setKbTitle] = useState('Hướng dẫn sử dụng MobileGate')
  const [kbDetail, setKbDetail] = useState('Quy trình tra cứu tem & phê duyệt hồ sơ')

  const [chatModal, setChatModal] = useState(null) // { conv, msgs: [] }
  const [replyText, setReplyText] = useState('')
  const [picker, setPicker] = useState(false)

  const loadAll = async () => {
    try {
      const [c, w, k, st, cu] = await Promise.all([
        mgPost('/iGoss/iGoss_ConvSearch', { ConvFilterModel: { PageIndex: 0, PageSize: 100 } }),
        mgPost('/iGoss/iGoss_WorkSearch', { WorkFilterModel: { PageIndex: 0, PageSize: 100 } }),
        mgPost('/iGoss/iGoss_KBSearch', { Ft_PageIndex: 0, Ft_PageSize: 100 }),
        mgPost('/iGoss/iGoss_ConvStatusGetAll', {}),
        mgPost('/iGoss/iGoss_CustomerQuickSearch', { Keyword: '' })
      ])
      setConvs(c?.DataList || [])
      setWorks(w?.DataList || [])
      setKbs(k?.DataList || [])
      setStatuses(Array.isArray(st) ? st : [])
      setCustomers(cu?.DataList || [])
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }
  useEffect(() => { loadAll() }, [])

  const saveConv = async (e) => {
    e.preventDefault()
    try {
      await mgPost('/iGoss/iGoss_ConvSave', { Conversation: { Title: convTitle, CustomerId: Number(convCustId) || 1, TypeId: 1, StatusId: 1, PriorityId: 1, ChannelId: 1 } })
      setMsg({ ok: true, text: 'Đã tạo hội thoại CSKH mới.' }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const openChat = async (conv) => {
    try {
      const m = await mgPost('/iGoss/iGoss_ConvMessageGetByConversation', { ConvId: conv.ConvId })
      setChatModal({ conv, msgs: Array.isArray(m) ? m : [] })
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const sendReply = async (e) => {
    e.preventDefault()
    if (!replyText.trim() || !chatModal) return
    try {
      await mgPost('/iGoss/iGoss_ConvReply', { ConvId: chatModal.conv.ConvId, Detail: replyText.trim() })
      setReplyText('')
      openChat(chatModal.conv)
      loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const addWork = async (e) => {
    e.preventDefault()
    try {
      await mgPost('/iGoss/iGoss_WorkAdd', { Work: { Name: workName, ConvId: convs[0]?.ConvId || 1001, Priority: 'Normal' } })
      setMsg({ ok: true, text: 'Đã thêm công việc mới.' }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const workAction = async (url, id, extra = {}, label) => {
    try { await mgPost(url, { Id: id, ...extra }); setMsg({ ok: true, text: label }); loadAll() } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const saveKb = async (e) => {
    e.preventDefault()
    try {
      await mgPost('/iGoss/iGoss_KBSave', { KB: { Title: kbTitle, CategoryId: 1, Detail: kbDetail, Status: 'Public' } })
      setMsg({ ok: true, text: 'Đã lưu bài viết tri thức KB.' }); loadAll()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const list = tab === 'conv' ? convs : tab === 'work' ? works : kbs
  const { slice, total, safePage } = paginateList(list, page, pageSize)

  useVinaPageExport({
    title: tab === 'conv' ? 'Hội thoại CSKH iGoss' : tab === 'work' ? 'Danh sách Công việc iGoss' : 'Kho Tri thức KB iGoss',
    onExportExcel: () => {
      if (tab === 'conv') return exportCurrentTable('xlsx', 'Hội thoại CSKH iGoss', ['ConvId', 'Tiêu đề', 'Tin cuối', 'Khách hàng', 'Trạng thái'], convs.map(c => [c.ConvId, c.Title, c.LastMessageSumary || '—', customers.find(cu => cu.CustomerId === c.CustomerId)?.Name || `KH#${c.CustomerId}`, statuses.find(s => s.StatusId === c.StatusId)?.Name || `#${c.StatusId}`]), 'IgossConv')
      if (tab === 'work') return exportCurrentTable('xlsx', 'Danh sách Công việc iGoss', ['WorkId', 'Tên công việc', 'Ưu tiên', 'Trạng thái'], works.map(w => [w.WorkId, w.Name, w.Priority, w.Status]), 'IgossWork')
      return exportCurrentTable('xlsx', 'Kho Tri thức KB iGoss', ['KBId', 'Tiêu đề', 'Nội dung', 'Trạng thái'], kbs.map(k => [k.KBId, k.Title, k.Detail, k.Status || 'Public']), 'IgossKB')
    },
    onExportPdf: () => {
      if (tab === 'conv') return exportCurrentTable('pdf', 'HỘI THOẠI CSKH IGOSS', ['ConvId', 'Tiêu đề', 'Tin cuối', 'Khách hàng', 'Trạng thái'], convs.map(c => [c.ConvId, c.Title, c.LastMessageSumary || '—', customers.find(cu => cu.CustomerId === c.CustomerId)?.Name || `KH#${c.CustomerId}`, statuses.find(s => s.StatusId === c.StatusId)?.Name || `#${c.StatusId}`]))
      if (tab === 'work') return exportCurrentTable('pdf', 'DANH SÁCH CÔNG VIỆC IGOSS', ['WorkId', 'Tên công việc', 'Ưu tiên', 'Trạng thái'], works.map(w => [w.WorkId, w.Name, w.Priority, w.Status]))
      return exportCurrentTable('pdf', 'KHO TRI THỨC KB IGOSS', ['KBId', 'Tiêu đề', 'Nội dung', 'Trạng thái'], kbs.map(k => [k.KBId, k.Title, k.Detail, k.Status || 'Public']))
    }
  }, [tab, convs, works, kbs, customers, statuses])

  return (
    <>
      <div className="toolbar">
        <h1 style={{ margin: 0, flex: 1 }}>iGoss — Hội thoại CSKH, Công việc &amp; Kho tri thức KB</h1>
        <TableExportButtons />
      </div>
      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'conv' ? 'active' : ''}`} onClick={() => { setTab('conv'); setPage(1) }}>Hội thoại CSKH ({convs.length})</button>
        <button type="button" className={`tab-btn ${tab === 'work' ? 'active' : ''}`} onClick={() => { setTab('work'); setPage(1) }}>Công việc ({works.length})</button>
        <button type="button" className={`tab-btn ${tab === 'kb' ? 'active' : ''}`} onClick={() => { setTab('kb'); setPage(1) }}>Kho tri thức KB ({kbs.length})</button>
      </div>

      {tab === 'conv' && (
        <form onSubmit={saveConv} className="card">
          <h2>Tạo Hội thoại CSKH</h2>
          <div className="row">
            <Field label="Tiêu đề hội thoại"><input value={convTitle} onChange={e => setConvTitle(e.target.value)} /></Field>
            <Field label="Khách hàng (Picker)"><PickerInput value={convCustName || String(convCustId)} onChange={v => { setConvCustName(v); if (!isNaN(Number(v))) setConvCustId(Number(v)) }} onPick={() => setPicker(true)} /></Field>
            <button type="submit" className="btn" style={{ flex: 'none' }}>+ Tạo hội thoại</button>
          </div>
        </form>
      )}

      {tab === 'work' && (
        <form onSubmit={addWork} className="card">
          <h2>Thêm Công việc mới</h2>
          <div className="row">
            <Field label="Tên công việc"><input value={workName} onChange={e => setWorkName(e.target.value)} /></Field>
            <button type="submit" className="btn" style={{ flex: 'none' }}>+ Thêm việc</button>
          </div>
        </form>
      )}

      {tab === 'kb' && (
        <form onSubmit={saveKb} className="card">
          <h2>Lưu Bài viết Tri thức</h2>
          <div className="row">
            <Field label="Tiêu đề bài viết"><input value={kbTitle} onChange={e => setKbTitle(e.target.value)} /></Field>
            <Field label="Nội dung tóm tắt"><input value={kbDetail} onChange={e => setKbDetail(e.target.value)} /></Field>
            <button type="submit" className="btn" style={{ flex: 'none' }}>+ Lưu bài KB</button>
          </div>
        </form>
      )}

      <div className="card" style={{ padding: 0 }}>
        <div className="table-wrap">
          {tab === 'conv' && (
            <table>
              <thead><tr><th>ConvId</th><th>Tiêu đề &amp; Tin cuối</th><th>Khách hàng</th><th>Trạng thái</th><th className="right">Thao tác</th></tr></thead>
              <tbody>
                {slice.map(c => {
                  const cust = customers.find(cu => cu.CustomerId === c.CustomerId)?.Name || `KH#${c.CustomerId}`
                  const st = statuses.find(s => s.StatusId === c.StatusId)?.Name || `#${c.StatusId}`
                  return (
                    <tr key={c.ConvId}>
                      <td><code>{c.ConvId}</code></td>
                      <td><b>{c.Title}</b><div className="muted" style={{ fontSize: 12 }}>{c.LastMessageSumary || '—'}</div></td>
                      <td>{cust}</td>
                      <td><Badge text={st} css="info" /></td>
                      <td className="right nowrap">
                        <button type="button" className="btn xs ghost" onClick={() => openChat(c)}>Xem &amp; Trả lời</button>
                      </td>
                    </tr>
                  )
                })}
                {slice.length === 0 && <tr><td colSpan={5} className="muted">Chưa có hội thoại.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'work' && (
            <table>
              <thead><tr><th>WorkId</th><th>Tên công việc</th><th>Ưu tiên</th><th>Trạng thái</th><th className="right">Thao tác</th></tr></thead>
              <tbody>
                {slice.map(w => (
                  <tr key={w.WorkId}>
                    <td><code>{w.WorkId}</code></td>
                    <td style={{ fontWeight: 600 }}>{w.Name}</td>
                    <td>{w.Priority}</td>
                    <td><Badge text={w.Status} /></td>
                    <td className="right nowrap">
                      <button type="button" className="btn xs" onClick={() => workAction('/iGoss/iGoss_WorkProcess', w.WorkId, { WorkStatuses: 'Processing' }, `Đã chuyển xử lý việc #${w.WorkId}`)}>Xử lý</button>{' '}
                      <button type="button" className="btn xs primary" onClick={() => workAction('/iGoss/iGoss_WorkProcess', w.WorkId, { WorkStatuses: 'Finished' }, `Đã hoàn thành việc #${w.WorkId}`)}>Hoàn thành</button>{' '}
                      <button type="button" className="btn xs danger" onClick={() => workAction('/iGoss/iGoss_WorkCancel', w.WorkId, {}, `Đã hủy việc #${w.WorkId}`)}>Hủy</button>
                    </td>
                  </tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={5} className="muted">Chưa có công việc.</td></tr>}
              </tbody>
            </table>
          )}

          {tab === 'kb' && (
            <table>
              <thead><tr><th>KBId</th><th>Tiêu đề</th><th>Nội dung</th><th>Trạng thái</th></tr></thead>
              <tbody>
                {slice.map(k => (
                  <tr key={k.KBId}><td><code>#{k.KBId}</code></td><td style={{ fontWeight: 600 }}>{k.Title}</td><td className="muted">{k.Detail}</td><td><Badge text={k.Status || 'Public'} /></td></tr>
                ))}
                {slice.length === 0 && <tr><td colSpan={4} className="muted">Chưa có bài viết KB.</td></tr>}
              </tbody>
            </table>
          )}
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={pageSize} onPage={setPage} onPageSize={(sz) => { setPageSize(sz); setPage(1) }} /></div>
      </div>

      {chatModal && (
        <Modal title={`Hội thoại #${chatModal.conv.ConvId} — ${chatModal.conv.Title}`} size="wide" onClose={() => setChatModal(null)}>
          <div style={{ maxHeight: 300, overflowY: 'auto', marginBottom: 12, padding: 10, background: '#f8fafc', borderRadius: 8 }}>
            {chatModal.msgs.map((m, i) => (
              <div key={i} style={{ marginBottom: 8, padding: 8, background: '#fff', borderRadius: 6, border: '1px solid var(--line)' }}>
                <div style={{ fontSize: 12 }} className="muted"><b>{m.UserFullName || m.UserEmail || 'Agent'}</b> · {fmtDateTime(m.CreateDTime)}</div>
                <div>{m.Detail}</div>
              </div>
            ))}
            {chatModal.msgs.length === 0 && <div className="muted">Chưa có tin nhắn.</div>}
          </div>
          <form onSubmit={sendReply} className="row">
            <input value={replyText} onChange={e => setReplyText(e.target.value)} placeholder="Nhập nội dung trả lời khách hàng..." />
            <button type="submit" className="btn" style={{ flex: 'none' }}>Gửi trả lời</button>
          </form>
        </Modal>
      )}

      {picker && (
        <PopupPickerModal title="Chọn Khách hàng iGoss" columns={[{ label: 'ID', key: 'CustomerId' }, { label: 'Mã KH', key: 'Code' }, { label: 'Tên khách hàng', key: 'Name' }, { label: 'SĐT', key: 'PhoneNo' }]}
          loadItems={async () => (await mgPost('/iGoss/iGoss_CustomerQuickSearch', {}))?.DataList || []}
          onSelect={c => { setConvCustId(c.CustomerId); setConvCustName(`${c.CustomerId} — ${c.Name}`); setPicker(false) }} onClose={() => setPicker(false)} />
      )}
    </>
  )
}

export function MasterDataPage() {
  const [tab, setTab] = useState('nnt') // nnt | dealer | brand | dept | country | sysuser | sysgroup | sysmod | catalog
  const [msg, setMsg] = useState(null)
  const [rows, setRows] = useState([])
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [q, setQ] = useState('')

  // Form inputs per tab
  const [nntF, setNntF] = useState({ MST: '', NNTFullName: '', ContactEmail: '' })
  const [userF, setUserF] = useState({ UserCode: '', UserName: '', EMail: '', UserPassword: '' })
  const [pwF, setPwF] = useState({ store: 'SYS', userCode: '', newPassword: '' })
  const [brandF, setBrandF] = useState({ BrandCode: '', BrandName: '' })
  const [deptF, setDeptF] = useState({ DepartmentCode: '', DepartmentName: '' })
  const [dealerF, setDealerF] = useState({ DLCode: '', DLName: '', DLEmail: '' })

  const loadTab = async (t) => {
    setPage(1)
    try {
      if (t === 'nnt') setRows((await mgPost('/MstNNT/WA_Mst_NNT_Get', {}))?.Lst_Mst_NNT || [])
      else if (t === 'dealer') setRows((await mgPost('/MstDealer/WA_Mst_Dealer_Get', {}))?.Lst_Mst_Dealer || [])
      else if (t === 'brand') setRows((await mgPost('/MstBrand/WA_Mst_Brand_Get', {}))?.Lst_Mst_Brand || [])
      else if (t === 'dept') setRows((await mgPost('/MstDepartment/WA_Mst_Department_Get', {}))?.Lst_Mst_Department || [])
      else if (t === 'country') setRows((await mgPost('/MstCountry/WA_Mst_Country_Get', {}))?.Lst_Mst_Country || [])
      else if (t === 'sysuser') setRows((await mgPost('/SysUser/WA_Sys_User_Get', {}))?.Lst_Sys_User || [])
      else if (t === 'sysgroup') setRows((await mgPost('/SysGroup/WA_Sys_Group_Get', {}))?.Lst_Sys_Group || [])
      else if (t === 'sysmod') setRows((await mgPost('/SysModules/WA_Sys_Modules_Get', {}))?.Lst_Sys_Modules || [])
      else if (t === 'catalog') {
        const [prov, vat, pm, it] = await Promise.all([
          mgPost('/MstProvince/WA_Mst_Province_Get', {}),
          mgPost('/MstVATRate/WA_Mst_VATRate_Get', {}),
          mgPost('/MstPaymentMethods/WA_Mst_PaymentMethods_Get', {}),
          mgPost('/MstInvoiceType/WA_Mst_InvoiceType_Get', {})
        ])
        setRows([
          ...(prov?.Lst_Mst_Province || []).map(x => ({ kind: 'Tỉnh/TP', code: x.ProvinceCode, name: x.ProvinceName, active: x.FlagActive })),
          ...(vat?.Lst_Mst_VATRate || []).map(x => ({ kind: 'Thuế VAT', code: x.VATRateCode, name: `${x.VATRate}% — ${x.VATDesc || ''}`, active: x.FlagActive })),
          ...(pm?.Lst_Mst_PaymentMethods || []).map(x => ({ kind: 'TT Thanh toán', code: x.PaymentMethodCode, name: x.PaymentMethodName, active: x.FlagActive })),
          ...(it?.Lst_Mst_InvoiceType || []).map(x => ({ kind: 'Loại HĐ', code: x.InvoiceType, name: x.InvoiceTypeName, active: x.FlagActive }))
        ])
      }
    } catch (e) { setMsg({ ok: false, text: e.message }); setRows([]) }
  }

  useEffect(() => { loadTab(tab) }, [tab])

  const createNnt = async (e) => {
    e.preventDefault()
    if (!nntF.MST.trim()) return
    try {
      await mgPost('/MstNNT/WA_Mst_NNT_Create', { Mst_NNT: { MST: nntF.MST.trim(), NNTFullName: nntF.NNTFullName.trim() || nntF.MST.trim(), ContactEmail: nntF.ContactEmail.trim(), FlagActive: '1' } })
      setNntF({ MST: '', NNTFullName: '', ContactEmail: '' }); setMsg({ ok: true, text: 'Đã tạo doanh nghiệp NNT.' }); loadTab('nnt')
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const createUser = async (e) => {
    e.preventDefault()
    if (!userF.UserCode.trim()) return
    try {
      await mgPost('/SysUser/WA_Sys_User_Create', { Sys_User: { UserCode: userF.UserCode.trim(), UserName: userF.UserName.trim() || userF.UserCode.trim(), EMail: userF.EMail.trim(), UserPassword: userF.UserPassword } })
      setUserF({ UserCode: '', UserName: '', EMail: '', UserPassword: '' }); setMsg({ ok: true, text: 'Đã tạo tài khoản hệ thống.' }); loadTab('sysuser')
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const resetPassword = async (e) => {
    e.preventDefault()
    try {
      await api.resetAccountPassword(pwF)
      setMsg({ ok: true, text: `Đã đặt mật khẩu mới cho ${pwF.userCode}.` }); setPwF({ ...pwF, userCode: '', newPassword: '' })
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const createBrand = async (e) => {
    e.preventDefault()
    if (!brandF.BrandCode.trim()) return
    try {
      await mgPost('/MstBrand/WA_Mst_Brand_Create', { Mst_Brand: { BrandCode: brandF.BrandCode.trim(), BrandName: brandF.BrandName.trim() || brandF.BrandCode.trim(), FlagActive: '1' } })
      setBrandF({ BrandCode: '', BrandName: '' }); setMsg({ ok: true, text: 'Đã thêm thương hiệu.' }); loadTab('brand')
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const createDept = async (e) => {
    e.preventDefault()
    if (!deptF.DepartmentCode.trim()) return
    try {
      await mgPost('/MstDepartment/WA_Mst_Department_Create', { Mst_Department: { DepartmentCode: deptF.DepartmentCode.trim(), DepartmentName: deptF.DepartmentName.trim() || deptF.DepartmentCode.trim(), FlagActive: '1' } })
      setDeptF({ DepartmentCode: '', DepartmentName: '' }); setMsg({ ok: true, text: 'Đã thêm phòng ban.' }); loadTab('dept')
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const createDealer = async (e) => {
    e.preventDefault()
    if (!dealerF.DLCode.trim()) return
    try {
      await mgPost('/MstDealer/WA_Mst_Dealer_Create', { Mst_Dealer: { DLCode: dealerF.DLCode.trim(), DLName: dealerF.DLName.trim() || dealerF.DLCode.trim(), DLEmail: dealerF.DLEmail.trim(), FlagActive: '1' } })
      setDealerF({ DLCode: '', DLName: '', DLEmail: '' }); setMsg({ ok: true, text: 'Đã thêm đại lý.' }); loadTab('dealer')
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const filtered = rows.filter(r => !q.trim() || JSON.stringify(r).toLowerCase().includes(q.trim().toLowerCase()))
  const { slice, total, safePage } = paginateList(filtered, page, pageSize)

  useVinaPageExport({
    title: `Danh mục Master MiniGate (${tab.toUpperCase()})`,
    onExportExcel: () => {
      if (tab === 'nnt') return exportCurrentTable('xlsx', 'Danh mục Doanh nghiệp NNT', ['MST', 'Tên doanh nghiệp', 'Email', 'Đăng ký', 'Trạng thái'], filtered.map(r => [r.MST, r.NNTFullName, r.ContactEmail || '', r.RegisterStatus || '', r.FlagActive === '1' ? 'ACTIVE' : 'OFF']), 'MstNNT')
      if (tab === 'dealer') return exportCurrentTable('xlsx', 'Danh mục Đại lý MstDealer', ['Mã ĐL', 'Tên đại lý', 'Email', 'SĐT', 'Trạng thái'], filtered.map(r => [r.DLCode, r.DLName, r.DLEmail || '', r.DLPhoneNo || '', r.FlagActive === '1' ? 'ACTIVE' : 'OFF']), 'MstDealer')
      if (tab === 'brand') return exportCurrentTable('xlsx', 'Danh mục Thương hiệu', ['BrandCode', 'BrandName', 'Trạng thái'], filtered.map(r => [r.BrandCode, r.BrandName, r.FlagActive === '1' ? 'ACTIVE' : 'OFF']), 'MstBrand')
      if (tab === 'dept') return exportCurrentTable('xlsx', 'Danh mục Phòng ban', ['Mã PB', 'Tên phòng ban', 'Trạng thái'], filtered.map(r => [r.DepartmentCode, r.DepartmentName, r.FlagActive === '1' ? 'ACTIVE' : 'OFF']), 'MstDept')
      if (tab === 'country') return exportCurrentTable('xlsx', 'Danh mục Quốc gia', ['CountryCode', 'CountryName', 'Trạng thái'], filtered.map(r => [r.CountryCode, r.CountryName, r.FlagActive === '1' ? 'ACTIVE' : 'OFF']), 'MstCountry')
      if (tab === 'sysuser') return exportCurrentTable('xlsx', 'Danh sách Tài khoản Hệ thống SysUser', ['UserCode', 'Họ tên', 'Email', 'Quyền', 'Trạng thái'], filtered.map(r => [r.UserCode, r.UserName, r.EMail || '', r.FlagSysAdmin === '1' ? 'SysAdmin' : 'User', r.FlagActive === '1' ? 'ACTIVE' : 'LOCKED']), 'SysUser')
      if (tab === 'sysgroup') return exportCurrentTable('xlsx', 'Danh sách Nhóm quyền SysGroup', ['GroupCode', 'GroupName', 'Trạng thái'], filtered.map(r => [r.GroupCode, r.GroupName, r.FlagActive === '1' ? 'ACTIVE' : 'OFF']), 'SysGroup')
      if (tab === 'sysmod') return exportCurrentTable('xlsx', 'Danh sách Phân hệ SysModules', ['ModuleCode', 'ModuleName', 'Solution', 'Trạng thái'], filtered.map(r => [r.ModuleCode, r.ModuleName, r.SolutionCode || '', r.FlagActive === '1' ? 'ACTIVE' : 'OFF']), 'SysModules')
      return exportCurrentTable('xlsx', 'Danh mục Hành chính và Thuế', ['Danh mục', 'Mã', 'Tên / Mô tả', 'Trạng thái'], filtered.map(r => [r.kind, r.code, r.name, r.active === '1' ? 'ACTIVE' : 'OFF']), 'Catalog')
    },
    onExportPdf: () => {
      if (tab === 'nnt') return exportCurrentTable('pdf', 'DANH MỤC DOANH NGHIỆP NNT', ['MST', 'Tên doanh nghiệp', 'Email', 'Đăng ký', 'Trạng thái'], filtered.map(r => [r.MST, r.NNTFullName, r.ContactEmail || '', r.RegisterStatus || '', r.FlagActive === '1' ? 'ACTIVE' : 'OFF']))
      if (tab === 'dealer') return exportCurrentTable('pdf', 'DANH MỤC ĐẠI LÝ (MSTDEALER)', ['Mã ĐL', 'Tên đại lý', 'Email / SĐT', 'Trạng thái'], filtered.map(r => [r.DLCode, r.DLName, `${r.DLEmail || ''} ${r.DLPhoneNo || ''}`.trim(), r.FlagActive === '1' ? 'ACTIVE' : 'OFF']))
      if (tab === 'brand') return exportCurrentTable('pdf', 'DANH MỤC THƯƠNG HIỆU', ['BrandCode', 'BrandName', 'Trạng thái'], filtered.map(r => [r.BrandCode, r.BrandName, r.FlagActive === '1' ? 'ACTIVE' : 'OFF']))
      if (tab === 'dept') return exportCurrentTable('pdf', 'DANH MỤC PHÒNG BAN', ['Mã PB', 'Tên phòng ban', 'Trạng thái'], filtered.map(r => [r.DepartmentCode, r.DepartmentName, r.FlagActive === '1' ? 'ACTIVE' : 'OFF']))
      if (tab === 'country') return exportCurrentTable('pdf', 'DANH MỤC QUỐC GIA', ['CountryCode', 'CountryName', 'Trạng thái'], filtered.map(r => [r.CountryCode, r.CountryName, r.FlagActive === '1' ? 'ACTIVE' : 'OFF']))
      if (tab === 'sysuser') return exportCurrentTable('pdf', 'DANH SÁCH TÀI KHOẢN HỆ THỐNG', ['UserCode', 'Họ tên', 'Email', 'Quyền', 'Trạng thái'], filtered.map(r => [r.UserCode, r.UserName, r.EMail || '', r.FlagSysAdmin === '1' ? 'SysAdmin' : 'User', r.FlagActive === '1' ? 'ACTIVE' : 'LOCKED']))
      if (tab === 'sysgroup') return exportCurrentTable('pdf', 'DANH SÁCH NHÓM QUYỀN', ['GroupCode', 'GroupName', 'Trạng thái'], filtered.map(r => [r.GroupCode, r.GroupName, r.FlagActive === '1' ? 'ACTIVE' : 'OFF']))
      if (tab === 'sysmod') return exportCurrentTable('pdf', 'DANH SÁCH PHÂN HỆ HỆ THỐNG', ['ModuleCode', 'ModuleName', 'Solution', 'Trạng thái'], filtered.map(r => [r.ModuleCode, r.ModuleName, r.SolutionCode || '', r.FlagActive === '1' ? 'ACTIVE' : 'OFF']))
      return exportCurrentTable('pdf', 'DANH MỤC HÀNH CHÍNH & THUẾ', ['Danh mục', 'Mã', 'Tên / Mô tả', 'Trạng thái'], filtered.map(r => [r.kind, r.code, r.name, r.active === '1' ? 'ACTIVE' : 'OFF']))
    }
  }, [tab, filtered])

  return (
    <>
      <div className="toolbar">
        <h1 style={{ margin: 0, flex: 1 }}>Danh mục Doanh nghiệp &amp; Quản trị Hệ thống</h1>
        <TableExportButtons />
      </div>
      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'nnt' ? 'active' : ''}`} onClick={() => setTab('nnt')}>Doanh nghiệp NNT</button>
        <button type="button" className={`tab-btn ${tab === 'dealer' ? 'active' : ''}`} onClick={() => setTab('dealer')}>Đại lý</button>
        <button type="button" className={`tab-btn ${tab === 'brand' ? 'active' : ''}`} onClick={() => setTab('brand')}>Thương hiệu</button>
        <button type="button" className={`tab-btn ${tab === 'dept' ? 'active' : ''}`} onClick={() => setTab('dept')}>Phòng ban</button>
        <button type="button" className={`tab-btn ${tab === 'country' ? 'active' : ''}`} onClick={() => setTab('country')}>Quốc gia</button>
        <button type="button" className={`tab-btn ${tab === 'sysuser' ? 'active' : ''}`} onClick={() => setTab('sysuser')}>Tài khoản</button>
        <button type="button" className={`tab-btn ${tab === 'sysgroup' ? 'active' : ''}`} onClick={() => setTab('sysgroup')}>Nhóm quyền</button>
        <button type="button" className={`tab-btn ${tab === 'sysmod' ? 'active' : ''}`} onClick={() => setTab('sysmod')}>Phân hệ</button>
        <button type="button" className={`tab-btn ${tab === 'catalog' ? 'active' : ''}`} onClick={() => setTab('catalog')}>Tỉnh / VAT / PTTT / Loại HĐ</button>
      </div>

      {tab === 'nnt' && (
        <form onSubmit={createNnt} className="card">
          <div className="row">
            <Field label="MST"><input value={nntF.MST} onChange={e => setNntF({ ...nntF, MST: e.target.value })} placeholder="0109998887" /></Field>
            <Field label="Tên doanh nghiệp"><input value={nntF.NNTFullName} onChange={e => setNntF({ ...nntF, NNTFullName: e.target.value })} placeholder="Công ty TNHH..." /></Field>
            <Field label="Email liên hệ"><input value={nntF.ContactEmail} onChange={e => setNntF({ ...nntF, ContactEmail: e.target.value })} placeholder="contact@..." /></Field>
            <button type="submit" className="btn" style={{ flex: 'none' }}>+ Thêm NNT</button>
          </div>
        </form>
      )}
      {tab === 'dealer' && (
        <form onSubmit={createDealer} className="card">
          <div className="row">
            <Field label="Mã đại lý"><input value={dealerF.DLCode} onChange={e => setDealerF({ ...dealerF, DLCode: e.target.value })} /></Field>
            <Field label="Tên đại lý"><input value={dealerF.DLName} onChange={e => setDealerF({ ...dealerF, DLName: e.target.value })} /></Field>
            <Field label="Email"><input value={dealerF.DLEmail} onChange={e => setDealerF({ ...dealerF, DLEmail: e.target.value })} /></Field>
            <button type="submit" className="btn" style={{ flex: 'none' }}>+ Thêm Đại lý</button>
          </div>
        </form>
      )}
      {tab === 'brand' && (
        <form onSubmit={createBrand} className="card">
          <div className="row">
            <Field label="Mã thương hiệu"><input value={brandF.BrandCode} onChange={e => setBrandF({ ...brandF, BrandCode: e.target.value })} /></Field>
            <Field label="Tên thương hiệu"><input value={brandF.BrandName} onChange={e => setBrandF({ ...brandF, BrandName: e.target.value })} /></Field>
            <button type="submit" className="btn" style={{ flex: 'none' }}>+ Thêm Brand</button>
          </div>
        </form>
      )}
      {tab === 'dept' && (
        <form onSubmit={createDept} className="card">
          <div className="row">
            <Field label="Mã phòng ban"><input value={deptF.DepartmentCode} onChange={e => setDeptF({ ...deptF, DepartmentCode: e.target.value })} /></Field>
            <Field label="Tên phòng ban"><input value={deptF.DepartmentName} onChange={e => setDeptF({ ...deptF, DepartmentName: e.target.value })} /></Field>
            <button type="submit" className="btn" style={{ flex: 'none' }}>+ Thêm Phòng ban</button>
          </div>
        </form>
      )}
      {tab === 'sysuser' && (
        <form onSubmit={createUser} className="card">
          <div className="row">
            <Field label="UserCode"><input value={userF.UserCode} onChange={e => setUserF({ ...userF, UserCode: e.target.value })} placeholder="user01" /></Field>
            <Field label="Họ tên"><input value={userF.UserName} onChange={e => setUserF({ ...userF, UserName: e.target.value })} /></Field>
            <Field label="Email"><input value={userF.EMail} onChange={e => setUserF({ ...userF, EMail: e.target.value })} /></Field>
            <Field label="Mật khẩu"><input type="password" autoComplete="new-password" required minLength={8} value={userF.UserPassword} onChange={e => setUserF({ ...userF, UserPassword: e.target.value })} /></Field>
            <button type="submit" className="btn" style={{ flex: 'none' }}>+ Tạo tài khoản</button>
          </div>
        </form>
      )}
      {tab === 'sysuser' && (
        <form onSubmit={resetPassword} className="card">
          <div className="row">
            <Field label="Loại tài khoản"><select value={pwF.store} onChange={e => setPwF({ ...pwF, store: e.target.value })}>
              <option value="SYS">Hệ thống</option><option value="INOS">Cổng INOS</option><option value="MASTER">Máy chủ quản lý</option><option value="RPT">Máy chủ báo cáo</option>
            </select></Field>
            <Field label="Mã tài khoản"><input required value={pwF.userCode} onChange={e => setPwF({ ...pwF, userCode: e.target.value })} /></Field>
            <Field label="Mật khẩu mới"><input type="password" autoComplete="new-password" required minLength={8} value={pwF.newPassword} onChange={e => setPwF({ ...pwF, newPassword: e.target.value })} /></Field>
            <button type="submit" className="btn" style={{ flex: 'none' }}>Đặt lại mật khẩu</button>
          </div>
        </form>
      )}

      <div className="card">
        <Field label="Tìm kiếm nhanh trong bảng hiện tại">
          <input value={q} onChange={e => { setQ(e.target.value); setPage(1) }} placeholder="Nhập mã hoặc tên để lọc..." />
        </Field>
      </div>

      <div className="card" style={{ padding: 0 }}>
        <div className="table-wrap">
          <table>
            <thead>
              {tab === 'nnt' && <tr><th>MST</th><th>Tên doanh nghiệp</th><th>Email</th><th>ĐK</th><th>Trạng thái</th><th className="right">Xóa</th></tr>}
              {tab === 'dealer' && <tr><th>Mã ĐL</th><th>Tên đại lý</th><th>Email / SĐT</th><th>Trạng thái</th></tr>}
              {tab === 'brand' && <tr><th>BrandCode</th><th>BrandName</th><th>Trạng thái</th></tr>}
              {tab === 'dept' && <tr><th>Mã PB</th><th>Tên phòng ban</th><th>Trạng thái</th></tr>}
              {tab === 'country' && <tr><th>CountryCode</th><th>CountryName</th><th>Trạng thái</th></tr>}
              {tab === 'sysuser' && <tr><th>UserCode</th><th>Họ tên</th><th>Email</th><th>Quyền</th><th>Trạng thái</th><th className="right">Thao tác</th></tr>}
              {tab === 'sysgroup' && <tr><th>GroupCode</th><th>GroupName</th><th>Trạng thái</th></tr>}
              {tab === 'sysmod' && <tr><th>ModuleCode</th><th>ModuleName</th><th>Solution</th><th>Trạng thái</th></tr>}
              {tab === 'catalog' && <tr><th>Danh mục</th><th>Mã</th><th>Tên / Mô tả</th><th>Trạng thái</th></tr>}
            </thead>
            <tbody>
              {slice.map((r, i) => {
                if (tab === 'nnt') return (
                  <tr key={i}><td><code>{r.MST}</code></td><td style={{ fontWeight: 600 }}>{r.NNTFullName}</td><td className="muted">{r.ContactEmail}</td><td><Badge text={r.RegisterStatus} css="info" /></td><td><Badge text={r.FlagActive === '1' ? 'ACTIVE' : 'OFF'} /></td>
                    <td className="right"><button type="button" className="btn xs danger" onClick={async () => { await mgPost('/MstNNT/WA_Mst_NNT_Delete', { Mst_NNT: { MST: r.MST } }); loadTab('nnt') }}>Xóa</button></td></tr>
                )
                if (tab === 'dealer') return <tr key={i}><td><code>{r.DLCode}</code></td><td>{r.DLName}</td><td className="muted">{r.DLEmail} {r.DLPhoneNo}</td><td><Badge text={r.FlagActive === '1' ? 'ACTIVE' : 'OFF'} /></td></tr>
                if (tab === 'brand') return <tr key={i}><td><code>{r.BrandCode}</code></td><td>{r.BrandName}</td><td><Badge text={r.FlagActive === '1' ? 'ACTIVE' : 'OFF'} /></td></tr>
                if (tab === 'dept') return <tr key={i}><td><code>{r.DepartmentCode}</code></td><td>{r.DepartmentName}</td><td><Badge text={r.FlagActive === '1' ? 'ACTIVE' : 'OFF'} /></td></tr>
                if (tab === 'country') return <tr key={i}><td><code>{r.CountryCode}</code></td><td>{r.CountryName}</td><td><Badge text={r.FlagActive === '1' ? 'ACTIVE' : 'OFF'} /></td></tr>
                if (tab === 'sysuser') return (
                  <tr key={i}><td><code>{r.UserCode}</code></td><td style={{ fontWeight: 600 }}>{r.UserName}</td><td className="muted">{r.EMail}</td><td>{r.FlagSysAdmin === '1' ? 'SysAdmin' : 'User'}</td><td><Badge text={r.FlagActive === '1' ? 'ACTIVE' : 'LOCKED'} /></td>
                    <td className="right nowrap">
                      <button type="button" className="btn xs" onClick={async () => { await mgPost('/SysUser/WA_Sys_User_Activate', { Sys_User: { UserCode: r.UserCode } }); loadTab('sysuser') }}>Kích hoạt</button>{' '}
                      <button type="button" className="btn xs danger" onClick={async () => { await mgPost('/SysUser/WA_Sys_User_Delete', { Sys_User: { UserCode: r.UserCode } }); loadTab('sysuser') }}>Khóa</button>
                    </td></tr>
                )
                if (tab === 'sysgroup') return <tr key={i}><td><code>{r.GroupCode}</code></td><td>{r.GroupName}</td><td><Badge text={r.FlagActive === '1' ? 'ACTIVE' : 'OFF'} /></td></tr>
                if (tab === 'sysmod') return <tr key={i}><td><code>{r.ModuleCode}</code></td><td>{r.ModuleName}</td><td>{r.SolutionCode}</td><td><Badge text={r.FlagActive === '1' ? 'ACTIVE' : 'OFF'} /></td></tr>
                return <tr key={i}><td><Badge text={r.kind} css="info" /></td><td><code>{r.code}</code></td><td>{r.name}</td><td><Badge text={r.active === '1' ? 'ACTIVE' : 'OFF'} /></td></tr>
              })}
              {slice.length === 0 && <tr><td colSpan={6} className="muted">Không có dữ liệu.</td></tr>}
            </tbody>
          </table>
        </div>
        <div style={{ padding: '0 14px 12px' }}><Pagination page={safePage} total={total} pageSize={pageSize} onPage={setPage} onPageSize={(sz) => { setPageSize(sz); setPage(1) }} /></div>
      </div>
    </>
  )
}

const HUB_CATALOG = [
  { group: 'Hạ tầng & Tiện ích', name: 'Common — Giờ hệ thống UTC', path: '/Common/WA_Common_GetDTime', body: '{}' },
  { group: 'Hạ tầng & Tiện ích', name: 'Seq — Sinh mã tự động', path: '/Seq/WA_Seq_Common_Get', body: '{"SequenceType":"TRANNO"}' },
  { group: 'Hạ tầng & Tiện ích', name: 'MasterServer — Danh sách OrgInNetwork', path: '/MasterServer/WA_MstSv_OrgInNetwork_GetByOrgIDSln', body: '{}' },
  { group: 'Hạ tầng & Tiện ích', name: 'Gateway Core — Danh sách người dùng Inos', path: '/api/v1/gateway/core/Inos_GetUser', body: '{"Email":"kien@vinacore.vn"}' },
  { group: 'Hạ tầng & Tiện ích', name: 'INOS — Thông báo hệ thống', path: '/INOS/GetNotifications', body: '{}' },
  { group: 'Hạ tầng & Tiện ích', name: 'Email — Gửi Batch Email', path: '/Email/WA_Email_BatchSendEmail_SaveAndSend', body: '{"Email_BatchSendEmail":{"Subject":"Test MiniGate","BodyText":"Hello"},"Lst_Email_BatchSendEmailTo":[{"EmailCode":"admin@vinacore.vn"}]}' },
  { group: 'Hóa đơn & T-VAN', name: 'Report — Dashboard Hóa đơn', path: '/Report/WA_Rpt_InvoiceForDashboard', body: '{}' },
  { group: 'Hóa đơn & T-VAN', name: 'ReportServer — Tra cứu NNT', path: '/ReportServer/WA_RptSv_Mst_NNT_Get', body: '{}' },
  { group: 'Hóa đơn & T-VAN', name: 'OS3A_TVAN — Hóa đơn truyền TCT', path: '/OS3A_TVAN_InvoiceInvoice/WA_OS3A_TVAN_InvoiceInvoice_Get', body: '{}' },
  { group: 'Hóa đơn & T-VAN', name: 'OSInvoiceTemp — Mẫu hóa đơn OS', path: '/OSInvoiceInvoiceTemp/WA_OS_Invoice_InvoiceTemp_Get', body: '{}' },
  { group: 'Hóa đơn & T-VAN', name: 'InvoiceCustomField — Trường động HĐ', path: '/InvoiceCustomField/WA_Invoice_CustomField_Get', body: '{}' },
  { group: 'Hóa đơn & T-VAN', name: 'Invoicelicense — Bản quyền HĐĐT', path: '/Invoicelicense/WA_Invoice_license_Get', body: '{}' },
  { group: 'Tài khoản & Đại lý', name: 'RptSvSysUser — User ReportServer', path: '/RptSvSysUser/WA_RptSv_Sys_User_Get', body: '{}' },
  { group: 'Tài khoản & Đại lý', name: 'RptSvCommission — Hoa hồng ĐL', path: '/RptSvInosLicOrderCommission/WA_RptSv_InosLicOrder_Commission_Get', body: '{}' },
  { group: 'Tài khoản & Đại lý', name: 'OSInos — Danh sách Tổ chức Inos', path: '/OSInos/WA_OS_Inos_Org_GetMyOrgList', body: '{}' },
  { group: 'Truy xuất & Tin nhắn', name: 'ElasticSearch — Tìm sự kiện ELTS', path: '/ElasticSearch/WA_ELTS_Event_Event_Search', body: '{}' },
  { group: 'Truy xuất & Tin nhắn', name: 'Msg — Tạo phiên Chat', path: '/Msg/Msg_CreateSession', body: '{"Title":"Phiên chat từ API Hub"}' },
  { group: 'Truy xuất & Tin nhắn', name: 'MGProductCenter — Tra cứu SP', path: '/MGProductCenter/Mst_Product_Get', body: '{}' }
]

export function ApiHubPage() {
  const [kw, setKw] = useState('')
  const [selected, setSelected] = useState(HUB_CATALOG[0])
  const [path, setPath] = useState(HUB_CATALOG[0].path)
  const [body, setBody] = useState(HUB_CATALOG[0].body)
  const [result, setResult] = useState(null)
  const [err, setErr] = useState('')
  const [busy, setBusy] = useState(false)

  const filtered = HUB_CATALOG.filter(x => !kw.trim() || `${x.group} ${x.name} ${x.path}`.toLowerCase().includes(kw.trim().toLowerCase()))

  useVinaPageExport({
    title: 'Danh mục Endpoint API Nghiệp vụ MiniGate',
    onExportExcel: () => exportCurrentTable('xlsx', 'Danh mục Endpoint API Nghiệp vụ', ['Nhóm', 'Tên Endpoint', 'Đường dẫn POST', 'Payload mẫu'], filtered.map(x => [x.group, x.name, x.path, x.body]), 'ApiHub'),
    onExportPdf: () => exportCurrentTable('pdf', 'DANH MỤC ENDPOINT API NGHIỆP VỤ', ['Nhóm', 'Tên Endpoint', 'Đường dẫn POST'], filtered.map(x => [x.group, x.name, x.path]))
  }, [filtered])

  const invoke = async (e) => {
    e?.preventDefault()
    setBusy(true); setErr('')
    try {
      const payload = body.trim() ? JSON.parse(body) : {}
      const data = await mgPost(path.trim(), payload)
      setResult(data)
    } catch (ex) { setErr(ex.message) } finally { setBusy(false) }
  }

  return (
    <>
      <h1>Trung tâm kết nối API nghiệp vụ</h1>
      <div className="grid" style={{ gridTemplateColumns: 'minmax(280px, 1fr) 1.5fr' }}>
        <div className="card">
          <Field label="Tìm endpoint / phân hệ" style={{ marginBottom: 10 }}>
            <input value={kw} onChange={e => setKw(e.target.value)} placeholder="Seq, OS3A, Report, Msg..." />
          </Field>
          <div style={{ maxHeight: 460, overflowY: 'auto' }}>
            {filtered.map((item, i) => (
              <div
                key={i}
                onClick={() => { setSelected(item); setPath(item.path); setBody(item.body); setResult(null); setErr('') }}
                style={{
                  padding: '9px 10px', borderRadius: 8, cursor: 'pointer', marginBottom: 4,
                  background: selected.path === item.path ? '#ecfdf5' : '#f8fafc',
                  border: selected.path === item.path ? '1px solid var(--brand)' : '1px solid var(--line)'
                }}
              >
                <div style={{ fontSize: 11, color: 'var(--muted)', fontWeight: 700 }}>{item.group}</div>
                <div style={{ fontWeight: 600 }}>{item.name}</div>
                <code>{item.path}</code>
              </div>
            ))}
          </div>
        </div>

        <div className="card">
          <h2>Thực thi API trực tiếp</h2>
          <form onSubmit={invoke}>
            <Field label="POST Endpoint Path" style={{ marginBottom: 10 }}>
              <input value={path} onChange={e => setPath(e.target.value)} />
            </Field>
            <Field label="JSON Payload" style={{ marginBottom: 12 }}>
              <textarea rows={5} value={body} onChange={e => setBody(e.target.value)} />
            </Field>
            <button type="submit" className="btn" disabled={busy}>{busy ? 'Đang gọi...' : `POST ${path}`}</button>
          </form>
          {err && <div style={{ marginTop: 12 }}><Flash msg={{ ok: false, text: err }} /></div>}
          {result !== null && (
            <div style={{ marginTop: 14 }}>
              <div className="muted" style={{ fontSize: 12, marginBottom: 6 }}>Phản hồi JSON từ server:</div>
              <pre className="json">{JSON.stringify(result, null, 2)}</pre>
            </div>
          )}
        </div>
      </div>
    </>
  )
}
