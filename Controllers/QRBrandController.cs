using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 QRBrandController.cs — 32 action POST lõi (Trạng thái QR, Kho, URL ProductCenter, Map thùng/Cặp/RFID, StorePoint, ExchangePoint, Đánh giá Rating, eTEM, Chủ đề thông báo, Box Add/Get/Out, NotifyUpdVersion).
/// Nguồn canonical: D:\idocNet\2019.9.MobileGate\Dev\V10\idN.MobileGate.Biz.Web\Controllers\QRBrandController.cs (15.554 dòng).
/// </summary>
public class QRBrandController(AppDbContext db, IConfiguration cfg) : MgApiControllerBase(db, cfg)
{
    private const string CtrlName = "QRBrandController";

    // ─── Trang quản trị / tra cứu trực quan Razor View (/QRBrand) ───
    [HttpGet]
    public async Task<IActionResult> Index(string? idNo, string? boxNo, string? userId, string? productCode, string? trackingCode)
    {
        var qStamps = Db.InvInventoryVerifiedIDs.AsQueryable();
        var qBox = Db.MapIDInBoxes.Where(x => x.FlagActive == "1");
        var qPoints = Db.RptSvNDStorePoints.AsQueryable();
        var qExchange = Db.RptSvNDExchangePoints.AsQueryable();
        var qRating = Db.RptSvNDRatingTimes.AsQueryable();

        if (!string.IsNullOrWhiteSpace(idNo))
        {
            var id = idNo.Trim();
            qStamps = qStamps.Where(x => x.IDNo == id);
            qBox = qBox.Where(x => x.IDNo == id);
        }
        if (!string.IsNullOrWhiteSpace(boxNo))
        {
            var b = boxNo.Trim();
            qStamps = qStamps.Where(x => x.BoxNo == b);
            qBox = qBox.Where(x => x.BoxNo == b);
        }
        if (!string.IsNullOrWhiteSpace(userId))
        {
            var u = userId.Trim();
            qPoints = qPoints.Where(x => x.UserID == u || x.PhoneNumber == u);
            qExchange = qExchange.Where(x => x.UserID == u || x.PhoneNumber == u);
            qRating = qRating.Where(x => x.UserID == u);
        }
        if (!string.IsNullOrWhiteSpace(productCode))
        {
            var p = productCode.Trim();
            qStamps = qStamps.Where(x => x.ProductCode == p);
            qRating = qRating.Where(x => x.ProductCode == p);
        }
        if (!string.IsNullOrWhiteSpace(trackingCode))
        {
            var tk = trackingCode.Trim();
            qStamps = qStamps.Where(x => x.IDNo == tk || x.StampCode == tk || x.BoxNo == tk);
        }

        ViewBag.IdNo = idNo ?? "";
        ViewBag.BoxNo = boxNo ?? "";
        ViewBag.UserId = userId ?? "";
        ViewBag.ProductCode = productCode ?? "";
        ViewBag.TrackingCode = trackingCode ?? "";

        ViewBag.Stamps = await qStamps.OrderByDescending(x => x.Id).Take(30).ToListAsync();
        ViewBag.BoxMaps = await qBox.OrderByDescending(x => x.Id).Take(30).ToListAsync();
        ViewBag.StorePoints = await qPoints.OrderByDescending(x => x.Id).Take(20).ToListAsync();
        ViewBag.ExchangePoints = await qExchange.OrderByDescending(x => x.Id).Take(20).ToListAsync();
        ViewBag.ProductRatings = await Db.RptSvNDProductRatings.OrderByDescending(x => x.RatingQty).Take(20).ToListAsync();
        ViewBag.RatingTimes = await qRating.OrderByDescending(x => x.Id).Take(20).ToListAsync();
        ViewBag.RatingStandards = await Db.MstRatingStandards.Where(x => x.FlagActive == "1").ToListAsync();
        ViewBag.EtemLogs = await Db.EltsEtemQueryLogs.OrderByDescending(x => x.Id).Take(20).ToListAsync();
        ViewBag.Topics = await Db.RptSvNDUserRegisterTopics.OrderByDescending(x => x.Id).Take(20).ToListAsync();
        ViewBag.Versions = await Db.MstNotifyUpdVersions.OrderByDescending(x => x.Id).Take(10).ToListAsync();
        return View();
    }

    // ========================================================================
    // 1, 2, 3. GetStatusQR / Mst_Inventory_Get / ProductCenter_ApiUrl_Get
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Inv_InvVerifiedID_GetStatusQR(MgRQ_Inv_InvVerifiedID_GetStatusQR? objRQ_Inv_InvVerifiedID_GetStatusQR)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InvVerifiedID_GetStatusQR);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var qr = (rq.ObjectQRMix ?? rq.ObjectMixCode ?? rq.IDNo ?? rq.BoxNo ?? rq.PalletNo ?? "").Trim();
            if (string.IsNullOrEmpty(qr))
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Thiếu mã QR (IDNo / BoxNo / PalletNo / ObjectQRMix).");

            var matches = await Db.InvInventoryVerifiedIDs
                .Where(x => x.IDNo == qr || x.BoxNo == qr || x.PalletNo == qr || x.CanNo == qr || x.StampCode == qr)
                .ToListAsync();
            if (matches.Count == 0)
                throw new MgBizException(MgErr.InvID_NotFound, $"Không tìm thấy mã QR '{qr}' trong hệ thống.", ("IDNo", qr));

            var first = matches.First();
            var prd = await Db.MstProducts.FirstOrDefaultAsync(p => p.ProductCode == first.ProductCode);
            var status = new
            {
                ObjectQRMix = qr,
                IDNo = first.IDNo,
                BoxNo = first.BoxNo,
                PalletNo = first.PalletNo,
                Status = first.Status,
                ProductCode = first.ProductCode,
                ProductName = !string.IsNullOrEmpty(first.mp_ProductName) ? first.mp_ProductName : (prd?.ProductName ?? ""),
                WarrantyDateStart = first.WarrantyDateStart,
                FlagSales = first.FlagSales,
                FlagIn = matches.Any(x => x.FlagUI == "1") ? "1" : "0",
                FlagOut = matches.Any(x => x.FlagSales == "1") ? "1" : "0",
                TotalQtyIDNo = matches.Count
            };
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Inv_InvVerifiedID_GetStatusQR = new[] { status },
                Lst_Inv_InventoryVerifiedID = matches
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InvVerifiedID_GetStatusQR), tid)); }
    }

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
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) q = q.Where(x => x.FlagActive == rq.FlagActive.Trim());
            if (!string.IsNullOrWhiteSpace(rq.invCode)) q = q.Where(x => EF.Functions.Like(x.InvBUPattern, $"%{rq.invCode.Trim()}%") || x.InvCode == rq.invCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.invKeyword))
            {
                var kw = $"%{rq.invKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.InvCode, kw) || EF.Functions.Like(x.InvName, kw));
            }
            var list = await q.OrderBy(x => x.InvCode).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_Inventory = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_Inventory_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_MstSv_ProductCenter_ApiUrl_Get(MgWARQBase? objRQ_MstSv_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_Sys_User);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var net = await Db.MstSvNetworks.FirstOrDefaultAsync(x => x.NetworkID == netId);
            var pimUrl = Cfg["ProductCenterApiUrl"] ?? "https://minipim.onrender.com/api";
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                ApiUrl = pimUrl,
                ProductCenterApiUrl = pimUrl,
                WSUrlAddr = net?.WSUrlAddr ?? pimUrl
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_MstSv_ProductCenter_ApiUrl_Get), tid)); }
    }

    // ========================================================================
    // 4–12. Map_IDInBox (Add/Get/Search/Del/Merge) / Map_StampPairHist (Add/Get) / Map_ID_RFId (Add/Search)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Map_IDInBox_Add(MgRQ_Map_IDInBox? objRQ_Map_IDInBox, string? strRQ_Map_IDInBox)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Map_IDInBox);
        var overrideStr = strRQ_Map_IDInBox ?? rq.strRQ_Map_IDInBox;
        if (!string.IsNullOrWhiteSpace(overrideStr)) rq = DeserializePreservingOuter(overrideStr, rq);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var list = rq.Lst_Map_IDInBox ?? (rq.Map_IDInBox != null ? new() { rq.Map_IDInBox } : new());
            if (list.Count == 0 && !string.IsNullOrWhiteSpace(rq.IDNo) && !string.IsNullOrWhiteSpace(rq.BoxNo))
                list.Add(new MapIDInBox { IDNo = rq.IDNo, BoxNo = rq.BoxNo, ProductCode = rq.ProductCode ?? "", InvCode = rq.InvCode ?? "KHO_TONG" });
            if (list.Count == 0) throw new MgBizException(MgErr.InBrand_InvalidInput, "Danh sách ghép thùng trống.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var saved = new List<MapIDInBox>();
            foreach (var it in list)
            {
                var idNo = (it.IDNo ?? "").Trim();
                var boxNo = (it.BoxNo ?? "").Trim();
                if (string.IsNullOrEmpty(idNo) || string.IsNullOrEmpty(boxNo))
                    throw new MgBizException(MgErr.InBrand_InvalidInput, "Cần cả IDNo và BoxNo.");

                var dup = await Db.MapIDInBoxes.FirstOrDefaultAsync(x => x.IDNo == idNo && x.FlagActive == "1");
                if (dup != null && dup.BoxNo != boxNo)
                    throw new MgBizException(MgErr.InBrand_DuplicateIDInBox, $"Tem '{idNo}' đã nằm trong thùng '{dup.BoxNo}'.", ("IDNo", idNo), ("BoxNo", dup.BoxNo));

                if (dup == null)
                {
                    var row = new MapIDInBox
                    {
                        BoxNo = boxNo, IDNo = idNo, NetworkID = netId, OrgID = orgId,
                        InvCode = string.IsNullOrWhiteSpace(it.InvCode) ? "KHO_TONG" : it.InvCode.Trim(),
                        ProductCode = it.ProductCode ?? "", ProductCodeUser = it.ProductCodeUser ?? "",
                        ProductName = it.ProductName ?? "", FlagActive = "1",
                        CreateTmpDTime = now, CreateTmpBy = actor, MobileScanDTime = now, LogLUDTimeUTC = now, LogLUBy = actor
                    };
                    Db.MapIDInBoxes.Add(row);
                    saved.Add(row);
                }
                else saved.Add(dup);

                var stamp = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == idNo);
                if (stamp != null)
                {
                    stamp.BoxNo = boxNo; stamp.FlagBox = "1"; stamp.FlagMap = "1";
                    stamp.MapBoxDTimeUTC = now; stamp.MapBoxBy = actor; stamp.LogLUDTimeUTC = now; stamp.LogLUBy = actor;
                }
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Map_IDInBox = saved }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Map_IDInBox_Add), tid)); }
    }

    [HttpPost]
    public Task<IActionResult> WA_Map_IDInBox_Get(MgRQ_Map_IDInBox? objRQ_Map_IDInBox)
        => QueryMapIdInBoxAsync(objRQ_Map_IDInBox, exactOnly: true, nameof(WA_Map_IDInBox_Get));

    [HttpPost]
    public Task<IActionResult> WA_Map_IDInBox_Search(MgRQ_Map_IDInBox? objRQ_Map_IDInBox)
        => QueryMapIdInBoxAsync(objRQ_Map_IDInBox, exactOnly: false, nameof(WA_Map_IDInBox_Search));

    private async Task<IActionResult> QueryMapIdInBoxAsync(MgRQ_Map_IDInBox? bound, bool exactOnly, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MapIDInBoxes.Where(x => x.FlagActive == "1");
            var idVal = (rq.ID_No ?? rq.IDNo ?? "").Trim();
            if (!string.IsNullOrEmpty(idVal))
                q = exactOnly ? q.Where(x => x.IDNo == idVal) : q.Where(x => EF.Functions.Like(x.IDNo, $"%{idVal}%"));
            if (!string.IsNullOrWhiteSpace(rq.BoxNo))
                q = exactOnly ? q.Where(x => x.BoxNo == rq.BoxNo.Trim()) : q.Where(x => EF.Functions.Like(x.BoxNo, $"%{rq.BoxNo.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.ProductCode)) q = q.Where(x => x.ProductCode == rq.ProductCode.Trim());
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Map_IDInBox = list
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Map_IDInBox_Del(MgRQ_Map_IDInBox? objRQ_Map_IDInBox, string? strRQ_Map_IDInBox)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Map_IDInBox);
        var overrideStr = strRQ_Map_IDInBox ?? rq.strRQ_Map_IDInBox;
        if (!string.IsNullOrWhiteSpace(overrideStr)) rq = DeserializePreservingOuter(overrideStr, rq);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var idVal = (rq.ID_No ?? rq.IDNo ?? "").Trim();
            var boxVal = (rq.BoxNo ?? "").Trim();
            if (string.IsNullOrEmpty(idVal) && string.IsNullOrEmpty(boxVal))
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Cần IDNo hoặc BoxNo để xóa ghép thùng.");

            var q = Db.MapIDInBoxes.Where(x => x.FlagActive == "1");
            if (!string.IsNullOrEmpty(idVal)) q = q.Where(x => x.IDNo == idVal);
            if (!string.IsNullOrEmpty(boxVal)) q = q.Where(x => x.BoxNo == boxVal);
            var rows = await q.ToListAsync();
            if (rows.Count == 0) throw new MgBizException(MgErr.InBrand_BoxNotFound, "Không tìm thấy dòng ghép thùng cần xóa.");

            var now = NowUtcStr();
            foreach (var r in rows)
            {
                r.FlagActive = "0"; r.LogLUDTimeUTC = now; r.LogLUBy = user;
                var st = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(s => s.IDNo == r.IDNo);
                if (st != null && st.BoxNo == r.BoxNo) { st.BoxNo = ""; st.FlagBox = "0"; st.LogLUDTimeUTC = now; st.LogLUBy = user; }
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid, "DELETED"), Lst_Map_IDInBox = rows }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Map_IDInBox_Del), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Map_IDInBox_Merge(MgRQ_Map_IDInBox? objRQ_Map_IDInBox, string? strRQ_Map_IDInBox)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Map_IDInBox);
        var overrideStr = strRQ_Map_IDInBox ?? rq.strRQ_Map_IDInBox;
        if (!string.IsNullOrWhiteSpace(overrideStr)) rq = DeserializePreservingOuter(overrideStr, rq);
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
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Cần cả BoxNo (thùng đích) và RefBoxNo (thùng nguồn).");
            var srcRows = await Db.MapIDInBoxes.Where(x => x.BoxNo == sourceBox && x.FlagActive == "1").ToListAsync();
            if (srcRows.Count == 0) throw new MgBizException(MgErr.InBrand_BoxNotFound, $"Thùng nguồn '{sourceBox}' trống hoặc không tồn tại.");
            var now = NowUtcStr();
            foreach (var r in srcRows)
            {
                r.RefBoxNo = sourceBox; r.BoxNo = targetBox; r.FlagMerge = "1"; r.LogLUDTimeUTC = now; r.LogLUBy = user;
                var st = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(s => s.IDNo == r.IDNo);
                if (st != null) { st.BoxNo = targetBox; st.LogLUDTimeUTC = now; st.LogLUBy = user; }
            }
            await Db.SaveChangesAsync();
            var merged = await Db.MapIDInBoxes.Where(x => x.BoxNo == targetBox && x.FlagActive == "1").ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid, "MERGED"), Lst_Map_IDInBox = merged }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Map_IDInBox_Merge), tid)); }
    }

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
            var items = rq.Lst_Map_StampPairHist ?? (rq.Map_StampPairHist != null ? new() { rq.Map_StampPairHist } : new());
            if (items.Count == 0) throw new MgBizException(MgErr.InBrand_InvalidInput, "Danh sách ghép cặp tem trống.");
            var now = NowUtcStr();
            var pairNo = await NextSeqAsync("StampPairHstNo", "SPH");
            foreach (var it in items)
            {
                if (string.IsNullOrWhiteSpace(it.QR_ID) || string.IsNullOrWhiteSpace(it.QR_BoxNo))
                    throw new MgBizException(MgErr.InBrand_InvalidInput, "Cần cả QR_ID và QR_BoxNo.");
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

    [HttpPost]
    public async Task<IActionResult> WA_Map_StampPairHist_Get(MgRQ_Map_StampPairHist? objRQ_Map_StampPairHist)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Map_StampPairHist);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MapStampPairHists.Where(x => x.FlagActive == "1");
            if (rq.Map_StampPairHist != null)
            {
                if (!string.IsNullOrWhiteSpace(rq.Map_StampPairHist.QR_ID)) q = q.Where(x => x.QR_ID == rq.Map_StampPairHist.QR_ID.Trim());
                if (!string.IsNullOrWhiteSpace(rq.Map_StampPairHist.QR_BoxNo)) q = q.Where(x => x.QR_BoxNo == rq.Map_StampPairHist.QR_BoxNo.Trim());
                if (!string.IsNullOrWhiteSpace(rq.Map_StampPairHist.StampPairHstNo)) q = q.Where(x => x.StampPairHstNo == rq.Map_StampPairHist.StampPairHstNo.Trim());
            }
            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Map_StampPairHist = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Map_StampPairHist_Get), tid)); }
    }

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
            if (items.Count == 0 && !string.IsNullOrWhiteSpace(rq.IDNo) && !string.IsNullOrWhiteSpace(rq.RFId))
                items.Add(new MapIDRFId { IDNo = rq.IDNo, RFId = rq.RFId });
            if (items.Count == 0) throw new MgBizException(MgErr.InBrand_InvalidInput, "Danh sách ghép RFID trống.");
            var now = NowUtcStr();
            foreach (var it in items)
            {
                if (string.IsNullOrWhiteSpace(it.IDNo) || string.IsNullOrWhiteSpace(it.RFId))
                    throw new MgBizException(MgErr.InBrand_InvalidInput, "Cần cả IDNo và RFId.");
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

    [HttpPost]
    public async Task<IActionResult> WA_Map_ID_RFId_Search(MgRQ_Map_ID_RFId? objRQ_Map_ID_RFId)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Map_ID_RFId);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MapIDRFIds.Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.IDNo)) q = q.Where(x => EF.Functions.Like(x.IDNo, $"%{rq.IDNo.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.RFId)) q = q.Where(x => x.RFId == rq.RFId.Trim());
            if (!string.IsNullOrWhiteSpace(rq.ShiftCode)) q = q.Where(x => x.ShiftCode == rq.ShiftCode.Trim());
            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Map_ID_RFId = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Map_ID_RFId_Search), tid)); }
    }

    // ========================================================================
    // 13–18. StorePoint (SummaryGet/SummarySearch/Get/Search) & ExchangePoint (Get/Search)
    // ========================================================================
    [HttpPost]
    public Task<IActionResult> WA_RptSvND_StorePoint_SummaryGet(MgRQ_RptSvND_StorePoint? objRQ_RptSvND_StorePoint)
        => QueryStorePointAsync(objRQ_RptSvND_StorePoint, includeDtl: true, nameof(WA_RptSvND_StorePoint_SummaryGet));

    [HttpPost]
    public Task<IActionResult> WA_RptSvND_StorePoint_SummarySearch(MgRQ_RptSvND_StorePoint? objRQ_RptSvND_StorePoint)
        => QueryStorePointAsync(objRQ_RptSvND_StorePoint, includeDtl: false, nameof(WA_RptSvND_StorePoint_SummarySearch));

    [HttpPost]
    public Task<IActionResult> WA_RptSvND_StorePoint_Get(MgRQ_RptSvND_StorePoint? objRQ_RptSvND_StorePoint)
        => QueryStorePointAsync(objRQ_RptSvND_StorePoint, includeDtl: true, nameof(WA_RptSvND_StorePoint_Get));

    [HttpPost]
    public Task<IActionResult> WA_RptSvND_StorePoint_Search(MgRQ_RptSvND_StorePoint? objRQ_RptSvND_StorePoint)
        => QueryStorePointAsync(objRQ_RptSvND_StorePoint, includeDtl: true, nameof(WA_RptSvND_StorePoint_Search));

    private async Task<IActionResult> QueryStorePointAsync(MgRQ_RptSvND_StorePoint? bound, bool includeDtl, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            var q = Db.RptSvNDStorePoints.Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.UserId)) q = q.Where(x => x.UserID == rq.UserId.Trim());
            if (!string.IsNullOrWhiteSpace(rq.PhoneNumber)) q = q.Where(x => x.PhoneNumber == rq.PhoneNumber.Trim());
            if (!string.IsNullOrWhiteSpace(rq.ProgramNoSys)) q = q.Where(x => x.ProgramNoSys == rq.ProgramNoSys.Trim());
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            foreach (var p in list)
                p.TotalValPointAvail = Math.Max(0, p.TotalValPoint - p.TotalValPointUsed - p.TotalValPointExpired);
            var prgs = list.Select(x => x.ProgramNoSys).Distinct().ToList();
            var dtls = includeDtl
                ? await Db.RptSvNDStorePointDtls.Where(d => prgs.Contains(d.ProgramNoSys)).OrderByDescending(d => d.Id).ToListAsync()
                : new();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_RptSvND_StorePoint = list,
                Lst_RptSvND_StorePointDtl = dtls
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public Task<IActionResult> WA_RptSvND_ExchangePoint_Get(MgRQ_RptSvND_ExchangePoint? objRQ_RptSvND_ExchangePoint)
        => QueryExchangePointAsync(objRQ_RptSvND_ExchangePoint, includeChildren: true, nameof(WA_RptSvND_ExchangePoint_Get));

    [HttpPost]
    public Task<IActionResult> WA_RptSvND_ExchangePoint_Search(MgRQ_RptSvND_ExchangePoint? objRQ_RptSvND_ExchangePoint)
        => QueryExchangePointAsync(objRQ_RptSvND_ExchangePoint, includeChildren: false, nameof(WA_RptSvND_ExchangePoint_Search));

    private async Task<IActionResult> QueryExchangePointAsync(MgRQ_RptSvND_ExchangePoint? bound, bool includeChildren, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            var q = Db.RptSvNDExchangePoints.Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.UserId)) q = q.Where(x => x.UserID == rq.UserId.Trim());
            if (!string.IsNullOrWhiteSpace(rq.ExchangeNo)) q = q.Where(x => x.ExchangeNo == rq.ExchangeNo.Trim());
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var nos = list.Select(x => x.ExchangeNo).ToList();
            var prds = includeChildren ? await Db.RptSvNDExchangePointInstProducts.Where(p => nos.Contains(p.ExchangeNo)).ToListAsync() : new();
            var prgs = includeChildren ? await Db.RptSvNDExchangePointInstPrograms.Where(p => nos.Contains(p.ExchangeNo)).ToListAsync() : new();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_RptSvND_ExchangePoint = list,
                Lst_RptSvND_ExchangePointInstProduct = prds,
                Lst_RptSvND_ExchangePointInstProgram = prgs
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ========================================================================
    // 19–25. RatingStandard / ProductRating / RatingTimes (Add/Update/GetLastestHist/SearchLastestHist)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Mst_RatingStandard_Search(MgRQ_Mst_RatingStandard? objRQ_Mst_RatingStandard)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_RatingStandard);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            var q = Db.MstRatingStandards.Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.ProductCode)) q = q.Where(x => x.ProductCode == rq.ProductCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.OrgID_PD)) q = q.Where(x => x.OrgID_PD == rq.OrgID_PD.Trim());
            var list = await q.OrderBy(x => x.RateStandardNo).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_RatingStandard = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_RatingStandard_Search), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSvND_ProductRating_Get(MgRQ_RptSvND_ProductRating? objRQ_RptSvND_ProductRating)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSvND_ProductRating);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            var q = Db.RptSvNDProductRatings.Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.ProductCode)) q = q.Where(x => x.ProductCode == rq.ProductCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.OrgID_PD)) q = q.Where(x => x.OrgID_PD == rq.OrgID_PD.Trim());
            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            var prdCodes = list.Select(x => x.ProductCode).ToList();
            var times = await Db.RptSvNDRatingTimes.Where(r => prdCodes.Contains(r.ProductCode) && r.FlagActive == "1").OrderByDescending(r => r.Id).Take(20).ToListAsync();
            var stds = await Db.MstRatingStandards.Where(s => prdCodes.Contains(s.ProductCode) && s.FlagActive == "1").ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_RptSvND_ProductRating = list,
                Lst_RptSvND_ProductRatingInstRateTimes = times,
                Lst_RptSvND_ProductRatingInstStandard = stds
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_RptSvND_ProductRating_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSvND_ProductRating_AllowRating_Search(MgRQ_RptSvND_ProductRating? objRQ_RptSvND_ProductRating)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSvND_ProductRating);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            var prds = await Db.MstProducts.Where(x => x.FlagActive == "1").OrderBy(x => x.ProductCode).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_RptSvND_ProductRating = prds }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_RptSvND_ProductRating_AllowRating_Search), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSvND_RatingTimes_Add(MgRQ_RptSvND_RatingTimes? objRQ_RptSvND_RatingTimes)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSvND_RatingTimes);
        if (rq.Lst_RptSvND_RatingTimesInstStandard == null && !string.IsNullOrWhiteSpace(rq.lst_RatingTimesInstStandard))
            rq.Lst_RptSvND_RatingTimesInstStandard = TryDeserialize<List<RptSvNDRatingTimesInstStandard>>(rq.lst_RatingTimesInstStandard);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            var prdCode = (rq.ProductCode ?? rq.RptSvND_RatingTimes?.ProductCode ?? "").Trim();
            if (string.IsNullOrEmpty(prdCode))
                throw new MgBizException(MgErr.InBrand_InvalidInput, "Thiếu mã sản phẩm ProductCode.");

            var now = NowUtcStr();
            var ratingNo = string.IsNullOrWhiteSpace(rq.RatingNo) ? await NextSeqAsync("RatingNo", "RT") : rq.RatingNo.Trim();
            var stds = rq.Lst_RptSvND_RatingTimesInstStandard ?? new();
            var val = rq.RatingTotalValue ?? rq.RptSvND_RatingTimes?.RatingTotalValue ?? (stds.Count > 0 ? Math.Round(stds.Average(s => s.RatingStandardValue), 2) : 5.0);

            var rtRow = new RptSvNDRatingTimes
            {
                RatingNo = ratingNo, OrgID = orgId, NetworkID = netId, ProductCode = prdCode,
                OrgID_PD = rq.OrgID_PD ?? orgId, UserID = rq.UserId ?? user, AccountId = rq.UserId ?? user,
                UserAvatar = rq.UserAvatar ?? "", UserName = rq.UserName ?? user,
                RatingTotalValue = val, Comment = rq.Comment ?? rq.RptSvND_RatingTimes?.Comment ?? "",
                Remark = rq.Remark ?? "", FlagActive = "1",
                CreateDTimeUTC = now, CreateBy = user, LUDTimeUTC = now, LUBy = user, LogLUDTimeUTC = now, LogLUBy = user
            };
            Db.RptSvNDRatingTimes.Add(rtRow);
            foreach (var st in stds)
            {
                st.Id = 0; st.RatingNo = ratingNo; st.NetworkID = netId; st.LogLUDTimeUTC = now; st.LogLUBy = user;
                Db.RptSvNDRatingTimesInstStandards.Add(st);
            }
            await Db.SaveChangesAsync();
            await RecalcProductRatingAsync(prdCode, netId, rtRow.OrgID_PD, user);
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_RptSvND_RatingTimes = new[] { rtRow }, Lst_RptSvND_RatingTimesInstStandard = stds }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_RptSvND_RatingTimes_Add), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSvND_RatingTimes_Update(MgRQ_RptSvND_RatingTimes? objRQ_RptSvND_RatingTimes, string? strRatingTimes)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSvND_RatingTimes);
        if (!string.IsNullOrWhiteSpace(strRatingTimes)) rq = DeserializePreservingOuter(strRatingTimes, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            var ratingNo = (rq.RatingNo ?? rq.RptSvND_RatingTimes?.RatingNo ?? "").Trim();
            var row = await Db.RptSvNDRatingTimes.FirstOrDefaultAsync(x => x.RatingNo == ratingNo)
                ?? throw new MgBizException(MgErr.RatingTimes_NotFound, $"Không tìm thấy lượt đánh giá '{ratingNo}'.");
            if (rq.RatingTotalValue.HasValue) row.RatingTotalValue = rq.RatingTotalValue.Value;
            else if (rq.RptSvND_RatingTimes is { RatingTotalValue: > 0 }) row.RatingTotalValue = rq.RptSvND_RatingTimes.RatingTotalValue;
            if (!string.IsNullOrWhiteSpace(rq.Comment)) row.Comment = rq.Comment.Trim();
            else if (!string.IsNullOrWhiteSpace(rq.RptSvND_RatingTimes?.Comment)) row.Comment = rq.RptSvND_RatingTimes.Comment.Trim();
            if (!string.IsNullOrWhiteSpace(rq.Remark)) row.Remark = rq.Remark.Trim();
            var now = NowUtcStr();
            row.LUDTimeUTC = now; row.LUBy = user; row.LogLUDTimeUTC = now; row.LogLUBy = user;
            await Db.SaveChangesAsync();
            await RecalcProductRatingAsync(row.ProductCode, netId, row.OrgID_PD, user);
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_RptSvND_RatingTimes = new[] { row } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_RptSvND_RatingTimes_Update), tid)); }
    }

    [HttpPost]
    public Task<IActionResult> WA_RptSvND_RatingTimes_GetLastestHist(MgRQ_RptSvND_RatingTimes? objRQ_RptSvND_RatingTimes)
        => QueryRatingHistAsync(objRQ_RptSvND_RatingTimes, includeStandards: true, nameof(WA_RptSvND_RatingTimes_GetLastestHist));

    [HttpPost]
    public Task<IActionResult> WA_RptSvND_RatingTimes_SearchLastestHist(MgRQ_RptSvND_RatingTimes? objRQ_RptSvND_RatingTimes)
        => QueryRatingHistAsync(objRQ_RptSvND_RatingTimes, includeStandards: false, nameof(WA_RptSvND_RatingTimes_SearchLastestHist));

    private async Task<IActionResult> QueryRatingHistAsync(MgRQ_RptSvND_RatingTimes? bound, bool includeStandards, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            var q = Db.RptSvNDRatingTimes.Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.UserId)) q = q.Where(x => x.UserID == rq.UserId.Trim());
            if (!string.IsNullOrWhiteSpace(rq.RatingNo)) q = q.Where(x => x.RatingNo == rq.RatingNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.ProductCode)) q = q.Where(x => x.ProductCode == rq.ProductCode.Trim());
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var nos = list.Select(x => x.RatingNo).ToList();
            var stds = includeStandards ? await Db.RptSvNDRatingTimesInstStandards.Where(s => nos.Contains(s.RatingNo)).ToListAsync() : new();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_RptSvND_RatingTimes = list,
                Lst_RptSvND_RatingTimesInstStandard = stds
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    private async Task RecalcProductRatingAsync(string productCode, string netId, string orgIdPd, string actor)
    {
        var times = await Db.RptSvNDRatingTimes.Where(x => x.ProductCode == productCode && x.FlagActive == "1").ToListAsync();
        var qty = times.Count;
        var avg = qty == 0 ? 0 : Math.Round(times.Average(t => t.RatingTotalValue), 2);
        var now = NowUtcStr();
        var prdRating = await Db.RptSvNDProductRatings.FirstOrDefaultAsync(x => x.ProductCode == productCode);
        if (prdRating == null)
        {
            var prd = await Db.MstProducts.FirstOrDefaultAsync(p => p.ProductCode == productCode);
            Db.RptSvNDProductRatings.Add(new RptSvNDProductRating
            {
                ProductCode = productCode, OrgID_PD = orgIdPd, NetworkID = netId,
                ProductCodeUser = prd?.ProductCodeUser ?? productCode, ProductName = prd?.ProductName ?? "",
                RatingQty = qty, RatingTotalValue = avg, CreateDTimeUTC = now, CreateBy = actor,
                FlagActive = "1", LogLUDTimeUTC = now, LogLUBy = actor
            });
        }
        else
        {
            prdRating.RatingQty = qty; prdRating.RatingTotalValue = avg;
            prdRating.LUDTimeUTC = now; prdRating.LUBy = actor; prdRating.LogLUDTimeUTC = now; prdRating.LogLUBy = actor;
        }
        await Db.SaveChangesAsync();
    }

    // ========================================================================
    // 26–32. Seq_Common / ELTS_eTEM_Search / UserRegisterTopic / BoxAdd / BoxGet / OutByBox / NotifyUpdVersion
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Seq_Common_Get(MgRQ_Seq_Common? objRQ_Seq_Common)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_Common);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var type = string.IsNullOrWhiteSpace(rq.SequenceType) ? "QRBRAND" : rq.SequenceType.Trim();
            var seq = await NextSeqAsync(type, type.Length > 4 ? type[..4].ToUpperInvariant() : type.ToUpperInvariant(), rq.Param_Prefix, rq.Param_Postfix);
            return PascalJson(BuildOkEntry(new MgRT_Seq_Common { c_K_DT_Sys = BuildSysInfo(tid), Lst_SeqCode = new() { seq } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Seq_Common_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_ELTS_eTEM_Search(MgRQ_ELTS_eTEM_Search? objRQ_ELTS_eTEM_Search)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_ELTS_eTEM_Search);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, authUser) = await CheckAuthorizeAsync(token, orgId);
        var user = ok ? authUser : (rq.UserID ?? "guest");

        try
        {
            var code = (rq.ProdID ?? rq.tx ?? rq.Box ?? rq.Carton ?? rq.PIN ?? "").Trim();
            if (string.IsNullOrEmpty(code) && !string.IsNullOrWhiteSpace(rq.URI))
                code = rq.URI.Trim().Split('/', '=').LastOrDefault() ?? rq.URI.Trim();

            var stamps = string.IsNullOrEmpty(code)
                ? await Db.InvInventoryVerifiedIDs.OrderByDescending(x => x.Id).Take(10).ToListAsync()
                : await Db.InvInventoryVerifiedIDs.Where(x => x.IDNo == code || x.StampCode == code || x.BoxNo == code || x.SecretNo == code || x.ProductCode == code).ToListAsync();

            if (!string.IsNullOrEmpty(code))
            {
                var now = NowUtcStr();
                Db.EltsEtemQueryLogs.Add(new EltsEtemQueryLog
                {
                    TrackingCode = code, IDNo = stamps.FirstOrDefault()?.IDNo ?? "",
                    PhoneNumber = rq.PhoneNumber ?? "", UserID = user,
                    MapLongitude = rq.MapLongitude ?? "", MapLatitude = rq.MapLatitude ?? "",
                    Location = rq.Location ?? "", QueryCount = 1, NetworkID = netId, OrgID = orgId,
                    CreateDTimeUTC = now, LogLUDTimeUTC = now
                });
                await Db.SaveChangesAsync();
            }

            var nnts = await Db.MstNNTs.Where(x => x.FlagActive == "1").Take(5).ToListAsync();
            var invs = await Db.InvoiceInvoices.OrderByDescending(x => x.Id).Take(5).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                TrackingCode = code,
                Lst_Mst_NNT = nnts,
                Lst_Rpt_Inv_InventoryBalanceSerialForSearch = stamps,
                Lst_Invoice_Invoice = invs
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_ELTS_eTEM_Search), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSvND_UserRegisterTopic_GetTopic(MgRQ_RptSvND_UserRegisterTopic? objRQ_RptSvND_UserRegisterTopic)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSvND_UserRegisterTopic);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            var q = Db.RptSvNDUserRegisterTopics.AsQueryable();
            var uid = !string.IsNullOrWhiteSpace(rq.UserID) ? rq.UserID.Trim() : user;
            if (!string.IsNullOrWhiteSpace(uid)) q = q.Where(x => x.UserID == uid || x.UserID == "kien");
            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_RptSvND_UserRegisterTopic = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_RptSvND_UserRegisterTopic_GetTopic), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InventoryVerifiedID_BoxAdd(MgRQ_Inv_InventoryVerifiedID? objRQ_Inv_InventoryVerifiedID)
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
            var items = rq.Lst_Inv_InventoryVerifiedID ?? new();
            if (items.Count == 0 && !string.IsNullOrWhiteSpace(rq.IDNo) && !string.IsNullOrWhiteSpace(rq.BoxNo))
                items.Add(new InvInventoryVerifiedID { IDNo = rq.IDNo, BoxNo = rq.BoxNo });
            if (items.Count == 0) throw new MgBizException(MgErr.InvID_ListEmpty, "Danh sách thêm vào thùng trống.");

            var now = NowUtcStr();
            var updated = new List<InvInventoryVerifiedID>();
            foreach (var it in items)
            {
                var idNo = (it.IDNo ?? "").Trim();
                var boxNo = (it.BoxNo ?? rq.BoxNo ?? "").Trim();
                if (string.IsNullOrEmpty(idNo) || string.IsNullOrEmpty(boxNo)) continue;
                var st = await Db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == idNo)
                    ?? throw new MgBizException(MgErr.InvID_NotFound, $"Không tìm thấy tem '{idNo}'.");
                st.BoxNo = boxNo; st.FlagBox = "1"; st.FlagMap = "1"; st.MapBoxDTimeUTC = now; st.MapBoxBy = user; st.LogLUDTimeUTC = now; st.LogLUBy = user;
                if (!await Db.MapIDInBoxes.AnyAsync(m => m.IDNo == idNo && m.BoxNo == boxNo && m.FlagActive == "1"))
                    Db.MapIDInBoxes.Add(new MapIDInBox { BoxNo = boxNo, IDNo = idNo, NetworkID = netId, OrgID = orgId, InvCode = st.InvCode, ProductCode = st.ProductCode, FlagActive = "1", CreateTmpDTime = now, CreateTmpBy = user, MobileScanDTime = now, LogLUDTimeUTC = now, LogLUBy = user });
                updated.Add(st);
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inv_InventoryVerifiedID = updated }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InventoryVerifiedID_BoxAdd), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InventoryVerifiedID_BoxGet(MgRQ_Inv_InventoryVerifiedID? objRQ_Inv_InventoryVerifiedID)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inv_InventoryVerifiedID);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvInventoryVerifiedIDs.Where(x => x.FlagBox == "1");
            if (!string.IsNullOrWhiteSpace(rq.BoxNo)) q = q.Where(x => x.BoxNo == rq.BoxNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.IDNo)) q = q.Where(x => x.IDNo == rq.IDNo.Trim());
            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inv_InventoryVerifiedID = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InventoryVerifiedID_BoxGet), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Inv_InventoryVerifiedID_OutByBox(MgRQ_Inv_InventoryVerifiedID_OutInv? objRQ_Inv_InventoryVerifiedID_OutInv)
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
            var boxNo = (rq.BoxNo ?? "").Trim();
            var stamps = !string.IsNullOrEmpty(boxNo)
                ? await Db.InvInventoryVerifiedIDs.Where(x => x.BoxNo == boxNo).ToListAsync()
                : new();
            if (stamps.Count == 0 && rq.Lst_Inv_InventoryVerifiedID is { Count: > 0 })
            {
                var boxes = rq.Lst_Inv_InventoryVerifiedID.Select(x => x.BoxNo).Where(b => !string.IsNullOrEmpty(b)).Distinct().ToList();
                var ids = rq.Lst_Inv_InventoryVerifiedID.Select(x => x.IDNo).Where(i => !string.IsNullOrEmpty(i)).Distinct().ToList();
                stamps = await Db.InvInventoryVerifiedIDs.Where(x => boxes.Contains(x.BoxNo) || ids.Contains(x.IDNo)).ToListAsync();
            }
            if (stamps.Count == 0) throw new MgBizException(MgErr.Box_NotFound, $"Không tìm thấy tem nào thuộc thùng '{boxNo}'.");

            var now = NowUtcStr();
            var no = string.IsNullOrWhiteSpace(rq.IVerifiedIDInOutNo) ? await NextSeqAsync("OutByBox", "OBOX") : rq.IVerifiedIDInOutNo.Trim();
            foreach (var s in stamps)
            {
                if (s.FlagSales == "1") throw new MgBizException(MgErr.InBrand_AlreadySoldOrOut, $"Tem '{s.IDNo}' đã xuất kho.");
                s.FlagUI = "1"; s.FlagSales = "1"; s.Status = "OUT"; s.IVerifiedIDInOutNo = no;
                s.IF_InvOutNo = rq.IF_InvOutNo ?? no; s.InvOutDTime = now; s.InvOutBy = user; s.LogLUDTimeUTC = now; s.LogLUBy = user;
            }
            var doc = new InvVerifiedIDInOut
            {
                IVerifiedIDInOutNo = no, NetworkID = netId, OrgID = orgId, ProductCode = stamps.First().ProductCode,
                QtyInit = stamps.Count, QtyVerified = stamps.Count, QtyPlan = stamps.Count,
                RefType = "OUTBYBOX", RefNo = boxNo, InvCode = rq.InvCode ?? stamps.First().InvCode,
                CustomerCode = rq.CustomerCode ?? "", CustomerName = rq.CustomerName ?? "",
                Status = "APPROVE", CreateDTimeUTC = now, CreateBy = user, LogLUDTimeUTC = now, LogLUBy = user
            };
            Db.InvVerifiedIDInOuts.Add(doc);
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), IVerifiedIDInOutNo = no, Inv_VerifiedIDInOut = doc, Lst_Inv_InventoryVerifiedID = stamps }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Inv_InventoryVerifiedID_OutByBox), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_NotifyUpdVersion_Get(MgRQ_Mst_NotifyUpdVersion? objRQ_Mst_NotifyUpdVersion)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_NotifyUpdVersion);
        var (token, netId, orgId, appVerHeader) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            var verStr = (!string.IsNullOrWhiteSpace(rq.AppVersion) ? rq.AppVersion : appVerHeader).Trim();
            var notify = await Db.MstNotifyUpdVersions.Where(x => x.FlagActive == "1").OrderByDescending(x => x.Id).FirstOrDefaultAsync();
            var net = await Db.MstSvNetworks.FirstOrDefaultAsync(x => x.NetworkID == netId);
            if (notify != null && !string.IsNullOrEmpty(verStr) && Version.TryParse(verStr, out var curV))
            {
                var minV = Version.TryParse(net?.MinVersion ?? notify.MinVersion, out var mv) ? mv : new Version(1, 0, 0);
                var defV = Version.TryParse(net?.DefaultVersion ?? notify.LatestVersion, out var dv) ? dv : new Version(2, 0, 0);
                notify.FlagNewVersion = curV < defV ? "1" : "0";
                notify.FlagForcedUpdate = curV < minV ? "1" : "0";
                notify.FlagStrongForcedUpdate = (curV < minV && curV < defV) ? "1" : "0";
            }
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_NotifyUpdVersion = notify != null ? new[] { notify } : Array.Empty<MstNotifyUpdVersion>() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_NotifyUpdVersion_Get), tid)); }
    }
}
