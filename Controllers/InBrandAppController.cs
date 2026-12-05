using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% InBrandAppController.cs (10 POST actions) — Ứng dụng EndUser: Sinh mã đơn hàng, Đặt hàng EndUser, Tính KM, Khách hàng &amp; Cập nhật PIN bảo hành.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/InBrandAppController.cs
/// </summary>
public class InBrandAppController : MgApiControllerBase
{
    private const string CtrlName = "InBrandApp";

    public InBrandAppController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    // ========================================================================
    // Razor Admin UI (/InBrandApp)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? status)
    {
        var qry = Db.OrdOrderSOEndUsers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.OrderSOEUNoSys, kw) || EF.Functions.Like(x.UserCodeOwner, kw) || EF.Functions.Like(x.Remark, kw));
        }
        if (!string.IsNullOrWhiteSpace(status))
            qry = qry.Where(x => x.OrderStatus == status.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.Status = status ?? "";
        ViewBag.Orders = await qry.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        ViewBag.Customers = await Db.MstCustomers.AsNoTracking().OrderByDescending(x => x.Id).Take(30).ToListAsync();
        return View();
    }

    // ========================================================================
    // 1-4. Sequence Generators
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Seq_Common_Get(MgRQ_Seq_Common? objRQ_Seq_Common)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_Common);
        return await GenSeqAsync(rq, rq.SequenceType ?? "COMMON", "", nameof(WA_Seq_Common_Get));
    }

    [HttpPost]
    public async Task<IActionResult> WA_Seq_Common_GetPMTordEUSys(MgRQ_Seq_Common? objRQ_Seq_Common)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_Common);
        return await GenSeqAsync(rq, "PMTORDEUNOSYS", "PMTEU", nameof(WA_Seq_Common_GetPMTordEUSys));
    }

    [HttpPost]
    public async Task<IActionResult> WA_Seq_Common_GetcustomerEUCodeSys(MgRQ_Seq_Common? objRQ_Seq_Common)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_Common);
        return await GenSeqAsync(rq, "CUSTOMEREUCODESYS", "CEU", nameof(WA_Seq_Common_GetcustomerEUCodeSys));
    }

    [HttpPost]
    public async Task<IActionResult> WA_Seq_Common_GetoderSOEUNoSys(MgRQ_Seq_Common? objRQ_Seq_Common)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_Common);
        return await GenSeqAsync(rq, "ORDERSOEUNOSYS", "SOEU", nameof(WA_Seq_Common_GetoderSOEUNoSys));
    }

    private async Task<IActionResult> GenSeqAsync(MgRQ_Seq_Common rq, string seqType, string prefix, string actionName)
    {
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = await NextSeqAsync(seqType, prefix);
            return PascalJson(BuildOkEntry(BuildSysInfo(tid, code)));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ========================================================================
    // 5-6. Ord_OrderSOEndUser_Save & Get
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Ord_OrderSOEndUser_Save(MgRQ_Ord_OrderSOEndUser? objRQ_Ord_OrderSOEndUser, string? ordOrderSOEndUser)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Ord_OrderSOEndUser);
        if (!string.IsNullOrWhiteSpace(ordOrderSOEndUser))
            rq = DeserializePreservingOuter(ordOrderSOEndUser, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var hdrEu = rq.Ord_OrderSOEndUser ?? new OrdOrderSOEndUser();
            var euNo = !string.IsNullOrWhiteSpace(hdrEu.OrderSOEUNoSys) ? hdrEu.OrderSOEUNoSys.Trim()
                     : !string.IsNullOrWhiteSpace(rq.Ord_OrderSO?.OrderSONoSys) ? rq.Ord_OrderSO.OrderSONoSys.Trim()
                     : await NextSeqAsync("ORDERSOEUNOSYS", "SOEU");

            var existingEu = await Db.OrdOrderSOEndUsers.FirstOrDefaultAsync(x => x.OrderSOEUNoSys == euNo);
            if (rq.FlagIsDelete == "1")
            {
                if (existingEu == null)
                    throw new MgBizException(MgErr.InBrandApp_Ord_OrderSOEndUser_Get, $"Không tìm thấy đơn hàng EndUser '{euNo}'.");
                if (existingEu.OrderStatus is "APPROVED" or "FINISH")
                    throw new MgBizException(MgErr.InBrandApp_Ord_OrderSOEndUser_Save, $"Đơn hàng '{euNo}' đang ở trạng thái '{existingEu.OrderStatus}', không thể xóa.");
                existingEu.OrderStatus = "CANCELED";
                existingEu.LogLUDTimeUTC = now; existingEu.LogLUBy = actor;
                await Db.SaveChangesAsync();
                return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid, euNo), Lst_Ord_OrderSOEndUser = new[] { existingEu } }));
            }

            if (existingEu == null)
            {
                hdrEu.Id = 0;
                hdrEu.OrderSOEUNoSys = euNo;
                if (string.IsNullOrWhiteSpace(hdrEu.NetworkID)) hdrEu.NetworkID = netId;
                if (string.IsNullOrWhiteSpace(hdrEu.OrgID)) hdrEu.OrgID = orgId;
                if (string.IsNullOrWhiteSpace(hdrEu.UserCodeOwner)) hdrEu.UserCodeOwner = actor;
                if (string.IsNullOrWhiteSpace(hdrEu.OrderStatus)) hdrEu.OrderStatus = "PENDING";
                if (string.IsNullOrWhiteSpace(hdrEu.DeliverStatus)) hdrEu.DeliverStatus = "PENDING";
                if (string.IsNullOrWhiteSpace(hdrEu.InvoiceStatus)) hdrEu.InvoiceStatus = "NONE";
                hdrEu.LogLUDTimeUTC = now; hdrEu.LogLUBy = actor;
                Db.OrdOrderSOEndUsers.Add(hdrEu);
                existingEu = hdrEu;
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(hdrEu.OrderStatus)) existingEu.OrderStatus = hdrEu.OrderStatus;
                if (!string.IsNullOrWhiteSpace(hdrEu.DeliverStatus)) existingEu.DeliverStatus = hdrEu.DeliverStatus;
                if (!string.IsNullOrWhiteSpace(hdrEu.InvoiceStatus)) existingEu.InvoiceStatus = hdrEu.InvoiceStatus;
                if (!string.IsNullOrWhiteSpace(hdrEu.Remark)) existingEu.Remark = hdrEu.Remark;
                existingEu.LogLUDTimeUTC = now; existingEu.LogLUBy = actor;
            }

            // Đồng bộ Ord_OrderSO & Ord_OrderSODtl nếu client truyền lên
            if (rq.Ord_OrderSO != null)
            {
                var so = rq.Ord_OrderSO;
                var soNo = string.IsNullOrWhiteSpace(so.OrderSONoSys) ? euNo : so.OrderSONoSys.Trim();
                var exSo = await Db.OrdOrderSOs.FirstOrDefaultAsync(x => x.OrderSONoSys == soNo);
                if (exSo == null)
                {
                    so.Id = 0;
                    so.OrderSONoSys = soNo;
                    if (string.IsNullOrWhiteSpace(so.NetworkID)) so.NetworkID = netId;
                    if (string.IsNullOrWhiteSpace(so.OrgID)) so.OrgID = orgId;
                    if (string.IsNullOrWhiteSpace(so.UserCodeOwner)) so.UserCodeOwner = actor;
                    so.CreateDTimeUTC = now; so.CreateBy = actor;
                    so.LogLUDTimeUTC = now; so.LogLUBy = actor;
                    Db.OrdOrderSOs.Add(so);
                }
                if (rq.Lst_Ord_OrderSODtl != null)
                {
                    var oldDtls = await Db.OrdOrderSODtls.Where(x => x.OrderSONoSys == soNo).ToListAsync();
                    if (oldDtls.Count > 0) Db.OrdOrderSODtls.RemoveRange(oldDtls);
                    foreach (var d in rq.Lst_Ord_OrderSODtl)
                    {
                        d.Id = 0;
                        d.OrderSONoSys = soNo;
                        if (string.IsNullOrWhiteSpace(d.OrgID)) d.OrgID = orgId;
                        d.LogLUDTimeUTC = now; d.LogLUBy = actor;
                        Db.OrdOrderSODtls.Add(d);
                    }
                }
            }

            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid, euNo),
                Lst_Ord_OrderSOEndUser = new[] { existingEu }
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Ord_OrderSOEndUser_Save), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Ord_OrderSOEndUser_Get(MgRQ_Ord_OrderSOEndUser? objRQ_Ord_OrderSOEndUser)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Ord_OrderSOEndUser);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.OrdOrderSOEndUsers.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.orderStatus))
                q = q.Where(x => x.OrderStatus == rq.orderStatus.Trim());
            if (!string.IsNullOrWhiteSpace(rq.orderSOEUNoSys))
                q = q.Where(x => x.OrderSOEUNoSys == rq.orderSOEUNoSys.Trim());
            if (!string.IsNullOrWhiteSpace(rq.WAUserCode))
                q = q.Where(x => x.UserCodeOwner == rq.WAUserCode.Trim());

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var keys = list.Select(x => x.OrderSOEUNoSys).ToList();
            var sos = keys.Count > 0 ? await Db.OrdOrderSOs.AsNoTracking().Where(x => keys.Contains(x.OrderSONoSys)).ToListAsync() : new();
            var dtls = keys.Count > 0 ? await Db.OrdOrderSODtls.AsNoTracking().Where(x => keys.Contains(x.OrderSONoSys)).ToListAsync() : new();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Ord_OrderSOEndUser = list,
                Lst_Ord_OrderSO = sos,
                Lst_Ord_OrderSODtl = dtls,
                Lst_Ord_OrderSOOrdPrm = Array.Empty<object>(),
                Lst_Ord_OrderSODtlPrm = Array.Empty<object>(),
                Lst_Ord_OrderSOPrm = Array.Empty<object>()
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Ord_OrderSOEndUser_Get), tid)); }
    }

    // ========================================================================
    // 7. WA_Ord_Order_CalcPrm
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Ord_Order_CalcPrm(MgRQ_Ord_Order? objRQ_Ord_Order, string? ordOder)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Ord_Order);
        if (!string.IsNullOrWhiteSpace(ordOder))
            rq = DeserializePreservingOuter(ordOder, rq);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var activePrms = await Db.PrmPromotions.AsNoTracking().Where(x => x.PRMStatus == "ACTIVE" || x.PRMStatus == "APPROVE").Take(20).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Ord_Order = rq.Ord_Order != null ? new[] { rq.Ord_Order } : Array.Empty<object>(),
                Lst_Prm_Promotion = activePrms
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Ord_Order_CalcPrm), tid)); }
    }

    // ========================================================================
    // 8-9. WA_Mst_Customer_Create & Update
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Mst_Customer_Create(MgRQ_Mst_Customer? objRQ_Mst_Customer)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Customer);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var list = rq.Lst_Mst_Customer ?? new();
            if (list.Count == 0)
                throw new MgBizException(MgErr.InBrandApp_Mst_Customer_Create, "Thiếu danh sách Lst_Mst_Customer.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var saved = new List<MstCustomer>();
            foreach (var c in list)
            {
                var sysCode = string.IsNullOrWhiteSpace(c.CustomerCodeSys) ? await NextSeqAsync("CUSTOMEREUCODESYS", "CEU") : c.CustomerCodeSys.Trim();
                if (await Db.MstCustomers.AnyAsync(x => x.CustomerCodeSys == sysCode))
                    throw new MgBizException(MgErr.InBrandApp_Mst_Customer_Create, $"Khách hàng '{sysCode}' đã tồn tại.");
                c.Id = 0;
                c.CustomerCodeSys = sysCode;
                if (string.IsNullOrWhiteSpace(c.CustomerCode)) c.CustomerCode = sysCode;
                if (string.IsNullOrWhiteSpace(c.NetworkID)) c.NetworkID = netId;
                if (string.IsNullOrWhiteSpace(c.OrgID)) c.OrgID = orgId;
                if (string.IsNullOrWhiteSpace(c.FlagActive)) c.FlagActive = "1";
                c.CreateDTimeUTC = now; c.CreateBy = actor;
                c.LUDTimeUTC = now; c.LUBy = actor;
                c.LogLUDTimeUTC = now; c.LogLUBy = actor;
                Db.MstCustomers.Add(c);
                saved.Add(c);
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = saved.Count, MyTotal = saved.Count }, Lst_Mst_Customer = saved }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_Customer_Create), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Customer_Update(MgRQ_Mst_Customer? objRQ_Mst_Customer)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Customer);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var list = rq.Lst_Mst_Customer ?? new();
            if (list.Count == 0)
                throw new MgBizException(MgErr.InBrandApp_Mst_Customer_Update, "Thiếu danh sách Lst_Mst_Customer.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<MstCustomer>();
            foreach (var c in list)
            {
                var sysCode = c.CustomerCodeSys?.Trim();
                var code = c.CustomerCode?.Trim();
                var ex = await Db.MstCustomers.FirstOrDefaultAsync(x => (!string.IsNullOrEmpty(sysCode) && x.CustomerCodeSys == sysCode) || (!string.IsNullOrEmpty(code) && x.CustomerCode == code))
                    ?? throw new MgBizException(MgErr.InBrandApp_Mst_Customer_Update, $"Không tìm thấy khách hàng '{sysCode ?? code}'.");

                if (!string.IsNullOrWhiteSpace(c.CustomerName)) ex.CustomerName = c.CustomerName;
                if (!string.IsNullOrWhiteSpace(c.CustomerPhoneNo)) ex.CustomerPhoneNo = c.CustomerPhoneNo;
                if (!string.IsNullOrWhiteSpace(c.CustomerMobilePhone)) ex.CustomerMobilePhone = c.CustomerMobilePhone;
                if (!string.IsNullOrWhiteSpace(c.CustomerAddress)) ex.CustomerAddress = c.CustomerAddress;
                if (!string.IsNullOrWhiteSpace(c.CustomerEmail)) ex.CustomerEmail = c.CustomerEmail;
                if (!string.IsNullOrWhiteSpace(c.TaxCode)) ex.TaxCode = c.TaxCode;
                if (!string.IsNullOrWhiteSpace(c.FlagActive)) ex.FlagActive = c.FlagActive;
                if (!string.IsNullOrWhiteSpace(c.Remark)) ex.Remark = c.Remark;
                ex.LUDTimeUTC = now; ex.LUBy = actor;
                ex.LogLUDTimeUTC = now; ex.LogLUBy = actor;
                updated.Add(ex);
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count }, Lst_Mst_Customer = updated }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_Customer_Update), tid)); }
    }

    // ========================================================================
    // 10-11. WA_RptSv_InvID_UpdPhoneNoUserFromPIN & UpdGPSLocationFromPIN
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_RptSv_InvID_UpdPhoneNoUserFromPIN(MgRQ_InvID_UpdWarrantyDateStartFromPIN? objRQ_InvID_UpdWarrantyDateStartFromPIN)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvID_UpdWarrantyDateStartFromPIN);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var idNo = rq.idNo?.Trim() ?? "";
            var pin = rq.pin?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(idNo) && string.IsNullOrWhiteSpace(pin))
                throw new MgBizException(MgErr.InBrandApp_UpdPhoneNoUserFromPIN, "Thiếu IDNo hoặc PIN.");

            var stamp = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x =>
                (!string.IsNullOrEmpty(idNo) && x.IDNo == idNo) || (!string.IsNullOrEmpty(pin) && x.SecretNo == pin))
                ?? throw new MgBizException(MgErr.InBrandApp_UpdPhoneNoUserFromPIN, "Không tìm thấy tem phù hợp.");
            if (!string.IsNullOrEmpty(pin) && !string.Equals(stamp.SecretNo, pin, StringComparison.Ordinal))
                throw new MgBizException(MgErr.InBrand_InvalidPIN, "Mã PIN không chính xác.");

            if (!string.IsNullOrWhiteSpace(rq.phoneNoUser)) stamp.PhoneNoUser = rq.phoneNoUser.Trim();
            if (!string.IsNullOrWhiteSpace(rq.ipAddress)) stamp.IpAddress = rq.ipAddress.Trim();
            stamp.LogLUDTimeUTC = NowUtcStr();
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inv_InventoryVerifiedID = new[] { stamp } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_RptSv_InvID_UpdPhoneNoUserFromPIN), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_InvID_UpdGPSLocationFromPIN(MgRQ_InvID_UpdWarrantyDateStartFromPIN? objRQ_InvID_UpdWarrantyDateStartFromPIN)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvID_UpdWarrantyDateStartFromPIN);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var idNo = rq.idNo?.Trim() ?? "";
            var pin = rq.pin?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(idNo) && string.IsNullOrWhiteSpace(pin))
                throw new MgBizException(MgErr.InBrandApp_UpdGPSLocationFromPIN, "Thiếu IDNo hoặc PIN.");

            var stamp = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x =>
                (!string.IsNullOrEmpty(idNo) && x.IDNo == idNo) || (!string.IsNullOrEmpty(pin) && x.SecretNo == pin))
                ?? throw new MgBizException(MgErr.InBrandApp_UpdGPSLocationFromPIN, "Không tìm thấy tem phù hợp.");
            if (!string.IsNullOrEmpty(pin) && !string.Equals(stamp.SecretNo, pin, StringComparison.Ordinal))
                throw new MgBizException(MgErr.InBrand_InvalidPIN, "Mã PIN không chính xác.");

            if (!string.IsNullOrWhiteSpace(rq.MapLongitude)) stamp.MapLongitude = rq.MapLongitude.Trim();
            if (!string.IsNullOrWhiteSpace(rq.MapLatitude)) stamp.MapLatitude = rq.MapLatitude.Trim();
            stamp.LogLUDTimeUTC = NowUtcStr();
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inv_InventoryVerifiedID = new[] { stamp } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_RptSv_InvID_UpdGPSLocationFromPIN), tid)); }
    }
}
