using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 InBrandController.cs — 44 action lõi tra cứu / xác thực / bảo hành PIN / xuất-kích hoạt / ghép tem-hộp-block-RFID.
/// Nguồn canonical: D:\idocNet\2019.9.MobileGate\Dev\V10\idN.MobileGate.Biz.Web\Controllers\InBrandController.cs (27.528 dòng).
/// </summary>
public class InBrandController(AppDbContext db, IConfiguration cfg) : MgApiControllerBase(db, cfg)
{
    private const string CtrlName = "InBrandController";

    // ─── Trang quản trị / tra cứu trực quan Razor View ───
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? boxNo, string? status)
    {
        var qStamps = Db.InvInventoryVerifiedIDs.AsQueryable();
        var qBoxes = Db.MapIDInBoxes.AsQueryable();
        var qInOuts = Db.InvVerifiedIDInOuts.AsQueryable();
        var qGen = Db.InvGenTimesList.AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qStamps = qStamps.Where(x => EF.Functions.Like(x.IDNo, kw) || EF.Functions.Like(x.ProductCode, kw) || EF.Functions.Like(x.mp_ProductName, kw) || EF.Functions.Like(x.BoxNo, kw));
            qBoxes = qBoxes.Where(x => EF.Functions.Like(x.IDNo, kw) || EF.Functions.Like(x.BoxNo, kw) || EF.Functions.Like(x.ProductCode, kw));
            qInOuts = qInOuts.Where(x => EF.Functions.Like(x.IVerifiedIDInOutNo, kw) || EF.Functions.Like(x.CustomerName, kw) || EF.Functions.Like(x.ProductCode, kw));
            qGen = qGen.Where(x => EF.Functions.Like(x.GenTimesNo, kw) || EF.Functions.Like(x.ProductCode, kw));
        }
        if (!string.IsNullOrWhiteSpace(boxNo))
        {
            var b = boxNo.Trim();
            qStamps = qStamps.Where(x => x.BoxNo == b);
            qBoxes = qBoxes.Where(x => x.BoxNo == b);
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            if (st == "IN") qStamps = qStamps.Where(x => x.FlagUI == "1" && x.FlagSales != "1");
            else if (st == "OUT") qStamps = qStamps.Where(x => x.FlagSales == "1");
            else if (st == "NG") qStamps = qStamps.Where(x => x.FlagNG == "1");
            qInOuts = qInOuts.Where(x => x.Status == st);
        }

        ViewBag.Q = q ?? "";
        ViewBag.BoxNo = boxNo ?? "";
        ViewBag.Status = status ?? "";
        ViewBag.Stamps = await qStamps.OrderByDescending(x => x.Id).Take(40).ToListAsync();
        ViewBag.BoxMaps = await qBoxes.OrderByDescending(x => x.Id).Take(40).ToListAsync();
        ViewBag.Blocks = await Db.MapBlocks.OrderByDescending(x => x.Id).Take(30).ToListAsync();
        ViewBag.InOuts = await qInOuts.OrderByDescending(x => x.Id).Take(30).ToListAsync();
        ViewBag.Pairs = await Db.MapStampPairHists.OrderByDescending(x => x.Id).Take(30).ToListAsync();
        ViewBag.Rfids = await Db.MapIDRFIds.OrderByDescending(x => x.Id).Take(30).ToListAsync();
        ViewBag.GenTimes = await qGen.OrderByDescending(x => x.Id).Take(20).ToListAsync();
        return View();
    }

    // ========================================================================
    // 1. WA_Inv_GenTimes_Get (InBrandController.cs:34)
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
            if (!string.IsNullOrWhiteSpace(rq.genTimesNo)) q = q.Where(x => EF.Functions.Like(x.GenTimesNo, $"%{rq.genTimesNo.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.productCode)) q = q.Where(x => x.ProductCode == rq.productCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.qrType)) q = q.Where(x => x.QRType == rq.qrType.Trim());
            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inv_GenTimes = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_GenTimes_Get), tid)); }
    }

    // ========================================================================
    // 2. WA_Inv_InventoryVerifiedID_AddMulti_ForGenInvFIn (InBrandController.cs:175)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Inv_InventoryVerifiedID_AddMulti_ForGenInvFIn(MgRQ_Inv_InventoryVerifiedID? objRQ_Inv_InventoryVerifiedID)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InventoryVerifiedID);
        if (rq.Lst_Inv_InventoryVerifiedID == null && !string.IsNullOrWhiteSpace(rq.strLstInvInventoryVerifiedID))
            rq.Lst_Inv_InventoryVerifiedID = TryDeserialize<List<InvInventoryVerifiedID>>(rq.strLstInvInventoryVerifiedID);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = rq.Lst_Inv_InventoryVerifiedID;
            if (items == null || items.Count == 0)
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Danh sách tem Lst_Inv_InventoryVerifiedID trống.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var saved = new List<InvInventoryVerifiedID>();

            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.IDNo))
                    throw new MgBizException(MgErr.InBrand_InvalidInput, "Thiếu mã tem IDNo.");
                var idNo = item.IDNo.Trim();
                var existing = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == idNo);
                if (existing != null)
                {
                    existing.InvCode = string.IsNullOrWhiteSpace(item.InvCode) ? existing.InvCode : item.InvCode;
                    existing.ProductCode = string.IsNullOrWhiteSpace(item.ProductCode) ? existing.ProductCode : item.ProductCode;
                    existing.ProductionLotNo = string.IsNullOrWhiteSpace(item.ProductionLotNo) ? existing.ProductionLotNo : item.ProductionLotNo;
                    existing.BoxNo = string.IsNullOrWhiteSpace(item.BoxNo) ? existing.BoxNo : item.BoxNo;
                    existing.FlagUI = "1"; existing.InvInDTime = now; existing.InvBy = actor;
                    existing.LUDTimeUTC = now; existing.LUBy = actor; existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
                    saved.Add(existing);
                }
                else
                {
                    item.Id = 0; item.IDNo = idNo;
                    item.NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? netId : item.NetworkID;
                    item.OrgID = string.IsNullOrWhiteSpace(item.OrgID) ? orgId : item.OrgID;
                    item.FlagUI = "1"; item.FlagSales = "0"; item.FlagNG = "0";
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
    // 3 & 4. WA_Inv_InventoryVerifiedID_UpdCanFromBox (308) / UpdBox (443)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Inv_InventoryVerifiedID_UpdCanFromBox(MgRQ_Inv_InventoryVerifiedID? objRQ_Inv_InventoryVerifiedID)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InventoryVerifiedID);
        if (rq.Lst_Inv_InventoryVerifiedID == null && !string.IsNullOrWhiteSpace(rq.strLstInvInventoryVerifiedID))
            rq.Lst_Inv_InventoryVerifiedID = TryDeserialize<List<InvInventoryVerifiedID>>(rq.strLstInvInventoryVerifiedID);

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = rq.Lst_Inv_InventoryVerifiedID;
            if (items == null || items.Count == 0)
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Danh sách cập nhật thùng (CanNo/BoxNo) trống.");

            var now = NowUtcStr();
            var updated = new List<InvInventoryVerifiedID>();
            foreach (var it in items)
            {
                if (string.IsNullOrWhiteSpace(it.BoxNo)) continue;
                var stamps = await Db.InvInventoryVerifiedIDs.Where(x => x.BoxNo == it.BoxNo.Trim()).ToListAsync();
                foreach (var s in stamps)
                {
                    s.CanNo = it.CanNo ?? ""; s.FlagCan = string.IsNullOrWhiteSpace(s.CanNo) ? "0" : "1";
                    s.MapCanDTimeUTC = now; s.MapCanBy = user; s.LogLUDTimeUTC = now; s.LogLUBy = user;
                    updated.Add(s);
                }
            }
            if (updated.Count == 0)
                throw new MgBizException(MgErr.InBrand_BoxNotFound, "Không tìm thấy tem nào thuộc BoxNo yêu cầu.");

            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), DTimeSys = now, Lst_Inv_InventoryVerifiedID = updated }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InventoryVerifiedID_UpdCanFromBox), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InventoryVerifiedID_UpdBox(List<InvInventoryVerifiedID>? Lst_Inv_InventoryVerifiedID, string? strLstInvInventoryVerifiedID, string? WAUserCode)
    {
        var body = await ReadRequestOrBoundAsync<MgRQ_Inv_InventoryVerifiedID>(null);
        var items = Lst_Inv_InventoryVerifiedID ?? body.Lst_Inv_InventoryVerifiedID;
        var rawStr = strLstInvInventoryVerifiedID ?? body.strLstInvInventoryVerifiedID;
        if ((items == null || items.Count == 0) && !string.IsNullOrWhiteSpace(rawStr))
            items = TryDeserialize<List<InvInventoryVerifiedID>>(rawStr);
        WAUserCode ??= body.WAUserCode;

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(body.GwUserCode, body.GwPassword);
            if (items == null || items.Count == 0)
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Thiếu danh sách tem cần cập nhật BoxNo.");

            var actor = string.IsNullOrWhiteSpace(WAUserCode) ? user : WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<InvInventoryVerifiedID>();
            foreach (var it in items)
            {
                if (string.IsNullOrWhiteSpace(it.IDNo)) continue;
                var s = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == it.IDNo.Trim())
                    ?? throw new MgBizException(MgErr.InBrand_IDNoNotFound, $"Không tìm thấy tem '{it.IDNo}'.");
                s.BoxNo = it.BoxNo ?? ""; s.FlagBox = string.IsNullOrWhiteSpace(s.BoxNo) ? "0" : "1";
                s.MapBoxDTimeUTC = now; s.MapBoxBy = actor; s.LogLUDTimeUTC = now; s.LogLUBy = actor;
                updated.Add(s);
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), DTimeSys = now, Lst_Inv_InventoryVerifiedID = updated }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InventoryVerifiedID_UpdBox), tid)); }
    }

    // ========================================================================
    // 5 & 6. WA_RptSv_Inv_InventoryVerifiedID_Get (591) / ForSearch (750)
    // ========================================================================
    [HttpPost]
    public Task<IActionResult> WA_RptSv_Inv_InventoryVerifiedID_Get(MgRQ_Inv_InventoryVerifiedID? objRQ_Inv_InventoryVerifiedID)
        => QueryVerifiedIDsAsync(objRQ_Inv_InventoryVerifiedID, nameof(WA_RptSv_Inv_InventoryVerifiedID_Get));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Rpt_Inv_InventoryVerifiedIDForSearch(MgRQ_Inv_InventoryVerifiedID? objRQ_Rpt_Inv_InventoryVerifiedIDForSearch)
        => QueryVerifiedIDsAsync(objRQ_Rpt_Inv_InventoryVerifiedIDForSearch, nameof(WA_RptSv_Rpt_Inv_InventoryVerifiedIDForSearch));

    private async Task<IActionResult> QueryVerifiedIDsAsync(MgRQ_Inv_InventoryVerifiedID? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvInventoryVerifiedIDs.AsQueryable();
            var mix = (rq.ObjectQRMix ?? rq.ObjectMixCode ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(mix))
                q = q.Where(x => x.IDNo == mix || x.BoxNo == mix || x.CanNo == mix || x.StampCode == mix);
            if (!string.IsNullOrWhiteSpace(rq.IDNo)) q = q.Where(x => EF.Functions.Like(x.IDNo, $"%{rq.IDNo.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.BoxNo)) q = q.Where(x => x.BoxNo == rq.BoxNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.CanNo)) q = q.Where(x => x.CanNo == rq.CanNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.ProductCode)) q = q.Where(x => x.ProductCode == rq.ProductCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.InvCode)) q = q.Where(x => x.InvCode == rq.InvCode.Trim());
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

    // ========================================================================
    // 7, 9, 10, 11, 12, 13. OutInv / OutGenInAndOut / Cancel / Precheck / Calc / OutGenOut
    // ========================================================================
    [HttpPost]
    public Task<IActionResult> WA_Inv_InventoryVerifiedID_OutInv(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
        => ProcessVerifiedIDOutAsync(objRQ_Inv_InventoryVerifiedID_OutInv, "OUTINV", nameof(WA_Inv_InventoryVerifiedID_OutInv));

    [HttpPost]
    public Task<IActionResult> WA_Inv_InvVerifiedID_OutGenInAndOut(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
        => ProcessVerifiedIDOutAsync(objRQ_Inv_InventoryVerifiedID_OutInv, "OUTGENINOUT", nameof(WA_Inv_InvVerifiedID_OutGenInAndOut));

    [HttpPost]
    public Task<IActionResult> WA_Inv_InvVerifiedID_OutGenOut(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
        => ProcessVerifiedIDOutAsync(objRQ_Inv_InventoryVerifiedID_OutInv, "OUTGENOUT", nameof(WA_Inv_InvVerifiedID_OutGenOut));

    private async Task<IActionResult> ProcessVerifiedIDOutAsync(MgRQ_Inv_InventoryVerifiedID_OutInv? bound, string refType, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var rawStamps = rq.lst_InventoryVerifiedID ?? rq.strLstInvInventoryVerifiedID;
        if (rq.Lst_Inv_InventoryVerifiedID == null && !string.IsNullOrWhiteSpace(rawStamps))
            rq.Lst_Inv_InventoryVerifiedID = TryDeserialize<List<InvInventoryVerifiedID>>(rawStamps);
        if (rq.Lst_Inv_VerifiedIDInOut == null && !string.IsNullOrWhiteSpace(rq.lst_InvVerifiedIDInOut))
            rq.Lst_Inv_VerifiedIDInOut = TryDeserialize<List<InvVerifiedIDInOut>>(rq.lst_InvVerifiedIDInOut);
        if (rq.Lst_Inv_InventoryGenBox == null && !string.IsNullOrWhiteSpace(rq.lst_InventoryGenBox))
            rq.Lst_Inv_InventoryGenBox = TryDeserialize<List<MgInvInventoryGenBox>>(rq.lst_InventoryGenBox);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = rq.Lst_Inv_InventoryVerifiedID ?? new List<InvInventoryVerifiedID>();
            var boxList = (rq.Lst_Inv_InventoryGenBox ?? new List<MgInvInventoryGenBox>())
                .Select(b => (b.BoxNo ?? b.QR_BoxNo ?? "").Trim())
                .Where(b => !string.IsNullOrEmpty(b))
                .Distinct()
                .ToList();
            if (boxList.Count > 0)
            {
                var boxStamps = await Db.InvInventoryVerifiedIDs.Where(x => boxList.Contains(x.BoxNo)).ToListAsync();
                foreach (var bs in boxStamps)
                {
                    if (!items.Any(i => i.IDNo == bs.IDNo)) items.Add(bs);
                }
            }
            if (items.Count == 0)
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Danh sách tem xuất kho trống (Lst_Inv_InventoryVerifiedID / lst_InventoryGenBox).");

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
                    ?? throw new MgBizException(MgErr.InBrand_IDNoNotFound, $"Không tìm thấy tem '{idNo}'.", ("IDNo", idNo));
                if (stamp.FlagSales == "1" && !string.IsNullOrEmpty(stamp.IF_InvOutNo))
                    throw new MgBizException(MgErr.InBrand_AlreadySoldOrOut, $"Tem '{idNo}' đã được xuất kho trước đó ({stamp.IF_InvOutNo}).", ("IDNo", idNo));

                stamp.FlagUI = "1";
                stamp.FlagSales = "1";
                stamp.IF_InvOutNo = string.IsNullOrWhiteSpace(rq.IF_InvOutNo) ? inOutNo : rq.IF_InvOutNo.Trim();
                stamp.IVerifiedIDInOutNo = inOutNo;
                stamp.InvOutDTime = now;
                stamp.InvOutBy = actor;
                if (!string.IsNullOrWhiteSpace(rq.CustomerCode)) { stamp.CustomerCode = rq.CustomerCode.Trim(); stamp.CustomerCodeCurr = rq.CustomerCode.Trim(); }
                stamp.LogLUDTimeUTC = now; stamp.LogLUBy = actor;
                processed.Add(stamp);
            }

            var doc = new InvVerifiedIDInOut
            {
                IVerifiedIDInOutNo = inOutNo, NetworkID = netId, OrgID = orgId,
                ProductCode = processed.FirstOrDefault()?.ProductCode ?? rq.ProductCode ?? "",
                ProductCodeUser = processed.FirstOrDefault()?.mp_ProductCodeUser ?? "",
                ProductName = processed.FirstOrDefault()?.mp_ProductName ?? "",
                QtyInit = processed.Count, QtyVerified = processed.Count, QtyPlan = processed.Count,
                RefNo = rq.RefNo ?? rq.IF_InvOutNo ?? "", RefNoSys = rq.RefNoSys ?? "", RefType = refType,
                InvOutType = rq.InvOutType ?? "OUT_SALE", InvCode = rq.InvCode ?? rq.InvOutCode ?? "",
                PlateNo = rq.PlateNo ?? "", TransportType = rq.TransportType ?? "", ReceivePlace = rq.ReceivePlace ?? "",
                CustomerCode = rq.CustomerCode ?? "", CustomerName = rq.CustomerName ?? "",
                Remark = rq.Remark ?? "", Status = "APPROVE",
                CreateDTimeUTC = now, CreateBy = actor, LogLUDTimeUTC = now, LogLUBy = actor
            };
            Db.InvVerifiedIDInOuts.Add(doc);
            await Db.SaveChangesAsync();

            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                IVerifiedIDInOutNo = inOutNo,
                Inv_VerifiedIDInOut = doc,
                Lst_Inv_VerifiedIDInOut = new[] { doc },
                Lst_Inv_InventoryVerifiedID = processed
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InvVerifiedID_Cancel(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
        => await CancelVerifiedIDInOutAsync(objRQ_Inv_InventoryVerifiedID_OutInv, nameof(WA_Inv_InvVerifiedID_Cancel));

    [HttpPost]
    public async Task<IActionResult> WA_Inv_VerifiedIDInOut_Cancel(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
        => await CancelVerifiedIDInOutAsync(objRQ_Inv_InventoryVerifiedID_OutInv, nameof(WA_Inv_VerifiedIDInOut_Cancel));

    private async Task<IActionResult> CancelVerifiedIDInOutAsync(MgRQ_Inv_InventoryVerifiedID_OutInv? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var no = (rq.IVerifiedIDInOutNo ?? rq.IF_InvOutNo ?? "").Trim();
            if (string.IsNullOrEmpty(no))
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Thiếu mã phiếu xuất tem (IVerifiedIDInOutNo).");

            var doc = await Db.InvVerifiedIDInOuts.FirstOrDefaultAsync(x => x.IVerifiedIDInOutNo == no)
                ?? throw new MgBizException(MgErr.InBrand_InOutNotFound, $"Không tìm thấy phiếu xuất tem '{no}'.");
            if (doc.Status == "CANCEL")
                throw new MgBizException(MgErr.InBrand_InOutAlreadyCancelled, $"Phiếu xuất tem '{no}' đã bị hủy trước đó.");

            var now = NowUtcStr();
            doc.Status = "CANCEL"; doc.LogLUDTimeUTC = now; doc.LogLUBy = user;

            var stamps = await Db.InvInventoryVerifiedIDs.Where(x => x.IVerifiedIDInOutNo == no).ToListAsync();
            foreach (var s in stamps)
            {
                s.FlagSales = "0"; s.IF_InvOutNo = ""; s.IVerifiedIDInOutNo = ""; s.InvOutDTime = ""; s.InvOutBy = "";
                s.LogLUDTimeUTC = now; s.LogLUBy = user;
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Inv_VerifiedIDInOut = doc, Lst_Inv_InventoryVerifiedID = stamps }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InvVerifiedID_OutGenInAndOutPrecheck(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InventoryVerifiedID_OutInv);
        var rawStamps = rq.lst_InventoryVerifiedID ?? rq.strLstInvInventoryVerifiedID;
        if (rq.Lst_Inv_InventoryVerifiedID == null && !string.IsNullOrWhiteSpace(rawStamps))
            rq.Lst_Inv_InventoryVerifiedID = TryDeserialize<List<InvInventoryVerifiedID>>(rawStamps);

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var ids = (rq.Lst_Inv_InventoryVerifiedID ?? new()).Select(x => x.IDNo?.Trim() ?? "").Where(x => x.Length > 0).Distinct().ToList();
            if (ids.Count == 0) throw new MgBizException(MgErr.InBrand_InvalidInput, "Danh sách tem cần kiểm tra trước xuất trống.");

            var found = await Db.InvInventoryVerifiedIDs.Where(x => ids.Contains(x.IDNo)).ToListAsync();
            var missing = ids.Except(found.Select(f => f.IDNo)).ToList();
            if (missing.Count > 0)
                throw new MgBizException(MgErr.InBrand_IDNoNotFound, $"Các tem không tồn tại: {string.Join(", ", missing)}");
            var alreadyOut = found.Where(f => f.FlagSales == "1").Select(f => f.IDNo).ToList();
            if (alreadyOut.Count > 0)
                throw new MgBizException(MgErr.InBrand_AlreadySoldOrOut, $"Các tem đã xuất kho: {string.Join(", ", alreadyOut)}");

            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid, "PRECHECK_OK"), Lst_Inv_InventoryVerifiedID = found }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InvVerifiedID_OutGenInAndOutPrecheck), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InvVerifiedID_CalcOutGenInAndOut(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InventoryVerifiedID_OutInv);
        var rawStamps = rq.lst_InventoryVerifiedID ?? rq.strLstInvInventoryVerifiedID;
        if (rq.Lst_Inv_InventoryVerifiedID == null && !string.IsNullOrWhiteSpace(rawStamps))
            rq.Lst_Inv_InventoryVerifiedID = TryDeserialize<List<InvInventoryVerifiedID>>(rawStamps);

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
    // 8 & 15 & 35. Warranty / PIN Activation & Dealer Update (1457 / 3237 / 12623)
    // ========================================================================
    [HttpPost]
    public Task<IActionResult> WA_RptSv_InvID_UpdWarrantyDateStartFromPIN(MgRQ_InvID_UpdWarrantyDateStartFromPIN? objRQ_InvID_UpdWarrantyDateStartFromPIN)
        => ActivateWarrantyFromPinAsync(objRQ_InvID_UpdWarrantyDateStartFromPIN, nameof(WA_RptSv_InvID_UpdWarrantyDateStartFromPIN));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_WarrantyDateStartFromPIN_Activate(MgRQ_InvID_UpdWarrantyDateStartFromPIN? objRQ_InvID_UpdWarrantyDateStartFromPIN)
        => ActivateWarrantyFromPinAsync(objRQ_InvID_UpdWarrantyDateStartFromPIN, nameof(WA_RptSv_WarrantyDateStartFromPIN_Activate));

    private async Task<IActionResult> ActivateWarrantyFromPinAsync(MgRQ_InvID_UpdWarrantyDateStartFromPIN? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        // Nguồn canonical InBrandController:1502/3237/12651 cho phép kích hoạt PIN công khai không bắt buộc Bearer login
        var (ok, authUser) = await CheckAuthorizeAsync(token, orgId);
        var user = ok ? authUser : (!string.IsNullOrWhiteSpace(rq.WAUserCode) ? rq.WAUserCode.Trim() : "public-pin");

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var idNo = (rq.idNo ?? "").Trim();
            var pin = (rq.pin ?? "").Trim();
            if (string.IsNullOrEmpty(idNo) || string.IsNullOrEmpty(pin))
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Cần nhập đủ mã tem (idNo) và mã cào PIN (pin).");

            var stamp = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == idNo)
                ?? throw new MgBizException(MgErr.InBrand_IDNoNotFound, $"Không tìm thấy tem '{idNo}'.", ("IDNo", idNo));

            if (!string.Equals(stamp.SecretNo, pin, StringComparison.Ordinal))
                throw new MgBizException(MgErr.InBrand_InvalidPIN, "Mã cào PIN không chính xác.", ("IDNo", idNo));

            if (!string.IsNullOrWhiteSpace(stamp.WarrantyDateStart))
                throw new MgBizException(MgErr.InBrand_WarrantyAlreadyActivated, $"Tem '{idNo}' đã kích hoạt bảo hành vào lúc {stamp.WarrantyDateStart}.", ("WarrantyDateStart", stamp.WarrantyDateStart));

            var now = NowUtcStr();
            stamp.WarrantyDateStart = now;
            if (!string.IsNullOrWhiteSpace(rq.dealerNameUser)) stamp.DealerNameUser = rq.dealerNameUser.Trim();
            if (!string.IsNullOrWhiteSpace(rq.phoneNoUser)) stamp.PhoneNoUser = rq.phoneNoUser.Trim();
            if (!string.IsNullOrWhiteSpace(rq.ipAddress)) stamp.IpAddress = rq.ipAddress.Trim();
            if (!string.IsNullOrWhiteSpace(rq.MapLongitude)) stamp.MapLongitude = rq.MapLongitude.Trim();
            if (!string.IsNullOrWhiteSpace(rq.MapLatitude)) stamp.MapLatitude = rq.MapLatitude.Trim();
            stamp.LogLUDTimeUTC = now; stamp.LogLUBy = user;
            await Db.SaveChangesAsync();

            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid, "ACTIVATED"), Inv_InventoryVerifiedID = stamp }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_InvID_UpdDealerNameUserFromPIN(MgRQ_InvID_UpdWarrantyDateStartFromPIN? objRQ_InvID_UpdWarrantyDateStartFromPIN)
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
            var stamp = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == idNo)
                ?? throw new MgBizException(MgErr.InBrand_IDNoNotFound, $"Không tìm thấy tem '{idNo}'.");
            if (!string.IsNullOrEmpty(pin) && !string.Equals(stamp.SecretNo, pin, StringComparison.Ordinal))
                throw new MgBizException(MgErr.InBrand_InvalidPIN, "Mã cào PIN không chính xác.");

            var now = NowUtcStr();
            stamp.DealerNameUser = rq.dealerNameUser ?? stamp.DealerNameUser;
            stamp.PhoneNoUser = rq.phoneNoUser ?? stamp.PhoneNoUser;
            stamp.LogLUDTimeUTC = now; stamp.LogLUBy = user;
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Inv_InventoryVerifiedID = stamp }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_RptSv_InvID_UpdDealerNameUserFromPIN), tid)); }
    }

    // ========================================================================
    // 14. WA_Inv_InvVerifiedID_GetStatusQR (InBrandController.cs:2812)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Inv_InvVerifiedID_GetStatusQR(MgRQ_Inv_InventoryVerifiedID? objRQ_Inv_InvVerifiedID_GetStatusQR)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InvVerifiedID_GetStatusQR);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var qr = (rq.ObjectQRMix ?? rq.ObjectMixCode ?? rq.IDNo ?? rq.BoxNo ?? "").Trim();
            if (string.IsNullOrEmpty(qr))
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Thiếu mã QR cần tra cứu (ObjectQRMix / IDNo / BoxNo).");

            var byId = await Db.InvInventoryVerifiedIDs.Where(x => x.IDNo == qr).ToListAsync();
            var byBox = byId.Count == 0 ? await Db.InvInventoryVerifiedIDs.Where(x => x.BoxNo == qr).ToListAsync() : new();
            var byCan = (byId.Count == 0 && byBox.Count == 0) ? await Db.InvInventoryVerifiedIDs.Where(x => x.CanNo == qr).ToListAsync() : new();

            var matches = byId.Count > 0 ? byId : byBox.Count > 0 ? byBox : byCan;
            if (matches.Count == 0)
                throw new MgBizException(MgErr.InBrand_IDNoNotFound, $"Không tìm thấy mã QR '{qr}' trong hệ thống.", ("ObjectQRMix", qr));

            var qrType = byId.Count > 0 ? "ID" : byBox.Count > 0 ? "BOX" : "CAN";
            var status = new
            {
                ObjectQRMix = qr,
                FlagIn = matches.Any(x => x.FlagUI == "1") ? "1" : "0",
                FlagOut = matches.Any(x => x.FlagSales == "1") ? "1" : "0",
                TotalQtyIDNo = matches.Count,
                QRMixType = qrType,
                ObjectQRMapMix = matches.First().BoxNo
            };

            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Inv_InvVerifiedID_GetStatusQR = new[] { status },
                Lst_Inv_InventoryVerified_OnlyID = matches.Select(m => new { m.IDNo, m.ProductCode, m.BoxNo, m.FlagUI, m.FlagSales, m.WarrantyDateStart }).ToList()
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InvVerifiedID_GetStatusQR), tid)); }
    }

    // ========================================================================
    // 16–24. Map_IDInBox: Add / Auto_Add / Auto_AddAutoMerge / Upd / GetAllByIDNo / GetInvOutByIDNo / AddPrecheck / UpdPrecheck / Merge
    // ========================================================================
    [HttpPost]
    public Task<IActionResult> WA_Map_IDInBox_Add(MgRQ_Map_IDInBox? objRQ_Map_IDInBox, string? strRQ_Map_IDInBox)
        => AddMapIdInBoxCoreAsync(objRQ_Map_IDInBox, strRQ_Map_IDInBox, autoMerge: false, precheckOnly: false, nameof(WA_Map_IDInBox_Add));

    [HttpPost]
    public Task<IActionResult> WA_Map_IDInBox_Auto_Add(MgRQ_Map_IDInBox? objRQ_Map_IDInBox, string? strRQ_Map_IDInBox)
        => AddMapIdInBoxCoreAsync(objRQ_Map_IDInBox, strRQ_Map_IDInBox, autoMerge: false, precheckOnly: false, nameof(WA_Map_IDInBox_Auto_Add));

    [HttpPost]
    public Task<IActionResult> WA_Map_IDInBox_Auto_AddAutoMerge(MgRQ_Map_IDInBox? objRQ_Map_IDInBox, string? strRQ_Map_IDInBox)
        => AddMapIdInBoxCoreAsync(objRQ_Map_IDInBox, strRQ_Map_IDInBox, autoMerge: true, precheckOnly: false, nameof(WA_Map_IDInBox_Auto_AddAutoMerge));

    [HttpPost]
    public Task<IActionResult> WA_Map_IDInBox_AddPrecheck(MgRQ_Map_IDInBox? objRQ_Map_IDInBox, string? strRQ_Map_IDInBox)
        => AddMapIdInBoxCoreAsync(objRQ_Map_IDInBox, strRQ_Map_IDInBox, autoMerge: false, precheckOnly: true, nameof(WA_Map_IDInBox_AddPrecheck));

    private async Task<IActionResult> AddMapIdInBoxCoreAsync(MgRQ_Map_IDInBox? bound, string? strJson, bool autoMerge, bool precheckOnly, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var overrideStr = strJson ?? rq.strRQ_Map_IDInBox;
        if (!string.IsNullOrWhiteSpace(overrideStr))
            rq = DeserializePreservingOuter(overrideStr, rq);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var list = rq.Lst_Map_IDInBox ?? (rq.Map_IDInBox != null ? new List<MapIDInBox> { rq.Map_IDInBox } : new List<MapIDInBox>());
            if (list.Count == 0 && !string.IsNullOrWhiteSpace(rq.IDNo) && !string.IsNullOrWhiteSpace(rq.BoxNo))
                list.Add(new MapIDInBox { IDNo = rq.IDNo, BoxNo = rq.BoxNo, ProductCode = rq.ProductCode ?? "", InvCode = rq.InvCode ?? "" });

            if (list.Count == 0)
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Danh sách ghép tem vào thùng (Lst_Map_IDInBox) trống.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var result = new List<MapIDInBox>();

            foreach (var it in list)
            {
                var idNo = (it.IDNo ?? "").Trim();
                var boxNo = (it.BoxNo ?? "").Trim();
                if (string.IsNullOrEmpty(idNo) || string.IsNullOrEmpty(boxNo))
                    throw new MgBizException(MgErr.InBrand_InvalidInput, "Mỗi dòng ghép hộp cần cả IDNo và BoxNo.");

                var dup = await Db.MapIDInBoxes.FirstOrDefaultAsync(x => x.IDNo == idNo && x.FlagActive == "1");
                if (dup != null)
                {
                    if (!autoMerge && dup.BoxNo != boxNo)
                        throw new MgBizException(MgErr.InBrand_DuplicateIDInBox, $"Tem '{idNo}' đã được ghép vào thùng '{dup.BoxNo}'.", ("IDNo", idNo), ("BoxNo", dup.BoxNo));
                    if (!precheckOnly)
                    {
                        dup.RefBoxNo = dup.BoxNo; dup.BoxNo = boxNo; dup.FlagMerge = autoMerge ? "1" : dup.FlagMerge;
                        dup.FlagReplace = "1"; dup.LogLUDTimeUTC = now; dup.LogLUBy = actor;
                    }
                    result.Add(dup);
                }
                else
                {
                    var row = new MapIDInBox
                    {
                        BoxNo = boxNo, IDNo = idNo, NetworkID = netId, OrgID = orgId,
                        InvCode = string.IsNullOrWhiteSpace(it.InvCode) ? "KHO_TONG" : it.InvCode.Trim(),
                        ProductCode = it.ProductCode ?? "", ProductCodeUser = it.ProductCodeUser ?? "",
                        ProductName = it.ProductName ?? "", RefBoxNo = it.RefBoxNo ?? "",
                        FlagActive = "1", FlagDuplicate = "0", FlagReplace = "0", FlagMerge = autoMerge ? "1" : "0",
                        CreateTmpDTime = now, CreateTmpBy = actor, MobileScanDTime = now,
                        LogLUDTimeUTC = now, LogLUBy = actor
                    };
                    if (!precheckOnly) Db.MapIDInBoxes.Add(row);
                    result.Add(row);
                }

                // Đồng bộ BoxNo ngược lại bảng InvInventoryVerifiedID
                if (!precheckOnly)
                {
                    var stamp = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == idNo);
                    if (stamp != null)
                    {
                        stamp.BoxNo = boxNo; stamp.FlagBox = "1"; stamp.FlagMap = "1";
                        stamp.MapBoxDTimeUTC = now; stamp.MapBoxBy = actor; stamp.LogLUDTimeUTC = now; stamp.LogLUBy = actor;
                    }
                }
            }

            if (!precheckOnly) await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid, precheckOnly ? "PRECHECK_OK" : "SAVED"), Lst_Map_IDInBox = result }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public Task<IActionResult> WA_Map_IDInBox_Upd(MgRQ_Map_IDInBox? objRQ_Map_IDInBox, string? strRQ_Map_IDInBox)
        => UpdMapIdInBoxCoreAsync(objRQ_Map_IDInBox, strRQ_Map_IDInBox, precheckOnly: false, nameof(WA_Map_IDInBox_Upd));

    [HttpPost]
    public Task<IActionResult> WA_Map_IDInBox_UpdPrecheck(MgRQ_Map_IDInBox? objRQ_Map_IDInBox, string? strRQ_Map_IDInBox)
        => UpdMapIdInBoxCoreAsync(objRQ_Map_IDInBox, strRQ_Map_IDInBox, precheckOnly: true, nameof(WA_Map_IDInBox_UpdPrecheck));

    private async Task<IActionResult> UpdMapIdInBoxCoreAsync(MgRQ_Map_IDInBox? bound, string? strJson, bool precheckOnly, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var overrideStr = strJson ?? rq.strRQ_Map_IDInBox;
        if (!string.IsNullOrWhiteSpace(overrideStr))
            rq = DeserializePreservingOuter(overrideStr, rq);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var boxNo = (rq.BoxNo ?? rq.Map_IDInBox?.BoxNo ?? "").Trim();
            if (string.IsNullOrEmpty(boxNo))
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Thiếu mã thùng BoxNo cần cập nhật.");

            var existing = await Db.MapIDInBoxes.Where(x => x.BoxNo == boxNo && x.FlagActive == "1").ToListAsync();
            if (existing.Count == 0)
                throw new MgBizException(MgErr.InBrand_BoxNotFound, $"Không tìm thấy thùng '{boxNo}'.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var newItems = rq.Lst_Map_IDInBox ?? new();
            foreach (var it in newItems)
            {
                var idCheck = (it.IDNo ?? "").Trim();
                if (string.IsNullOrEmpty(idCheck)) continue;
                var other = await Db.MapIDInBoxes.FirstOrDefaultAsync(x => x.IDNo == idCheck && x.FlagActive == "1" && x.BoxNo != boxNo);
                if (other != null)
                    throw new MgBizException(MgErr.InBrand_DuplicateIDInBox, $"Tem '{idCheck}' đã được ghép vào thùng khác '{other.BoxNo}'.", ("IDNo", idCheck), ("BoxNo", other.BoxNo));
            }
            if (!precheckOnly && newItems.Count > 0)
            {
                var now = NowUtcStr();
                foreach (var old in existing)
                {
                    old.FlagActive = "0"; old.LogLUDTimeUTC = now; old.LogLUBy = actor;
                    var oldStamp = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(s => s.IDNo == old.IDNo);
                    if (oldStamp != null && oldStamp.BoxNo == boxNo)
                    {
                        oldStamp.BoxNo = ""; oldStamp.FlagBox = "0"; oldStamp.LogLUDTimeUTC = now; oldStamp.LogLUBy = actor;
                    }
                }
                foreach (var it in newItems)
                {
                    var idNo = (it.IDNo ?? "").Trim();
                    if (string.IsNullOrEmpty(idNo)) continue;
                    Db.MapIDInBoxes.Add(new MapIDInBox
                    {
                        BoxNo = boxNo, IDNo = idNo, OrgID = orgId, NetworkID = string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID,
                        InvCode = string.IsNullOrWhiteSpace(it.InvCode) ? "KHO_TONG" : it.InvCode,
                        ProductCode = it.ProductCode ?? "", ProductCodeUser = it.ProductCodeUser ?? "",
                        ProductName = it.ProductName ?? "", FlagActive = "1", FlagReplace = "1",
                        CreateTmpDTime = now, CreateTmpBy = actor, MobileScanDTime = now, LogLUDTimeUTC = now, LogLUBy = actor
                    });
                    var stamp = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(s => s.IDNo == idNo);
                    if (stamp != null)
                    {
                        stamp.BoxNo = boxNo; stamp.FlagBox = "1"; stamp.FlagMap = "1";
                        stamp.MapBoxDTimeUTC = now; stamp.MapBoxBy = actor; stamp.LogLUDTimeUTC = now; stamp.LogLUBy = actor;
                    }
                }
                await Db.SaveChangesAsync();
            }

            var finalList = await Db.MapIDInBoxes.Where(x => x.BoxNo == boxNo && x.FlagActive == "1").ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Map_IDInBox = finalList }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Map_IDInBox_GetAllByIDNo(MgRQ_Map_IDInBox? objRQ_Map_IDInBox)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Map_IDInBox);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var idOrBox = (rq.ID_No ?? rq.IDNo ?? rq.BoxNo ?? "").Trim();
            if (string.IsNullOrEmpty(idOrBox))
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Thiếu mã tem hoặc mã thùng (ID_No / BoxNo).");

            var hit = await Db.MapIDInBoxes.FirstOrDefaultAsync(x => (x.IDNo == idOrBox || x.BoxNo == idOrBox) && x.FlagActive == "1");
            if (hit == null)
                throw new MgBizException(MgErr.InBrand_BoxNotFound, $"Không tìm thấy bản ghi ghép hộp cho '{idOrBox}'.");

            var allInBox = await Db.MapIDInBoxes.Where(x => x.BoxNo == hit.BoxNo && x.FlagActive == "1").OrderBy(x => x.IDNo).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Map_IDInBox = allInBox }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Map_IDInBox_GetAllByIDNo), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Map_IDInBox_GetInvOutByIDNo(MgRQ_Map_IDInBox? objRQ_Map_IDInBox)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Map_IDInBox);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var idNo = (rq.ID_No ?? rq.IDNo ?? "").Trim();
            var list = await Db.MapIDInBoxes.Where(x => (x.IDNo == idNo || x.BoxNo == idNo) && x.FlagActive == "1").ToListAsync();
            var stamps = await Db.InvInventoryVerifiedIDs.Where(x => x.IDNo == idNo || x.BoxNo == idNo).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Map_IDInBox = list, Lst_Inv_InventoryVerifiedID = stamps }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Map_IDInBox_GetInvOutByIDNo), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Map_IDInBox_Merge(MgRQ_Map_IDInBox? objRQ_Map_IDInBox, string? strRQ_Map_IDInBox)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Map_IDInBox);
        var overrideStr = strRQ_Map_IDInBox ?? rq.strRQ_Map_IDInBox;
        if (!string.IsNullOrWhiteSpace(overrideStr))
            rq = DeserializePreservingOuter(overrideStr, rq);

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var targetBox = (rq.BoxNo ?? rq.Map_IDInBox?.BoxNo ?? "").Trim();
            var sourceBox = (rq.RefBoxNo ?? rq.Map_IDInBox?.RefBoxNo ?? "").Trim();
            if (string.IsNullOrEmpty(targetBox) || string.IsNullOrEmpty(sourceBox))
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Cần cả thùng đích (BoxNo) và thùng nguồn (RefBoxNo) để gộp.");

            var srcRows = await Db.MapIDInBoxes.Where(x => x.BoxNo == sourceBox && x.FlagActive == "1").ToListAsync();
            if (srcRows.Count == 0)
                throw new MgBizException(MgErr.InBrand_BoxNotFound, $"Thùng nguồn '{sourceBox}' không tồn tại hoặc trống.");

            var now = NowUtcStr();
            foreach (var r in srcRows)
            {
                r.RefBoxNo = sourceBox; r.BoxNo = targetBox; r.FlagMerge = "1";
                r.LogLUDTimeUTC = now; r.LogLUBy = user;
                var stamp = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(s => s.IDNo == r.IDNo);
                if (stamp != null) { stamp.BoxNo = targetBox; stamp.LogLUDTimeUTC = now; stamp.LogLUBy = user; }
            }
            await Db.SaveChangesAsync();

            var merged = await Db.MapIDInBoxes.Where(x => x.BoxNo == targetBox && x.FlagActive == "1").ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid, "MERGED"), Lst_Map_IDInBox = merged }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Map_IDInBox_Merge), tid)); }
    }

    // ========================================================================
    // 25 & 26. WA_MstSv_Mst_Network_GetMinVersion (6055) / WA_Mst_Device_GetByDeviceID (6210)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_MstSv_Mst_Network_GetMinVersion(MgRQ_Device? objRQ_MstSv_Mst_Network)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_Mst_Network);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var targetNet = string.IsNullOrWhiteSpace(rq.NetworkIDFilter) ? (string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID) : rq.NetworkIDFilter;
            var net = await Db.MstSvNetworks.FirstOrDefaultAsync(x => x.NetworkID == targetNet)
                ?? throw new MgBizException(MgErr.InBrand_NetworkNotFound, $"Không tìm thấy network '{targetNet}'.");
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid, net.MinVersion), Lst_MstSv_Mst_Network = new[] { net } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_MstSv_Mst_Network_GetMinVersion), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Device_GetByDeviceID(MgRQ_Device? objRQ_Mst_Device)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Device);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var devId = (rq.DeviceID ?? "").Trim();
            if (string.IsNullOrEmpty(devId)) throw new MgBizException(MgErr.InBrand_InvalidInput, "Thiếu DeviceID.");
            var dev = await Db.MstDevices.FirstOrDefaultAsync(x => x.DeviceID == devId)
                ?? throw new MgBizException(MgErr.InBrand_DeviceNotFound, $"Không tìm thấy thiết bị '{devId}'.");
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_Device = new[] { dev } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_Device_GetByDeviceID), tid)); }
    }

    // ========================================================================
    // 27–33. OutGenInAndOut_Get/Search/Upd & ActivateSales / Get / Search / Upd
    // ========================================================================
    [HttpPost]
    public Task<IActionResult> WA_Inv_InvVerifiedID_OutGenInAndOut_Get(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
        => QueryVerifiedIDInOutAsync(objRQ_Inv_InventoryVerifiedID_OutInv, "OUTGENINOUT", nameof(WA_Inv_InvVerifiedID_OutGenInAndOut_Get));

    [HttpPost]
    public Task<IActionResult> WA_Inv_InvVerifiedID_OutGenInAndOut_Search(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
        => QueryVerifiedIDInOutAsync(objRQ_Inv_InventoryVerifiedID_OutInv, null, nameof(WA_Inv_InvVerifiedID_OutGenInAndOut_Search));

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InvVerifiedID_OutGenInAndOut_Upd(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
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
            if (!string.IsNullOrWhiteSpace(rq.PlateNo)) doc.PlateNo = rq.PlateNo.Trim();
            if (!string.IsNullOrWhiteSpace(rq.ReceivePlace)) doc.ReceivePlace = rq.ReceivePlace.Trim();
            if (!string.IsNullOrWhiteSpace(rq.Remark)) doc.Remark = rq.Remark.Trim();
            if (!string.IsNullOrWhiteSpace(rq.CustomerName)) doc.CustomerName = rq.CustomerName.Trim();
            doc.LogLUDTimeUTC = NowUtcStr(); doc.LogLUBy = user;
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Inv_VerifiedIDInOut = doc }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InvVerifiedID_OutGenInAndOut_Upd), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InvVerifiedID_ActivateSales(MgRQ_Inv_InvVerifiedID_ActivateSales? objRQ_Inv_InvVerifiedID_ActivateSales)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InvVerifiedID_ActivateSales);
        if (rq.Lst_Inv_InventoryVerifiedID == null && !string.IsNullOrWhiteSpace(rq.lst_InventoryVerifiedID))
            rq.Lst_Inv_InventoryVerifiedID = TryDeserialize<List<InvInventoryVerifiedID>>(rq.lst_InventoryVerifiedID);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = rq.Lst_Inv_InventoryVerifiedID ?? new();
            if (items.Count == 0 && !string.IsNullOrWhiteSpace(rq.IDNo))
                items.Add(new InvInventoryVerifiedID { IDNo = rq.IDNo });
            if (items.Count == 0)
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Danh sách tem kích hoạt bán hàng trống.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var no = string.IsNullOrWhiteSpace(rq.IVerifiedIDInOutNo)
                ? await NextSeqAsync("ActivateSalesNo", "ACT")
                : rq.IVerifiedIDInOutNo.Trim();

            var activated = new List<InvInventoryVerifiedID>();
            foreach (var it in items)
            {
                var stamp = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == it.IDNo.Trim())
                    ?? throw new MgBizException(MgErr.InBrand_IDNoNotFound, $"Không tìm thấy tem '{it.IDNo}'.");
                if (stamp.FlagSales == "1")
                    throw new MgBizException(MgErr.InBrand_AlreadySoldOrOut, $"Tem '{stamp.IDNo}' đã được kích hoạt bán hàng trước đó.");
                stamp.FlagSales = "1";
                stamp.IVerifiedIDInOutNo = no;
                stamp.CustomerCode = rq.CustomerCode ?? stamp.CustomerCode;
                stamp.CustomerCodeCurr = rq.CustomerCode ?? stamp.CustomerCodeCurr;
                stamp.InvOutDTime = rq.SalesDTime ?? now;
                stamp.InvOutBy = actor;
                stamp.LogLUDTimeUTC = now; stamp.LogLUBy = actor;
                activated.Add(stamp);
            }

            var doc = new InvVerifiedIDInOut
            {
                IVerifiedIDInOutNo = no, NetworkID = netId, OrgID = orgId,
                ProductCode = rq.ProductCode ?? activated.First().ProductCode,
                ProductCodeUser = activated.First().mp_ProductCodeUser,
                ProductName = activated.First().mp_ProductName,
                QtyInit = activated.Count, QtyVerified = activated.Count, QtyPlan = activated.Count,
                RefType = "ACTIVATESALES", SalesDTime = rq.SalesDTime ?? now, PackageDate = rq.PackageDate ?? "",
                CustomerCode = rq.CustomerCode ?? "", CustomerName = rq.CustomerName ?? "",
                Status = "APPROVE", CreateDTimeUTC = now, CreateBy = actor, LogLUDTimeUTC = now, LogLUBy = actor
            };
            Db.InvVerifiedIDInOuts.Add(doc);
            await Db.SaveChangesAsync();

            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                IVerifiedIDInOutNo = no,
                Inv_VerifiedIDInOut = doc,
                Lst_Inv_VerifiedIDInOut = new[] { doc },
                Lst_Inv_InventoryVerifiedID = activated
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InvVerifiedID_ActivateSales), tid)); }
    }

    [HttpPost]
    public Task<IActionResult> WA_Inv_InvVerifiedID_ActivateSales_Get(MgRQ_Inv_InvVerifiedID_ActivateSales? objRQ_Inv_InvVerifiedID_ActivateSales)
        => QueryActivateSalesAsync(objRQ_Inv_InvVerifiedID_ActivateSales, nameof(WA_Inv_InvVerifiedID_ActivateSales_Get));

    [HttpPost]
    public Task<IActionResult> WA_Inv_InvVerifiedID_ActivateSales_Search(MgRQ_Inv_InvVerifiedID_ActivateSales? objRQ_Inv_InvVerifiedID_ActivateSales)
        => QueryActivateSalesAsync(objRQ_Inv_InvVerifiedID_ActivateSales, nameof(WA_Inv_InvVerifiedID_ActivateSales_Search));

    private async Task<IActionResult> QueryActivateSalesAsync(MgRQ_Inv_InvVerifiedID_ActivateSales? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        return await QueryVerifiedIDInOutCoreAsync(rq.IVerifiedIDInOutNo, rq.ProductCode, "ACTIVATESALES", rq, actionName);
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InvVerifiedID_ActivateSales_Upd(MgRQ_Inv_InvVerifiedID_ActivateSales? objRQ_Inv_InvVerifiedID_ActivateSales)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InvVerifiedID_ActivateSales);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var no = (rq.IVerifiedIDInOutNo ?? "").Trim();
            var doc = await Db.InvVerifiedIDInOuts.FirstOrDefaultAsync(x => x.IVerifiedIDInOutNo == no)
                ?? throw new MgBizException(MgErr.InBrand_InOutNotFound, $"Không tìm thấy phiếu kích hoạt bán hàng '{no}'.");
            if (!string.IsNullOrWhiteSpace(rq.CustomerCode)) doc.CustomerCode = rq.CustomerCode.Trim();
            if (!string.IsNullOrWhiteSpace(rq.CustomerName)) doc.CustomerName = rq.CustomerName.Trim();
            if (!string.IsNullOrWhiteSpace(rq.SalesDTime)) doc.SalesDTime = rq.SalesDTime.Trim();
            doc.LogLUDTimeUTC = NowUtcStr(); doc.LogLUBy = user;
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Inv_VerifiedIDInOut = doc }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InvVerifiedID_ActivateSales_Upd), tid)); }
    }

    private async Task<IActionResult> QueryVerifiedIDInOutAsync(MgRQ_Inv_InventoryVerifiedID_OutInv? bound, string? refType, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        return await QueryVerifiedIDInOutCoreAsync(rq.IVerifiedIDInOutNo, rq.ProductCode, refType, rq, actionName);
    }

    private async Task<IActionResult> QueryVerifiedIDInOutCoreAsync(string? no, string? productCode, string? refType, MgWARQBase rq, string actionName)
    {
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvVerifiedIDInOuts.AsQueryable();
            if (!string.IsNullOrWhiteSpace(refType)) q = q.Where(x => x.RefType == refType);
            if (!string.IsNullOrWhiteSpace(no)) q = q.Where(x => x.IVerifiedIDInOutNo == no.Trim());
            if (!string.IsNullOrWhiteSpace(productCode)) q = q.Where(x => x.ProductCode == productCode.Trim());
            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            var nos = list.Select(x => x.IVerifiedIDInOutNo).ToList();
            var stamps = await Db.InvInventoryVerifiedIDs.Where(x => nos.Contains(x.IVerifiedIDInOutNo)).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inv_VerifiedIDInOut = list, Lst_Inv_InventoryVerifiedID = stamps }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ========================================================================
    // 36 & 37. WA_Seq_Common_Get (15400) / WA_Inbrand_Seq_Common_Get (15525)
    // ========================================================================
    [HttpPost]
    public Task<IActionResult> WA_Seq_Common_Get(MgRQ_Seq_Common? objRQ_Seq_Common)
        => GetCommonSeqAsync(objRQ_Seq_Common, nameof(WA_Seq_Common_Get));

    [HttpPost]
    public Task<IActionResult> WA_Inbrand_Seq_Common_Get(MgRQ_Seq_Common? objRQ_Seq_Common)
        => GetCommonSeqAsync(objRQ_Seq_Common, nameof(WA_Inbrand_Seq_Common_Get));

    private async Task<IActionResult> GetCommonSeqAsync(MgRQ_Seq_Common? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var type = string.IsNullOrWhiteSpace(rq.SequenceType) ? "INBRAND" : rq.SequenceType.Trim();
            var seq = await NextSeqAsync(type, type.Length > 4 ? type[..4].ToUpperInvariant() : type.ToUpperInvariant(), rq.Param_Prefix, rq.Param_Postfix);
            return PascalJson(BuildOkEntry(new MgRT_Seq_Common { c_K_DT_Sys = BuildSysInfo(tid), Lst_SeqCode = new() { seq } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ========================================================================
    // 38. WA_Map_StampPairHist_Add (InBrandController.cs:16744)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Map_StampPairHist_Add(MgRQ_Map_StampPairHist? objRQ_Map_StampPairHist, string? strRQ_Map_StampPairHist)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Map_StampPairHist);
        var raw = strRQ_Map_StampPairHist ?? rq.strRQ_Map_StampPairHist;
        if (!string.IsNullOrWhiteSpace(raw)) rq = DeserializePreservingOuter(raw, rq);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = rq.Lst_Map_StampPairHist ?? (rq.Map_StampPairHist != null ? new List<MapStampPairHist> { rq.Map_StampPairHist } : new());
            if (items.Count == 0)
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Danh sách ghép cặp tem trống (Lst_Map_StampPairHist).");

            var now = NowUtcStr();
            var pairNo = await NextSeqAsync("StampPairHstNo", "SPH");
            foreach (var it in items)
            {
                if (string.IsNullOrWhiteSpace(it.QR_ID) || string.IsNullOrWhiteSpace(it.QR_BoxNo))
                    throw new MgBizException(MgErr.InBrand_InvalidInput, "Cần cả QR_ID và QR_BoxNo khi ghép cặp tem.");
                it.Id = 0; it.NetworkID = netId; it.OrgID = orgId;
                it.StampPairHstNo = string.IsNullOrWhiteSpace(it.StampPairHstNo) ? pairNo : it.StampPairHstNo;
                it.FlagActive = "1"; it.CreateTmpDTime = now; it.CreateDTimeUTC = now; it.CreateBy = user;
                it.LogLUDTimeUTC = now; it.LogLUBy = user; it.TimeStamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
                Db.MapStampPairHists.Add(it);
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Map_StampPairHist = items }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Map_StampPairHist_Add), tid)); }
    }

    // ========================================================================
    // 39, 40, 41. WA_Map_Block_GetAllByIDNo (18026) / Add (18181) / Upd (18339)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Map_Block_GetAllByIDNo(MgRQ_Map_Block? objRQ_Map_Block)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Map_Block);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var key = (rq.BoxNo ?? rq.IDNo ?? "").Trim();
            if (string.IsNullOrEmpty(key)) throw new MgBizException(MgErr.InBrand_InvalidInput, "Thiếu BoxNo hoặc IDNo.");

            var map = await Db.MapIDInBoxes.FirstOrDefaultAsync(x => (x.IDNo == key || x.BoxNo == key) && x.FlagActive == "1");
            var boxNo = map?.BoxNo ?? key;
            var blocks = await Db.MapBlocks.Where(x => x.BoxNo == boxNo && x.FlagActive == "1").ToListAsync();
            if (blocks.Count == 0)
                throw new MgBizException(MgErr.InBrand_BlockNotFound, $"Không tìm thấy block cho '{key}'.");

            var ids = await Db.MapIDInBoxes.Where(x => x.BoxNo == boxNo && x.FlagActive == "1").ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Map_Block = blocks, Lst_Map_IDInBox = ids }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Map_Block_GetAllByIDNo), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Map_Block_Add(MgRQ_Map_Block? objRQ_Map_Block, string? strRQ_Map_Block)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Map_Block);
        var raw = strRQ_Map_Block ?? rq.strRQ_Map_Block;
        if (!string.IsNullOrWhiteSpace(raw)) rq = DeserializePreservingOuter(raw, rq);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var blk = rq.Map_Block ?? throw new MgBizException(MgErr.InBrand_InvalidInput, "Thiếu đối tượng Map_Block.");
            if (string.IsNullOrWhiteSpace(blk.BoxNo)) throw new MgBizException(MgErr.InBrand_InvalidInput, "Thiếu mã thùng BoxNo.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var existing = await Db.MapBlocks.FirstOrDefaultAsync(x => x.BoxNo == blk.BoxNo.Trim());
            if (existing != null)
            {
                if (!string.IsNullOrWhiteSpace(blk.ProductCode)) existing.ProductCode = blk.ProductCode;
                if (!string.IsNullOrWhiteSpace(blk.InvCode)) existing.InvCode = blk.InvCode;
                if (!string.IsNullOrWhiteSpace(blk.ShiftCode)) existing.ShiftCode = blk.ShiftCode;
                if (!string.IsNullOrWhiteSpace(blk.LotCode)) existing.LotCode = blk.LotCode;
                if (!string.IsNullOrWhiteSpace(blk.BlockType)) existing.BlockType = blk.BlockType;
                if (!string.IsNullOrWhiteSpace(blk.BlockLocalID)) existing.BlockLocalID = blk.BlockLocalID;
                if (!string.IsNullOrWhiteSpace(blk.Remark)) existing.Remark = blk.Remark;
                if (blk.Qty > 0) existing.Qty = blk.Qty;
                existing.QtyVerified = (rq.Lst_Map_IDInBox?.Count ?? 0) > 0 ? rq.Lst_Map_IDInBox!.Count : (blk.QtyVerified > 0 ? blk.QtyVerified : existing.QtyVerified);
                existing.LUDTimeUTC = now; existing.LUBy = actor; existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
                blk = existing;
            }
            else
            {
                blk.Id = 0; blk.BoxNo = blk.BoxNo.Trim(); blk.NetworkID = netId; blk.OrgID = orgId;
                blk.FlagActive = "1"; blk.QtyVerified = rq.Lst_Map_IDInBox?.Count ?? blk.QtyVerified;
                blk.CreateDTimeUTC = now; blk.CreateBy = user; blk.LogLUDTimeUTC = now; blk.LogLUBy = user;
                Db.MapBlocks.Add(blk);
            }

            foreach (var m in rq.Lst_Map_IDInBox ?? new())
            {
                if (string.IsNullOrWhiteSpace(m.IDNo)) continue;
                if (!await Db.MapIDInBoxes.AnyAsync(x => x.IDNo == m.IDNo.Trim() && x.BoxNo == blk.BoxNo && x.FlagActive == "1"))
                {
                    Db.MapIDInBoxes.Add(new MapIDInBox
                    {
                        BoxNo = blk.BoxNo, IDNo = m.IDNo.Trim(), NetworkID = netId, OrgID = orgId,
                        InvCode = blk.InvCode, ProductCode = blk.ProductCode, FlagActive = "1",
                        CreateTmpDTime = now, CreateTmpBy = user, MobileScanDTime = now, LogLUDTimeUTC = now, LogLUBy = user
                    });
                }
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Map_Block = new[] { blk } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Map_Block_Add), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Map_Block_Upd(MgRQ_Map_Block? objRQ_Map_Block, string? strRQ_Map_Block)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Map_Block);
        var raw = strRQ_Map_Block ?? rq.strRQ_Map_Block;
        if (!string.IsNullOrWhiteSpace(raw)) rq = DeserializePreservingOuter(raw, rq);

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var boxNo = (rq.BoxNo ?? rq.Map_Block?.BoxNo ?? "").Trim();
            var blk = await Db.MapBlocks.FirstOrDefaultAsync(x => x.BoxNo == boxNo)
                ?? throw new MgBizException(MgErr.InBrand_BlockNotFound, $"Không tìm thấy block '{boxNo}'.");
            if (rq.Map_Block != null)
            {
                if (!string.IsNullOrWhiteSpace(rq.Map_Block.ProductCode)) blk.ProductCode = rq.Map_Block.ProductCode;
                if (!string.IsNullOrWhiteSpace(rq.Map_Block.InvCode)) blk.InvCode = rq.Map_Block.InvCode;
                if (!string.IsNullOrWhiteSpace(rq.Map_Block.ShiftCode)) blk.ShiftCode = rq.Map_Block.ShiftCode;
                if (!string.IsNullOrWhiteSpace(rq.Map_Block.LotCode)) blk.LotCode = rq.Map_Block.LotCode;
                if (!string.IsNullOrWhiteSpace(rq.Map_Block.BlockLocalID)) blk.BlockLocalID = rq.Map_Block.BlockLocalID;
                if (!string.IsNullOrWhiteSpace(rq.Map_Block.Remark)) blk.Remark = rq.Map_Block.Remark;
                if (rq.Map_Block.Qty > 0) blk.Qty = rq.Map_Block.Qty;
                if (!string.IsNullOrWhiteSpace(rq.Map_Block.BlockType)) blk.BlockType = rq.Map_Block.BlockType;
            }
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            blk.LUDTimeUTC = now; blk.LUBy = actor; blk.LogLUDTimeUTC = now; blk.LogLUBy = actor;
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Map_Block = new[] { blk } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Map_Block_Upd), tid)); }
    }

    // ========================================================================
    // 42 & 43. WA_InvF_BrokenStamp_Get (22817) / Save (22950)
    // ========================================================================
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
            var no = string.IsNullOrWhiteSpace(hdr.IF_BSNo)
                ? await NextSeqAsync("IFBSNo", "BS")
                : hdr.IF_BSNo.Trim();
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
                var dtl = new InvFBrokenStampDtl { IF_BSNo = no, OrgID = orgId, IDNo = idNo, NetworkID = netId, LogLUDTimeUTC = now, LogLUBy = actor };
                Db.InvFBrokenStampDtls.Add(dtl);
                dtls.Add(dtl);
            }

            // Đánh dấu FlagNG = "1" trên các tem bị hỏng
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

    // ========================================================================
    // 44. WA_Map_ID_RFId_Add (InBrandController.cs:23098)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Map_ID_RFId_Add(MgRQ_Map_ID_RFId? objRQ_Map_ID_RFId, string? strRQ_Map_ID_RFId)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Map_ID_RFId);
        var raw = strRQ_Map_ID_RFId ?? rq.strRQ_Map_ID_RFId;
        if (!string.IsNullOrWhiteSpace(raw)) rq = DeserializePreservingOuter(raw, rq);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = rq.Lst_Map_ID_RFId ?? new();
            if (items.Count == 0)
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Danh sách ghép RFID trống (Lst_Map_ID_RFId).");

            var now = NowUtcStr();
            foreach (var it in items)
            {
                if (string.IsNullOrWhiteSpace(it.IDNo) || string.IsNullOrWhiteSpace(it.RFId))
                    throw new MgBizException(MgErr.InBrand_InvalidInput, "Mỗi dòng cần cả IDNo và RFId.");
                it.Id = 0; it.NetworkID = netId; it.OrgID = orgId;
                it.ShiftCode = string.IsNullOrWhiteSpace(it.ShiftCode) ? (rq.ShiftCode ?? "CA1") : it.ShiftCode;
                it.FlagActive = "1"; it.FlagSuccess = "1";
                it.CreateDTimeUTC = now; it.CreateBy = user; it.LogLUDTimeUTC = now; it.LogLUBy = user;
                Db.MapIDRFIds.Add(it);
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Map_ID_RFId = items }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Map_ID_RFId_Add), tid)); }
    }
}
