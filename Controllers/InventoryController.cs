using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 InventoryController.cs — 42/42 action POST kiểm kho / nhập xuất / điều chuyển / báo cáo tồn kho qua MobileGate.
/// Nguồn canonical: D:\idocNet\2019.9.MobileGate\Dev\V10\idN.MobileGate.Biz.Web\Controllers\InventoryController.cs (6.865 dòng).
/// </summary>
public class InventoryController(AppDbContext db, IConfiguration cfg) : MgApiControllerBase(db, cfg)
{
    private const string CtrlName = "InventoryController";

    // ─── Trang quản trị / tra cứu trực quan Razor View ───
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? status, string? invCode)
    {
        var qIn = Db.InvFInventoryIns.AsQueryable();
        var qOut = Db.InvFInventoryOuts.AsQueryable();
        var qAud = Db.InvFInvAudits.AsQueryable();
        var qMo = Db.InvFMoveOrds.AsQueryable();
        var qBal = Db.InvInventoryBalances.AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qIn = qIn.Where(x => EF.Functions.Like(x.IF_InvInNo, kw) || EF.Functions.Like(x.Remark, kw) || EF.Functions.Like(x.CustomerCode, kw));
            qOut = qOut.Where(x => EF.Functions.Like(x.IF_InvOutNo, kw) || EF.Functions.Like(x.Remark, kw) || EF.Functions.Like(x.CustomerCode, kw));
            qAud = qAud.Where(x => EF.Functions.Like(x.IF_InvAudNo, kw) || EF.Functions.Like(x.Remark, kw));
            qMo = qMo.Where(x => EF.Functions.Like(x.IF_MONo, kw) || EF.Functions.Like(x.Remark, kw));
            qBal = qBal.Where(x => EF.Functions.Like(x.ProductCode, kw) || EF.Functions.Like(x.InvCode, kw));
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            qIn = qIn.Where(x => x.IF_InvInStatus == st);
            qOut = qOut.Where(x => x.IF_InvOutStatus == st);
            qAud = qAud.Where(x => x.IF_InvAuditStatus == st);
            qMo = qMo.Where(x => x.IF_MOStatus == st);
        }
        if (!string.IsNullOrWhiteSpace(invCode))
        {
            var ic = invCode.Trim();
            qIn = qIn.Where(x => x.InvCodeIn == ic);
            qOut = qOut.Where(x => x.InvCodeOut == ic);
            qAud = qAud.Where(x => x.InvCodeAudit == ic);
            qMo = qMo.Where(x => x.InvCodeOut == ic || x.InvCodeIn == ic);
            qBal = qBal.Where(x => x.InvCode == ic);
        }

        ViewBag.Q = q ?? "";
        ViewBag.Status = status ?? "";
        ViewBag.InvCode = invCode ?? "";
        ViewBag.Ins = await qIn.OrderByDescending(x => x.Id).Take(30).ToListAsync();
        ViewBag.Outs = await qOut.OrderByDescending(x => x.Id).Take(30).ToListAsync();
        ViewBag.Audits = await qAud.OrderByDescending(x => x.Id).Take(30).ToListAsync();
        ViewBag.Moves = await qMo.OrderByDescending(x => x.Id).Take(30).ToListAsync();
        ViewBag.Balances = await qBal.OrderBy(x => x.InvCode).ThenBy(x => x.ProductCode).Take(50).ToListAsync();
        ViewBag.Warehouses = await Db.MstInventories.OrderBy(x => x.InvCode).ToListAsync();
        ViewBag.Products = await Db.MstProducts.OrderBy(x => x.ProductCode).ToListAsync();
        return View();
    }

    // ========================================================================
    // 1. WA_InvF_InventoryIn_Get (InventoryController.cs:31)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_InvF_InventoryIn_Get(MgRQ_InvF_InventoryIn? objRQ_InvF_InventoryIn)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_InventoryIn);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvFInventoryIns.AsQueryable();

            if (!string.IsNullOrWhiteSpace(rq.invInNo))
                q = q.Where(x => x.IF_InvInNo == rq.invInNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.customerCode))
                q = q.Where(x => x.CustomerCode == rq.customerCode.Trim());
            var statuses = SplitStatusList(rq.invInStatus);
            if (statuses.Count > 0)
                q = q.Where(x => statuses.Contains(x.IF_InvInStatus));
            if (!string.IsNullOrWhiteSpace(rq.datefrom))
                q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.datefrom.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.dateto))
                q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.dateto.Trim() + " 23:59:59") <= 0);

            if (!string.IsNullOrWhiteSpace(rq.productKeyword))
            {
                var kw = $"%{rq.productKeyword.Trim()}%";
                var nos = await Db.InvFInventoryInDtls
                    .Where(d => EF.Functions.Like(d.mp_ProductCodeUser, kw) || EF.Functions.Like(d.mp_ProductName, kw) || EF.Functions.Like(d.ProductCode, kw))
                    .Select(d => d.IF_InvInNo).Distinct().ToListAsync();
                q = q.Where(x => nos.Contains(x.IF_InvInNo));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var inNos = list.Select(x => x.IF_InvInNo).ToList();

            var rt = new MgRT_InvF_InventoryIn
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_InvF_InventoryIn = list,
                Lst_InvF_InventoryInDtl = await Db.InvFInventoryInDtls.Where(x => inNos.Contains(x.IF_InvInNo)).ToListAsync(),
                Lst_InvF_InventoryInInstLot = await Db.InvFInventoryInInstLots.Where(x => inNos.Contains(x.IF_InvInNo)).ToListAsync(),
                Lst_InvF_InventoryInInstSerial = await Db.InvFInventoryInInstSerials.Where(x => inNos.Contains(x.IF_InvInNo)).ToListAsync(),
                Lst_InvF_InventoryInQR = await Db.InvFInventoryInQRs.Where(x => inNos.Contains(x.IF_InvInNo)).ToListAsync()
            };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InventoryIn_Get), tid)); }
    }

    // ========================================================================
    // 2. WA_InvF_InventoryIn_GetByIF_InvInNo (InventoryController.cs:223)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_InvF_InventoryIn_GetByIF_InvInNo(MgRQ_InvF_InventoryIn? objRQ_InvF_InventoryIn)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_InventoryIn);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var no = (rq.invInNo ?? rq.InvF_InventoryIn?.IF_InvInNo ?? "").Trim();
            if (string.IsNullOrEmpty(no))
                throw new MgBizException(MgErr.InvF_InventoryIn_InvalidInput, "Thiếu mã phiếu nhập kho (invInNo).");

            var list = await Db.InvFInventoryIns.Where(x => x.IF_InvInNo == no).ToListAsync();
            var rt = new MgRT_InvF_InventoryIn
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = list.Count, MyTotal = list.Count },
                Lst_InvF_InventoryIn = list,
                Lst_InvF_InventoryInDtl = await Db.InvFInventoryInDtls.Where(x => x.IF_InvInNo == no).ToListAsync(),
                Lst_InvF_InventoryInInstLot = await Db.InvFInventoryInInstLots.Where(x => x.IF_InvInNo == no).ToListAsync(),
                Lst_InvF_InventoryInInstSerial = await Db.InvFInventoryInInstSerials.Where(x => x.IF_InvInNo == no).ToListAsync(),
                Lst_InvF_InventoryInQR = await Db.InvFInventoryInQRs.Where(x => x.IF_InvInNo == no).ToListAsync()
            };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InventoryIn_GetByIF_InvInNo), tid)); }
    }

    // ========================================================================
    // 3. WA_InvF_InventoryIn_Appr (InventoryController.cs:378)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_InvF_InventoryIn_Appr(string? invInNo, string? remark, string? WAUserCode)
    {
        var body = await ReadRequestOrBoundAsync<MgRQ_InvF_InventoryIn>(null);
        invInNo ??= body.invInNo ?? body.InvF_InventoryIn?.IF_InvInNo;
        remark ??= body.InvF_InventoryIn?.Remark;
        WAUserCode ??= body.WAUserCode;

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(body.GwUserCode, body.GwPassword);
            var no = (invInNo ?? "").Trim();
            if (string.IsNullOrEmpty(no))
                throw new MgBizException(MgErr.InvF_InventoryIn_InvalidInput, "Thiếu mã phiếu nhập kho (invInNo).");

            var doc = await Db.InvFInventoryIns.FirstOrDefaultAsync(x => x.IF_InvInNo == no)
                ?? throw new MgBizException(MgErr.InvF_InventoryIn_NotFound, $"Không tìm thấy phiếu nhập kho '{no}'.", ("IF_InvInNo", no));

            if (doc.IF_InvInStatus != "PENDING")
                throw new MgBizException(MgErr.InvF_InventoryIn_InvalidStatus, $"Phiếu nhập '{no}' đang ở trạng thái '{doc.IF_InvInStatus}', chỉ được duyệt phiếu PENDING.", ("IF_InvInStatus", doc.IF_InvInStatus));

            var actor = string.IsNullOrWhiteSpace(WAUserCode) ? user : WAUserCode.Trim();
            var now = NowUtcStr();
            doc.IF_InvInStatus = "APPROVE";
            doc.ApprDTimeUTC = now;
            doc.ApprBy = actor;
            if (!string.IsNullOrWhiteSpace(remark)) doc.Remark = remark.Trim();
            doc.LogLUDTimeUTC = now;
            doc.LogLUBy = actor;

            var dtls = await Db.InvFInventoryInDtls.Where(x => x.IF_InvInNo == no).ToListAsync();
            foreach (var d in dtls)
            {
                d.IF_InvInStatusDtl = "APPROVE";
                d.LogLUDTimeUTC = now;
                d.LogLUBy = actor;
                var invCode = string.IsNullOrWhiteSpace(d.InvCodeInActual) ? doc.InvCodeIn : d.InvCodeInActual;
                await AdjustBalanceAsync(invCode, d.ProductCode, d.Qty, netId, orgId, actor);
            }

            var lots = await Db.InvFInventoryInInstLots.Where(x => x.IF_InvInNo == no).ToListAsync();
            foreach (var l in lots)
            {
                l.IF_InvInILStatus = "APPROVE";
                var invCode = string.IsNullOrWhiteSpace(l.InvCodeInActual) ? doc.InvCodeIn : l.InvCodeInActual;
                await AdjustBalanceLotAsync(invCode, l.ProductCode, l.ProductLotNo, l.Qty, l.ProductionDate, l.ExpiredDate, netId, orgId, actor);
            }

            var serials = await Db.InvFInventoryInInstSerials.Where(x => x.IF_InvInNo == no).ToListAsync();
            foreach (var s in serials)
            {
                s.IF_InvInISStatus = "APPROVE";
                var invCode = string.IsNullOrWhiteSpace(s.InvCodeInActual) ? doc.InvCodeIn : s.InvCodeInActual;
                if (!await Db.InvInventoryBalanceSerials.AnyAsync(x => x.SerialNo == s.SerialNo))
                {
                    Db.InvInventoryBalanceSerials.Add(new InvInventoryBalanceSerial
                    {
                        OrgID = orgId, NetworkID = netId, InvCode = invCode, ProductCode = s.ProductCode,
                        SerialNo = s.SerialNo, RefNo_Type = "INVIN", RefNo_PK = no, BlockStatus = "0", FlagNG = "0",
                        LogLUDTimeUTC = now, LogLUBy = actor
                    });
                }
            }

            await Db.SaveChangesAsync();
            var rt = new MgRT_InvF_InventoryIn { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_InventoryIn = new() { doc }, Lst_InvF_InventoryInDtl = dtls };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InventoryIn_Appr), tid)); }
    }

    // ========================================================================
    // 4. WA_InvF_InventoryIn_Cancel (InventoryController.cs:538)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_InvF_InventoryIn_Cancel(string? invInNo, string? WAUserCode)
    {
        var body = await ReadRequestOrBoundAsync<MgRQ_InvF_InventoryIn>(null);
        invInNo ??= body.invInNo ?? body.InvF_InventoryIn?.IF_InvInNo;
        WAUserCode ??= body.WAUserCode;

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(body.GwUserCode, body.GwPassword);
            var no = (invInNo ?? "").Trim();
            if (string.IsNullOrEmpty(no))
                throw new MgBizException(MgErr.InvF_InventoryIn_InvalidInput, "Thiếu mã phiếu nhập kho (invInNo).");

            var doc = await Db.InvFInventoryIns.FirstOrDefaultAsync(x => x.IF_InvInNo == no)
                ?? throw new MgBizException(MgErr.InvF_InventoryIn_NotFound, $"Không tìm thấy phiếu nhập kho '{no}'.", ("IF_InvInNo", no));

            if (doc.IF_InvInStatus != "PENDING")
                throw new MgBizException(MgErr.InvF_InventoryIn_InvalidStatus, $"Không thể hủy phiếu nhập ở trạng thái '{doc.IF_InvInStatus}'.");

            var actor = string.IsNullOrWhiteSpace(WAUserCode) ? user : WAUserCode.Trim();
            var now = NowUtcStr();
            doc.IF_InvInStatus = "CANCEL";
            doc.LUDTimeUTC = now;
            doc.LUBy = actor;
            doc.LogLUDTimeUTC = now;
            doc.LogLUBy = actor;

            var dtls = await Db.InvFInventoryInDtls.Where(x => x.IF_InvInNo == no).ToListAsync();
            foreach (var d in dtls) { d.IF_InvInStatusDtl = "CANCEL"; d.LogLUDTimeUTC = now; d.LogLUBy = actor; }
            await Db.SaveChangesAsync();

            var rt = new MgRT_InvF_InventoryIn { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_InventoryIn = new() { doc }, Lst_InvF_InventoryInDtl = dtls };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InventoryIn_Cancel), tid)); }
    }

    // ========================================================================
    // 5. WA_InvF_InventoryIn_Save (InventoryController.cs:696)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_InvF_InventoryIn_Save(MgRQ_InvF_InventoryIn? objRQ_InvF_InventoryIn, string? inventoryIn)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_InventoryIn);
        if (!string.IsNullOrWhiteSpace(inventoryIn))
            rq = DeserializePreservingOuter(inventoryIn, rq);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var hdr = rq.InvF_InventoryIn ?? throw new MgBizException(MgErr.InvF_InventoryIn_InvalidInput, "Thiếu đối tượng InvF_InventoryIn.");
            if (rq.FlagIsDelete == "1" && !string.IsNullOrWhiteSpace(hdr.IF_InvInNo))
            {
                var delNo = hdr.IF_InvInNo.Trim();
                var delDoc = await Db.InvFInventoryIns.FirstOrDefaultAsync(x => x.IF_InvInNo == delNo)
                    ?? throw new MgBizException(MgErr.InvF_InventoryIn_NotFound, $"Không tìm thấy phiếu nhập '{delNo}'.");
                if (delDoc.IF_InvInStatus != "PENDING")
                    throw new MgBizException(MgErr.InvF_InventoryIn_InvalidStatus, $"Chỉ được xóa phiếu nhập PENDING (hiện tại: '{delDoc.IF_InvInStatus}').");
                Db.InvFInventoryInDtls.RemoveRange(Db.InvFInventoryInDtls.Where(x => x.IF_InvInNo == delNo));
                Db.InvFInventoryInInstLots.RemoveRange(Db.InvFInventoryInInstLots.Where(x => x.IF_InvInNo == delNo));
                Db.InvFInventoryInInstSerials.RemoveRange(Db.InvFInventoryInInstSerials.Where(x => x.IF_InvInNo == delNo));
                Db.InvFInventoryInQRs.RemoveRange(Db.InvFInventoryInQRs.Where(x => x.IF_InvInNo == delNo));
                Db.InvFInventoryIns.Remove(delDoc);
                await Db.SaveChangesAsync();
                return PascalJson(BuildOkEntry(new MgRT_InvF_InventoryIn { c_K_DT_Sys = BuildSysInfo(tid, "DELETED"), Lst_InvF_InventoryIn = new() { delDoc } }));
            }

            if (string.IsNullOrWhiteSpace(hdr.InvCodeIn))
                throw new MgBizException(MgErr.InvF_InventoryIn_InvalidInput, "Thiếu mã kho nhập (InvCodeIn).");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var no = string.IsNullOrWhiteSpace(hdr.IF_InvInNo)
                ? await NextSeqAsync("IFInvInNo", "IFIN")
                : hdr.IF_InvInNo.Trim();

            var existing = await Db.InvFInventoryIns.FirstOrDefaultAsync(x => x.IF_InvInNo == no);
            if (existing != null)
            {
                if (existing.IF_InvInStatus != "PENDING")
                    throw new MgBizException(MgErr.InvF_InventoryIn_InvalidStatus, $"Phiếu nhập '{no}' đang ở trạng thái '{existing.IF_InvInStatus}', không thể cập nhật.");
                existing.InvInType = string.IsNullOrWhiteSpace(hdr.InvInType) ? existing.InvInType : hdr.InvInType;
                existing.InvCodeIn = hdr.InvCodeIn;
                if (!string.IsNullOrEmpty(hdr.IF_InvAudNo)) existing.IF_InvAudNo = hdr.IF_InvAudNo;
                if (!string.IsNullOrEmpty(hdr.CustomerCode)) existing.CustomerCode = hdr.CustomerCode;
                if (!string.IsNullOrEmpty(hdr.InvoiceNo)) existing.InvoiceNo = hdr.InvoiceNo;
                if (!string.IsNullOrEmpty(hdr.OrderNoSys)) existing.OrderNoSys = hdr.OrderNoSys;
                if (!string.IsNullOrEmpty(hdr.OrderNo)) existing.OrderNo = hdr.OrderNo;
                if (!string.IsNullOrEmpty(hdr.OrderType)) existing.OrderType = hdr.OrderType;
                if (!string.IsNullOrEmpty(hdr.InvInDesc)) existing.InvInDesc = hdr.InvInDesc;
                if (!string.IsNullOrEmpty(hdr.AreaCode)) existing.AreaCode = hdr.AreaCode;
                if (!string.IsNullOrEmpty(hdr.FlagIn_Out)) existing.FlagIn_Out = hdr.FlagIn_Out;
                if (!string.IsNullOrEmpty(hdr.RefNo)) existing.RefNo = hdr.RefNo;
                if (!string.IsNullOrEmpty(hdr.RefNoSys)) existing.RefNoSys = hdr.RefNoSys;
                if (!string.IsNullOrEmpty(hdr.RefType)) existing.RefType = hdr.RefType;
                if (!string.IsNullOrEmpty(hdr.UserDeliver)) existing.UserDeliver = hdr.UserDeliver;
                if (!string.IsNullOrEmpty(hdr.Remark)) existing.Remark = hdr.Remark;
                if (!string.IsNullOrEmpty(hdr.FlagQR)) existing.FlagQR = hdr.FlagQR;
                if (!string.IsNullOrEmpty(hdr.InvFCFInCode01)) existing.InvFCFInCode01 = hdr.InvFCFInCode01;
                if (!string.IsNullOrEmpty(hdr.InvFCFInCode02)) existing.InvFCFInCode02 = hdr.InvFCFInCode02;
                if (!string.IsNullOrEmpty(hdr.InvFCFInCode03)) existing.InvFCFInCode03 = hdr.InvFCFInCode03;
                if (!string.IsNullOrEmpty(hdr.InvFCFInCode04)) existing.InvFCFInCode04 = hdr.InvFCFInCode04;
                if (!string.IsNullOrEmpty(hdr.InvFCFInCode05)) existing.InvFCFInCode05 = hdr.InvFCFInCode05;
                if (!string.IsNullOrEmpty(hdr.InvFCFInCode06)) existing.InvFCFInCode06 = hdr.InvFCFInCode06;
                if (!string.IsNullOrEmpty(hdr.InvFCFInCode07)) existing.InvFCFInCode07 = hdr.InvFCFInCode07;
                if (!string.IsNullOrEmpty(hdr.InvFCFInCode08)) existing.InvFCFInCode08 = hdr.InvFCFInCode08;
                if (!string.IsNullOrEmpty(hdr.InvFCFInCode09)) existing.InvFCFInCode09 = hdr.InvFCFInCode09;
                if (!string.IsNullOrEmpty(hdr.InvFCFInCode10)) existing.InvFCFInCode10 = hdr.InvFCFInCode10;
                if (!string.IsNullOrEmpty(hdr.mct_CustomerCode)) existing.mct_CustomerCode = hdr.mct_CustomerCode;
                if (!string.IsNullOrEmpty(hdr.mct_CustomerName)) existing.mct_CustomerName = hdr.mct_CustomerName;
                if (!string.IsNullOrEmpty(hdr.mii_InvCode)) existing.mii_InvCode = hdr.mii_InvCode;
                if (!string.IsNullOrEmpty(hdr.mii_InvName)) existing.mii_InvName = hdr.mii_InvName;
                existing.LUDTimeUTC = now;
                existing.LUBy = actor;
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
                hdr = existing;

                if (rq.Lst_InvF_InventoryInDtl != null)
                    Db.InvFInventoryInDtls.RemoveRange(Db.InvFInventoryInDtls.Where(x => x.IF_InvInNo == no));
                if (rq.Lst_InvF_InventoryInInstLot != null)
                    Db.InvFInventoryInInstLots.RemoveRange(Db.InvFInventoryInInstLots.Where(x => x.IF_InvInNo == no));
                if (rq.Lst_InvF_InventoryInInstSerial != null)
                    Db.InvFInventoryInInstSerials.RemoveRange(Db.InvFInventoryInInstSerials.Where(x => x.IF_InvInNo == no));
                if (rq.Lst_InvF_InventoryInQR != null)
                    Db.InvFInventoryInQRs.RemoveRange(Db.InvFInventoryInQRs.Where(x => x.IF_InvInNo == no));
            }
            else
            {
                hdr.IF_InvInNo = no;
                hdr.NetworkID = string.IsNullOrWhiteSpace(hdr.NetworkID) ? netId : hdr.NetworkID;
                hdr.OrgID = string.IsNullOrWhiteSpace(hdr.OrgID) ? orgId : hdr.OrgID;
                hdr.IF_InvInStatus = "PENDING";
                hdr.CreateDTimeUTC = now;
                hdr.CreateBy = actor;
                hdr.LogLUDTimeUTC = now;
                hdr.LogLUBy = actor;
                Db.InvFInventoryIns.Add(hdr);
            }

            double totalVal = 0, totalDesc = 0;
            var dtls = rq.Lst_InvF_InventoryInDtl ?? new();
            foreach (var d in dtls)
            {
                d.Id = 0;
                d.IF_InvInNo = no;
                d.NetworkID = hdr.NetworkID;
                d.InvCodeInActual = string.IsNullOrWhiteSpace(d.InvCodeInActual) ? hdr.InvCodeIn : d.InvCodeInActual;
                d.ValInvIn = d.ValInvIn > 0 ? d.ValInvIn : d.Qty * d.UPIn;
                d.ValInDesc = d.ValInDesc > 0 ? d.ValInDesc : d.Qty * d.UPInDesc;
                d.ValInAfterDesc = d.ValInvIn - d.ValInDesc;
                d.IF_InvInStatusDtl = "PENDING";
                d.LogLUDTimeUTC = now;
                d.LogLUBy = actor;
                totalVal += d.ValInvIn;
                totalDesc += d.ValInDesc;
                Db.InvFInventoryInDtls.Add(d);
            }
            if (dtls.Count > 0)
            {
                hdr.TotalValIn = totalVal;
                hdr.TotalValInDesc = totalDesc;
                hdr.TotalValInAfterDesc = totalVal - totalDesc;
            }

            foreach (var l in rq.Lst_InvF_InventoryInInstLot ?? new())
            {
                l.Id = 0; l.IF_InvInNo = no; l.NetworkID = hdr.NetworkID;
                l.InvCodeInActual = string.IsNullOrWhiteSpace(l.InvCodeInActual) ? hdr.InvCodeIn : l.InvCodeInActual;
                l.IF_InvInILStatus = "PENDING"; l.LogLUDTimeUTC = now; l.LogLUBy = actor;
                Db.InvFInventoryInInstLots.Add(l);
            }
            foreach (var s in rq.Lst_InvF_InventoryInInstSerial ?? new())
            {
                s.Id = 0; s.IF_InvInNo = no; s.NetworkID = hdr.NetworkID;
                s.InvCodeInActual = string.IsNullOrWhiteSpace(s.InvCodeInActual) ? hdr.InvCodeIn : s.InvCodeInActual;
                s.IF_InvInISStatus = "PENDING"; s.LogLUDTimeUTC = now; s.LogLUBy = actor;
                Db.InvFInventoryInInstSerials.Add(s);
            }
            foreach (var q in rq.Lst_InvF_InventoryInQR ?? new())
            {
                q.Id = 0; q.IF_InvInNo = no; q.NetworkID = hdr.NetworkID; q.LogLUDTimeUTC = now; q.LogLUBy = actor;
                Db.InvFInventoryInQRs.Add(q);
            }

            await Db.SaveChangesAsync();
            var rt = new MgRT_InvF_InventoryIn
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_InvF_InventoryIn = new() { hdr },
                Lst_InvF_InventoryInDtl = dtls
            };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InventoryIn_Save), tid)); }
    }

    // ========================================================================
    // 6. WA_InvF_InventoryIn_Delete (InventoryController.cs:854)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_InvF_InventoryIn_Delete(string? invInNo, string? WAUserCode)
    {
        var body = await ReadRequestOrBoundAsync<MgRQ_InvF_InventoryIn>(null);
        invInNo ??= body.invInNo ?? body.InvF_InventoryIn?.IF_InvInNo;

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(body.GwUserCode, body.GwPassword);
            var no = (invInNo ?? "").Trim();
            if (string.IsNullOrEmpty(no))
                throw new MgBizException(MgErr.InvF_InventoryIn_InvalidInput, "Thiếu mã phiếu nhập kho (invInNo).");

            var doc = await Db.InvFInventoryIns.FirstOrDefaultAsync(x => x.IF_InvInNo == no)
                ?? throw new MgBizException(MgErr.InvF_InventoryIn_NotFound, $"Không tìm thấy phiếu nhập kho '{no}'.");
            if (doc.IF_InvInStatus != "PENDING")
                throw new MgBizException(MgErr.InvF_InventoryIn_InvalidStatus, $"Chỉ được xóa phiếu nhập PENDING (hiện tại: '{doc.IF_InvInStatus}').");

            Db.InvFInventoryInDtls.RemoveRange(Db.InvFInventoryInDtls.Where(x => x.IF_InvInNo == no));
            Db.InvFInventoryInInstLots.RemoveRange(Db.InvFInventoryInInstLots.Where(x => x.IF_InvInNo == no));
            Db.InvFInventoryInInstSerials.RemoveRange(Db.InvFInventoryInInstSerials.Where(x => x.IF_InvInNo == no));
            Db.InvFInventoryInQRs.RemoveRange(Db.InvFInventoryInQRs.Where(x => x.IF_InvInNo == no));
            Db.InvFInventoryIns.Remove(doc);
            await Db.SaveChangesAsync();

            var rt = new MgRT_InvF_InventoryIn { c_K_DT_Sys = BuildSysInfo(tid, $"Deleted {no}") };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InventoryIn_Delete), tid)); }
    }

    // ========================================================================
    // 7. WA_Mst_Inventory_Get (InventoryController.cs:1012)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Mst_Inventory_Get(MgRQ_Mst_Inventory? objRQ_Mst_Inventory)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Inventory);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstInventories.AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.FlagActive))
                q = q.Where(x => x.FlagActive == rq.FlagActive.Trim());
            if (!string.IsNullOrWhiteSpace(rq.invCode))
                q = q.Where(x => EF.Functions.Like(x.InvBUPattern, $"%{rq.invCode.Trim()}%") || x.InvCode == rq.invCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.flagInOut))
                q = q.Where(x => x.FlagIn_Out == rq.flagInOut.Trim());
            if (!string.IsNullOrWhiteSpace(rq.invKeyword))
            {
                var kw = $"%{rq.invKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.InvCode, kw) || EF.Functions.Like(x.InvName, kw));
            }
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.InvCode).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_Inventory = list
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_Inventory_Get), tid)); }
    }

    // ========================================================================
    // 8. WA_InvF_InventoryOut_Save (InventoryController.cs:1193)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_InvF_InventoryOut_Save(MgRQ_InvF_InventoryOut? objRQ_InvF_InventoryOut, string? inventoryOut)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_InventoryOut);
        if (!string.IsNullOrWhiteSpace(inventoryOut))
            rq = DeserializePreservingOuter(inventoryOut, rq);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var hdr = rq.InvF_InventoryOut ?? throw new MgBizException(MgErr.InvF_InventoryOut_InvalidInput, "Thiếu đối tượng InvF_InventoryOut.");
            if (rq.FlagIsDelete == "1" && !string.IsNullOrWhiteSpace(hdr.IF_InvOutNo))
            {
                var delNo = hdr.IF_InvOutNo.Trim();
                var delDoc = await Db.InvFInventoryOuts.FirstOrDefaultAsync(x => x.IF_InvOutNo == delNo)
                    ?? throw new MgBizException(MgErr.InvF_InventoryOut_NotFound, $"Không tìm thấy phiếu xuất '{delNo}'.");
                if (delDoc.IF_InvOutStatus != "PENDING")
                    throw new MgBizException(MgErr.InvF_InventoryOut_InvalidStatus, $"Chỉ được xóa phiếu xuất PENDING (hiện tại: '{delDoc.IF_InvOutStatus}').");
                Db.InvFInventoryOutDtls.RemoveRange(Db.InvFInventoryOutDtls.Where(x => x.IF_InvOutNo == delNo));
                Db.InvFInventoryOutInstLots.RemoveRange(Db.InvFInventoryOutInstLots.Where(x => x.IF_InvOutNo == delNo));
                Db.InvFInventoryOutInstSerials.RemoveRange(Db.InvFInventoryOutInstSerials.Where(x => x.IF_InvOutNo == delNo));
                Db.InvFInventoryOutQRs.RemoveRange(Db.InvFInventoryOutQRs.Where(x => x.IF_InvOutNo == delNo));
                Db.InvFInventoryOuts.Remove(delDoc);
                await Db.SaveChangesAsync();
                return PascalJson(BuildOkEntry(new MgRT_InvF_InventoryOut { c_K_DT_Sys = BuildSysInfo(tid, "DELETED"), Lst_InvF_InventoryOut = new() { delDoc } }));
            }

            if (string.IsNullOrWhiteSpace(hdr.InvCodeOut))
                throw new MgBizException(MgErr.InvF_InventoryOut_InvalidInput, "Thiếu mã kho xuất (InvCodeOut).");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var no = string.IsNullOrWhiteSpace(hdr.IF_InvOutNo)
                ? await NextSeqAsync("IFInvOutNo", "IFOUT")
                : hdr.IF_InvOutNo.Trim();

            var existing = await Db.InvFInventoryOuts.FirstOrDefaultAsync(x => x.IF_InvOutNo == no);
            if (existing != null)
            {
                if (existing.IF_InvOutStatus != "PENDING")
                    throw new MgBizException(MgErr.InvF_InventoryOut_InvalidStatus, $"Phiếu xuất '{no}' đang ở trạng thái '{existing.IF_InvOutStatus}', không thể cập nhật.");
                existing.InvOutType = string.IsNullOrWhiteSpace(hdr.InvOutType) ? existing.InvOutType : hdr.InvOutType;
                existing.InvCodeOut = hdr.InvCodeOut;
                if (!string.IsNullOrEmpty(hdr.CustomerCode)) existing.CustomerCode = hdr.CustomerCode;
                if (!string.IsNullOrEmpty(hdr.CustomerName)) existing.CustomerName = hdr.CustomerName;
                if (!string.IsNullOrEmpty(hdr.OrderNoSys)) existing.OrderNoSys = hdr.OrderNoSys;
                if (!string.IsNullOrEmpty(hdr.OrderNo)) existing.OrderNo = hdr.OrderNo;
                if (!string.IsNullOrEmpty(hdr.OrderType)) existing.OrderType = hdr.OrderType;
                if (!string.IsNullOrEmpty(hdr.InvOutDesc)) existing.InvOutDesc = hdr.InvOutDesc;
                if (!string.IsNullOrEmpty(hdr.AreaCode)) existing.AreaCode = hdr.AreaCode;
                if (!string.IsNullOrEmpty(hdr.RefNo)) existing.RefNo = hdr.RefNo;
                if (!string.IsNullOrEmpty(hdr.RefNoSys)) existing.RefNoSys = hdr.RefNoSys;
                if (!string.IsNullOrEmpty(hdr.RefType)) existing.RefType = hdr.RefType;
                if (!string.IsNullOrEmpty(hdr.UseReceive)) existing.UseReceive = hdr.UseReceive;
                if (!string.IsNullOrEmpty(hdr.Remark)) existing.Remark = hdr.Remark;
                if (!string.IsNullOrEmpty(hdr.FlagQR)) existing.FlagQR = hdr.FlagQR;
                if (!string.IsNullOrEmpty(hdr.ProfileStatus)) existing.ProfileStatus = hdr.ProfileStatus;
                if (!string.IsNullOrEmpty(hdr.ShippingCustomerCode)) existing.ShippingCustomerCode = hdr.ShippingCustomerCode;
                if (!string.IsNullOrEmpty(hdr.ShippingCustomerName)) existing.ShippingCustomerName = hdr.ShippingCustomerName;
                if (!string.IsNullOrEmpty(hdr.ShippingAreaCode)) existing.ShippingAreaCode = hdr.ShippingAreaCode;
                if (!string.IsNullOrEmpty(hdr.PlateNo)) existing.PlateNo = hdr.PlateNo;
                if (!string.IsNullOrEmpty(hdr.DriverName)) existing.DriverName = hdr.DriverName;
                if (!string.IsNullOrEmpty(hdr.DriverPhoneNo)) existing.DriverPhoneNo = hdr.DriverPhoneNo;
                if (!string.IsNullOrEmpty(hdr.InvFCFOutCode01)) existing.InvFCFOutCode01 = hdr.InvFCFOutCode01;
                if (!string.IsNullOrEmpty(hdr.InvFCFOutCode02)) existing.InvFCFOutCode02 = hdr.InvFCFOutCode02;
                if (!string.IsNullOrEmpty(hdr.InvFCFOutCode03)) existing.InvFCFOutCode03 = hdr.InvFCFOutCode03;
                if (!string.IsNullOrEmpty(hdr.InvFCFOutCode04)) existing.InvFCFOutCode04 = hdr.InvFCFOutCode04;
                if (!string.IsNullOrEmpty(hdr.InvFCFOutCode05)) existing.InvFCFOutCode05 = hdr.InvFCFOutCode05;
                if (!string.IsNullOrEmpty(hdr.InvFCFOutCode06)) existing.InvFCFOutCode06 = hdr.InvFCFOutCode06;
                if (!string.IsNullOrEmpty(hdr.InvFCFOutCode07)) existing.InvFCFOutCode07 = hdr.InvFCFOutCode07;
                if (!string.IsNullOrEmpty(hdr.InvFCFOutCode08)) existing.InvFCFOutCode08 = hdr.InvFCFOutCode08;
                if (!string.IsNullOrEmpty(hdr.InvFCFOutCode09)) existing.InvFCFOutCode09 = hdr.InvFCFOutCode09;
                if (!string.IsNullOrEmpty(hdr.InvFCFOutCode10)) existing.InvFCFOutCode10 = hdr.InvFCFOutCode10;
                if (!string.IsNullOrEmpty(hdr.mct_CustomerCode)) existing.mct_CustomerCode = hdr.mct_CustomerCode;
                if (!string.IsNullOrEmpty(hdr.mct_CustomerName)) existing.mct_CustomerName = hdr.mct_CustomerName;
                if (!string.IsNullOrEmpty(hdr.mii_InvCode)) existing.mii_InvCode = hdr.mii_InvCode;
                if (!string.IsNullOrEmpty(hdr.mii_InvName)) existing.mii_InvName = hdr.mii_InvName;
                existing.LUDTimeUTC = now; existing.LUBy = actor; existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
                hdr = existing;

                if (rq.Lst_InvF_InventoryOutDtl != null)
                    Db.InvFInventoryOutDtls.RemoveRange(Db.InvFInventoryOutDtls.Where(x => x.IF_InvOutNo == no));
                if (rq.Lst_InvF_InventoryOutInstLot != null)
                    Db.InvFInventoryOutInstLots.RemoveRange(Db.InvFInventoryOutInstLots.Where(x => x.IF_InvOutNo == no));
                if (rq.Lst_InvF_InventoryOutInstSerial != null)
                    Db.InvFInventoryOutInstSerials.RemoveRange(Db.InvFInventoryOutInstSerials.Where(x => x.IF_InvOutNo == no));
                if (rq.Lst_InvF_InventoryOutQR != null)
                    Db.InvFInventoryOutQRs.RemoveRange(Db.InvFInventoryOutQRs.Where(x => x.IF_InvOutNo == no));
            }
            else
            {
                hdr.IF_InvOutNo = no;
                hdr.NetworkID = string.IsNullOrWhiteSpace(hdr.NetworkID) ? netId : hdr.NetworkID;
                hdr.OrgID = string.IsNullOrWhiteSpace(hdr.OrgID) ? orgId : hdr.OrgID;
                hdr.IF_InvOutStatus = "PENDING";
                hdr.ProfileStatus = string.IsNullOrWhiteSpace(hdr.ProfileStatus) ? "NEW" : hdr.ProfileStatus;
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor; hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.InvFInventoryOuts.Add(hdr);
            }

            double totalVal = 0, totalDesc = 0;
            var dtls = rq.Lst_InvF_InventoryOutDtl ?? new();
            foreach (var d in dtls)
            {
                d.Id = 0; d.IF_InvOutNo = no; d.NetworkID = hdr.NetworkID;
                d.InvCodeOutActual = string.IsNullOrWhiteSpace(d.InvCodeOutActual) ? hdr.InvCodeOut : d.InvCodeOutActual;
                d.ValOut = d.ValOut > 0 ? d.ValOut : d.Qty * d.UPOut;
                d.ValOutDesc = d.ValOutDesc > 0 ? d.ValOutDesc : d.Qty * d.UPOutDesc;
                d.ValOutAfterDesc = d.ValOut - d.ValOutDesc;
                d.IF_InvOutStatusDtl = "PENDING"; d.LogLUDTimeUTC = now; d.LogLUBy = actor;
                totalVal += d.ValOut; totalDesc += d.ValOutDesc;
                Db.InvFInventoryOutDtls.Add(d);
            }
            if (dtls.Count > 0)
            {
                hdr.TotalValOut = totalVal; hdr.TotalValOutDesc = totalDesc; hdr.TotalValOutAfterDesc = totalVal - totalDesc;
            }
            foreach (var l in rq.Lst_InvF_InventoryOutInstLot ?? new())
            {
                l.Id = 0; l.IF_InvOutNo = no; l.NetworkID = hdr.NetworkID;
                l.InvCodeOutActual = string.IsNullOrWhiteSpace(l.InvCodeOutActual) ? hdr.InvCodeOut : l.InvCodeOutActual;
                l.IF_InvOutILStatus = "PENDING"; l.LogLUDTimeUTC = now; l.LogLUBy = actor;
                Db.InvFInventoryOutInstLots.Add(l);
            }
            foreach (var s in rq.Lst_InvF_InventoryOutInstSerial ?? new())
            {
                s.Id = 0; s.IF_InvOutNo = no; s.NetworkID = hdr.NetworkID;
                s.InvCodeOutActual = string.IsNullOrWhiteSpace(s.InvCodeOutActual) ? hdr.InvCodeOut : s.InvCodeOutActual;
                s.IF_InvOutISStatus = "PENDING"; s.LogLUDTimeUTC = now; s.LogLUBy = actor;
                Db.InvFInventoryOutInstSerials.Add(s);
            }
            foreach (var q in rq.Lst_InvF_InventoryOutQR ?? new())
            {
                q.Id = 0; q.IF_InvOutNo = no; q.NetworkID = hdr.NetworkID; q.LogLUDTimeUTC = now; q.LogLUBy = actor;
                Db.InvFInventoryOutQRs.Add(q);
            }

            await Db.SaveChangesAsync();
            var rt = new MgRT_InvF_InventoryOut { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_InventoryOut = new() { hdr }, Lst_InvF_InventoryOutDtl = dtls };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InventoryOut_Save), tid)); }
    }

    // ========================================================================
    // 9. WA_InvF_InventoryOut_Appr (InventoryController.cs:1350)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_InvF_InventoryOut_Appr(string? invOutNo, string? remark, string? WAUserCode)
    {
        var body = await ReadRequestOrBoundAsync<MgRQ_InvF_InventoryOut>(null);
        invOutNo ??= body.invOutNo ?? body.InvF_InventoryOut?.IF_InvOutNo;
        remark ??= body.InvF_InventoryOut?.Remark;
        WAUserCode ??= body.WAUserCode;

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(body.GwUserCode, body.GwPassword);
            var no = (invOutNo ?? "").Trim();
            if (string.IsNullOrEmpty(no))
                throw new MgBizException(MgErr.InvF_InventoryOut_InvalidInput, "Thiếu mã phiếu xuất kho (invOutNo).");

            var doc = await Db.InvFInventoryOuts.FirstOrDefaultAsync(x => x.IF_InvOutNo == no)
                ?? throw new MgBizException(MgErr.InvF_InventoryOut_NotFound, $"Không tìm thấy phiếu xuất kho '{no}'.");
            if (doc.IF_InvOutStatus != "PENDING")
                throw new MgBizException(MgErr.InvF_InventoryOut_InvalidStatus, $"Phiếu xuất '{no}' đang ở trạng thái '{doc.IF_InvOutStatus}', chỉ được duyệt phiếu PENDING.");

            var dtls = await Db.InvFInventoryOutDtls.Where(x => x.IF_InvOutNo == no).ToListAsync();
            // Gom tổng số lượng cần xuất theo (InvCode, ProductCode) trước khi trừ để chống xuất âm khi nhiều dòng trùng SP
            var groupedReqs = dtls
                .GroupBy(d => new { InvCode = string.IsNullOrWhiteSpace(d.InvCodeOutActual) ? doc.InvCodeOut : d.InvCodeOutActual, d.ProductCode })
                .Select(g => new { g.Key.InvCode, g.Key.ProductCode, TotalQty = g.Sum(x => x.Qty) });
            foreach (var grp in groupedReqs)
            {
                var bal = await Db.InvInventoryBalances.FirstOrDefaultAsync(b => b.InvCode == grp.InvCode && b.ProductCode == grp.ProductCode);
                if (bal == null || bal.QtyAvailOK < grp.TotalQty)
                    throw new MgBizException(MgErr.InvF_InventoryOut_InsufficientStock,
                        $"Không đủ tồn kho cho sản phẩm '{grp.ProductCode}' tại kho '{grp.InvCode}' (tồn khả dụng: {bal?.QtyAvailOK ?? 0}, cần xuất: {grp.TotalQty}).",
                        ("ProductCode", grp.ProductCode), ("InvCode", grp.InvCode));
            }

            var actor = string.IsNullOrWhiteSpace(WAUserCode) ? user : WAUserCode.Trim();
            var now = NowUtcStr();
            doc.IF_InvOutStatus = "APPROVE";
            doc.ApprDTimeUTC = now; doc.ApprBy = actor;
            if (!string.IsNullOrWhiteSpace(remark)) doc.Remark = remark.Trim();
            doc.LogLUDTimeUTC = now; doc.LogLUBy = actor;

            foreach (var d in dtls)
            {
                d.IF_InvOutStatusDtl = "APPROVE"; d.LogLUDTimeUTC = now; d.LogLUBy = actor;
                var invCode = string.IsNullOrWhiteSpace(d.InvCodeOutActual) ? doc.InvCodeOut : d.InvCodeOutActual;
                await AdjustBalanceAsync(invCode, d.ProductCode, -d.Qty, netId, orgId, actor);
            }
            var lots = await Db.InvFInventoryOutInstLots.Where(x => x.IF_InvOutNo == no).ToListAsync();
            foreach (var l in lots)
            {
                l.IF_InvOutILStatus = "APPROVE";
                var invCode = string.IsNullOrWhiteSpace(l.InvCodeOutActual) ? doc.InvCodeOut : l.InvCodeOutActual;
                await AdjustBalanceLotAsync(invCode, l.ProductCode, l.ProductLotNo, -l.Qty, "", "", netId, orgId, actor);
            }
            var serials = await Db.InvFInventoryOutInstSerials.Where(x => x.IF_InvOutNo == no).ToListAsync();
            foreach (var s in serials)
            {
                s.IF_InvOutISStatus = "APPROVE";
                var bs = await Db.InvInventoryBalanceSerials.FirstOrDefaultAsync(x => x.SerialNo == s.SerialNo);
                if (bs != null) Db.InvInventoryBalanceSerials.Remove(bs);
            }

            await Db.SaveChangesAsync();
            var rt = new MgRT_InvF_InventoryOut { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_InventoryOut = new() { doc }, Lst_InvF_InventoryOutDtl = dtls };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InventoryOut_Appr), tid)); }
    }

    // ========================================================================
    // 10. WA_InvF_InventoryOut_Cancel (InventoryController.cs:1503)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_InvF_InventoryOut_Cancel(string? invOutNo, string? WAUserCode)
    {
        var body = await ReadRequestOrBoundAsync<MgRQ_InvF_InventoryOut>(null);
        invOutNo ??= body.invOutNo ?? body.InvF_InventoryOut?.IF_InvOutNo;
        WAUserCode ??= body.WAUserCode;

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(body.GwUserCode, body.GwPassword);
            var no = (invOutNo ?? "").Trim();
            if (string.IsNullOrEmpty(no))
                throw new MgBizException(MgErr.InvF_InventoryOut_InvalidInput, "Thiếu mã phiếu xuất kho (invOutNo).");

            var doc = await Db.InvFInventoryOuts.FirstOrDefaultAsync(x => x.IF_InvOutNo == no)
                ?? throw new MgBizException(MgErr.InvF_InventoryOut_NotFound, $"Không tìm thấy phiếu xuất kho '{no}'.");
            if (doc.IF_InvOutStatus != "PENDING")
                throw new MgBizException(MgErr.InvF_InventoryOut_InvalidStatus, $"Không thể hủy phiếu xuất ở trạng thái '{doc.IF_InvOutStatus}'.");

            var actor = string.IsNullOrWhiteSpace(WAUserCode) ? user : WAUserCode.Trim();
            var now = NowUtcStr();
            doc.IF_InvOutStatus = "CANCEL";
            doc.LUDTimeUTC = now; doc.LUBy = actor; doc.LogLUDTimeUTC = now; doc.LogLUBy = actor;
            var dtls = await Db.InvFInventoryOutDtls.Where(x => x.IF_InvOutNo == no).ToListAsync();
            foreach (var d in dtls) { d.IF_InvOutStatusDtl = "CANCEL"; d.LogLUDTimeUTC = now; d.LogLUBy = actor; }
            await Db.SaveChangesAsync();

            var rt = new MgRT_InvF_InventoryOut { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_InventoryOut = new() { doc }, Lst_InvF_InventoryOutDtl = dtls };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InventoryOut_Cancel), tid)); }
    }

    // ========================================================================
    // 11, 12, 13. WA_InvF_InventoryOut_Get / Search / GetDetail (1653 / 1863 / 2050)
    // ========================================================================
    [HttpPost]
    public Task<IActionResult> WA_InvF_InventoryOut_Get(MgRQ_InvF_InventoryOut? objRQ_InvF_InventoryOut)
        => QueryInventoryOutAsync(objRQ_InvF_InventoryOut, includeDetails: true, nameof(WA_InvF_InventoryOut_Get));

    [HttpPost]
    public Task<IActionResult> WA_InvF_InventoryOut_Search(MgRQ_InvF_InventoryOut? objRQ_InvF_InventoryOut)
        => QueryInventoryOutAsync(objRQ_InvF_InventoryOut, includeDetails: false, nameof(WA_InvF_InventoryOut_Search));

    [HttpPost]
    public Task<IActionResult> WA_InvF_InventoryOut_GetDetail(MgRQ_InvF_InventoryOut? objRQ_InvF_InventoryOut)
        => QueryInventoryOutAsync(objRQ_InvF_InventoryOut, includeDetails: true, nameof(WA_InvF_InventoryOut_GetDetail));

    private async Task<IActionResult> QueryInventoryOutAsync(MgRQ_InvF_InventoryOut? bound, bool includeDetails, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvFInventoryOuts.AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.invOutNo))
                q = q.Where(x => x.IF_InvOutNo == rq.invOutNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.customerCode))
                q = q.Where(x => x.CustomerCode == rq.customerCode.Trim());
            var statuses = SplitStatusList(rq.invOutStatus);
            if (statuses.Count > 0)
                q = q.Where(x => statuses.Contains(x.IF_InvOutStatus));
            if (!string.IsNullOrWhiteSpace(rq.datefrom))
                q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.datefrom.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.dateto))
                q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.dateto.Trim() + " 23:59:59") <= 0);
            if (!string.IsNullOrWhiteSpace(rq.productKeyword))
            {
                var kw = $"%{rq.productKeyword.Trim()}%";
                var nos = await Db.InvFInventoryOutDtls
                    .Where(d => EF.Functions.Like(d.ProductCode, kw) || EF.Functions.Like(d.mp_ProductName, kw) || EF.Functions.Like(d.mp_ProductCodeUser, kw))
                    .Select(d => d.IF_InvOutNo).Distinct().ToListAsync();
                q = q.Where(x => nos.Contains(x.IF_InvOutNo));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var outNos = list.Select(x => x.IF_InvOutNo).ToList();

            var rt = new MgRT_InvF_InventoryOut
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_InvF_InventoryOut = list,
                Lst_InvF_InventoryOutDtl = includeDetails ? await Db.InvFInventoryOutDtls.Where(x => outNos.Contains(x.IF_InvOutNo)).ToListAsync() : new(),
                Lst_InvF_InventoryOutInstLot = includeDetails ? await Db.InvFInventoryOutInstLots.Where(x => outNos.Contains(x.IF_InvOutNo)).ToListAsync() : new(),
                Lst_InvF_InventoryOutInstSerial = includeDetails ? await Db.InvFInventoryOutInstSerials.Where(x => outNos.Contains(x.IF_InvOutNo)).ToListAsync() : new(),
                Lst_InvF_InventoryOutQR = includeDetails ? await Db.InvFInventoryOutQRs.Where(x => outNos.Contains(x.IF_InvOutNo)).ToListAsync() : new()
            };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ========================================================================
    // 14. WA_InvF_InventoryOut_UpdProfile (InventoryController.cs:2250)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_InvF_InventoryOut_UpdProfile(MgRQ_InvF_InventoryOut? objRQ_InvF_InventoryOut, string? inventoryOut)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_InventoryOut);
        if (!string.IsNullOrWhiteSpace(inventoryOut))
            rq = TryDeserialize<MgRQ_InvF_InventoryOut>(inventoryOut) ?? rq;

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var no = (rq.InvF_InventoryOut?.IF_InvOutNo ?? rq.invOutNo ?? "").Trim();
            if (string.IsNullOrEmpty(no))
                throw new MgBizException(MgErr.InvF_InventoryOut_InvalidInput, "Thiếu mã phiếu xuất kho (IF_InvOutNo).");

            var doc = await Db.InvFInventoryOuts.FirstOrDefaultAsync(x => x.IF_InvOutNo == no)
                ?? throw new MgBizException(MgErr.InvF_InventoryOut_NotFound, $"Không tìm thấy phiếu xuất kho '{no}'.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            if (rq.InvF_InventoryOut != null)
            {
                if (!string.IsNullOrWhiteSpace(rq.InvF_InventoryOut.ProfileStatus)) doc.ProfileStatus = rq.InvF_InventoryOut.ProfileStatus;
                if (!string.IsNullOrWhiteSpace(rq.InvF_InventoryOut.Remark)) doc.Remark = rq.InvF_InventoryOut.Remark;
                if (!string.IsNullOrWhiteSpace(rq.InvF_InventoryOut.ShippingCustomerCode)) doc.ShippingCustomerCode = rq.InvF_InventoryOut.ShippingCustomerCode;
                if (!string.IsNullOrWhiteSpace(rq.InvF_InventoryOut.ShippingCustomerName)) doc.ShippingCustomerName = rq.InvF_InventoryOut.ShippingCustomerName;
                if (!string.IsNullOrWhiteSpace(rq.InvF_InventoryOut.ShippingAreaCode)) doc.ShippingAreaCode = rq.InvF_InventoryOut.ShippingAreaCode;
            }
            doc.LUDTimeUTC = now; doc.LUBy = actor; doc.LogLUDTimeUTC = now; doc.LogLUBy = actor;
            await Db.SaveChangesAsync();

            var rt = new MgRT_InvF_InventoryOut { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_InventoryOut = new() { doc } };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InventoryOut_UpdProfile), tid)); }
    }

    // ========================================================================
    // 15 & 16. WA_InventoryInNo_GetSeq (2407) / WA_InventoryOutNo_GetSeq (2556)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_InventoryInNo_GetSeq(MgWARQBase? objRQ_Seq_Common)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_Common);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var seq = await NextSeqAsync("IFInvInNo", "IFIN");
            var rt = new MgRT_Seq_Common { c_K_DT_Sys = BuildSysInfo(tid), Lst_SeqCode = new() { seq } };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InventoryInNo_GetSeq), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_InventoryOutNo_GetSeq(MgWARQBase? objRQ_Seq_Common)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_Common);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var seq = await NextSeqAsync("IFInvOutNo", "IFOUT");
            var rt = new MgRT_Seq_Common { c_K_DT_Sys = BuildSysInfo(tid), Lst_SeqCode = new() { seq } };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InventoryOutNo_GetSeq), tid)); }
    }

    // ========================================================================
    // 17. WA_Mst_InvOutType_Get (InventoryController.cs:2704)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Mst_InvOutType_Get(MgRQ_Mst_InvOutType? objRQ_Mst_InvOutType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_InvOutType);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstInvOutTypes.Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.invOutType))
                q = q.Where(x => x.InvOutType == rq.invOutType.Trim());
            var list = await q.OrderBy(x => x.InvOutType).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_InvOutType = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_InvOutType_Get), tid)); }
    }

    // ========================================================================
    // 18, 19, 20. WA_Inv_InventoryBalanceLot_Get (2873) / Serial (3041) / Balance (3207)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Inv_InventoryBalanceLot_Get(MgRQ_Inv_Balance? objRQ_Inv_InventoryBalanceLot)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InventoryBalanceLot);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvInventoryBalanceLots.Where(x => x.QtyTotalOK > 0);
            if (!string.IsNullOrWhiteSpace(rq.productCode)) q = q.Where(x => x.ProductCode == rq.productCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.invCode)) q = q.Where(x => EF.Functions.Like(x.InvCode, $"%{rq.invCode.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.productLotNo)) q = q.Where(x => x.ProductLotNo == rq.productLotNo.Trim());
            var list = await q.OrderBy(x => x.InvCode).ThenBy(x => x.ProductCode).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inv_InventoryBalanceLot = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InventoryBalanceLot_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InventoryBalanceSerial_Get(MgRQ_Inv_Balance? objRQ_Inv_InventoryBalanceSerial)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InventoryBalanceSerial);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvInventoryBalanceSerials.AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.productCode)) q = q.Where(x => x.ProductCode == rq.productCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.invCode)) q = q.Where(x => EF.Functions.Like(x.InvCode, $"%{rq.invCode.Trim()}%"));
            var list = await q.OrderBy(x => x.SerialNo).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inv_InventoryBalanceSerial = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InventoryBalanceSerial_Get), tid)); }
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
            if (!string.IsNullOrWhiteSpace(rq.invCode)) q = q.Where(x => EF.Functions.Like(x.InvCode, $"%{rq.invCode.Trim()}%"));
            var list = await q.OrderBy(x => x.InvCode).ThenBy(x => x.ProductCode).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inv_InventoryBalance = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InventoryBalance_Get), tid)); }
    }

    // ========================================================================
    // 21 & 22. WA_Mst_Product_Get (3372) / WA_Mst_Customer_Get (3572)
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
            if (!string.IsNullOrWhiteSpace(rq.productLevelSys)) q = q.Where(x => x.ProductLevelSys == rq.productLevelSys.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productCodeBase)) q = q.Where(x => x.ProductCodeBase == rq.productCodeBase.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productCode)) q = q.Where(x => EF.Functions.Like(x.ProductCode, $"%{rq.productCode.Trim()}%"));
            var prdTypes = SplitStatusList(rq.productType);
            if (prdTypes.Count > 0) q = q.Where(x => prdTypes.Contains(x.ProductType.ToUpper()));
            if (!string.IsNullOrWhiteSpace(rq.flagBuy)) q = q.Where(x => x.FlagBuy == rq.flagBuy.Trim());
            if (!string.IsNullOrWhiteSpace(rq.flagSell)) q = q.Where(x => x.FlagSell == rq.flagSell.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productGrpCode)) q = q.Where(x => x.ProductGrpCode == rq.productGrpCode.Trim());
            var codes = SplitStatusList(rq.lstProductCode);
            if (codes.Count > 0) q = q.Where(x => codes.Contains(x.ProductCode));
            if (!string.IsNullOrWhiteSpace(rq.productKeyword))
            {
                var kw = $"%{rq.productKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.ProductCodeUser, kw) || EF.Functions.Like(x.ProductName, kw) || EF.Functions.Like(x.ProductCode, kw));
            }
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.ProductCode).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_Product = list
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_Product_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Customer_Get(MgRQ_Mst_Customer? objRQ_Mst_Customer)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Customer);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstCustomers.Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.flagSupplier)) q = q.Where(x => x.FlagSupplier == rq.flagSupplier.Trim());
            if (!string.IsNullOrWhiteSpace(rq.flagEndUser)) q = q.Where(x => x.FlagEndUser == rq.flagEndUser.Trim());
            if (!string.IsNullOrWhiteSpace(rq.flagDealer)) q = q.Where(x => x.FlagDealer == rq.flagDealer.Trim());
            if (!string.IsNullOrWhiteSpace(rq.customerKeyword))
            {
                var kw = $"%{rq.customerKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.CustomerCode, kw) || EF.Functions.Like(x.CustomerName, kw));
            }
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.CustomerCode).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_Customer = list
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_Customer_Get), tid)); }
    }

    // ========================================================================
    // 23. WA_Rpt_OrderSummary_TotalProductForInv (InventoryController.cs:3731)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Rpt_OrderSummary_TotalProductForInv(MgRQ_DmsOrder? objRQ_Rpt_OrderSummary_TotalProductForInv)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Rpt_OrderSummary_TotalProductForInv);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.DmsOrderDocs.AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.orderNoSys)) q = q.Where(x => x.OrderNoSys == rq.orderNoSys.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productCode)) q = q.Where(x => x.ProductCode == rq.productCode.Trim());
            var list = await q.Select(x => new
            {
                x.OrderNoSys, x.OrderType, x.OrgID, x.ProductCode,
                QtyAppr = x.QtyAppr.ToString(), QtyInvOutAvail = x.QtyInvOutAvail.ToString(),
                x.CustomerCodeSys, x.OrderNo
            }).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Rpt_OrderSummary_TotalProductForInv = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Rpt_OrderSummary_TotalProductForInv), tid)); }
    }

    // ========================================================================
    // 24–29. InvF_InvAudit: Get / Finish / Cancel / Appr / Save / FlagAuditSpecial
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_InvF_InvAudit_Get(MgRQ_InvF_InvAudit? objRQ_InvF_InvAudit)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_InvAudit);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvFInvAudits.AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.invAudNo)) q = q.Where(x => x.IF_InvAudNo == rq.invAudNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.invCodeAudit)) q = q.Where(x => x.InvCodeAudit == rq.invCodeAudit.Trim());
            var statuses = SplitStatusList(rq.invAuditStatus);
            if (statuses.Count > 0) q = q.Where(x => statuses.Contains(x.IF_InvAuditStatus));
            if (!string.IsNullOrWhiteSpace(rq.createDateFrom)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.createDateFrom.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.createDateTo)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.createDateTo.Trim() + " 23:59:59") <= 0);
            if (!string.IsNullOrWhiteSpace(rq.productKeyword))
            {
                var kw = $"%{rq.productKeyword.Trim()}%";
                var nos = await Db.InvFInvAuditDtls
                    .Where(d => EF.Functions.Like(d.ProductCode, kw) || EF.Functions.Like(d.mp_ProductName, kw) || EF.Functions.Like(d.mp_ProductCodeUser, kw))
                    .Select(d => d.IF_InvAudNo).Distinct().ToListAsync();
                q = q.Where(x => nos.Contains(x.IF_InvAudNo));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var nosList = list.Select(x => x.IF_InvAudNo).ToList();

            var rt = new MgRT_InvF_InvAudit
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_InvF_InvAudit = list,
                Lst_InvF_InvAuditDtl = await Db.InvFInvAuditDtls.Where(x => nosList.Contains(x.IF_InvAudNo)).ToListAsync(),
                Lst_InvF_InvAuditInstLot = await Db.InvFInvAuditInstLots.Where(x => nosList.Contains(x.IF_InvAudNo)).ToListAsync(),
                Lst_InvF_InvAuditInstSerial = await Db.InvFInvAuditInstSerials.Where(x => nosList.Contains(x.IF_InvAudNo)).ToListAsync()
            };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InvAudit_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_InvF_InvAudit_Finish(MgRQ_InvF_InvAudit? objRQ_InvF_InvAudit)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_InvAudit);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var no = (rq.invAudNo ?? rq.InvF_InvAudit?.IF_InvAudNo ?? "").Trim();
            if (string.IsNullOrEmpty(no)) throw new MgBizException(MgErr.InvF_InvAudit_InvalidInput, "Thiếu mã phiếu kiểm kho (invAudNo).");

            var doc = await Db.InvFInvAudits.FirstOrDefaultAsync(x => x.IF_InvAudNo == no)
                ?? throw new MgBizException(MgErr.InvF_InvAudit_NotFound, $"Không tìm thấy phiếu kiểm kho '{no}'.");
            if (doc.IF_InvAuditStatus != "PENDING")
                throw new MgBizException(MgErr.InvF_InvAudit_InvalidStatus, $"Chỉ được kết thúc kiểm kho khi ở trạng thái PENDING (hiện tại: '{doc.IF_InvAuditStatus}').");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            doc.IF_InvAuditStatus = "FINISH";
            doc.FinishDTimeUTC = now; doc.FinishBy = actor; doc.LogLUDTimeUTC = now; doc.LogLUBy = actor;
            await Db.SaveChangesAsync();

            var rt = new MgRT_InvF_InvAudit { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_InvAudit = new() { doc } };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InvAudit_Finish), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_InvF_InvAudit_Cancel(MgRQ_InvF_InvAudit? objRQ_InvF_InvAudit)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_InvAudit);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var no = (rq.invAudNo ?? rq.InvF_InvAudit?.IF_InvAudNo ?? "").Trim();
            if (string.IsNullOrEmpty(no)) throw new MgBizException(MgErr.InvF_InvAudit_InvalidInput, "Thiếu mã phiếu kiểm kho (invAudNo).");

            var doc = await Db.InvFInvAudits.FirstOrDefaultAsync(x => x.IF_InvAudNo == no)
                ?? throw new MgBizException(MgErr.InvF_InvAudit_NotFound, $"Không tìm thấy phiếu kiểm kho '{no}'.");
            if (doc.IF_InvAuditStatus is "APPROVE" or "CANCEL")
                throw new MgBizException(MgErr.InvF_InvAudit_InvalidStatus, $"Không thể hủy phiếu kiểm kho ở trạng thái '{doc.IF_InvAuditStatus}'.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            doc.IF_InvAuditStatus = "CANCEL";
            doc.CancelDTimeUTC = now; doc.CancelBy = actor; doc.LogLUDTimeUTC = now; doc.LogLUBy = actor;
            await Db.SaveChangesAsync();

            var rt = new MgRT_InvF_InvAudit { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_InvAudit = new() { doc } };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InvAudit_Cancel), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_InvF_InvAudit_Appr(MgRQ_InvF_InvAudit? objRQ_InvF_InvAudit)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_InvAudit);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var no = (rq.invAudNo ?? rq.InvF_InvAudit?.IF_InvAudNo ?? "").Trim();
            if (string.IsNullOrEmpty(no)) throw new MgBizException(MgErr.InvF_InvAudit_InvalidInput, "Thiếu mã phiếu kiểm kho (invAudNo).");

            var doc = await Db.InvFInvAudits.FirstOrDefaultAsync(x => x.IF_InvAudNo == no)
                ?? throw new MgBizException(MgErr.InvF_InvAudit_NotFound, $"Không tìm thấy phiếu kiểm kho '{no}'.");
            if (doc.IF_InvAuditStatus is not ("PENDING" or "FINISH"))
                throw new MgBizException(MgErr.InvF_InvAudit_InvalidStatus, $"Phiếu kiểm kho '{no}' đang ở trạng thái '{doc.IF_InvAuditStatus}', không thể duyệt.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            doc.IF_InvAuditStatus = "APPROVE";
            doc.ApprDTimeUTC = now; doc.ApprBy = actor; doc.LogLUDTimeUTC = now; doc.LogLUBy = actor;

            // Side-effect: cân bằng tồn kho thực tế theo kết quả kiểm kê (tổng hợp + lô + serial)
            var dtls = await Db.InvFInvAuditDtls.Where(x => x.IF_InvAudNo == no).ToListAsync();
            foreach (var d in dtls)
            {
                d.IF_InvAuditStatusDtl = "APPROVE"; d.LogLUDTimeUTC = now; d.LogLUBy = actor;
                var invCode = string.IsNullOrWhiteSpace(d.InvCodeActual) ? doc.InvCodeAudit : d.InvCodeActual;
                var diff = d.QtyActual - d.QtyInit;
                if (Math.Abs(diff) > 0.000001)
                    await AdjustBalanceAsync(invCode, d.ProductCode, diff, netId, orgId, actor);
            }
            var auditLots = await Db.InvFInvAuditInstLots.Where(x => x.IF_InvAudNo == no).ToListAsync();
            foreach (var l in auditLots)
            {
                l.IF_InvAuditILStatus = "APPROVE"; l.LogLUDTimeUTC = now; l.LogLUBy = actor;
                var invCode = string.IsNullOrWhiteSpace(l.InvCodeActual) ? doc.InvCodeAudit : l.InvCodeActual;
                var diff = l.QtyActual - l.QtyInit;
                if (Math.Abs(diff) > 0.000001)
                    await AdjustBalanceLotAsync(invCode, l.ProductCode, l.ProductLotNo, diff, "", "", netId, orgId, actor);
            }
            var auditSerials = await Db.InvFInvAuditInstSerials.Where(x => x.IF_InvAudNo == no).ToListAsync();
            foreach (var s in auditSerials)
            {
                s.IF_InvAuditISStatus = "APPROVE"; s.LogLUDTimeUTC = now; s.LogLUBy = actor;
                var invCode = string.IsNullOrWhiteSpace(s.InvCodeActual) ? doc.InvCodeAudit : s.InvCodeActual;
                var bs = await Db.InvInventoryBalanceSerials.FirstOrDefaultAsync(x => x.SerialNo == s.SerialNo);
                if (s.FlagExist == "0" && bs != null)
                    Db.InvInventoryBalanceSerials.Remove(bs);
                else if (s.FlagExist == "1" && bs == null)
                    Db.InvInventoryBalanceSerials.Add(new InvInventoryBalanceSerial
                    {
                        OrgID = orgId, NetworkID = netId, InvCode = invCode, ProductCode = s.ProductCode,
                        SerialNo = s.SerialNo, RefNo_Type = "INVAUDIT", RefNo_PK = no, BlockStatus = "0", FlagNG = "0",
                        LogLUDTimeUTC = now, LogLUBy = actor
                    });
            }
            await Db.SaveChangesAsync();

            var rt = new MgRT_InvF_InvAudit { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_InvAudit = new() { doc }, Lst_InvF_InvAuditDtl = dtls };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InvAudit_Appr), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_InvF_InvAudit_Save(MgRQ_InvF_InvAudit? objRQ_InvF_InvAudit, string? invAudit)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_InvAudit);
        if (!string.IsNullOrWhiteSpace(invAudit))
            rq = DeserializePreservingOuter(invAudit, rq);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var hdr = rq.InvF_InvAudit ?? throw new MgBizException(MgErr.InvF_InvAudit_InvalidInput, "Thiếu đối tượng InvF_InvAudit.");
            if (string.IsNullOrWhiteSpace(hdr.InvCodeAudit))
                throw new MgBizException(MgErr.InvF_InvAudit_InvalidInput, "Thiếu mã kho kiểm kê (InvCodeAudit).");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var no = string.IsNullOrWhiteSpace(hdr.IF_InvAudNo)
                ? await NextSeqAsync("IFInvAudNo", "IFAUD")
                : hdr.IF_InvAudNo.Trim();

            var existing = await Db.InvFInvAudits.FirstOrDefaultAsync(x => x.IF_InvAudNo == no);
            if (existing != null)
            {
                if (existing.IF_InvAuditStatus != "PENDING")
                    throw new MgBizException(MgErr.InvF_InvAudit_InvalidStatus, $"Phiếu kiểm kho '{no}' đang ở trạng thái '{existing.IF_InvAuditStatus}', không thể sửa.");
                existing.InvCodeAudit = hdr.InvCodeAudit;
                existing.Remark = hdr.Remark ?? "";
                existing.LUDTimeUTC = now; existing.LUBy = actor; existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
                hdr = existing;

                Db.InvFInvAuditDtls.RemoveRange(Db.InvFInvAuditDtls.Where(x => x.IF_InvAudNo == no));
                Db.InvFInvAuditInstLots.RemoveRange(Db.InvFInvAuditInstLots.Where(x => x.IF_InvAudNo == no));
                Db.InvFInvAuditInstSerials.RemoveRange(Db.InvFInvAuditInstSerials.Where(x => x.IF_InvAudNo == no));
            }
            else
            {
                hdr.IF_InvAudNo = no;
                hdr.NetworkID = string.IsNullOrWhiteSpace(hdr.NetworkID) ? netId : hdr.NetworkID;
                hdr.OrgID = string.IsNullOrWhiteSpace(hdr.OrgID) ? orgId : hdr.OrgID;
                hdr.IF_InvAuditStatus = "PENDING";
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor; hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.InvFInvAudits.Add(hdr);
            }

            var dtls = rq.Lst_InvF_InvAuditDtl ?? new();
            foreach (var d in dtls)
            {
                d.Id = 0; d.IF_InvAudNo = no;
                d.InvCodeInit = string.IsNullOrWhiteSpace(d.InvCodeInit) ? hdr.InvCodeAudit : d.InvCodeInit;
                d.InvCodeActual = string.IsNullOrWhiteSpace(d.InvCodeActual) ? hdr.InvCodeAudit : d.InvCodeActual;
                d.InventoryAction = d.QtyActual > d.QtyInit ? "IN" : d.QtyActual < d.QtyInit ? "OUT" : "EQUAL";
                d.IF_InvAuditStatusDtl = "PENDING"; d.LogLUDTimeUTC = now; d.LogLUBy = actor;
                Db.InvFInvAuditDtls.Add(d);
            }
            foreach (var l in rq.Lst_InvF_InvAuditInstLot ?? new())
            {
                l.Id = 0; l.IF_InvAudNo = no; l.IF_InvAuditILStatus = "PENDING"; l.LogLUDTimeUTC = now; l.LogLUBy = actor;
                Db.InvFInvAuditInstLots.Add(l);
            }
            foreach (var s in rq.Lst_InvF_InvAuditInstSerial ?? new())
            {
                s.Id = 0; s.IF_InvAudNo = no; s.IF_InvAuditISStatus = "PENDING"; s.LogLUDTimeUTC = now; s.LogLUBy = actor;
                Db.InvFInvAuditInstSerials.Add(s);
            }

            await Db.SaveChangesAsync();
            var rt = new MgRT_InvF_InvAudit { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_InvAudit = new() { hdr }, Lst_InvF_InvAuditDtl = dtls };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InvAudit_Save), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_InvF_InvAuditDtl_FlagAuditSpecial(MgRQ_InvF_InvAudit? objRQ_InvF_InvAudit, string? invAudit)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_InvAudit);
        if (!string.IsNullOrWhiteSpace(invAudit))
            rq = DeserializePreservingOuter(invAudit, rq);

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var no = (rq.invAudNo ?? rq.InvF_InvAudit?.IF_InvAudNo ?? "").Trim();
            if (string.IsNullOrEmpty(no)) throw new MgBizException(MgErr.InvF_InvAudit_InvalidInput, "Thiếu mã phiếu kiểm kho.");

            var doc = await Db.InvFInvAudits.FirstOrDefaultAsync(x => x.IF_InvAudNo == no)
                ?? throw new MgBizException(MgErr.InvF_InvAudit_NotFound, $"Không tìm thấy phiếu kiểm kho '{no}'.");

            var now = NowUtcStr();
            var dtls = await Db.InvFInvAuditDtls.Where(x => x.IF_InvAudNo == no).ToListAsync();
            foreach (var item in rq.Lst_InvF_InvAuditDtl ?? new())
            {
                var target = dtls.FirstOrDefault(d => d.ProductCode == item.ProductCode);
                if (target != null)
                {
                    target.FlagAudit = string.IsNullOrWhiteSpace(item.FlagAudit) ? "1" : item.FlagAudit;
                    target.QtyActual = item.QtyActual;
                    target.InventoryAction = target.QtyActual > target.QtyInit ? "IN" : target.QtyActual < target.QtyInit ? "OUT" : "EQUAL";
                    target.LogLUDTimeUTC = now;
                    target.LogLUBy = user;
                }
            }
            await Db.SaveChangesAsync();
            var rt = new MgRT_InvF_InvAudit { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_InvAudit = new() { doc }, Lst_InvF_InvAuditDtl = dtls };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_InvAuditDtl_FlagAuditSpecial), tid)); }
    }

    // ========================================================================
    // 30–34. InvF_MoveOrd: Get / Save / Appr / Cancel / GetSeq
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_InvF_MoveOrd_Get(MgRQ_InvF_MoveOrd? objRQ_InvF_MoveOrd)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_MoveOrd);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvFMoveOrds.AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.iFMONo)) q = q.Where(x => x.IF_MONo == rq.iFMONo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.invCodeIn)) q = q.Where(x => x.InvCodeIn == rq.invCodeIn.Trim());
            if (!string.IsNullOrWhiteSpace(rq.invCodeOut)) q = q.Where(x => x.InvCodeOut == rq.invCodeOut.Trim());
            var statuses = SplitStatusList(rq.iFMOStatus);
            if (statuses.Count > 0) q = q.Where(x => statuses.Contains(x.IF_MOStatus));
            if (!string.IsNullOrWhiteSpace(rq.createDateFrom)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.createDateFrom.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.createDateTo)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.createDateTo.Trim() + " 23:59:59") <= 0);
            if (!string.IsNullOrWhiteSpace(rq.productCodeUser))
            {
                var pcu = rq.productCodeUser.Trim();
                var nos = await Db.InvFMoveOrdDtls.Where(d => d.mp_ProductCodeUser == pcu || d.ProductCode == pcu)
                    .Select(d => d.IF_MONo).Distinct().ToListAsync();
                q = q.Where(x => nos.Contains(x.IF_MONo));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var moNos = list.Select(x => x.IF_MONo).ToList();

            var rt = new MgRT_InvF_MoveOrd
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_InvF_MoveOrd = list,
                Lst_InvF_MoveOrdDtl = await Db.InvFMoveOrdDtls.Where(x => moNos.Contains(x.IF_MONo)).ToListAsync(),
                Lst_InvF_MoveOrdInstLot = await Db.InvFMoveOrdInstLots.Where(x => moNos.Contains(x.IF_MONo)).ToListAsync(),
                Lst_InvF_MoveOrdInstSerial = await Db.InvFMoveOrdInstSerials.Where(x => moNos.Contains(x.IF_MONo)).ToListAsync()
            };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_MoveOrd_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_InvF_MoveOrd_Save(MgRQ_InvF_MoveOrd? objRQ_InvF_MoveOrd, string? invfMoveOrd)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_MoveOrd);
        if (!string.IsNullOrWhiteSpace(invfMoveOrd))
            rq = DeserializePreservingOuter(invfMoveOrd, rq);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var hdr = rq.InvF_MoveOrd ?? throw new MgBizException(MgErr.InvF_MoveOrd_InvalidInput, "Thiếu đối tượng InvF_MoveOrd.");
            if (rq.FlagIsDelete == "1" && !string.IsNullOrWhiteSpace(hdr.IF_MONo))
            {
                var delNo = hdr.IF_MONo.Trim();
                var delDoc = await Db.InvFMoveOrds.FirstOrDefaultAsync(x => x.IF_MONo == delNo)
                    ?? throw new MgBizException(MgErr.InvF_MoveOrd_NotFound, $"Không tìm thấy phiếu điều chuyển '{delNo}'.");
                if (delDoc.IF_MOStatus != "PENDING")
                    throw new MgBizException(MgErr.InvF_MoveOrd_InvalidStatus, $"Chỉ được xóa phiếu điều chuyển PENDING (hiện tại: '{delDoc.IF_MOStatus}').");
                Db.InvFMoveOrdDtls.RemoveRange(Db.InvFMoveOrdDtls.Where(x => x.IF_MONo == delNo));
                Db.InvFMoveOrdInstLots.RemoveRange(Db.InvFMoveOrdInstLots.Where(x => x.IF_MONo == delNo));
                Db.InvFMoveOrdInstSerials.RemoveRange(Db.InvFMoveOrdInstSerials.Where(x => x.IF_MONo == delNo));
                Db.InvFMoveOrds.Remove(delDoc);
                await Db.SaveChangesAsync();
                return PascalJson(BuildOkEntry(new MgRT_InvF_MoveOrd { c_K_DT_Sys = BuildSysInfo(tid, "DELETED"), Lst_InvF_MoveOrd = new() { delDoc } }));
            }

            if (string.IsNullOrWhiteSpace(hdr.InvCodeOut) || string.IsNullOrWhiteSpace(hdr.InvCodeIn))
                throw new MgBizException(MgErr.InvF_MoveOrd_InvalidInput, "Cần cả kho xuất (InvCodeOut) và kho nhập (InvCodeIn).");
            if (string.Equals(hdr.InvCodeOut, hdr.InvCodeIn, StringComparison.OrdinalIgnoreCase))
                throw new MgBizException(MgErr.InvF_MoveOrd_InvalidInput, "Kho xuất và kho nhập không được trùng nhau.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var no = string.IsNullOrWhiteSpace(hdr.IF_MONo)
                ? await NextSeqAsync("IFMONo", "IFMO")
                : hdr.IF_MONo.Trim();

            var existing = await Db.InvFMoveOrds.FirstOrDefaultAsync(x => x.IF_MONo == no);
            if (existing != null)
            {
                if (existing.IF_MOStatus != "PENDING")
                    throw new MgBizException(MgErr.InvF_MoveOrd_InvalidStatus, $"Phiếu điều chuyển '{no}' đang ở trạng thái '{existing.IF_MOStatus}'.");
                existing.InvCodeOut = hdr.InvCodeOut;
                existing.InvCodeIn = hdr.InvCodeIn;
                if (!string.IsNullOrWhiteSpace(hdr.MoveOrdType)) existing.MoveOrdType = hdr.MoveOrdType;
                if (!string.IsNullOrEmpty(hdr.IF_InvAudNo)) existing.IF_InvAudNo = hdr.IF_InvAudNo;
                if (!string.IsNullOrEmpty(hdr.Remark)) existing.Remark = hdr.Remark;
                existing.LUDTimeUTC = now; existing.LUBy = actor; existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
                hdr = existing;

                if (rq.Lst_InvF_MoveOrdDtl != null)
                    Db.InvFMoveOrdDtls.RemoveRange(Db.InvFMoveOrdDtls.Where(x => x.IF_MONo == no));
                if (rq.Lst_InvF_MoveOrdInstLot != null)
                    Db.InvFMoveOrdInstLots.RemoveRange(Db.InvFMoveOrdInstLots.Where(x => x.IF_MONo == no));
                if (rq.Lst_InvF_MoveOrdInstSerial != null)
                    Db.InvFMoveOrdInstSerials.RemoveRange(Db.InvFMoveOrdInstSerials.Where(x => x.IF_MONo == no));
            }
            else
            {
                hdr.IF_MONo = no;
                hdr.NetworkID = string.IsNullOrWhiteSpace(hdr.NetworkID) ? netId : hdr.NetworkID;
                hdr.OrgID = string.IsNullOrWhiteSpace(hdr.OrgID) ? orgId : hdr.OrgID;
                hdr.IF_MOStatus = "PENDING";
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor; hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.InvFMoveOrds.Add(hdr);
            }

            var dtls = rq.Lst_InvF_MoveOrdDtl ?? new();
            foreach (var d in dtls)
            {
                d.Id = 0; d.IF_MONo = no; d.InvCodeOut = hdr.InvCodeOut; d.InvCodeIn = hdr.InvCodeIn;
                d.NetworkID = hdr.NetworkID; d.OrgID = hdr.OrgID; d.IF_MOStatusDtl = "PENDING";
                d.LogLUDTimeUTC = now; d.LogLUBy = actor;
                Db.InvFMoveOrdDtls.Add(d);
            }
            var lots = rq.Lst_InvF_MoveOrdInstLot ?? new();
            foreach (var l in lots)
            {
                l.Id = 0; l.IF_MONo = no; l.InvCodeOut = hdr.InvCodeOut; l.InvCodeIn = hdr.InvCodeIn;
                l.NetworkID = hdr.NetworkID; l.OrgID = hdr.OrgID; l.IF_MOILStatus = "PENDING";
                l.LogLUDTimeUTC = now; l.LogLUBy = actor;
                Db.InvFMoveOrdInstLots.Add(l);
            }
            var serials = rq.Lst_InvF_MoveOrdInstSerial ?? new();
            foreach (var s in serials)
            {
                s.Id = 0; s.IF_MONo = no; s.InvCodeOut = hdr.InvCodeOut; s.InvCodeIn = hdr.InvCodeIn;
                s.NetworkID = hdr.NetworkID; s.OrgID = hdr.OrgID; s.IF_MOISStatus = "PENDING";
                s.LogLUDTimeUTC = now; s.LogLUBy = actor;
                Db.InvFMoveOrdInstSerials.Add(s);
            }
            await Db.SaveChangesAsync();

            var rt = new MgRT_InvF_MoveOrd
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_InvF_MoveOrd = new() { hdr },
                Lst_InvF_MoveOrdDtl = dtls,
                Lst_InvF_MoveOrdInstLot = lots,
                Lst_InvF_MoveOrdInstSerial = serials
            };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_MoveOrd_Save), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_InvF_MoveOrd_Appr(MgRQ_InvF_MoveOrd? objRQ_InvF_MoveOrd)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_MoveOrd);
        if (!string.IsNullOrWhiteSpace(rq.strInvF_MoveOrd))
            rq.InvF_MoveOrd = TryDeserialize<InvFMoveOrd>(rq.strInvF_MoveOrd) ?? rq.InvF_MoveOrd;

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var no = (rq.iFMONo ?? rq.InvF_MoveOrd?.IF_MONo ?? "").Trim();
            if (string.IsNullOrEmpty(no)) throw new MgBizException(MgErr.InvF_MoveOrd_InvalidInput, "Thiếu mã phiếu điều chuyển (IF_MONo).");

            var doc = await Db.InvFMoveOrds.FirstOrDefaultAsync(x => x.IF_MONo == no)
                ?? throw new MgBizException(MgErr.InvF_MoveOrd_NotFound, $"Không tìm thấy phiếu điều chuyển '{no}'.");
            if (doc.IF_MOStatus != "PENDING")
                throw new MgBizException(MgErr.InvF_MoveOrd_InvalidStatus, $"Chỉ được duyệt phiếu điều chuyển PENDING (hiện tại: '{doc.IF_MOStatus}').");

            var dtls = await Db.InvFMoveOrdDtls.Where(x => x.IF_MONo == no).ToListAsync();
            foreach (var d in dtls)
            {
                var balOut = await Db.InvInventoryBalances.FirstOrDefaultAsync(b => b.InvCode == doc.InvCodeOut && b.ProductCode == d.ProductCode);
                if (balOut == null || balOut.QtyAvailOK < d.Qty)
                    throw new MgBizException(MgErr.InvF_InventoryOut_InsufficientStock, $"Kho xuất '{doc.InvCodeOut}' không đủ tồn cho '{d.ProductCode}'.");
            }

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            doc.IF_MOStatus = "APPROVE"; doc.ApprDTimeUTC = now; doc.ApprBy = actor; doc.LogLUDTimeUTC = now; doc.LogLUBy = actor;

            foreach (var d in dtls)
            {
                d.IF_MOStatusDtl = "APPROVE"; d.LogLUDTimeUTC = now; d.LogLUBy = actor;
                await AdjustBalanceAsync(doc.InvCodeOut, d.ProductCode, -d.Qty, netId, orgId, actor);
                await AdjustBalanceAsync(doc.InvCodeIn, d.ProductCode, d.Qty, netId, orgId, actor);
            }
            var moLots = await Db.InvFMoveOrdInstLots.Where(x => x.IF_MONo == no).ToListAsync();
            foreach (var l in moLots)
            {
                l.IF_MOILStatus = "APPROVE"; l.LogLUDTimeUTC = now; l.LogLUBy = actor;
                await AdjustBalanceLotAsync(doc.InvCodeOut, l.ProductCode, l.ProductLotNo, -l.Qty, "", "", netId, orgId, actor);
                await AdjustBalanceLotAsync(doc.InvCodeIn, l.ProductCode, l.ProductLotNo, l.Qty, "", "", netId, orgId, actor);
            }
            var moSerials = await Db.InvFMoveOrdInstSerials.Where(x => x.IF_MONo == no).ToListAsync();
            foreach (var s in moSerials)
            {
                s.IF_MOISStatus = "APPROVE"; s.LogLUDTimeUTC = now; s.LogLUBy = actor;
                var bs = await Db.InvInventoryBalanceSerials.FirstOrDefaultAsync(x => x.SerialNo == s.SerialNo);
                if (bs != null) { bs.InvCode = doc.InvCodeIn; bs.RefNo_Type = "MOVEORD"; bs.RefNo_PK = no; bs.LogLUDTimeUTC = now; bs.LogLUBy = actor; }
            }
            await Db.SaveChangesAsync();

            var rt = new MgRT_InvF_MoveOrd { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_MoveOrd = new() { doc }, Lst_InvF_MoveOrdDtl = dtls };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_MoveOrd_Appr), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_InvF_MoveOrd_Cancel(MgRQ_InvF_MoveOrd? objRQ_InvF_MoveOrd, string? ifMONo)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InvF_MoveOrd);
        if (!string.IsNullOrWhiteSpace(rq.strInvF_MoveOrd))
            rq.InvF_MoveOrd = TryDeserialize<InvFMoveOrd>(rq.strInvF_MoveOrd) ?? rq.InvF_MoveOrd;

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var no = (ifMONo ?? rq.iFMONo ?? rq.InvF_MoveOrd?.IF_MONo ?? "").Trim();
            if (string.IsNullOrEmpty(no)) throw new MgBizException(MgErr.InvF_MoveOrd_InvalidInput, "Thiếu mã phiếu điều chuyển (ifMONo).");

            var doc = await Db.InvFMoveOrds.FirstOrDefaultAsync(x => x.IF_MONo == no)
                ?? throw new MgBizException(MgErr.InvF_MoveOrd_NotFound, $"Không tìm thấy phiếu điều chuyển '{no}'.");
            if (doc.IF_MOStatus != "PENDING")
                throw new MgBizException(MgErr.InvF_MoveOrd_InvalidStatus, $"Không thể hủy phiếu điều chuyển ở trạng thái '{doc.IF_MOStatus}'.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            doc.IF_MOStatus = "CANCEL"; doc.CancelDTimeUTC = now; doc.CancelBy = actor; doc.LogLUDTimeUTC = now; doc.LogLUBy = actor;
            await Db.SaveChangesAsync();

            var rt = new MgRT_InvF_MoveOrd { c_K_DT_Sys = BuildSysInfo(tid), Lst_InvF_MoveOrd = new() { doc } };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_MoveOrd_Cancel), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_InvF_MoveOrd_GetSeq(MgWARQBase? objRQ_Seq_Common)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_Common);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var seq = await NextSeqAsync("IFMONo", "IFMO");
            var rt = new MgRT_Seq_Common { c_K_DT_Sys = BuildSysInfo(tid), Lst_SeqCode = new() { seq } };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_InvF_MoveOrd_GetSeq), tid)); }
    }

    // ========================================================================
    // 35. WA_Rpt_Inv_InventoryBalance (InventoryController.cs:5528)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Rpt_Inv_InventoryBalance(MgRQ_Inv_Balance? objRQ_Rpt_Inv_InventoryBalance, string? invCode, string? productCode, string? productGrpCode, string? reportDate)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Rpt_Inv_InventoryBalance);
        invCode ??= rq.invCode;
        productCode ??= rq.productCode;
        productGrpCode ??= rq.productGrpCode;

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var bals = await Db.InvInventoryBalances.ToListAsync();
            var prds = await Db.MstProducts.ToDictionaryAsync(p => p.ProductCode);

            var rows = bals
                .Where(b => string.IsNullOrWhiteSpace(invCode) || b.InvCode.Contains(invCode.Trim(), StringComparison.OrdinalIgnoreCase))
                .Where(b => string.IsNullOrWhiteSpace(productCode) || b.ProductCode.Equals(productCode.Trim(), StringComparison.OrdinalIgnoreCase))
                .Select(b =>
                {
                    prds.TryGetValue(b.ProductCode, out var p);
                    return new
                    {
                        b.OrgID, b.InvCode, b.ProductCode,
                        mp_ProductCodeBase = p?.ProductCodeBase ?? b.ProductCode,
                        mp_ProductCodeRoot = p?.ProductCodeRoot ?? b.ProductCode,
                        mp_ProductCodeUser = p?.ProductCodeUser ?? b.ProductCode,
                        mp_ProductName = p?.ProductName ?? "",
                        mp_ProductNameEN = p?.ProductNameEN ?? "",
                        mp_FlagLot = p?.FlagLot ?? "0",
                        mp_FlagSerial = p?.FlagSerial ?? "0",
                        mp_ProductType = p?.ProductType ?? "PRODUCT",
                        mp_UnitCode = p?.UnitCode ?? "CAI",
                        mp_ValConvert = p?.ValConvert ?? 1,
                        ProductGrpCode = p?.ProductGrpCode ?? "",
                        Qty = b.QtyTotalOK,
                        ValMixBase = p?.UPBuy ?? 0,
                        TotalVal = b.QtyTotalOK * (p?.UPBuy ?? 0)
                    };
                })
                .Where(x => string.IsNullOrWhiteSpace(productGrpCode) || x.ProductGrpCode.Equals(productGrpCode.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();

            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Rpt_Inv_InventoryBalance = rows }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Rpt_Inv_InventoryBalance), tid)); }
    }

    // ========================================================================
    // 36. WA_Mst_ProductGroup_Get (InventoryController.cs:5696)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Mst_ProductGroup_Get(MgRQ_Mst_Product? objRQ_Mst_ProductGroup)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_ProductGroup);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstProductGroups.Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.productGrpCode)) q = q.Where(x => x.ProductGrpCode == rq.productGrpCode.Trim());
            var list = await q.OrderBy(x => x.ProductGrpCode).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_ProductGroup = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_ProductGroup_Get), tid)); }
    }

    // ========================================================================
    // 37. WA_Sys_User_GetForCurrentUser (InventoryController.cs:5844)
    // ========================================================================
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

    // ========================================================================
    // 38. WA_Rpt_Summary_In_Out_Sup_PivotSpecial (InventoryController.cs:5968)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Rpt_Summary_In_Out_Sup_PivotSpecial(MgRQ_Inv_Balance? objRQ_Rpt_Summary_In_Out_Sup_PivotSpecial)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Rpt_Summary_In_Out_Sup_PivotSpecial);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var inSummary = await Db.InvFInventoryInDtls.Where(d => d.IF_InvInStatusDtl == "APPROVE")
                .GroupBy(d => d.ProductCode)
                .Select(g => new { ProductCode = g.Key, TotalIn = g.Sum(x => x.Qty), ValIn = g.Sum(x => x.ValInAfterDesc) })
                .ToDictionaryAsync(x => x.ProductCode);
            var outSummary = await Db.InvFInventoryOutDtls.Where(d => d.IF_InvOutStatusDtl == "APPROVE")
                .GroupBy(d => d.ProductCode)
                .Select(g => new { ProductCode = g.Key, TotalOut = g.Sum(x => x.Qty), ValOut = g.Sum(x => x.ValOutAfterDesc) })
                .ToDictionaryAsync(x => x.ProductCode);
            var prds = await Db.MstProducts.ToListAsync();
            var bals = await Db.InvInventoryBalances.GroupBy(b => b.ProductCode)
                .Select(g => new { ProductCode = g.Key, QtyEnd = g.Sum(x => x.QtyTotalOK) })
                .ToDictionaryAsync(x => x.ProductCode);

            var rows = prds.Select(p =>
            {
                inSummary.TryGetValue(p.ProductCode, out var i);
                outSummary.TryGetValue(p.ProductCode, out var o);
                bals.TryGetValue(p.ProductCode, out var b);
                return new
                {
                    p.ProductCode, p.ProductCodeUser, p.ProductName, p.UnitCode,
                    QtyIn = i?.TotalIn ?? 0, ValIn = i?.ValIn ?? 0,
                    QtyOut = o?.TotalOut ?? 0, ValOut = o?.ValOut ?? 0,
                    QtyEnd = b?.QtyEnd ?? 0
                };
            }).ToList();

            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Rpt_Summary_In_Out_Sup_PivotSpecial = rows }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Rpt_Summary_In_Out_Sup_PivotSpecial), tid)); }
    }

    // ========================================================================
    // 39. WA_Ser_RO_Get (InventoryController.cs:6101)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Ser_RO_Get(MgRQ_DmsOrder? objRQ_Ser_RO)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Ser_RO);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.SerRODocs.Where(x => x.FlagRORepair == "1");
            if (!string.IsNullOrWhiteSpace(rq.roNo)) q = q.Where(x => x.RONo == rq.roNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.roNoSys)) q = q.Where(x => x.RONoSys == rq.roNoSys.Trim());
            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Ser_RO = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Ser_RO_Get), tid)); }
    }

    // ========================================================================
    // 40, 41, 42. WA_Ord_OrderDL_Get (6239) / SR (6447) / SO (6655)
    // ========================================================================
    [HttpPost]
    public Task<IActionResult> WA_Ord_OrderDL_Get(MgRQ_DmsOrder? objRQ_Ord_OrderDL)
        => QueryDmsOrderAsync(objRQ_Ord_OrderDL, "DL", "Lst_Ord_OrderDL", nameof(WA_Ord_OrderDL_Get));

    [HttpPost]
    public Task<IActionResult> WA_Ord_OrderSR_Get(MgRQ_DmsOrder? objRQ_Ord_OrderSR)
        => QueryDmsOrderAsync(objRQ_Ord_OrderSR, "SR", "Lst_Ord_OrderSR", nameof(WA_Ord_OrderSR_Get));

    [HttpPost]
    public Task<IActionResult> WA_Ord_OrderSO_Get(MgRQ_DmsOrder? objRQ_Ord_OrderSO)
        => QueryDmsOrderAsync(objRQ_Ord_OrderSO, "SO", "Lst_Ord_OrderSO", nameof(WA_Ord_OrderSO_Get));

    private async Task<IActionResult> QueryDmsOrderAsync(MgRQ_DmsOrder? bound, string cat, string listPropName, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.DmsOrderDocs.Where(x => x.OrderCategory == cat);
            var noSys = cat switch { "DL" => rq.orderDLNoSys, "SR" => rq.orderSRNoSys, _ => rq.orderSONoSys } ?? rq.orderNoSys;
            if (!string.IsNullOrWhiteSpace(noSys)) q = q.Where(x => x.OrderNoSys == noSys.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productCode)) q = q.Where(x => x.ProductCode == rq.productCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productCodeUser)) q = q.Where(x => x.ProductCodeUser == rq.productCodeUser.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productName)) q = q.Where(x => EF.Functions.Like(x.ProductName, $"%{rq.productName.Trim()}%"));
            var statuses = SplitStatusList(rq.orderStatus);
            if (statuses.Count > 0) q = q.Where(x => statuses.Contains(x.OrderStatus));
            if (!string.IsNullOrWhiteSpace(rq.fromDate)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.fromDate.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.toDate)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.toDate.Trim() + " 23:59:59") <= 0);
            var apprFrom = rq.apprDTimeFrom ?? rq.fromApprDate;
            var apprTo = rq.apprDTimeTo ?? rq.toApprDate;
            if (!string.IsNullOrWhiteSpace(apprFrom)) q = q.Where(x => string.Compare(x.ApprDTimeUTC, apprFrom.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(apprTo)) q = q.Where(x => string.Compare(x.ApprDTimeUTC, apprTo.Trim() + " 23:59:59") <= 0);

            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            var data = new Dictionary<string, object?> { ["c_K_DT_Sys"] = BuildSysInfo(tid), [listPropName] = list };
            return PascalJson(BuildOkEntry(data));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ─── Helper cập nhật tồn kho & tồn lô (Side-effect thực) ───
    private async Task AdjustBalanceAsync(string invCode, string productCode, double delta, string netId, string orgId, string actor)
    {
        var now = NowUtcStr();
        var bal = await Db.InvInventoryBalances.FirstOrDefaultAsync(x => x.InvCode == invCode && x.ProductCode == productCode);
        if (bal == null)
        {
            bal = new InvInventoryBalance
            {
                OrgID = orgId, NetworkID = netId, InvCode = invCode, ProductCode = productCode,
                QtyTotalOK = Math.Max(0, delta), QtyAvailOK = Math.Max(0, delta),
                LogLUDTimeUTC = now, LogLUBy = actor
            };
            Db.InvInventoryBalances.Add(bal);
        }
        else
        {
            bal.QtyTotalOK = Math.Max(0, bal.QtyTotalOK + delta);
            bal.QtyAvailOK = Math.Max(0, bal.QtyAvailOK + delta);
            bal.LogLUDTimeUTC = now;
            bal.LogLUBy = actor;
        }
    }

    private async Task AdjustBalanceLotAsync(string invCode, string productCode, string lotNo, double delta, string prodDate, string expDate, string netId, string orgId, string actor)
    {
        if (string.IsNullOrWhiteSpace(lotNo)) return;
        var now = NowUtcStr();
        var lot = await Db.InvInventoryBalanceLots.FirstOrDefaultAsync(x => x.InvCode == invCode && x.ProductCode == productCode && x.ProductLotNo == lotNo);
        if (lot == null)
        {
            lot = new InvInventoryBalanceLot
            {
                OrgID = orgId, NetworkID = netId, InvCode = invCode, ProductCode = productCode, ProductLotNo = lotNo,
                QtyTotalOK = Math.Max(0, delta), QtyAvailOK = Math.Max(0, delta),
                ProductionDate = prodDate, ExpiredDate = expDate, ValDateExpired = expDate,
                LogLUDTimeUTC = now, LogLUBy = actor
            };
            Db.InvInventoryBalanceLots.Add(lot);
        }
        else
        {
            lot.QtyTotalOK = Math.Max(0, lot.QtyTotalOK + delta);
            lot.QtyAvailOK = Math.Max(0, lot.QtyAvailOK + delta);
            lot.LogLUDTimeUTC = now;
            lot.LogLUBy = actor;
        }
    }
}
