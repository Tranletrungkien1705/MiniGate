// The existing legacy stock handlers, not a new authorization or transaction contract.
const KINDS = {
  in: { name: 'phiếu nhập kho', endpoint: 'InventoryIn', header: 'InvF_InventoryIn', no: 'IF_InvInNo', status: 'IF_InvInStatus', actionKey: 'invInNo' },
  out: { name: 'phiếu xuất kho', endpoint: 'InventoryOut', header: 'InvF_InventoryOut', no: 'IF_InvOutNo', status: 'IF_InvOutStatus', actionKey: 'invOutNo' },
  audit: { name: 'phiếu kiểm kho', endpoint: 'InvAudit', header: 'InvF_InvAudit', no: 'IF_InvAudNo', status: 'IF_InvAuditStatus', actionKey: 'invAudNo' },
  move: { name: 'lệnh điều chuyển kho', endpoint: 'MoveOrd', header: 'InvF_MoveOrd', no: 'IF_MONo', status: 'IF_MOStatus', actionKey: 'iFMONo' },
}
const exactCode = v => typeof v === 'string' && v.length > 0 && v === v.trim() && !/[\u0000-\u001f\u007f]/.test(v)
const numeric = (v,min,strict=false) => (typeof v === 'number' || typeof v === 'string' && v.trim() !== '') && Number.isFinite(Number(v)) && (strict ? Number(v) > min : Number(v) >= min)
const require = (ok,msg) => { if (!ok) throw new Error(msg) }
const clone = v => JSON.parse(JSON.stringify(v))
export function makeLegacyStockSave(s) {
  const c=KINDS[s.kind]; require(!!c,'Loại phiếu không hợp lệ.')
  require(s.status==='PENDING' && (s.isNew || exactCode(s.no) && s.docNo===s.no),'Phiếu hoặc trạng thái chưa khớp.')
  require(s.invCode.trim(),'Cần chọn mã kho.')
  require(s.lines.length>0 && s.lines.every(l=>l.ProductCode.trim()),'Cần ít nhất 1 dòng hàng hóa có Mã SP hợp lệ.')
  // The old save replaces all lines and trace allocations; do not hide that loss.
  require(s.isNew || s.traceCount===0,'Phiếu có lô/serial/QR. Không gửi bản lưu thiếu phân bổ; dùng nghiệp vụ đầy đủ.')
  require(s.lines.every(l=>exactCode(l.UnitCode)),'Cần đơn vị tính hiện có cho từng dòng.')
  if(s.kind==='audit'){
    require(s.lines.every(l=>numeric(l.Qty,0)&&numeric(l.QtyActual,0)),'Kiểm kê cần số sổ và số thực tế hợp lệ, có thể bằng 0.')
  }else{
    require(s.lines.every(l=>numeric(l.Qty,0,true)),'Số lượng nhập/xuất/điều chuyển phải lớn hơn 0; không tự đổi thành 1.')
  }
  if(s.kind==='in'||s.kind==='out')require(s.lines.every(l=>numeric(l.Price,0))&&Number.isFinite(s.grandTotal),'Đơn giá không hợp lệ; không tự thay giá.')
  if(s.kind==='move')require(s.invCodeDest.trim()&&s.invCodeDest.trim()!==s.invCode.trim(),'Kho nhận phải khác kho xuất.')
  const n=s.docNo.trim()||undefined,w=s.invCode.trim(),r=s.remark.trim(),rows=s.lines
  const basic=l=>({ProductCode:l.ProductCode.trim(),UnitCode:l.UnitCode})
  let header,details
  if(s.kind==='in'){
    header={IF_InvInNo:n,InvCodeIn:w,InvInType:s.invType,CustomerCode:s.customerCode.trim(),Remark:r||'Phiếu nhập kho',IF_InvInStatus:s.status,TotalValIn:s.grandTotal,TotalValInAfterDesc:s.grandTotal}
    details=rows.map(l=>({InvCodeInActual:w,ProductCode:l.ProductCode.trim(),mp_ProductName:l.ProductName,UnitCode:l.UnitCode,Qty:Number(l.Qty),UPIn:Number(l.Price),ValIn:Number(l.Qty)*Number(l.Price),ValInAfterDesc:Number(l.Qty)*Number(l.Price)}))
  }else if(s.kind==='out'){
    header={IF_InvOutNo:n,InvCodeOut:w,InvOutType:s.invType,CustomerCode:s.customerCode.trim(),CustomerName:s.customerName.trim(),Remark:r||'Phiếu xuất kho',IF_InvOutStatus:s.status,TotalValOut:s.grandTotal,TotalValOutAfterDesc:s.grandTotal}
    details=rows.map(l=>({InvCodeOutActual:w,ProductCode:l.ProductCode.trim(),UnitCode:l.UnitCode,Qty:Number(l.Qty),UPOut:Number(l.Price),ValOut:Number(l.Qty)*Number(l.Price),ValOutAfterDesc:Number(l.Qty)*Number(l.Price)}))
  }else if(s.kind==='audit'){
    header={IF_InvAudNo:n,InvCodeAudit:w,Remark:r||'Phiếu kiểm kho'}
    details=rows.map(l=>({InvCodeActual:w,...basic(l),QtyInit:Number(l.Qty),QtyActual:Number(l.QtyActual)}))
  }else{
    header={IF_MONo:n,InvCodeOut:w,InvCodeIn:s.invCodeDest.trim(),Remark:r||'Lệnh điều chuyển kho'}
    details=rows.map(l=>({...basic(l),Qty:Number(l.Qty)}))
  }
  return {kind:s.kind,operation:'save',isNew:s.isNew,url:'/Inventory/WA_InvF_'+c.endpoint+'_Save',payload:clone({[c.header]:header,['Lst_'+c.header+'Dtl']:details}),expectedNo:n||'',expectedStatus:'PENDING',label:'Lưu '+c.name}
}
export function makeLegacyStockAction(s,url,payload,okText) {
  const c=KINDS[s.kind];require(!!c&&!s.isNew&&exactCode(s.no)&&s.docNo===s.no,'Phiếu chưa khớp.')
  const action=['Appr','Cancel','Finish'].find(a=>url==='/Inventory/WA_InvF_'+c.endpoint+'_'+a)
  require(!!action&&(s.status==='PENDING'?(action!=='Finish'||s.kind==='audit'):(s.kind==='audit'&&s.status==='FINISH'&&action!=='Finish')),'Trạng thái hoặc tác vụ không hợp lệ.')
  require(Object.keys(payload).length===1&&payload[c.actionKey]===s.no,'Mã phiếu không khớp thao tác.')
  return {kind:s.kind,operation:'action',isNew:false,url,payload:clone(payload),expectedNo:s.no,expectedStatus:{Appr:'APPROVE',Cancel:'CANCEL',Finish:'FINISH'}[action],label:{Appr:'Duyệt',Cancel:'Hủy',Finish:'Hoàn tất'}[action]+' '+c.name,okText}
}
export function legacyStockReceipt(intent,res) {
  const c=KINDS[intent.kind],list=c&&res?.['Lst_'+c.header]
  const row=Array.isArray(list)&&list.length===1?list[0]:null
  const no=row?.[c?.no]
  require(exactCode(no)&&no.toLowerCase()!=='new'&&(!intent.expectedNo||intent.expectedNo===no)&&row[c.status]===intent.expectedStatus,'Chưa xác nhận được mã phiếu/trạng thái từ phản hồi.')
  return no
}
export function legacyStockIntentOwner(intent,route,snapshot) {return !!intent&&intent.route===route&&intent.snapshot===snapshot}
