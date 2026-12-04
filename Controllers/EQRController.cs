using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 EQRController.cs — 47 action POST lõi (Đợt sinh tem, EQR nhập/xuất, Box/Block DVP, Phiên SX, Lệnh xuất FrmOut, Hóa đơn/NNT, Tem hỏng, Tồn kho).
/// Nguồn canonical: D:\idocNet\2019.9.MobileGate\Dev\V10\idN.MobileGate.Biz.Web\Controllers\EQRController.cs (23.428 dòng).
/// </summary>
public class EQRController(AppDbContext db, IConfiguration cfg) : MgApiControllerBase(db, cfg)
{
    private const string CtrlName = "EQRController";

    // ─── Trang quản trị / tra cứu trực quan Razor View (/EQR) ───
    [HttpGet]
    public async Task<IActionResult> Index(string? genTimesNo, string? productCode, string? status, string? fromDate, string? toDate, string? blockNo, string? fOutStatus)
    {
        var qGen = Db.InvGenTimesList.AsQueryable();
        if (!string.IsNullOrWhiteSpace(genTimesNo)) qGen = qGen.Where(x => EF.Functions.Like(x.GenTimesNo, $"%{genTimesNo.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(productCode)) qGen = qGen.Where(x => x.ProductCode == productCode.Trim());
        if (!string.IsNullOrWhiteSpace(status)) qGen = qGen.Where(x => x.Status == status.Trim());
        if (!string.IsNullOrWhiteSpace(fromDate)) qGen = qGen.Where(x => string.Compare(x.CreateDTimeUTC, fromDate.Trim()) >= 0);
        if (!string.IsNullOrWhiteSpace(toDate)) qGen = qGen.Where(x => string.Compare(x.CreateDTimeUTC, toDate.Trim() + " 23:59:59") <= 0);

        var qStamps = Db.InvInventoryVerifiedIDs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(productCode)) qStamps = qStamps.Where(x => x.ProductCode == productCode.Trim());
        if (!string.IsNullOrWhiteSpace(status)) qStamps = qStamps.Where(x => x.Status == status.Trim());

        var qSameBlocks = Db.DvpPackBlockSamePrds.AsQueryable();
        if (!string.IsNullOrWhiteSpace(blockNo)) qSameBlocks = qSameBlocks.Where(x => EF.Functions.Like(x.BlockNo, $"%{blockNo.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(productCode)) qSameBlocks = qSameBlocks.Where(x => x.ProductCode == productCode.Trim());

        var qFrmOuts = Db.InvFFrmOuts.AsQueryable();
        if (!string.IsNullOrWhiteSpace(fOutStatus)) qFrmOuts = qFrmOuts.Where(x => x.FOutStatus == fOutStatus.Trim());

        ViewBag.GenTimesNo = genTimesNo ?? "";
        ViewBag.ProductCode = productCode ?? "";
        ViewBag.Status = status ?? "";
        ViewBag.FromDate = fromDate ?? "";
        ViewBag.ToDate = toDate ?? "";
        ViewBag.BlockNo = blockNo ?? "";
        ViewBag.FOutStatus = fOutStatus ?? "";

        ViewBag.GenTimes = await qGen.OrderByDescending(x => x.Id).Take(30).ToListAsync();
        ViewBag.Stamps = await qStamps.OrderByDescending(x => x.Id).Take(40).ToListAsync();
        ViewBag.SameBlocks = await qSameBlocks.OrderByDescending(x => x.Id).Take(30).ToListAsync();
        ViewBag.MixBlocks = await Db.DvpPackBlockMixPrds.OrderByDescending(x => x.Id).Take(20).ToListAsync();
        ViewBag.Sessions = await Db.InvFProductionSessions.OrderByDescending(x => x.Id).Take(20).ToListAsync();
        ViewBag.FrmOuts = await qFrmOuts.OrderByDescending(x => x.Id).Take(30).ToListAsync();
        ViewBag.Invoices = await Db.InvoiceInvoices.OrderByDescending(x => x.Id).Take(20).ToListAsync();
        ViewBag.NNTs = await Db.MstNNTs.OrderByDescending(x => x.Id).Take(20).ToListAsync();
        ViewBag.BrokenStamps = await Db.InvFBrokenStamps.OrderByDescending(x => x.Id).Take(20).ToListAsync();
        ViewBag.Products = await Db.MstProducts.OrderBy(x => x.ProductCode).ToListAsync();
        return View();
    }

    // ========================================================================
    // 1. WA_Inv_GenTimes_Get (EQRController.cs:34)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Inv_GenTimes_Get(MgRQ_Inv_GenTimes? objRQ_Inv_GenTimes)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_GenTimes);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvGenTimesList.AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.genTimesNo)) q = q.Where(x => x.GenTimesNo == rq.genTimesNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productCode)) q = q.Where(x => x.ProductCode == rq.productCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.qrType)) q = q.Where(x => x.QRType == rq.qrType.Trim());
            if (!string.IsNullOrWhiteSpace(rq.status)) q = q.Where(x => x.Status == rq.status.Trim());
            if (!string.IsNullOrWhiteSpace(rq.fromDate)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.fromDate.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.toDate)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.toDate.Trim() + " 23:59:59") <= 0);
            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inv_GenTimes = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_GenTimes_Get), tid)); }
    }

    // ========================================================================
    // 2. WA_Inv_InventoryVerifiedID_AddMulti_ForGenInvFIn (EQRController.cs:173)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Inv_InventoryVerifiedID_AddMulti_ForGenInvFIn(MgRQ_Inv_InventoryVerifiedID? objRQ_Inv_InventoryVerifiedID)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InventoryVerifiedID);
        var raw = rq.lst_InventoryVerifiedID ?? rq.strLstInvInventoryVerifiedID;
        if (rq.Lst_Inv_InventoryVerifiedID == null && !string.IsNullOrWhiteSpace(raw))
            rq.Lst_Inv_InventoryVerifiedID = TryDeserialize<List<InvInventoryVerifiedID>>(raw);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = rq.Lst_Inv_InventoryVerifiedID;
            if (items == null || items.Count == 0)
                throw new MgBizException(MgErr.InvID_AddMultiFailed, "Danh sách mã EQR cần thêm trống.");

            if (!string.IsNullOrWhiteSpace(rq.GenTimesNo))
            {
                var gtNo = rq.GenTimesNo.Trim();
                if (!await Db.InvGenTimesList.AnyAsync(x => x.GenTimesNo == gtNo))
                    throw new MgBizException(MgErr.GenTimes_NotFound, $"Không tìm thấy đợt sinh tem '{gtNo}'.", ("GenTimesNo", gtNo));
            }

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var saved = new List<InvInventoryVerifiedID>();

            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.IDNo))
                    throw new MgBizException(MgErr.InvID_AddMultiFailed, "Thiếu mã tem IDNo.");
                var idNo = item.IDNo.Trim();
                var existing = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == idNo);
                if (existing != null)
                {
                    if (!string.IsNullOrWhiteSpace(item.InvCode)) existing.InvCode = item.InvCode;
                    if (!string.IsNullOrWhiteSpace(item.ProductCode)) existing.ProductCode = item.ProductCode;
                    if (!string.IsNullOrWhiteSpace(item.GenTimesNo)) existing.GenTimesNo = item.GenTimesNo;
                    if (!string.IsNullOrWhiteSpace(item.SecretNo)) existing.SecretNo = item.SecretNo;
                    if (!string.IsNullOrWhiteSpace(item.BoxNo)) existing.BoxNo = item.BoxNo;
                    if (!string.IsNullOrWhiteSpace(item.PalletNo)) existing.PalletNo = item.PalletNo;
                    existing.FlagUI = "1"; existing.Status = "IN"; existing.InvInDTime = now; existing.InvBy = actor;
                    existing.LUDTimeUTC = now; existing.LUBy = actor; existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
                    saved.Add(existing);
                }
                else
                {
                    item.Id = 0; item.IDNo = idNo;
                    item.NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? netId : item.NetworkID;
                    item.OrgID = string.IsNullOrWhiteSpace(item.OrgID) ? orgId : item.OrgID;
                    if (string.IsNullOrWhiteSpace(item.GenTimesNo) && !string.IsNullOrWhiteSpace(rq.GenTimesNo))
                        item.GenTimesNo = rq.GenTimesNo.Trim();
                    item.FlagUI = "1"; item.FlagSales = "0"; item.FlagNG = "0"; item.Status = "IN";
                    item.FlagBox = string.IsNullOrWhiteSpace(item.BoxNo) ? "0" : "1";
                    item.FlagCan = string.IsNullOrWhiteSpace(item.CanNo) ? "0" : "1";
                    item.InvInDTime = now; item.InvBy = actor;
                    item.CreateDTimeUTC = now; item.CreateBy = actor; item.LogLUDTimeUTC = now; item.LogLUBy = actor;
                    Db.InvInventoryVerifiedIDs.Add(item);
                    saved.Add(item);
                }
            }

            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), DTimeSys = now, Lst_Inv_InventoryVerifiedID = saved }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InventoryVerifiedID_AddMulti_ForGenInvFIn), tid)); }
    }

    // ========================================================================
    // 3 & 4. WA_Inv_InventoryVerifiedID_UpdCanFromBox (306) / UpdBox (441)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Inv_InventoryVerifiedID_UpdCanFromBox(MgRQ_Inv_InventoryVerifiedID? objRQ_Inv_InventoryVerifiedID)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InventoryVerifiedID);
        var raw = rq.lst_InventoryVerifiedID ?? rq.strLstInvInventoryVerifiedID;
        if (rq.Lst_Inv_InventoryVerifiedID == null && !string.IsNullOrWhiteSpace(raw))
            rq.Lst_Inv_InventoryVerifiedID = TryDeserialize<List<InvInventoryVerifiedID>>(raw);

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = rq.Lst_Inv_InventoryVerifiedID ?? new();
            if (items.Count == 0 && !string.IsNullOrWhiteSpace(rq.BoxNo))
                items.Add(new InvInventoryVerifiedID { BoxNo = rq.BoxNo, CanNo = rq.CanNo ?? "" });
            if (items.Count == 0)
                throw new MgBizException(MgErr.InvID_ListEmpty, "Danh sách cập nhật lon/thùng trống.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<InvInventoryVerifiedID>();
            foreach (var it in items)
            {
                if (string.IsNullOrWhiteSpace(it.BoxNo)) continue;
                var boxNo = it.BoxNo.Trim();
                var stamps = await Db.InvInventoryVerifiedIDs.Where(x => x.BoxNo == boxNo).ToListAsync();
                if (stamps.Count == 0)
                    throw new MgBizException(MgErr.Box_NotFound, $"Không tìm thấy thùng '{boxNo}'.", ("BoxNo", boxNo));
                if (stamps.Any(s => s.FlagSales == "1"))
                    throw new MgBizException(MgErr.InBrand_AlreadySoldOrOut, $"Thùng '{boxNo}' đã xuất kho, không thể cập nhật.");

                foreach (var s in stamps)
                {
                    if (!string.IsNullOrEmpty(it.CanNo))
                    {
                        s.CanNo = it.CanNo;
                        s.FlagCan = "1";
                        s.MapCanDTimeUTC = now;
                        s.MapCanBy = actor;
                    }
                    s.LUDTimeUTC = now; s.LUBy = actor; s.LogLUDTimeUTC = now; s.LogLUBy = actor;
                    updated.Add(s);
                }
            }
            if (updated.Count == 0)
                throw new MgBizException(MgErr.Box_NotFound, "Không tìm thấy tem nào thuộc BoxNo yêu cầu.");

            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), DTimeSys = now, Lst_Inv_InventoryVerifiedID = updated }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InventoryVerifiedID_UpdCanFromBox), tid)); }
    }

    private sealed class MgRQ_UpdBox : MgWARQBase
    {
        public string? lst_InventoryVerifiedID { get; set; }
        public string? strLstInvInventoryVerifiedID { get; set; }
        public List<MgUpdBoxItem>? Lst_Inv_InventoryVerifiedID { get; set; }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InventoryVerifiedID_UpdBox(List<MgUpdBoxItem>? Lst_Inv_InventoryVerifiedID, string? strLstInvInventoryVerifiedID, string? WAUserCode, string? GwUserCode = null, string? GwPassword = null)
    {
        var body = await ReadRequestOrBoundAsync<MgRQ_UpdBox>(null);
        var items = (Lst_Inv_InventoryVerifiedID is { Count: > 0 } ? Lst_Inv_InventoryVerifiedID : null)
            ?? body.Lst_Inv_InventoryVerifiedID;
        var rawStr = strLstInvInventoryVerifiedID ?? body.lst_InventoryVerifiedID ?? body.strLstInvInventoryVerifiedID;
        if ((items == null || items.Count == 0) && !string.IsNullOrWhiteSpace(rawStr))
            items = TryDeserialize<List<MgUpdBoxItem>>(rawStr);
        WAUserCode ??= body.WAUserCode;

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(GwUserCode ?? body.GwUserCode, GwPassword ?? body.GwPassword);
            if (items == null || items.Count == 0)
                throw new MgBizException(MgErr.InvID_ListEmpty, "Danh sách EQR cập nhật thùng rỗng.");

            var actor = string.IsNullOrWhiteSpace(WAUserCode) ? user : WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<InvInventoryVerifiedID>();
            foreach (var it in items)
            {
                if (string.IsNullOrWhiteSpace(it.IDNo)) continue;
                var s = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == it.IDNo.Trim())
                    ?? throw new MgBizException(MgErr.InvID_NotFound, $"Không tìm thấy tem '{it.IDNo}'.");
                if (it.BoxNo != null) { s.BoxNo = it.BoxNo; s.FlagBox = string.IsNullOrWhiteSpace(it.BoxNo) ? "0" : "1"; }
                if (it.PalletNo != null) s.PalletNo = it.PalletNo;
                s.MapBoxDTimeUTC = now; s.MapBoxBy = actor; s.LogLUDTimeUTC = now; s.LogLUBy = actor;
                updated.Add(s);
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), DTimeSys = now, Lst_Inv_InventoryVerifiedID = updated }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InventoryVerifiedID_UpdBox), tid)); }
    }

    // ========================================================================
    // 5, 6, 7, 8. Product / VerifiedID Get & Search / Customer
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Mst_Product_Get(MgRQ_Mst_Product? objRQ_Mst_Product)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Product);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstProducts.Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.productCode)) q = q.Where(x => x.ProductCode == rq.productCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productGrpCode)) q = q.Where(x => x.ProductGrpCode == rq.productGrpCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productKeyword))
            {
                var kw = $"%{rq.productKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.ProductCode, kw) || EF.Functions.Like(x.ProductName, kw) || EF.Functions.Like(x.ProductCodeUser, kw));
            }
            var list = await q.OrderBy(x => x.ProductCode).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_Product = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_Product_Get), tid)); }
    }

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Inv_InventoryVerifiedID_Get(MgRQ_Inv_InventoryVerifiedID? objRQ_Inv_InventoryVerifiedID)
        => QueryVerifiedIDsAsync(objRQ_Inv_InventoryVerifiedID, nameof(WA_RptSv_Inv_InventoryVerifiedID_Get), requireAuth: true);

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Rpt_Inv_InventoryVerifiedIDForSearch(MgRQ_Inv_InventoryVerifiedID? objRQ_Rpt_Inv_InventoryVerifiedIDForSearch)
        => QueryVerifiedIDsAsync(objRQ_Rpt_Inv_InventoryVerifiedIDForSearch, nameof(WA_RptSv_Rpt_Inv_InventoryVerifiedIDForSearch), requireAuth: false);

    private async Task<IActionResult> QueryVerifiedIDsAsync(MgRQ_Inv_InventoryVerifiedID? bound, string actionName, bool requireAuth)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        if (requireAuth)
        {
            var (ok, _) = await CheckAuthorizeAsync(token, orgId);
            if (!ok) return AuthorizeFailedJson();
        }

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvInventoryVerifiedIDs.AsQueryable();
            var mix = (rq.ObjectQRMix ?? rq.ObjectMixCode ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(mix))
                q = q.Where(x => x.IDNo == mix || x.BoxNo == mix || x.CanNo == mix || x.StampCode == mix || x.PalletNo == mix);
            if (!string.IsNullOrWhiteSpace(rq.IDNo)) q = q.Where(x => x.IDNo == rq.IDNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.BoxNo)) q = q.Where(x => x.BoxNo == rq.BoxNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.CanNo)) q = q.Where(x => x.CanNo == rq.CanNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.PalletNo)) q = q.Where(x => x.PalletNo == rq.PalletNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.GenTimesNo)) q = q.Where(x => x.GenTimesNo == rq.GenTimesNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.ProductCode)) q = q.Where(x => x.ProductCode == rq.ProductCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.InvCode)) q = q.Where(x => x.InvCode == rq.InvCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.CustomerCode)) q = q.Where(x => x.CustomerCode == rq.CustomerCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.Status)) q = q.Where(x => x.Status == rq.Status.Trim());
            if (!string.IsNullOrWhiteSpace(rq.FromDate)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.FromDate.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.ToDate)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.ToDate.Trim() + " 23:59:59") <= 0);
            if (!string.IsNullOrWhiteSpace(rq.Keyword))
            {
                var kw = $"%{rq.Keyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.IDNo, kw) || EF.Functions.Like(x.BoxNo, kw) || EF.Functions.Like(x.mp_ProductName, kw));
            }
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                DTimeSys = NowUtcStr(),
                Lst_Inv_InventoryVerifiedID = list
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Customer_Get(MgRQ_Mst_Customer? objRQ_InBrand_Mst_Customer)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InBrand_Mst_Customer);
        var tid = GetNextTId();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstCustomers.Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.flagSupplier)) q = q.Where(x => x.FlagSupplier == rq.flagSupplier.Trim());
            if (!string.IsNullOrWhiteSpace(rq.flagDealer)) q = q.Where(x => x.FlagDealer == rq.flagDealer.Trim());
            if (!string.IsNullOrWhiteSpace(rq.flagEndUser)) q = q.Where(x => x.FlagEndUser == rq.flagEndUser.Trim());
            if (!string.IsNullOrWhiteSpace(rq.customerKeyword))
            {
                var kw = $"%{rq.customerKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.CustomerCode, kw) || EF.Functions.Like(x.CustomerName, kw));
            }
            var list = await q.OrderBy(x => x.CustomerCode).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_Customer = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_Customer_Get), tid)); }
    }

    // ========================================================================
    // 9, 10, 11. Invoice_Invoice_Get / GetLinkPDFMobile / GetLinkPdfQinvoiceMobile / Mst_NNT_Get
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Invoice_Invoice_Get(MgRQ_Invoice_Invoice? objRQ_Invoice_Invoice)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_Invoice);
        var tid = GetNextTId();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvoiceInvoices.AsQueryable();
            var code = rq.invoiceCode ?? rq.Invoice_Invoice?.InvoiceCode;
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.InvoiceCode == code.Trim());
            if (!string.IsNullOrWhiteSpace(rq.CustomerCode)) q = q.Where(x => x.CustomerNNTCode == rq.CustomerCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.FromDate)) q = q.Where(x => string.Compare(x.InvoiceDateUTC, rq.FromDate.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.ToDate)) q = q.Where(x => string.Compare(x.InvoiceDateUTC, rq.ToDate.Trim() + " 23:59:59") <= 0);
            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            var codes = list.Select(x => x.InvoiceCode).ToList();
            var dtls = await Db.InvoiceInvoiceDtls.Where(d => codes.Contains(d.InvoiceCode)).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Invoice_Invoice = list, Lst_Invoice_InvoiceDtl = dtls }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_RptSv_Invoice_Invoice_Get), tid)); }
    }

    [HttpPost]
    public Task<IActionResult> WA_GetLinkPDFMobile(string? invoiceCode)
        => GetInvoicePdfLinkAsync(invoiceCode, "hoadontvan", nameof(WA_GetLinkPDFMobile));

    [HttpPost]
    public Task<IActionResult> WA_GetLinkPdfQinvoiceMobile(string? invoiceCode)
        => GetInvoicePdfLinkAsync(invoiceCode, "qinvoice", nameof(WA_GetLinkPdfQinvoiceMobile));

    private async Task<IActionResult> GetInvoicePdfLinkAsync(string? invoiceCode, string provider, string actionName)
    {
        var body = await ReadRequestOrBoundAsync<MgRQ_Invoice_Invoice>(null);
        var code = (invoiceCode ?? body.invoiceCode ?? body.Invoice_Invoice?.InvoiceCode ?? "").Trim();
        var tid = GetNextTId();
        try
        {
            if (string.IsNullOrEmpty(code))
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Thiếu mã tra cứu hóa đơn (invoiceCode).");
            var inv = await Db.InvoiceInvoices.FirstOrDefaultAsync(x => x.InvoiceCode == code);
            var pdfUrl = inv != null && !string.IsNullOrWhiteSpace(inv.InvoiceFilePathFull)
                ? inv.InvoiceFilePathFull
                : $"https://qinvoicelite.onrender.com/{provider}/pdf/{Uri.EscapeDataString(code)}.pdf";
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), InvoiceCode = code, LinkPDF = pdfUrl, UrlPDF = pdfUrl }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_NNT_Get(MgRQ_Mst_NNT? objRQ_Mst_NNT, string? nntKeyword)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_NNT);
        nntKeyword ??= rq.nntKeyword;
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstNNTs.Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.MST)) q = q.Where(x => x.MST == rq.MST.Trim());
            if (!string.IsNullOrWhiteSpace(rq.DLCode)) q = q.Where(x => x.DLCode == rq.DLCode.Trim());
            if (!string.IsNullOrWhiteSpace(nntKeyword))
            {
                var kw = $"%{nntKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.DLCode, kw) || EF.Functions.Like(x.NNTFullName, kw) || EF.Functions.Like(x.MST, kw));
            }
            var (start, count) = ParsePaging(rq);
            var list = await q.OrderBy(x => x.MST).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_NNT = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_NNT_Get), tid)); }
    }

    // ========================================================================
    // 12–22. OutInv / Warranty / CurrentUser / OutGenInAndOut / Cancel / Sequence / Precheck / Calc / OutGenOut
    // ========================================================================
    [HttpPost]
    public Task<IActionResult> WA_Inv_InventoryVerifiedID_OutInv(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
        => ProcessOutAsync(objRQ_Inv_InventoryVerifiedID_OutInv, "OUTINV", requireInStatus: true, nameof(WA_Inv_InventoryVerifiedID_OutInv));

    [HttpPost]
    public Task<IActionResult> WA_Inv_InvVerifiedID_OutGenInAndOut(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
        => ProcessOutAsync(objRQ_Inv_InventoryVerifiedID_OutInv, "OUTGENINOUT", requireInStatus: false, nameof(WA_Inv_InvVerifiedID_OutGenInAndOut));

    [HttpPost]
    public Task<IActionResult> WA_Inv_InvVerifiedID_OutGenInAndOutBySequence(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
        => ProcessOutAsync(objRQ_Inv_InventoryVerifiedID_OutInv, "OUTGENINOUT_SEQ", requireInStatus: false, nameof(WA_Inv_InvVerifiedID_OutGenInAndOutBySequence));

    [HttpPost]
    public Task<IActionResult> WA_Inv_InvVerifiedID_OutGenOut(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
        => ProcessOutAsync(objRQ_Inv_InventoryVerifiedID_OutInv, "OUTGENOUT", requireInStatus: false, nameof(WA_Inv_InvVerifiedID_OutGenOut));

    private async Task<IActionResult> ProcessOutAsync(MgRQ_Inv_InventoryVerifiedID_OutInv? bound, string refType, bool requireInStatus, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var rawStamps = rq.lst_InventoryVerifiedID ?? rq.strLstInvInventoryVerifiedID;
        if (rq.Lst_Inv_InventoryVerifiedID == null && !string.IsNullOrWhiteSpace(rawStamps))
            rq.Lst_Inv_InventoryVerifiedID = TryDeserialize<List<InvInventoryVerifiedID>>(rawStamps);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = rq.Lst_Inv_InventoryVerifiedID;
            if (items == null || items.Count == 0)
                throw new MgBizException(MgErr.InvID_ListEmpty, "Danh sách tem xuất kho trống.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var inOutNo = string.IsNullOrWhiteSpace(rq.IVerifiedIDInOutNo)
                ? await NextSeqAsync("IVerifiedIDInOutNo", "VIO")
                : rq.IVerifiedIDInOutNo.Trim();

            var processed = new List<InvInventoryVerifiedID>();
            foreach (var it in items)
            {
                var idNo = (it.IDNo ?? "").Trim();
                if (string.IsNullOrEmpty(idNo)) continue;
                var stamp = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == idNo)
                    ?? throw new MgBizException(MgErr.InvID_NotFound, $"Không tìm thấy tem '{idNo}'.", ("IDNo", idNo));
                if (requireInStatus && (stamp.FlagUI != "1" || stamp.FlagSales == "1" || stamp.Status == "OUT"))
                    throw new MgBizException(MgErr.InvID_NotIN, $"Tem '{idNo}' không ở trạng thái trong kho (IN).", ("IDNo", idNo));
                if (!requireInStatus && stamp.FlagSales == "1" && !string.IsNullOrEmpty(stamp.IF_InvOutNo))
                    throw new MgBizException(MgErr.InBrand_AlreadySoldOrOut, $"Tem '{idNo}' đã được xuất kho ({stamp.IF_InvOutNo}).", ("IDNo", idNo));

                stamp.FlagUI = "1"; stamp.FlagSales = "1"; stamp.Status = "OUT";
                stamp.IF_InvOutNo = string.IsNullOrWhiteSpace(rq.IF_InvOutNo) ? inOutNo : rq.IF_InvOutNo.Trim();
                stamp.IVerifiedIDInOutNo = inOutNo; stamp.InvOutDTime = now; stamp.InvOutBy = actor;
                if (!string.IsNullOrWhiteSpace(rq.CustomerCode)) { stamp.CustomerCode = rq.CustomerCode.Trim(); stamp.CustomerCodeCurr = rq.CustomerCode.Trim(); }
                stamp.LogLUDTimeUTC = now; stamp.LogLUBy = actor;
                processed.Add(stamp);
            }

            var doc = new InvVerifiedIDInOut
            {
                IVerifiedIDInOutNo = inOutNo, NetworkID = netId, OrgID = orgId,
                ProductCode = processed.FirstOrDefault()?.ProductCode ?? rq.ProductCode ?? "",
                QtyInit = processed.Count, QtyVerified = processed.Count, QtyPlan = processed.Count,
                RefNo = rq.RefNo ?? rq.IF_InvOutNo ?? "", RefNoSys = rq.RefNoSys ?? "", RefType = refType,
                InvOutType = rq.InvOutType ?? "OUT_SALE", InvCode = rq.InvCode ?? rq.InvOutCode ?? "",
                PlateNo = rq.PlateNo ?? "", TransportType = rq.TransportType ?? "", ReceivePlace = rq.ReceivePlace ?? "",
                CustomerCode = rq.CustomerCode ?? "", CustomerName = rq.CustomerName ?? "", Remark = rq.Remark ?? "",
                Status = "APPROVE", CreateDTimeUTC = now, CreateBy = actor, LogLUDTimeUTC = now, LogLUBy = actor
            };
            Db.InvVerifiedIDInOuts.Add(doc);
            await Db.SaveChangesAsync();

            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), IVerifiedIDInOutNo = inOutNo, Inv_VerifiedIDInOut = doc, Lst_Inv_VerifiedIDInOut = new[] { doc }, Lst_Inv_InventoryVerifiedID = processed }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_InvID_UpdWarrantyDateStartFromPIN(MgRQ_InvID_UpdWarrantyDateStartFromPIN? objRQ_InvID_UpdWarrantyDateStartFromPIN)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvID_UpdWarrantyDateStartFromPIN);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, authUser) = await CheckAuthorizeAsync(token, orgId);
        var user = ok ? authUser : (!string.IsNullOrWhiteSpace(rq.WAUserCode) ? rq.WAUserCode.Trim() : "public-pin");

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var idNo = (rq.idNo ?? "").Trim();
            var pin = (rq.pin ?? "").Trim();
            if (string.IsNullOrEmpty(idNo) || string.IsNullOrEmpty(pin))
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Cần nhập đủ IDNo và PIN.");
            var stamp = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == idNo)
                ?? throw new MgBizException(MgErr.InvID_NotFound, $"Không tìm thấy tem '{idNo}'.");
            if (!string.Equals(stamp.SecretNo, pin, StringComparison.Ordinal))
                throw new MgBizException(MgErr.InBrand_InvalidPIN, "Mã cào PIN không chính xác.");
            if (!string.IsNullOrWhiteSpace(stamp.WarrantyDateStart))
                throw new MgBizException(MgErr.InBrand_WarrantyAlreadyActivated, $"Tem '{idNo}' đã kích hoạt bảo hành.");

            var now = NowUtcStr();
            stamp.WarrantyDateStart = now; stamp.FlagSales = "1";
            if (!string.IsNullOrWhiteSpace(rq.dealerNameUser)) stamp.DealerNameUser = rq.dealerNameUser.Trim();
            if (!string.IsNullOrWhiteSpace(rq.phoneNoUser)) stamp.PhoneNoUser = rq.phoneNoUser.Trim();
            if (!string.IsNullOrWhiteSpace(rq.ipAddress)) stamp.IpAddress = rq.ipAddress.Trim();
            stamp.LogLUDTimeUTC = now; stamp.LogLUBy = user;
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid, "ACTIVATED"), Inv_InventoryVerifiedID = stamp }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_RptSv_InvID_UpdWarrantyDateStartFromPIN), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_GetForCurrentUser(MgWARQBase? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var net = await Db.MstSvNetworks.FirstOrDefaultAsync(x => x.NetworkID == netId);
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                UrlBase = net?.WSUrlAddr ?? $"{Request.Scheme}://{Request.Host}",
                Lst_Sys_User = new[] { new { UserCode = user, UserName = user, NetworkID = netId, OrgID = orgId, FlagActive = "1" } }
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Sys_User_GetForCurrentUser), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InvVerifiedID_Cancel(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InventoryVerifiedID_OutInv);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var no = (rq.IVerifiedIDInOutNo ?? rq.IF_InvOutNo ?? "").Trim();
            if (string.IsNullOrEmpty(no)) throw new MgBizException(MgErr.InBrand_InvalidInput, "Thiếu IVerifiedIDInOutNo.");
            var doc = await Db.InvVerifiedIDInOuts.FirstOrDefaultAsync(x => x.IVerifiedIDInOutNo == no)
                ?? throw new MgBizException(MgErr.InBrand_InOutNotFound, $"Không tìm thấy phiếu '{no}'.");
            if (doc.Status == "CANCEL") throw new MgBizException(MgErr.InBrand_InOutAlreadyCancelled, $"Phiếu '{no}' đã bị hủy.");
            var now = NowUtcStr();
            doc.Status = "CANCEL"; doc.LogLUDTimeUTC = now; doc.LogLUBy = user;
            var stamps = await Db.InvInventoryVerifiedIDs.Where(x => x.IVerifiedIDInOutNo == no).ToListAsync();
            foreach (var s in stamps) { s.FlagSales = "0"; s.Status = "IN"; s.IF_InvOutNo = ""; s.IVerifiedIDInOutNo = ""; s.InvOutDTime = ""; s.InvOutBy = ""; s.LogLUDTimeUTC = now; s.LogLUBy = user; }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Inv_VerifiedIDInOut = doc, Lst_Inv_InventoryVerifiedID = stamps }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InvVerifiedID_Cancel), tid)); }
    }

    [HttpPost]
    public Task<IActionResult> WA_Inv_InvVerifiedID_OutGenInAndOutPrecheck(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
        => PrecheckOutAsync(objRQ_Inv_InventoryVerifiedID_OutInv, nameof(WA_Inv_InvVerifiedID_OutGenInAndOutPrecheck));

    [HttpPost]
    public Task<IActionResult> WA_Inv_InvVerifiedID_OutGenInAndOutPrecheckByRQW(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
        => PrecheckOutAsync(objRQ_Inv_InventoryVerifiedID_OutInv, nameof(WA_Inv_InvVerifiedID_OutGenInAndOutPrecheckByRQW));

    private async Task<IActionResult> PrecheckOutAsync(MgRQ_Inv_InventoryVerifiedID_OutInv? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var raw = rq.lst_InventoryVerifiedID ?? rq.strLstInvInventoryVerifiedID;
        if (rq.Lst_Inv_InventoryVerifiedID == null && !string.IsNullOrWhiteSpace(raw))
            rq.Lst_Inv_InventoryVerifiedID = TryDeserialize<List<InvInventoryVerifiedID>>(raw);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var ids = (rq.Lst_Inv_InventoryVerifiedID ?? new()).Select(x => x.IDNo?.Trim() ?? "").Where(x => x.Length > 0).Distinct().ToList();
            if (ids.Count == 0) throw new MgBizException(MgErr.InvID_ListEmpty, "Danh sách kiểm tra trước xuất trống.");
            var found = await Db.InvInventoryVerifiedIDs.Where(x => ids.Contains(x.IDNo)).ToListAsync();
            var missing = ids.Except(found.Select(f => f.IDNo)).ToList();
            if (missing.Count > 0) throw new MgBizException(MgErr.InvID_NotFound, $"Thiếu tem: {string.Join(", ", missing)}");
            var alreadyOut = found.Where(f => f.FlagSales == "1").Select(f => f.IDNo).ToList();
            if (alreadyOut.Count > 0) throw new MgBizException(MgErr.InBrand_AlreadySoldOrOut, $"Đã xuất: {string.Join(", ", alreadyOut)}");
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid, "PRECHECK_OK"), Lst_Inv_InventoryVerifiedID = found }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InvVerifiedID_CalcOutGenInAndOut(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InventoryVerifiedID_OutInv);
        var raw = rq.lst_InventoryVerifiedID ?? rq.strLstInvInventoryVerifiedID;
        if (rq.Lst_Inv_InventoryVerifiedID == null && !string.IsNullOrWhiteSpace(raw))
            rq.Lst_Inv_InventoryVerifiedID = TryDeserialize<List<InvInventoryVerifiedID>>(raw);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var ids = (rq.Lst_Inv_InventoryVerifiedID ?? new()).Select(x => x.IDNo?.Trim() ?? "").Where(x => x.Length > 0).Distinct().ToList();
            var found = await Db.InvInventoryVerifiedIDs.Where(x => ids.Contains(x.IDNo)).ToListAsync();
            var calc = found.GroupBy(x => x.ProductCode).Select(g => new
            {
                IVerifiedIDInOutNo = rq.IVerifiedIDInOutNo ?? "",
                OrgID = orgId,
                ProductCode = g.Key,
                QtyInit = g.Count(),
                QtyVerifiedTotal = g.Count(),
                QtyVerifiedOK = g.Count(x => x.FlagNG != "1" && x.FlagSales != "1"),
                QtyVerifiedNG = g.Count(x => x.FlagNG == "1" || x.FlagSales == "1")
            }).ToList();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inv_VerifiedIDInOut_Calc = calc, Lst_Inv_InventoryVerifiedID = found }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InvVerifiedID_CalcOutGenInAndOut), tid)); }
    }

    // ========================================================================
    // 23–26. OutByBlock / Get / Search / Upd (19438–19958)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Inv_InventoryVerifiedID_OutByBlock(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InventoryVerifiedID_OutInv);
        var raw = rq.lst_InventoryVerifiedID ?? rq.strLstInvInventoryVerifiedID;
        if (rq.Lst_Inv_InventoryVerifiedID == null && !string.IsNullOrWhiteSpace(raw))
            rq.Lst_Inv_InventoryVerifiedID = TryDeserialize<List<InvInventoryVerifiedID>>(raw);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var blockOrBox = (rq.BlockNo ?? rq.BoxNo ?? "").Trim();
            var stamps = new List<InvInventoryVerifiedID>();
            if (!string.IsNullOrEmpty(blockOrBox))
                stamps = await Db.InvInventoryVerifiedIDs.Where(x => x.BlockNo == blockOrBox || x.BoxNo == blockOrBox).ToListAsync();
            if (stamps.Count == 0 && rq.Lst_Inv_InventoryVerifiedID is { Count: > 0 })
            {
                var ids = rq.Lst_Inv_InventoryVerifiedID.Select(x => x.IDNo.Trim()).ToList();
                stamps = await Db.InvInventoryVerifiedIDs.Where(x => ids.Contains(x.IDNo)).ToListAsync();
            }
            if (stamps.Count == 0)
                throw new MgBizException(MgErr.InBrand_BlockNotFound, $"Không tìm thấy tem nào thuộc Block/Box '{blockOrBox}'.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var no = string.IsNullOrWhiteSpace(rq.IVerifiedIDInOutNo) ? await NextSeqAsync("OutByBlock", "OBLK") : rq.IVerifiedIDInOutNo.Trim();
            foreach (var s in stamps)
            {
                if (s.FlagSales == "1") throw new MgBizException(MgErr.InBrand_AlreadySoldOrOut, $"Tem '{s.IDNo}' đã xuất kho.");
                s.FlagUI = "1"; s.FlagSales = "1"; s.Status = "OUT"; s.IVerifiedIDInOutNo = no;
                s.IF_InvOutNo = rq.IF_InvOutNo ?? no; s.InvOutDTime = now; s.InvOutBy = actor; s.LogLUDTimeUTC = now; s.LogLUBy = actor;
            }
            var doc = new InvVerifiedIDInOut
            {
                IVerifiedIDInOutNo = no, NetworkID = netId, OrgID = orgId,
                ProductCode = stamps.First().ProductCode, QtyInit = stamps.Count, QtyVerified = stamps.Count, QtyPlan = stamps.Count,
                RefType = "OUTBYBLOCK", RefNo = blockOrBox, InvCode = rq.InvCode ?? stamps.First().InvCode,
                CustomerCode = rq.CustomerCode ?? "", CustomerName = rq.CustomerName ?? "", Remark = rq.Remark ?? "",
                Status = "APPROVE", CreateDTimeUTC = now, CreateBy = actor, LogLUDTimeUTC = now, LogLUBy = actor
            };
            Db.InvVerifiedIDInOuts.Add(doc);
            if (!string.IsNullOrEmpty(blockOrBox))
            {
                var sb = await Db.DvpPackBlockSamePrds.FirstOrDefaultAsync(x => x.BlockNo == blockOrBox);
                if (sb != null) sb.IF_InvOutNo = doc.IVerifiedIDInOutNo;
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), IVerifiedIDInOutNo = no, Inv_VerifiedIDInOut = doc, Lst_Inv_VerifiedIDInOut = new[] { doc }, Lst_Inv_InventoryVerifiedID = stamps }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InventoryVerifiedID_OutByBlock), tid)); }
    }

    [HttpPost]
    public Task<IActionResult> WA_Inv_InventoryVerifiedID_OutByBlock_Get(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
        => QueryOutByBlockAsync(objRQ_Inv_InventoryVerifiedID_OutInv, nameof(WA_Inv_InventoryVerifiedID_OutByBlock_Get));

    [HttpPost]
    public Task<IActionResult> WA_Inv_InventoryVerifiedID_OutByBlock_Search(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
        => QueryOutByBlockAsync(objRQ_Inv_InventoryVerifiedID_OutInv, nameof(WA_Inv_InventoryVerifiedID_OutByBlock_Search));

    private async Task<IActionResult> QueryOutByBlockAsync(MgRQ_Inv_InventoryVerifiedID_OutInv? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvVerifiedIDInOuts.Where(x => x.RefType == "OUTBYBLOCK");
            if (!string.IsNullOrWhiteSpace(rq.IVerifiedIDInOutNo)) q = q.Where(x => x.IVerifiedIDInOutNo == rq.IVerifiedIDInOutNo.Trim());
            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            var nos = list.Select(x => x.IVerifiedIDInOutNo).ToList();
            var stamps = await Db.InvInventoryVerifiedIDs.Where(x => nos.Contains(x.IVerifiedIDInOutNo)).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inv_VerifiedIDInOut = list, Lst_Inv_InventoryVerifiedID = stamps }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InventoryVerifiedID_OutByBlock_Upd(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InventoryVerifiedID_OutInv);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var no = (rq.IVerifiedIDInOutNo ?? "").Trim();
            var doc = await Db.InvVerifiedIDInOuts.FirstOrDefaultAsync(x => x.IVerifiedIDInOutNo == no)
                ?? throw new MgBizException(MgErr.InBrand_InOutNotFound, $"Không tìm thấy phiếu '{no}'.");
            if (!string.IsNullOrWhiteSpace(rq.CustomerCode)) doc.CustomerCode = rq.CustomerCode.Trim();
            if (!string.IsNullOrWhiteSpace(rq.CustomerName)) doc.CustomerName = rq.CustomerName.Trim();
            if (!string.IsNullOrWhiteSpace(rq.PlateNo)) doc.PlateNo = rq.PlateNo.Trim();
            if (!string.IsNullOrWhiteSpace(rq.Remark)) doc.Remark = rq.Remark.Trim();
            doc.LogLUDTimeUTC = NowUtcStr(); doc.LogLUBy = user;
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Inv_VerifiedIDInOut = doc }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InventoryVerifiedID_OutByBlock_Upd), tid)); }
    }

    // ========================================================================
    // 27–37. BalanceLot_ByProductCode / Pack_Block_SamePrd / MixPrd / Mst_Inventory_GetForDVP / InventoryOut_Save / StampGeneral
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Rpt_Inv_InventoryBalanceLot_ByProductCode(MgRQ_Inv_Balance? objRQ_Rpt_Inv_InventoryBalanceLot)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Rpt_Inv_InventoryBalanceLot);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvInventoryBalanceLots.Where(x => x.QtyTotalOK > 0);
            if (!string.IsNullOrWhiteSpace(rq.productCode)) q = q.Where(x => x.ProductCode == rq.productCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.invCode)) q = q.Where(x => x.InvCode == rq.invCode.Trim());
            var list = await q.OrderBy(x => x.ProductLotNo).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Rpt_Inv_InventoryBalanceLot = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Rpt_Inv_InventoryBalanceLot_ByProductCode), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Pack_Block_SamePrd_GetAllByIDNo(MgRQ_DVP_Pack_Block_SamePrd? objRQ_DVP_Pack_Block_SamePrd)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_DVP_Pack_Block_SamePrd);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var key = (rq.IDNo ?? rq.BlockNo ?? "").Trim();
            if (string.IsNullOrEmpty(key)) throw new MgBizException(MgErr.InBrand_InvalidInput, "Thiếu IDNo hoặc BlockNo.");
            var item = await Db.DvpPackIdInBoxes.FirstOrDefaultAsync(x => (x.IDNo == key || x.BlockNo == key) && x.FlagActive == "1");
            var blockNo = item?.BlockNo ?? key;
            var blocks = await Db.DvpPackBlockSamePrds.Where(x => x.BlockNo == blockNo && x.FlagActive == "1").ToListAsync();
            if (blocks.Count == 0) throw new MgBizException(MgErr.Pack_Block_SamePrd_NotFound, $"Không tìm thấy Block SamePrd cho '{key}'.");
            var ids = await Db.DvpPackIdInBoxes.Where(x => x.BlockNo == blockNo && x.FlagActive == "1").ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Pack_Block_SamePrd = blocks, Lst_Pack_IDInBox = ids }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Pack_Block_SamePrd_GetAllByIDNo), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Pack_Block_SamePrd_GetAllByBoxNo(MgRQ_DVP_Pack_Block_SamePrd? objRQ_DVP_Pack_Block_SamePrd)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_DVP_Pack_Block_SamePrd);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var blockNo = (rq.BlockNo ?? rq.BoxNo ?? "").Trim();
            var blocks = string.IsNullOrEmpty(blockNo)
                ? await Db.DvpPackBlockSamePrds.Where(x => x.FlagActive == "1").OrderByDescending(x => x.Id).ToListAsync()
                : await Db.DvpPackBlockSamePrds.Where(x => x.BlockNo == blockNo && x.FlagActive == "1").ToListAsync();
            var bNos = blocks.Select(b => b.BlockNo).ToList();
            var ids = await Db.DvpPackIdInBoxes.Where(x => bNos.Contains(x.BlockNo) && x.FlagActive == "1").ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Pack_Block_SamePrd = blocks, Lst_Pack_IDInBox = ids }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Pack_Block_SamePrd_GetAllByBoxNo), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Pack_Block_SamePrd_Add(MgRQ_DVP_Pack_Block_SamePrd? objRQ_DVP_Pack_Block_SamePrd, string? strRQ_Pack_Block_SamePrd)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_DVP_Pack_Block_SamePrd);
        var raw = strRQ_Pack_Block_SamePrd ?? rq.strRQ_Pack_Block_SamePrd;
        if (!string.IsNullOrWhiteSpace(raw)) rq = DeserializePreservingOuter(raw, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var blk = rq.Pack_Block_SamePrd ?? new DvpPackBlockSamePrd { BlockNo = rq.BlockNo ?? "", ProductCode = rq.ProductCode ?? "", InvCode = rq.InvCode ?? "KHO_TONG", Qty = rq.Qty ?? 0 };
            if (string.IsNullOrWhiteSpace(blk.BlockNo))
                blk.BlockNo = await NextSeqAsync("BlockSamePrd", "BLKS");
            var now = NowUtcStr();
            var existing = await Db.DvpPackBlockSamePrds.FirstOrDefaultAsync(x => x.BlockNo == blk.BlockNo.Trim());
            if (existing != null)
            {
                if (!string.IsNullOrWhiteSpace(blk.ProductCode)) existing.ProductCode = blk.ProductCode;
                if (!string.IsNullOrWhiteSpace(blk.InvCode)) existing.InvCode = blk.InvCode;
                if (!string.IsNullOrWhiteSpace(blk.BlockType)) existing.BlockType = blk.BlockType;
                if (!string.IsNullOrWhiteSpace(blk.LotNo)) existing.LotNo = blk.LotNo;
                if (!string.IsNullOrWhiteSpace(blk.Remark)) existing.Remark = blk.Remark;
                if (blk.Qty > 0) existing.Qty = blk.Qty;
                if ((rq.Lst_Pack_IDInBox?.Count ?? 0) > 0) existing.QtySerial = rq.Lst_Pack_IDInBox!.Count;
                existing.LUDTime = now; existing.LUBy = actor; existing.LogLUDTime = now; existing.LogLUBy = actor;
                blk = existing;
            }
            else
            {
                blk.Id = 0; blk.BlockNo = blk.BlockNo.Trim(); blk.NetworkID = netId; blk.OrgID = orgId;
                blk.FlagActive = "1"; blk.QtySerial = rq.Lst_Pack_IDInBox?.Count ?? blk.QtySerial;
                blk.CreateDTime = now; blk.CreateBy = actor; blk.LUDTime = now; blk.LUBy = actor; blk.LogLUDTime = now; blk.LogLUBy = actor;
                Db.DvpPackBlockSamePrds.Add(blk);
            }
            foreach (var it in rq.Lst_Pack_IDInBox ?? new())
            {
                if (string.IsNullOrWhiteSpace(it.IDNo)) continue;
                var idNo = it.IDNo.Trim();
                if (!await Db.DvpPackIdInBoxes.AnyAsync(x => x.IDNo == idNo && x.BlockNo == blk.BlockNo && x.FlagActive == "1"))
                {
                    Db.DvpPackIdInBoxes.Add(new DvpPackIdInBox
                    {
                        IDNo = idNo, IDNo_User = it.IDNo_User ?? idNo, NetworkID = netId, OrgID = orgId,
                        InvCode = blk.InvCode, BlockNo = blk.BlockNo, BlockType = blk.BlockType,
                        ProductCode = blk.ProductCode, FlagActive = "1", CreateTmpDTime = now, CreateTmpBy = actor, LogLUDTime = now, LogLUBy = actor
                    });
                }
                var st = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == idNo);
                if (st != null) { st.BlockNo = blk.BlockNo; st.LogLUDTimeUTC = now; st.LogLUBy = actor; }
            }
            await Db.SaveChangesAsync();
            var ids = await Db.DvpPackIdInBoxes.Where(x => x.BlockNo == blk.BlockNo && x.FlagActive == "1").ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Pack_Block_SamePrd = new[] { blk }, Lst_Pack_IDInBox = ids }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Pack_Block_SamePrd_Add), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Pack_Block_SamePrd_Upd(MgRQ_DVP_Pack_Block_SamePrd? objRQ_Pack_Block_SamePrd, string? strRQ_Pack_Block_SamePrd)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Pack_Block_SamePrd);
        var raw = strRQ_Pack_Block_SamePrd ?? rq.strRQ_Pack_Block_SamePrd;
        if (!string.IsNullOrWhiteSpace(raw)) rq = DeserializePreservingOuter(raw, rq);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var blockNo = (rq.BlockNo ?? rq.Pack_Block_SamePrd?.BlockNo ?? "").Trim();
            var blk = await Db.DvpPackBlockSamePrds.FirstOrDefaultAsync(x => x.BlockNo == blockNo)
                ?? throw new MgBizException(MgErr.Pack_Block_SamePrd_NotFound, $"Không tìm thấy block '{blockNo}'.");
            var src = rq.Pack_Block_SamePrd;
            if (src != null)
            {
                if (!string.IsNullOrWhiteSpace(src.ProductCode)) blk.ProductCode = src.ProductCode;
                if (!string.IsNullOrWhiteSpace(src.InvCode)) blk.InvCode = src.InvCode;
                if (!string.IsNullOrWhiteSpace(src.InvLocalCode)) blk.InvLocalCode = src.InvLocalCode;
                if (!string.IsNullOrWhiteSpace(src.LotNo)) blk.LotNo = src.LotNo;
                if (!string.IsNullOrWhiteSpace(src.BlockType)) blk.BlockType = src.BlockType;
                if (!string.IsNullOrWhiteSpace(src.Remark)) blk.Remark = src.Remark;
                if (src.Qty > 0) blk.Qty = src.Qty;
            }
            if (rq.Qty.HasValue && rq.Qty.Value > 0) blk.Qty = rq.Qty.Value;
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            blk.LUDTime = now; blk.LUBy = actor; blk.LogLUDTime = now; blk.LogLUBy = actor;
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Pack_Block_SamePrd = new[] { blk } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Pack_Block_SamePrd_Upd), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Pack_Block_MixPrd_GetAllByBoxNo(MgRQ_DVP_Pack_Block_MixPrd? objRQ_DVP_Pack_Block_MixPrd)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_DVP_Pack_Block_MixPrd);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var mixNo = (rq.BlockMixNo ?? rq.BoxNo ?? "").Trim();
            var blocks = string.IsNullOrEmpty(mixNo)
                ? await Db.DvpPackBlockMixPrds.Where(x => x.FlagActive == "1").OrderByDescending(x => x.Id).ToListAsync()
                : await Db.DvpPackBlockMixPrds.Where(x => x.BlockMixNo == mixNo && x.FlagActive == "1").ToListAsync();
            var mNos = blocks.Select(b => b.BlockMixNo).ToList();
            var ids = await Db.DvpPackIdInBoxes.Where(x => mNos.Contains(x.BlockMixNo) && x.FlagActive == "1").ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Pack_Block_MixPrd = blocks, Lst_Pack_IDInBlockMixPrd = ids }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Pack_Block_MixPrd_GetAllByBoxNo), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Pack_Block_MixPrd_Add(MgRQ_DVP_Pack_Block_MixPrd? objRQ_DVP_Pack_Block_MixPrd, string? strRQ_Pack_Block_MixPrd)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_DVP_Pack_Block_MixPrd);
        var raw = strRQ_Pack_Block_MixPrd ?? rq.strRQ_Pack_Block_MixPrd;
        if (!string.IsNullOrWhiteSpace(raw)) rq = DeserializePreservingOuter(raw, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var blk = rq.Pack_Block_MixPrd ?? new DvpPackBlockMixPrd { BlockMixNo = rq.BlockMixNo ?? "", InvCode = rq.InvCode ?? "KHO_TONG" };
            if (string.IsNullOrWhiteSpace(blk.BlockMixNo))
                blk.BlockMixNo = await NextSeqAsync("BlockMixPrd", "BLKM");
            var now = NowUtcStr();
            var existing = await Db.DvpPackBlockMixPrds.FirstOrDefaultAsync(x => x.BlockMixNo == blk.BlockMixNo.Trim());
            if (existing != null)
            {
                if (!string.IsNullOrWhiteSpace(blk.InvCode)) existing.InvCode = blk.InvCode;
                if (!string.IsNullOrWhiteSpace(blk.BlockType)) existing.BlockType = blk.BlockType;
                if (!string.IsNullOrWhiteSpace(blk.Remark)) existing.Remark = blk.Remark;
                existing.LUDTime = now; existing.LUBy = actor; existing.LogLUDTime = now; existing.LogLUBy = actor;
                blk = existing;
            }
            else
            {
                blk.Id = 0; blk.BlockMixNo = blk.BlockMixNo.Trim(); blk.NetworkID = netId; blk.OrgID = orgId;
                blk.FlagActive = "1"; blk.CreateDTime = now; blk.CreateBy = actor; blk.LUDTime = now; blk.LUBy = actor; blk.LogLUDTime = now; blk.LogLUBy = actor;
                Db.DvpPackBlockMixPrds.Add(blk);
            }
            foreach (var it in rq.Lst_Pack_IDInBlockMixPrd ?? new())
            {
                if (string.IsNullOrWhiteSpace(it.IDNo)) continue;
                var idNo = it.IDNo.Trim();
                if (!await Db.DvpPackIdInBoxes.AnyAsync(x => x.IDNo == idNo && x.BlockMixNo == blk.BlockMixNo && x.FlagActive == "1"))
                {
                    Db.DvpPackIdInBoxes.Add(new DvpPackIdInBox
                    {
                        IDNo = idNo, IDNo_User = it.IDNo_User ?? idNo, NetworkID = netId, OrgID = orgId,
                        InvCode = blk.InvCode, BlockMixNo = blk.BlockMixNo, BlockType = blk.BlockType,
                        ProductCode = it.ProductCode ?? "", ProductCodeUser = it.ProductCodeUser ?? "",
                        FlagActive = "1", CreateTmpDTime = now, CreateTmpBy = actor, LogLUDTime = now, LogLUBy = actor
                    });
                }
            }
            await Db.SaveChangesAsync();
            var ids = await Db.DvpPackIdInBoxes.Where(x => x.BlockMixNo == blk.BlockMixNo && x.FlagActive == "1").ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Pack_Block_MixPrd = new[] { blk }, Lst_Pack_IDInBlockMixPrd = ids }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Pack_Block_MixPrd_Add), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Inventory_GetForDVP(MgRQ_Mst_Inventory? objRQ_Mst_Inventory)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Inventory);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstInventories.Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.invCode)) q = q.Where(x => EF.Functions.Like(x.InvBUPattern, $"%{rq.invCode.Trim()}%") || x.InvCode == rq.invCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.flagInOut)) q = q.Where(x => x.FlagIn_Out == rq.flagInOut.Trim());
            if (!string.IsNullOrWhiteSpace(rq.invKeyword))
            {
                var kw = $"%{rq.invKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.InvCode, kw) || EF.Functions.Like(x.InvName, kw));
            }
            var list = await q.OrderBy(x => x.InvCode).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_Inventory = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_Inventory_GetForDVP), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_InvF_InventoryOut_Save(MgRQ_DVP_InvF_InventoryOut? objRQ_InvF_InventoryOut, string? strRQ_InvF_InventoryOut)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_InventoryOut);
        var raw = strRQ_InvF_InventoryOut ?? rq.strRQ_InvF_InventoryOut;
        if (!string.IsNullOrWhiteSpace(raw)) rq = DeserializePreservingOuter(raw, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var hdr = rq.InvF_InventoryOut ?? throw new MgBizException(MgErr.InvF_InventoryOut_InvalidInput, "Thiếu đối tượng InvF_InventoryOut.");
            if (string.IsNullOrWhiteSpace(hdr.InvCodeOut))
                throw new MgBizException(MgErr.InvF_InventoryOut_InvalidInput, "Thiếu mã kho xuất (InvCodeOut).");
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var no = string.IsNullOrWhiteSpace(hdr.IF_InvOutNo) ? await NextSeqAsync("IFInvOutNo", "IFOUT") : hdr.IF_InvOutNo.Trim();
            var existing = await Db.InvFInventoryOuts.FirstOrDefaultAsync(x => x.IF_InvOutNo == no);

            if (rq.FlagIsDelete == "1")
            {
                if (existing == null) throw new MgBizException(MgErr.InvF_InventoryOut_NotFound, $"Không tìm thấy phiếu xuất '{no}'.");
                if (existing.IF_InvOutStatus == "APPROVE") throw new MgBizException(MgErr.InvF_InventoryOut_InvalidStatus, "Không thể xóa phiếu đã duyệt.");
                Db.InvFInventoryOutInstSerials.RemoveRange(Db.InvFInventoryOutInstSerials.Where(x => x.IF_InvOutNo == no));
                Db.InvFInventoryOutDtls.RemoveRange(Db.InvFInventoryOutDtls.Where(x => x.IF_InvOutNo == no));
                Db.InvFInventoryOuts.Remove(existing);
                await Db.SaveChangesAsync();
                return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_InventoryOut = Array.Empty<InvFInventoryOut>() }));
            }

            if (existing != null)
            {
                if (existing.IF_InvOutStatus == "APPROVE")
                    throw new MgBizException(MgErr.InvF_InventoryOut_InvalidStatus, $"Phiếu xuất '{no}' đã duyệt, không thể ghi đè.");
                existing.InvOutType = hdr.InvOutType;
                existing.InvCodeOut = hdr.InvCodeOut;
                existing.CustomerCode = hdr.CustomerCode;
                existing.RefNo = hdr.RefNo;
                existing.RefType = hdr.RefType;
                existing.TotalValOut = hdr.TotalValOut;
                existing.TotalValOutAfterDesc = hdr.TotalValOutAfterDesc;
                existing.Remark = hdr.Remark;
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
                hdr = existing;
                Db.InvFInventoryOutDtls.RemoveRange(Db.InvFInventoryOutDtls.Where(x => x.IF_InvOutNo == no));
                Db.InvFInventoryOutInstSerials.RemoveRange(Db.InvFInventoryOutInstSerials.Where(x => x.IF_InvOutNo == no));
            }
            else
            {
                hdr.Id = 0; hdr.IF_InvOutNo = no; hdr.NetworkID = netId; hdr.OrgID = orgId;
                hdr.IF_InvOutStatus = string.IsNullOrWhiteSpace(hdr.IF_InvOutStatus) ? "PENDING" : hdr.IF_InvOutStatus;
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor; hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.InvFInventoryOuts.Add(hdr);
            }

            foreach (var d in rq.Lst_InvF_InventoryOutDtl ?? new())
            {
                d.Id = 0; d.IF_InvOutNo = no; d.NetworkID = netId; d.InvCodeOutActual = string.IsNullOrWhiteSpace(d.InvCodeOutActual) ? hdr.InvCodeOut : d.InvCodeOutActual;
                d.IF_InvOutStatusDtl = hdr.IF_InvOutStatus; d.LogLUDTimeUTC = now; d.LogLUBy = actor;
                Db.InvFInventoryOutDtls.Add(d);
            }
            foreach (var s in rq.Lst_InvF_InventoryOutInstSerial ?? new())
            {
                s.Id = 0; s.IF_InvOutNo = no; s.NetworkID = netId; s.InvCodeOutActual = string.IsNullOrWhiteSpace(s.InvCodeOutActual) ? hdr.InvCodeOut : s.InvCodeOutActual;
                s.IF_InvOutISStatus = hdr.IF_InvOutStatus; s.LogLUDTimeUTC = now; s.LogLUBy = actor;
                Db.InvFInventoryOutInstSerials.Add(s);
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_InventoryOut = new[] { hdr }, Lst_InvF_InventoryOutDtl = rq.Lst_InvF_InventoryOutDtl ?? new() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InventoryOut_Save), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_StampGeneral_OutGenInAndOut(MgRQ_DVP_Inv_StampGeneral_OutInv? objRQ_Inv_StampGeneral_OutInv)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_StampGeneral_OutInv);
        if (rq.Lst_Inv_StampGeneralInOut == null && !string.IsNullOrWhiteSpace(rq.lst_InvStampGeneralInOut))
            rq.Lst_Inv_StampGeneralInOut = TryDeserialize<List<InvVerifiedIDInOut>>(rq.lst_InvStampGeneralInOut);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var now = NowUtcStr();
            var no = await NextSeqAsync("StampGenOut", "SGO");
            var items = rq.Lst_Inv_StampGeneralInOut ?? (rq.Inv_StampGeneralInOut != null ? new() { rq.Inv_StampGeneralInOut } : new());
            if (items.Count == 0)
                items.Add(new InvVerifiedIDInOut { ProductCode = rq.ProductCode ?? "PRD001", LotNo = rq.LotNo ?? "", Qty = 1 });

            foreach (var it in items)
            {
                it.Id = 0; it.IVerifiedIDInOutNo = string.IsNullOrWhiteSpace(it.IVerifiedIDInOutNo) ? no : it.IVerifiedIDInOutNo;
                it.NetworkID = netId; it.OrgID = orgId; it.RefType = "STAMPGENERAL"; it.InvCode = rq.InvCodeOut ?? it.InvCode;
                it.CustomerCode = rq.CustomerCode ?? it.CustomerCode; it.Status = "APPROVE";
                it.CreateDTimeUTC = now; it.CreateBy = user; it.LogLUDTimeUTC = now; it.LogLUBy = user;
                Db.InvVerifiedIDInOuts.Add(it);
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inv_StampGeneralInOut = items }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_StampGeneral_OutGenInAndOut), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_StampGeneral_CalcOutGenInAndOut(MgRQ_DVP_Inv_StampGeneral_OutInv? objRQ_Inv_StampGeneral_OutInv)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_StampGeneral_OutInv);
        if (rq.Lst_Inv_StampGeneralInOut == null && !string.IsNullOrWhiteSpace(rq.lst_InvStampGeneralInOut))
            rq.Lst_Inv_StampGeneralInOut = TryDeserialize<List<InvVerifiedIDInOut>>(rq.lst_InvStampGeneralInOut);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = rq.Lst_Inv_StampGeneralInOut ?? new();
            var summary = items.GroupBy(x => x.ProductCode).Select(g => new
            {
                ProductCode = g.Key,
                TotalQty = g.Sum(x => x.Qty > 0 ? x.Qty : x.QtyVerified),
                TotalUserQty = g.Sum(x => x.UserQty),
                TotalAmount = g.Sum(x => (x.Qty > 0 ? x.Qty : x.QtyVerified) * x.Price)
            }).ToList();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inv_StampGeneralInOut_Calc = summary }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_StampGeneral_CalcOutGenInAndOut), tid)); }
    }

    // ========================================================================
    // 38–47. ProductionSession / Map_BlockBySession / ModeSupporter / InvF_FrmOut / UpdPrdDTime / BrokenStamp / Balance
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_InvF_ProductionSession_Add(MgRQ_InvF_ProductionSession? objRQ_InvF_ProductionSession, string? strRQ_InvF_ProductionSession)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_ProductionSession);
        var raw = strRQ_InvF_ProductionSession ?? rq.strRQ_InvF_ProductionSession;
        if (!string.IsNullOrWhiteSpace(raw)) rq = DeserializePreservingOuter(raw, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var ps = rq.InvF_ProductionSession ?? throw new MgBizException(MgErr.ProductionSession_Invalid, "Thiếu đối tượng InvF_ProductionSession.");
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            if (string.IsNullOrWhiteSpace(ps.IF_PSNo)) ps.IF_PSNo = await NextSeqAsync("IFPSNo", "PS");
            ps.Id = 0; ps.NetworkID = netId; ps.OrgID = orgId; ps.FlagActive = "1";
            ps.CreateDTimeUTC = now; ps.CreateBy = actor; ps.LogLUDTimeUTC = now; ps.LogLUBy = actor;
            var dtls = rq.Lst_InvF_ProductionSessionDtl ?? rq.Lst_InvF_ProductionSessionInst ?? new();
            if (dtls.Count > 0) ps.QtyVerified = dtls.Count;
            Db.InvFProductionSessions.Add(ps);
            foreach (var d in dtls)
            {
                d.Id = 0; d.IF_PSNo = ps.IF_PSNo; d.NetworkID = netId; d.OrgID = orgId; d.LogLUDTime = now; d.LogLUBy = actor;
                Db.InvFProductionSessionDtls.Add(d);
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_ProductionSession = new[] { ps }, Lst_InvF_ProductionSessionDtl = dtls }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_ProductionSession_Add), tid)); }
    }

    [HttpPost]
    public Task<IActionResult> WA_Map_BlockBySession_Add(MgRQ_Map_BlockBySession? objRQ_Map_BlockBySession, string? strRQ_Map_BlockBySession)
        => AddBlockBySessionAsync(objRQ_Map_BlockBySession, strRQ_Map_BlockBySession, forgive: false, nameof(WA_Map_BlockBySession_Add));

    [HttpPost]
    public Task<IActionResult> WA_Map_BlockBySession_AddForgive(MgRQ_Map_BlockBySession? objRQ_Map_BlockBySession, string? strRQ_Map_BlockBySession)
        => AddBlockBySessionAsync(objRQ_Map_BlockBySession, strRQ_Map_BlockBySession, forgive: true, nameof(WA_Map_BlockBySession_AddForgive));

    private async Task<IActionResult> AddBlockBySessionAsync(MgRQ_Map_BlockBySession? bound, string? strJson, bool forgive, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var raw = strJson ?? rq.strRQ_Map_BlockBySession;
        if (!string.IsNullOrWhiteSpace(raw)) rq = DeserializePreservingOuter(raw, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var mbs = rq.Map_BlockBySession ?? throw new MgBizException(MgErr.BlockBySession_Invalid, "Thiếu đối tượng Map_BlockBySession.");
            var ids = rq.Lst_Map_IDInBlockBySession ?? new();
            if (!forgive && mbs.BlockSize > 0 && ids.Count < mbs.BlockSize)
                throw new MgBizException(MgErr.BlockBySession_Invalid, $"Số lượng tem ({ids.Count}) chưa đủ kích thước Block ({mbs.BlockSize}).");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            if (string.IsNullOrWhiteSpace(mbs.BlockNo)) mbs.BlockNo = await NextSeqAsync("BlockSession", "BLKS");
            if (string.IsNullOrWhiteSpace(mbs.MMSTBSNo)) mbs.MMSTBSNo = await NextSeqAsync("MMSTBSNo", "TBS");
            mbs.Id = 0; mbs.NetworkID = netId; mbs.OrgID = orgId; mbs.FlagForgive = forgive ? "1" : "0";
            mbs.QtyVerified = ids.Count > 0 ? ids.Count : mbs.QtyVerified;
            mbs.LogLUDTimeUTC = now; mbs.LogLUBy = actor;
            Db.MapBlockBySessions.Add(mbs);
            foreach (var it in ids)
            {
                it.Id = 0; it.BlockNo = mbs.BlockNo; it.NetworkID = netId; it.OrgID = orgId; it.FlagActive = "1";
                it.CreateDTimeUTC = now; it.CreateBy = actor; it.LogLUDTimeUTC = now; it.LogLUBy = actor;
                Db.MapIdInBlockBySessions.Add(it);
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Map_BlockBySession = new[] { mbs }, Lst_Map_IDInBlockBySession = ids }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_ModeSupporter_CheckInfo(MgRQ_ModeSupporter? objRQ_ModeSupporter, string? strRQ_ModeSupporter)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_ModeSupporter);
        var pwd = (strRQ_ModeSupporter ?? rq.SupporterPassword ?? rq.ModeSupporter?.SupporterPassword ?? "").Trim();
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var cfgRow = await Db.ModeSupporterConfigs.FirstOrDefaultAsync(x => x.FlagActive == "1" && x.SupporterPassword == pwd);
            if (cfgRow == null)
                throw new MgBizException(MgErr.ModeSupporter_InvalidPassword, "Mật khẩu chế độ kỹ thuật viên hỗ trợ không đúng.");
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), ModeSupporter = cfgRow, Lst_ModeSupporter = new[] { cfgRow } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_ModeSupporter_CheckInfo), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_InvF_FrmOut_Get(MgRQ_InvF_FrmOut? objRQ_InvF_FrmOut)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_FrmOut);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvFFrmOuts.AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.IF_FONo)) q = q.Where(x => x.IF_FONo == rq.IF_FONo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.FOutStatus)) q = q.Where(x => x.FOutStatus == rq.FOutStatus.Trim());
            if (!string.IsNullOrWhiteSpace(rq.FromDTime)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.FromDTime.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.ToDTime)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.ToDTime.Trim() + " 23:59:59") <= 0);
            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            var nos = list.Select(x => x.IF_FONo).ToList();
            var dtls = await Db.InvFFrmOutDtls.Where(d => nos.Contains(d.IF_FONo)).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_FrmOut = list, Lst_InvF_FrmOutDtl = dtls }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_FrmOut_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_InvF_FrmOut_UpdateStatus(MgRQ_InvF_FrmOut? objRQ_InvF_FrmOut, string? strRQ_InvF_FrmOut)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_FrmOut);
        var raw = strRQ_InvF_FrmOut ?? rq.strRQ_InvF_FrmOut;
        if (!string.IsNullOrWhiteSpace(raw)) rq = DeserializePreservingOuter(raw, rq);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var foNo = (rq.IF_FONo ?? rq.InvF_FrmOut?.IF_FONo ?? "").Trim();
            var newStatus = (rq.FOutStatus ?? rq.InvF_FrmOut?.FOutStatus ?? "").Trim();
            if (string.IsNullOrEmpty(foNo) || string.IsNullOrEmpty(newStatus))
                throw new MgBizException(MgErr.FrmOut_InvalidStatus, "Cần nhập đủ IF_FONo và FOutStatus.");
            var doc = await Db.InvFFrmOuts.FirstOrDefaultAsync(x => x.IF_FONo == foNo)
                ?? throw new MgBizException(MgErr.FrmOut_NotFound, $"Không tìm thấy lệnh xuất '{foNo}'.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            doc.FOutStatus = newStatus;
            if (!string.IsNullOrWhiteSpace(rq.InvF_FrmOut?.Remark)) doc.Remark = rq.InvF_FrmOut.Remark;
            doc.LogLUDTimeUTC = now; doc.LogLUBy = actor;
            var dtls = await Db.InvFFrmOutDtls.Where(d => d.IF_FONo == foNo).ToListAsync();
            foreach (var d in dtls) { d.FOutStatusDtl = newStatus; d.LogLUDTimeUTC = now; d.LogLUBy = actor; }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_FrmOut = new[] { doc }, Lst_InvF_FrmOutDtl = dtls }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_FrmOut_UpdateStatus), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InventoryVerifiedID_UpdPrdDTime(MgRQ_Inv_InventoryVerifiedID? objRQ_Inv_InventoryVerifiedID)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InventoryVerifiedID);
        var raw = rq.lst_InventoryVerifiedID ?? rq.strLstInvInventoryVerifiedID;
        if (rq.Lst_Inv_InventoryVerifiedID == null && !string.IsNullOrWhiteSpace(raw))
            rq.Lst_Inv_InventoryVerifiedID = TryDeserialize<List<InvInventoryVerifiedID>>(raw);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var prdTime = (rq.strProductionDTimeUTC ?? rq.ProductionDTimeUTC ?? NowUtcStr()).Trim();
            var items = rq.Lst_Inv_InventoryVerifiedID ?? new();
            if (items.Count == 0 && !string.IsNullOrWhiteSpace(rq.IDNo))
                items.Add(new InvInventoryVerifiedID { IDNo = rq.IDNo });
            if (items.Count == 0) throw new MgBizException(MgErr.InvID_ListEmpty, "Danh sách tem cập nhật ngày sản xuất trống.");

            var now = NowUtcStr();
            var updated = new List<InvInventoryVerifiedID>();
            foreach (var it in items)
            {
                var s = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == it.IDNo.Trim())
                    ?? throw new MgBizException(MgErr.InvID_NotFound, $"Không tìm thấy tem '{it.IDNo}'.");
                s.ProductionDTimeUTC = prdTime;
                s.ProductionDate = prdTime.Length >= 10 ? prdTime[..10] : prdTime;
                s.LogLUDTimeUTC = now; s.LogLUBy = user;
                updated.Add(s);
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inv_InventoryVerifiedID = updated }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InventoryVerifiedID_UpdPrdDTime), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_InvF_BrokenStamp_Get(MgRQ_InvF_BrokenStamp? objRQ_InvF_BrokenStamp)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_BrokenStamp);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvFBrokenStamps.AsQueryable();
            var bsNo = rq.IF_BSNo ?? rq.brokenStampNo;
            if (!string.IsNullOrWhiteSpace(bsNo)) q = q.Where(x => x.IF_BSNo == bsNo.Trim());
            var ws = rq.workShopCode ?? rq.invCode;
            if (!string.IsNullOrWhiteSpace(ws)) q = q.Where(x => x.WorkShopCode == ws.Trim());
            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            var nos = list.Select(x => x.IF_BSNo).ToList();
            var dtls = await Db.InvFBrokenStampDtls.Where(d => nos.Contains(d.IF_BSNo)).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_BrokenStamp = list, Lst_InvF_BrokenStampDtl = dtls }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_BrokenStamp_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_InvF_BrokenStamp_Save(MgRQ_InvF_BrokenStamp? objRQ_InvF_BrokenStamp, string? strRQ_InvF_BrokenStamp)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_BrokenStamp);
        var raw = strRQ_InvF_BrokenStamp ?? rq.strRQ_InvF_BrokenStamp;
        if (!string.IsNullOrWhiteSpace(raw)) rq = DeserializePreservingOuter(raw, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var hdr = rq.InvF_BrokenStamp ?? new InvFBrokenStamp { WorkShopCode = rq.workShopCode ?? rq.invCode ?? "KHO_TONG" };
            var ids = (rq.Lst_InvF_BrokenStampDtl?.Select(d => d.IDNo) ?? rq.Lst_IDNo ?? Enumerable.Empty<string>())
                .Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct().ToList();
            var now = NowUtcStr();
            var no = string.IsNullOrWhiteSpace(hdr.IF_BSNo) ? await NextSeqAsync("IFBSNo", "BS") : hdr.IF_BSNo.Trim();
            var existingBs = await Db.InvFBrokenStamps.FirstOrDefaultAsync(x => x.IF_BSNo == no);

            if (rq.FlagIsDelete == "1")
            {
                if (existingBs != null)
                {
                    Db.InvFBrokenStampDtls.RemoveRange(Db.InvFBrokenStampDtls.Where(x => x.IF_BSNo == no));
                    Db.InvFBrokenStamps.Remove(existingBs);
                    await Db.SaveChangesAsync();
                }
                return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_BrokenStamp = Array.Empty<InvFBrokenStamp>() }));
            }

            if (existingBs != null)
            {
                if (!string.IsNullOrWhiteSpace(hdr.WorkShopCode)) existingBs.WorkShopCode = hdr.WorkShopCode;
                existingBs.QtyVerify = ids.Count > 0 ? ids.Count : (hdr.QtyVerify > 0 ? hdr.QtyVerify : existingBs.QtyVerify);
                existingBs.Qty = hdr.Qty > 0 ? hdr.Qty : existingBs.QtyVerify;
                if (!string.IsNullOrWhiteSpace(hdr.IF_BSStatus)) existingBs.IF_BSStatus = hdr.IF_BSStatus;
                existingBs.LogLUDTimeUTC = now; existingBs.LogLUBy = actor;
                hdr = existingBs;
                Db.InvFBrokenStampDtls.RemoveRange(Db.InvFBrokenStampDtls.Where(x => x.IF_BSNo == no));
            }
            else
            {
                hdr.Id = 0; hdr.IF_BSNo = no; hdr.NetworkID = netId; hdr.OrgID = orgId;
                if (string.IsNullOrWhiteSpace(hdr.WorkShopCode)) hdr.WorkShopCode = rq.workShopCode ?? rq.invCode ?? "KHO_TONG";
                hdr.QtyVerify = ids.Count > 0 ? ids.Count : hdr.QtyVerify;
                if (hdr.Qty <= 0) hdr.Qty = hdr.QtyVerify;
                hdr.IF_BSStatus = string.IsNullOrWhiteSpace(hdr.IF_BSStatus) ? "APPROVE" : hdr.IF_BSStatus;
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor; hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.InvFBrokenStamps.Add(hdr);
            }

            var dtls = new List<InvFBrokenStampDtl>();
            foreach (var idNo in ids)
            {
                var d = new InvFBrokenStampDtl { IF_BSNo = no, OrgID = orgId, IDNo = idNo, NetworkID = netId, LogLUDTimeUTC = now, LogLUBy = actor };
                Db.InvFBrokenStampDtls.Add(d);
                dtls.Add(d);
            }
            if (ids.Count > 0)
            {
                var stamps = await Db.InvInventoryVerifiedIDs.Where(x => ids.Contains(x.IDNo)).ToListAsync();
                foreach (var s in stamps) { s.FlagNG = "1"; s.Status = "NG"; s.LogLUDTimeUTC = now; s.LogLUBy = actor; }
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_BrokenStamp = new[] { hdr }, Lst_InvF_BrokenStampDtl = dtls }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_BrokenStamp_Save), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InventoryBalance_Get(MgRQ_Inv_Balance? objRQ_Inv_InventoryBalance)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InventoryBalance);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvInventoryBalances.Where(x => x.QtyTotalOK > 0);
            if (!string.IsNullOrWhiteSpace(rq.productCode)) q = q.Where(x => x.ProductCode == rq.productCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.invCode)) q = q.Where(x => x.InvCode == rq.invCode.Trim());
            var list = await q.OrderBy(x => x.InvCode).ThenBy(x => x.ProductCode).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inv_InventoryBalance = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InventoryBalance_Get), tid)); }
    }
}
