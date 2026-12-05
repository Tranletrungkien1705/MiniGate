using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% DMSController.cs (34 POST actions) — Khuyến mại, Giá, Voucher, Đơn hàng DL/SO/SR, Thanh toán.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/DMSController.cs
/// </summary>
public class DMSController : MgApiControllerBase
{
    private const string CtrlName = "DMS";

    public DMSController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    // ========================================================================
    // Razor Admin UI (/DMS)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? orderStatus, string? kind)
    {
        var kindU = (kind ?? "").Trim().ToUpperInvariant();
        var kw = string.IsNullOrWhiteSpace(q) ? null : $"%{q.Trim()}%";

        var qSo = Db.OrdOrderSOs.AsNoTracking().AsQueryable();
        var qDl = Db.OrdOrderDLs.AsNoTracking().AsQueryable();
        var qSr = Db.OrdOrderSRs.AsNoTracking().AsQueryable();
        if (kw != null)
        {
            qSo = qSo.Where(x => EF.Functions.Like(x.OrderSONoSys, kw) || EF.Functions.Like(x.OrderNo, kw) || EF.Functions.Like(x.CustomerName, kw));
            qDl = qDl.Where(x => EF.Functions.Like(x.OrderDLNoSys, kw) || EF.Functions.Like(x.OrderNo, kw) || EF.Functions.Like(x.CustomerName, kw));
            qSr = qSr.Where(x => EF.Functions.Like(x.OrderSRNoSys, kw) || EF.Functions.Like(x.OrderNo, kw) || EF.Functions.Like(x.CustomerName, kw));
        }
        if (!string.IsNullOrWhiteSpace(orderStatus))
        {
            var st = orderStatus.Trim();
            qSo = qSo.Where(x => x.OrderStatus == st);
            qDl = qDl.Where(x => x.OrderStatus == st);
            qSr = qSr.Where(x => x.OrderStatus == st);
        }

        ViewBag.Q = q ?? "";
        ViewBag.OrderStatus = orderStatus ?? "";
        ViewBag.Kind = kindU;
        ViewBag.OrdersSO = (kindU == "" || kindU == "SO") ? await qSo.OrderByDescending(x => x.Id).Take(100).ToListAsync() : new List<OrdOrderSO>();
        ViewBag.OrdersDL = (kindU == "" || kindU == "DL") ? await qDl.OrderByDescending(x => x.Id).Take(100).ToListAsync() : new List<OrdOrderDL>();
        ViewBag.OrdersSR = (kindU == "" || kindU == "SR") ? await qSr.OrderByDescending(x => x.Id).Take(100).ToListAsync() : new List<OrdOrderSR>();
        ViewBag.Promotions = await Db.PrmPromotions.AsNoTracking().OrderByDescending(x => x.Id).Take(50).ToListAsync();
        ViewBag.Prices = await Db.MstPrdPrices.AsNoTracking().OrderByDescending(x => x.Id).Take(50).ToListAsync();
        ViewBag.Payments = await Db.PmtPaymentOrders.AsNoTracking().OrderByDescending(x => x.Id).Take(50).ToListAsync();
        return View();
    }

    // ========================================================================
    // 1–4. Promotions (Prm_Promotion / CalcPrm / MainType / PrmType)
    // ========================================================================

    [HttpPost]
    public async Task<IActionResult> WA_Prm_Promotion_Get(MgRQ_Prm_Promotion? objRQ_Prm_Promotion)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Prm_Promotion);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.PrmPromotions.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.PRMCodeSys)) q = q.Where(x => x.PRMCodeSys == rq.PRMCodeSys.Trim());
            if (!string.IsNullOrWhiteSpace(rq.PRMCode)) q = q.Where(x => x.PRMCode == rq.PRMCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.PRMMainType)) q = q.Where(x => x.PRMMainType == rq.PRMMainType.Trim());
            if (!string.IsNullOrWhiteSpace(rq.PRMPrdType)) q = q.Where(x => x.PRMPrdType == rq.PRMPrdType.Trim());
            if (!string.IsNullOrWhiteSpace(rq.prmKeyword))
            {
                var kw = $"%{rq.prmKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.PRMCode, kw) || EF.Functions.Like(x.PRMName, kw));
            }
            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            var codes = list.Select(x => x.PRMCodeSys).ToList();
            var mains = await Db.PrmPromotionMains.AsNoTracking().Where(x => codes.Contains(x.PRMCodeSys)).ToListAsync();
            var prms = await Db.PrmPromotionPrms.AsNoTracking().Where(x => codes.Contains(x.PRMCodeSys)).ToListAsync();
            var specs = await Db.PrmPromotionPrmSpecs.AsNoTracking().Where(x => codes.Contains(x.PRMCodeSys)).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Prm_Promotion = list,
                Lst_Prm_PromotionMain = mains,
                Lst_Prm_PromotionPrm = prms,
                Lst_Prm_PromotionPrmSpec = specs
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Prm_Promotion_Get), tid)); }
    }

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
            var ord = rq.Ord_Order ?? new MgOrd_OrderCalcDto();
            var lines = rq.Lst_Ord_OrderDtl ?? ord.Lst_Ord_OrderDtl ?? new List<MgOrd_OrderLineDto>();
            if (lines.Count == 0)
                throw new MgBizException(MgErr.DMS_Ord_Order_CalcPrm, "Danh sách chi tiết đơn hàng tính khuyến mại trống.");

            var promos = await Db.PrmPromotions.AsNoTracking().Where(x => x.PRMStatus == "APPROVE").ToListAsync();
            var prmCodes = promos.Select(p => p.PRMCodeSys).ToList();
            var prmMains = await Db.PrmPromotionMains.AsNoTracking().Where(x => prmCodes.Contains(x.PRMCodeSys) && x.FlagActive == "1").ToListAsync();
            var prmRules = await Db.PrmPromotionPrms.AsNoTracking().Where(x => prmCodes.Contains(x.PRMCodeSys) && x.FlagActive == "1").ToListAsync();
            var prmSpecs = await Db.PrmPromotionPrmSpecs.AsNoTracking().Where(x => prmCodes.Contains(x.PRMCodeSys) && x.FlagActive == "1").ToListAsync();

            double totalOrd = 0, totalDiscount = 0, totalTax = 0;
            var applied = new List<PrmPromotion>();

            foreach (var d in lines)
            {
                if (d.UnitPrice <= 0 && d.UPrice is > 0) d.UnitPrice = d.UPrice.Value;
                var lineVal = d.Qty * d.UnitPrice;
                d.ValAmount = lineVal;

                var matchingSpec = prmSpecs.FirstOrDefault(s => s.RefCode == d.ProductCode);
                if (matchingSpec != null)
                {
                    var promo = promos.FirstOrDefault(p => p.PRMCodeSys == matchingSpec.PRMCodeSys);
                    var mainCond = prmMains.FirstOrDefault(m => m.PRMCodeSys == matchingSpec.PRMCodeSys);
                    var rule = prmRules.FirstOrDefault(r => r.PRMCodeSys == matchingSpec.PRMCodeSys);
                    if (promo != null && rule != null && (mainCond == null || d.Qty >= mainCond.Qty))
                    {
                        var rate = rule.UPRateDc > 0 ? rule.UPRateDc : rule.ValOrdRateDc;
                        var dcAmt = rate > 0 ? lineVal * rate / 100.0 : rule.UPDc * d.Qty;
                        d.DiscountRate = rate;
                        d.ValDiscount = dcAmt;
                        d.PRMCodeSys = promo.PRMCodeSys;
                        if (!applied.Any(a => a.PRMCodeSys == promo.PRMCodeSys)) applied.Add(promo);
                    }
                }
                else if (d.DiscountRate > 0)
                {
                    d.ValDiscount = lineVal * d.DiscountRate / 100.0;
                }

                var afterDc = Math.Max(0, lineVal - d.ValDiscount);
                d.ValTax = afterDc * d.VATRate / 100.0;
                totalOrd += lineVal;
                totalDiscount += d.ValDiscount;
                totalTax += d.ValTax;
            }

            ord.TotalValOrd = totalOrd;
            ord.TotalValDiscount = totalDiscount;
            ord.TotalValAfterDiscount = Math.Max(0, totalOrd - totalDiscount);
            ord.TotalValTax = totalTax;
            ord.TotalValAmount = ord.TotalValAfterDiscount + totalTax;
            ord.Lst_Ord_OrderDtl = lines;
            if (applied.Count > 0 && string.IsNullOrWhiteSpace(ord.PRMCodeSys))
                ord.PRMCodeSys = applied[0].PRMCodeSys;

            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Ord_Order = ord,
                Lst_Ord_OrderDtl = lines,
                Lst_Prm_Promotion = applied
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Ord_Order_CalcPrm), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_PromotionMainType_Get(MgRQ_Mst_PromotionMainType? objRQ_Mst_PromotionMainType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_PromotionMainType);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstPromotionMainTypes.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.flagActive)) q = q.Where(x => x.FlagActive == rq.flagActive.Trim());
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_PromotionMainType = await q.OrderBy(x => x.PRMMainType).ToListAsync() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_PromotionMainType_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_PromotionPrmType_Get(MgRQ_Mst_PromotionPrmType? objRQ_Mst_PromotionPrmType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_PromotionPrmType);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstPromotionPrmTypes.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.flagActive)) q = q.Where(x => x.FlagActive == rq.flagActive.Trim());
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_PromotionPrmType = await q.OrderBy(x => x.PRMPrmType).ToListAsync() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_PromotionPrmType_Get), tid)); }
    }

    // ========================================================================
    // 5–10. Master Catalogs (Customer / Product / ProductGroup / ProductType / Brand)
    // ========================================================================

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
            var q = Db.MstCustomers.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.flagSupplier)) q = q.Where(x => x.FlagSupplier == rq.flagSupplier.Trim());
            if (!string.IsNullOrWhiteSpace(rq.flagDealer)) q = q.Where(x => x.FlagDealer == rq.flagDealer.Trim());
            if (!string.IsNullOrWhiteSpace(rq.flagEndUser)) q = q.Where(x => x.FlagEndUser == rq.flagEndUser.Trim());
            if (!string.IsNullOrWhiteSpace(rq.customerKeyword))
            {
                var kw = $"%{rq.customerKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.CustomerCode, kw) || EF.Functions.Like(x.CustomerName, kw));
            }
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_Customer = await q.OrderBy(x => x.CustomerCode).ToListAsync() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_Customer_Get), tid)); }
    }

    [HttpPost]
    public Task<IActionResult> WA_Mst_Product_Get(MgRQ_Mst_Product? objRQ_Mst_Product)
        => QueryProductsAsync(objRQ_Mst_Product, nameof(WA_Mst_Product_Get));

    [HttpPost]
    public Task<IActionResult> WA_Mst_Product_Search(MgRQ_Mst_Product? objRQ_Mst_Product)
        => QueryProductsAsync(objRQ_Mst_Product, nameof(WA_Mst_Product_Search));

    private async Task<IActionResult> QueryProductsAsync(MgRQ_Mst_Product? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstProducts.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.productCode)) q = q.Where(x => x.ProductCode == rq.productCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productGrpCode)) q = q.Where(x => x.ProductGrpCode == rq.productGrpCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productType)) q = q.Where(x => x.ProductType == rq.productType.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productKeyword))
            {
                var kw = $"%{rq.productKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.ProductCode, kw) || EF.Functions.Like(x.ProductCodeUser, kw) || EF.Functions.Like(x.ProductName, kw));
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
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_ProductGroup_Get(MgRQ_Mst_ProductGroup? objRQ_Mst_ProductGroup)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_ProductGroup);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstProductGroups.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.productGrpCode)) q = q.Where(x => x.ProductGrpCode == rq.productGrpCode.Trim());
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_ProductGroup = await q.OrderBy(x => x.ProductGrpCode).ToListAsync() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_ProductGroup_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_ProductType_Get(MgRQ_DmsMst_ProductType? objRQ_Mst_ProductType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_ProductType);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstProductTypes.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.ProductType)) q = q.Where(x => x.ProductType == rq.ProductType.Trim());
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) q = q.Where(x => x.FlagActive == rq.FlagActive.Trim());
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_ProductType = await q.OrderBy(x => x.ProductType).ToListAsync() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_ProductType_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Brand_Get(MgRQ_Mst_Brand? objRQ_Mst_Brand)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Brand);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstBrands.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.brandCode)) q = q.Where(x => x.BrandCode == rq.brandCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.brandKeyword))
            {
                var kw = $"%{rq.brandKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.BrandCode, kw) || EF.Functions.Like(x.BrandName, kw));
            }
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_Brand = await q.OrderBy(x => x.BrandCode).ToListAsync() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_Brand_Get), tid)); }
    }

    // ========================================================================
    // 11–19. Orders DL / SO / SR (Save / Get / Approve)
    // ========================================================================

    [HttpPost]
    public async Task<IActionResult> WA_Ord_OrderDL_Save(MgRQ_Ord_OrderDL? objRQ_Ord_OrderDL, string? ordOrderDL)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Ord_OrderDL);
        if (!string.IsNullOrWhiteSpace(ordOrderDL)) rq = DeserializePreservingOuter(ordOrderDL, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var hdr = rq.Ord_OrderDL ?? throw new MgBizException(MgErr.DMS_Ord_OrderDL_Save, "Thiếu đối tượng Ord_OrderDL.");
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var no = string.IsNullOrWhiteSpace(hdr.OrderDLNoSys) ? await NextSeqAsync("OrdDLNo", "DL") : hdr.OrderDLNoSys.Trim();
            var existing = await Db.OrdOrderDLs.FirstOrDefaultAsync(x => x.OrderDLNoSys == no);

            if (rq.FlagIsDelete == "1")
            {
                if (existing == null) throw new MgBizException(MgErr.DMS_Ord_OrderDL_Get, $"Không tìm thấy đơn hàng DL '{no}'.");
                if (existing.OrderStatus == "APPROVE") throw new MgBizException(MgErr.DMS_Ord_OrderDL_Approve, "Không thể xóa đơn đã duyệt.");
                Db.OrdOrderDLDtls.RemoveRange(Db.OrdOrderDLDtls.Where(x => x.OrderDLNoSys == no));
                Db.OrdOrderDLOrdPrms.RemoveRange(Db.OrdOrderDLOrdPrms.Where(x => x.OrderDLNoSys == no));
                Db.OrdOrderDLPrms.RemoveRange(Db.OrdOrderDLPrms.Where(x => x.OrderDLNoSys == no));
                Db.OrdOrderDLInvoices.RemoveRange(Db.OrdOrderDLInvoices.Where(x => x.OrderDLNoSys == no));
                Db.OrdOrderDLs.Remove(existing);
                await SyncDmsOrderDocAsync("DL", no, delete: true, netId, orgId, actor, now);
                await Db.SaveChangesAsync();
                return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Ord_OrderDL = Array.Empty<OrdOrderDL>() }));
            }

            if (existing != null)
            {
                if (existing.OrderStatus == "APPROVE")
                    throw new MgBizException(MgErr.DMS_Ord_OrderDL_Save, $"Đơn hàng DL '{no}' đã duyệt, không thể sửa.");
                if (!string.IsNullOrWhiteSpace(hdr.OrderNo)) existing.OrderNo = hdr.OrderNo;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerCodeSys)) existing.CustomerCodeSys = hdr.CustomerCodeSys;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerCode)) existing.CustomerCode = hdr.CustomerCode;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerName)) existing.CustomerName = hdr.CustomerName;
                if (!string.IsNullOrWhiteSpace(hdr.Remark)) existing.Remark = hdr.Remark;
                if (hdr.TotalValOrderAppr > 0) existing.TotalValOrderAppr = hdr.TotalValOrderAppr;
                if (hdr.TotalValReceivables > 0) existing.TotalValReceivables = hdr.TotalValReceivables;
                existing.LUDTimeUTC = now; existing.LUBy = actor; existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
                hdr = existing;
                if (rq.Lst_Ord_OrderDLDtl != null)
                    Db.OrdOrderDLDtls.RemoveRange(Db.OrdOrderDLDtls.Where(x => x.OrderDLNoSys == no));
            }
            else
            {
                hdr.Id = 0; hdr.OrderDLNoSys = no; hdr.NetworkID = netId; hdr.OrgID = orgId;
                hdr.OrderNo = string.IsNullOrWhiteSpace(hdr.OrderNo) ? no : hdr.OrderNo;
                hdr.OrderType = string.IsNullOrWhiteSpace(hdr.OrderType) ? "DL" : hdr.OrderType;
                hdr.OrderStatus = string.IsNullOrWhiteSpace(hdr.OrderStatus) ? "PENDING" : hdr.OrderStatus;
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor; hdr.LUDTimeUTC = now; hdr.LUBy = actor;
                hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.OrdOrderDLs.Add(hdr);
            }

            var dtls = rq.Lst_Ord_OrderDLDtl ?? new List<OrdOrderDLDtl>();
            foreach (var d in dtls)
            {
                d.Id = 0; d.OrderDLNoSys = no; d.NetworkID = netId; d.OrderStatusDtl = hdr.OrderStatus;
                if (d.TPAppr <= 0) d.TPAppr = d.QtyAppr * d.UPAppr;
                d.LogLUDTimeUTC = now; d.LogLUBy = actor;
                Db.OrdOrderDLDtls.Add(d);
            }
            if (hdr.TotalValOrderAppr <= 0 && dtls.Count > 0)
            {
                hdr.TotalValOrderAppr = dtls.Sum(x => x.TPAppr);
                hdr.TotalValReceivables = hdr.TotalValOrderAppr - hdr.TotalValOrderDc;
                hdr.TotalValRemain = Math.Max(0, hdr.TotalValReceivables - hdr.TotalValPmt);
            }
            await SyncDmsOrderDocAsync("DL", no, delete: false, netId, orgId, actor, now, hdr.CustomerCodeSys, hdr.CustomerName, hdr.OrderStatus, hdr.TotalValReceivables);
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Ord_OrderDL = new[] { hdr }, Lst_Ord_OrderDLDtl = dtls }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Ord_OrderDL_Save), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Ord_OrderSO_Save(MgRQ_Ord_OrderSO? objRQ_Ord_OrderSO, string? ordOrderSO)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Ord_OrderSO);
        if (!string.IsNullOrWhiteSpace(ordOrderSO)) rq = DeserializePreservingOuter(ordOrderSO, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var hdr = rq.Ord_OrderSO ?? throw new MgBizException(MgErr.DMS_Ord_OrderSO_Save, "Thiếu đối tượng Ord_OrderSO.");
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var no = string.IsNullOrWhiteSpace(hdr.OrderSONoSys) ? await NextSeqAsync("OrdSONo", "SO") : hdr.OrderSONoSys.Trim();
            var existing = await Db.OrdOrderSOs.FirstOrDefaultAsync(x => x.OrderSONoSys == no);

            if (rq.FlagIsDelete == "1")
            {
                if (existing == null) throw new MgBizException(MgErr.DMS_Ord_OrderSO_Get, $"Không tìm thấy đơn hàng SO '{no}'.");
                if (existing.OrderStatus == "APPROVE") throw new MgBizException(MgErr.DMS_Ord_OrderSO_Approve, "Không thể xóa đơn đã duyệt.");
                Db.OrdOrderSODtls.RemoveRange(Db.OrdOrderSODtls.Where(x => x.OrderSONoSys == no));
                Db.OrdOrderSOs.Remove(existing);
                await SyncDmsOrderDocAsync("SO", no, delete: true, netId, orgId, actor, now);
                await Db.SaveChangesAsync();
                return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Ord_OrderSO = Array.Empty<OrdOrderSO>() }));
            }

            if (existing != null)
            {
                if (existing.OrderStatus == "APPROVE")
                    throw new MgBizException(MgErr.DMS_Ord_OrderSO_Save, $"Đơn hàng SO '{no}' đã duyệt, không thể sửa.");
                if (!string.IsNullOrWhiteSpace(hdr.OrderNo)) existing.OrderNo = hdr.OrderNo;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerCodeSys)) existing.CustomerCodeSys = hdr.CustomerCodeSys;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerCode)) existing.CustomerCode = hdr.CustomerCode;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerName)) existing.CustomerName = hdr.CustomerName;
                if (!string.IsNullOrWhiteSpace(hdr.Remark)) existing.Remark = hdr.Remark;
                if (hdr.TotalValOrderAppr > 0) existing.TotalValOrderAppr = hdr.TotalValOrderAppr;
                if (hdr.TotalValReceivables > 0) existing.TotalValReceivables = hdr.TotalValReceivables;
                existing.LUDTimeUTC = now; existing.LUBy = actor; existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
                hdr = existing;
                if (rq.Lst_Ord_OrderSODtl != null)
                    Db.OrdOrderSODtls.RemoveRange(Db.OrdOrderSODtls.Where(x => x.OrderSONoSys == no));
            }
            else
            {
                hdr.Id = 0; hdr.OrderSONoSys = no; hdr.NetworkID = netId; hdr.OrgID = orgId;
                hdr.OrderNo = string.IsNullOrWhiteSpace(hdr.OrderNo) ? no : hdr.OrderNo;
                hdr.OrderType = string.IsNullOrWhiteSpace(hdr.OrderType) ? "SO" : hdr.OrderType;
                hdr.OrderStatus = string.IsNullOrWhiteSpace(hdr.OrderStatus) ? "PENDING" : hdr.OrderStatus;
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor; hdr.LUDTimeUTC = now; hdr.LUBy = actor;
                hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.OrdOrderSOs.Add(hdr);
            }

            var dtls = rq.Lst_Ord_OrderSODtl ?? new List<OrdOrderSODtl>();
            foreach (var d in dtls)
            {
                d.Id = 0; d.OrderSONoSys = no; d.NetworkID = netId; d.OrderStatusDtl = hdr.OrderStatus;
                if (d.TPAppr <= 0) d.TPAppr = d.QtyAppr * d.UPAppr;
                d.LogLUDTimeUTC = now; d.LogLUBy = actor;
                Db.OrdOrderSODtls.Add(d);
            }
            if (hdr.TotalValOrderAppr <= 0 && dtls.Count > 0)
            {
                hdr.TotalValOrderAppr = dtls.Sum(x => x.TPAppr);
                hdr.TotalValReceivables = hdr.TotalValOrderAppr - hdr.TotalValOrderDc;
                hdr.TotalValRemain = Math.Max(0, hdr.TotalValReceivables - hdr.TotalValPmt);
            }
            await SyncDmsOrderDocAsync("SO", no, delete: false, netId, orgId, actor, now, hdr.CustomerCodeSys, hdr.CustomerName, hdr.OrderStatus, hdr.TotalValReceivables);
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Ord_OrderSO = new[] { hdr }, Lst_Ord_OrderSODtl = dtls }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Ord_OrderSO_Save), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Ord_OrderSR_Save(MgRQ_Ord_OrderSR? objRQ_Ord_OrderSR, string? ordOrderSR)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Ord_OrderSR);
        if (!string.IsNullOrWhiteSpace(ordOrderSR)) rq = DeserializePreservingOuter(ordOrderSR, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var hdr = rq.Ord_OrderSR ?? throw new MgBizException(MgErr.DMS_Ord_OrderSR_Save, "Thiếu đối tượng Ord_OrderSR.");
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var no = string.IsNullOrWhiteSpace(hdr.OrderSRNoSys) ? await NextSeqAsync("OrdSRNo", "SR") : hdr.OrderSRNoSys.Trim();
            var existing = await Db.OrdOrderSRs.FirstOrDefaultAsync(x => x.OrderSRNoSys == no);

            if (rq.FlagIsDelete == "1")
            {
                if (existing == null) throw new MgBizException(MgErr.DMS_Ord_OrderSR_Get, $"Không tìm thấy đơn hàng SR '{no}'.");
                if (existing.OrderStatus == "APPROVE") throw new MgBizException(MgErr.DMS_Ord_OrderSR_Approve, "Không thể xóa đơn đã duyệt.");
                Db.OrdOrderSRDtls.RemoveRange(Db.OrdOrderSRDtls.Where(x => x.OrderSRNoSys == no));
                Db.OrdOrderSRs.Remove(existing);
                await SyncDmsOrderDocAsync("SR", no, delete: true, netId, orgId, actor, now);
                await Db.SaveChangesAsync();
                return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Ord_OrderSR = Array.Empty<OrdOrderSR>() }));
            }

            if (existing != null)
            {
                if (existing.OrderStatus == "APPROVE")
                    throw new MgBizException(MgErr.DMS_Ord_OrderSR_Save, $"Đơn hàng SR '{no}' đã duyệt, không thể sửa.");
                if (!string.IsNullOrWhiteSpace(hdr.OrderNo)) existing.OrderNo = hdr.OrderNo;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerCodeSys)) existing.CustomerCodeSys = hdr.CustomerCodeSys;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerCode)) existing.CustomerCode = hdr.CustomerCode;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerName)) existing.CustomerName = hdr.CustomerName;
                if (!string.IsNullOrWhiteSpace(hdr.Remark)) existing.Remark = hdr.Remark;
                if (hdr.TotalValOrderAppr > 0) existing.TotalValOrderAppr = hdr.TotalValOrderAppr;
                if (hdr.TotalValReceivables > 0) existing.TotalValReceivables = hdr.TotalValReceivables;
                existing.LUDTimeUTC = now; existing.LUBy = actor; existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
                hdr = existing;
                if (rq.Lst_Ord_OrderSRDtl != null)
                    Db.OrdOrderSRDtls.RemoveRange(Db.OrdOrderSRDtls.Where(x => x.OrderSRNoSys == no));
            }
            else
            {
                hdr.Id = 0; hdr.OrderSRNoSys = no; hdr.NetworkID = netId; hdr.OrgID = orgId;
                hdr.OrderNo = string.IsNullOrWhiteSpace(hdr.OrderNo) ? no : hdr.OrderNo;
                hdr.OrderType = string.IsNullOrWhiteSpace(hdr.OrderType) ? "SR" : hdr.OrderType;
                hdr.OrderStatus = string.IsNullOrWhiteSpace(hdr.OrderStatus) ? "PENDING" : hdr.OrderStatus;
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor; hdr.LUDTimeUTC = now; hdr.LUBy = actor;
                hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.OrdOrderSRs.Add(hdr);
            }

            var dtls = rq.Lst_Ord_OrderSRDtl ?? new List<OrdOrderSRDtl>();
            foreach (var d in dtls)
            {
                d.Id = 0; d.OrderSRNoSys = no; d.NetworkID = netId; d.OrderStatusDtl = hdr.OrderStatus;
                if (d.TPAppr <= 0) d.TPAppr = d.QtyAppr * d.UPAppr;
                d.LogLUDTimeUTC = now; d.LogLUBy = actor;
                Db.OrdOrderSRDtls.Add(d);
            }
            if (hdr.TotalValOrderAppr <= 0 && dtls.Count > 0)
            {
                hdr.TotalValOrderAppr = dtls.Sum(x => x.TPAppr);
                hdr.TotalValReceivables = hdr.TotalValOrderAppr - hdr.TotalValOrderDc;
                hdr.TotalValRemain = Math.Max(0, hdr.TotalValReceivables - hdr.TotalValPmt);
            }
            await SyncDmsOrderDocAsync("SR", no, delete: false, netId, orgId, actor, now, hdr.CustomerCodeSys, hdr.CustomerName, hdr.OrderStatus, hdr.TotalValReceivables);
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Ord_OrderSR = new[] { hdr }, Lst_Ord_OrderSRDtl = dtls }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Ord_OrderSR_Save), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Ord_OrderDL_Get(MgRQ_Ord_OrderDL? objRQ_Ord_OrderDL)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Ord_OrderDL);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.OrdOrderDLs.AsNoTracking().AsQueryable();
            var no = rq.orderDLNoSys ?? rq.Ord_OrderDL?.OrderDLNoSys;
            if (!string.IsNullOrWhiteSpace(no)) q = q.Where(x => x.OrderDLNoSys == no.Trim());
            var stList = SplitStatusList(rq.orderStatus);
            if (stList.Count > 0) q = q.Where(x => stList.Contains(x.OrderStatus));
            if (!string.IsNullOrWhiteSpace(rq.fromDate)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.fromDate.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.toDate)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.toDate.Trim() + " 23:59:59") <= 0);
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var nos = list.Select(x => x.OrderDLNoSys).ToList();
            var dtls = await Db.OrdOrderDLDtls.AsNoTracking().Where(d => nos.Contains(d.OrderDLNoSys)).ToListAsync();
            var ordPrms = await Db.OrdOrderDLOrdPrms.AsNoTracking().Where(p => nos.Contains(p.OrderDLNoSys)).ToListAsync();
            var prms = await Db.OrdOrderDLPrms.AsNoTracking().Where(p => nos.Contains(p.OrderDLNoSys)).ToListAsync();
            var invs = await Db.OrdOrderDLInvoices.AsNoTracking().Where(i => nos.Contains(i.OrderDLNoSys)).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Ord_OrderDL = list,
                Lst_Ord_OrderDLDtl = dtls,
                Lst_Ord_OrderDLOrdPrm = ordPrms,
                Lst_Ord_OrderDLPrm = prms,
                Lst_Ord_OrderDLInvoice = invs
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Ord_OrderDL_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Ord_OrderSO_Get(MgRQ_Ord_OrderSO? objRQ_Ord_OrderSO)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Ord_OrderSO);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.OrdOrderSOs.AsNoTracking().AsQueryable();
            var no = rq.orderSONoSys ?? rq.Ord_OrderSO?.OrderSONoSys;
            if (!string.IsNullOrWhiteSpace(no)) q = q.Where(x => x.OrderSONoSys == no.Trim());
            var stList = SplitStatusList(rq.orderStatus);
            if (stList.Count > 0) q = q.Where(x => stList.Contains(x.OrderStatus));
            if (!string.IsNullOrWhiteSpace(rq.fromDate)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.fromDate.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.toDate)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.toDate.Trim() + " 23:59:59") <= 0);
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var nos = list.Select(x => x.OrderSONoSys).ToList();
            var dtls = await Db.OrdOrderSODtls.AsNoTracking().Where(d => nos.Contains(d.OrderSONoSys)).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Ord_OrderSO = list,
                Lst_Ord_OrderSODtl = dtls
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Ord_OrderSO_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Ord_OrderSR_Get(MgRQ_Ord_OrderSR? objRQ_Ord_OrderSR)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Ord_OrderSR);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.OrdOrderSRs.AsNoTracking().AsQueryable();
            var no = rq.orderSRNoSys ?? rq.Ord_OrderSR?.OrderSRNoSys;
            if (!string.IsNullOrWhiteSpace(no)) q = q.Where(x => x.OrderSRNoSys == no.Trim());
            var stList = SplitStatusList(rq.orderStatus);
            if (stList.Count > 0) q = q.Where(x => stList.Contains(x.OrderStatus));
            if (!string.IsNullOrWhiteSpace(rq.fromDate)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.fromDate.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.toDate)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.toDate.Trim() + " 23:59:59") <= 0);
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var nos = list.Select(x => x.OrderSRNoSys).ToList();
            var dtls = await Db.OrdOrderSRDtls.AsNoTracking().Where(d => nos.Contains(d.OrderSRNoSys)).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Ord_OrderSR = list,
                Lst_Ord_OrderSRDtl = dtls
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Ord_OrderSR_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Ord_OrderDL_Approve(MgRQ_Ord_OrderDL? objRQ_Ord_OrderDL, string? ordOrderDL)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Ord_OrderDL);
        if (!string.IsNullOrWhiteSpace(ordOrderDL)) rq = DeserializePreservingOuter(ordOrderDL, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var no = (rq.orderDLNoSys ?? rq.Ord_OrderDL?.OrderDLNoSys ?? rq.Lst_Ord_OrderDL?.FirstOrDefault()?.OrderDLNoSys ?? "").Trim();
            var ord = await Db.OrdOrderDLs.FirstOrDefaultAsync(x => x.OrderDLNoSys == no)
                ?? throw new MgBizException(MgErr.DMS_Ord_OrderDL_Approve, $"Không tìm thấy đơn hàng DL '{no}'.");
            if (ord.OrderStatus != "PENDING")
                throw new MgBizException(MgErr.DMS_Ord_OrderDL_Approve, $"Đơn '{no}' đang ở trạng thái '{ord.OrderStatus}', chỉ duyệt/hủy đơn PENDING.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var newStatus = rq.FlagAppr == "0" ? "CANCEL" : "APPROVE";
            ord.OrderStatus = newStatus;
            if (newStatus == "APPROVE") { ord.ApprDTimeUTC = now; ord.ApprBy = actor; } else { ord.CancelDTimeUTC = now; ord.CancelBy = actor; }
            ord.LogLUDTimeUTC = now; ord.LogLUBy = actor;
            foreach (var d in await Db.OrdOrderDLDtls.Where(x => x.OrderDLNoSys == no).ToListAsync()) d.OrderStatusDtl = newStatus;
            await SyncDmsOrderDocAsync("DL", no, delete: false, netId, orgId, actor, now, ord.CustomerCodeSys, ord.CustomerName, newStatus, ord.TotalValReceivables);
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Ord_OrderDL = new[] { ord } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Ord_OrderDL_Approve), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Ord_OrderSO_Approve(MgRQ_Ord_OrderSO? objRQ_Ord_OrderSO, string? ordOrderSO)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Ord_OrderSO);
        if (!string.IsNullOrWhiteSpace(ordOrderSO)) rq = DeserializePreservingOuter(ordOrderSO, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var no = (rq.orderSONoSys ?? rq.Ord_OrderSO?.OrderSONoSys ?? rq.Lst_Ord_OrderSO?.FirstOrDefault()?.OrderSONoSys ?? "").Trim();
            var ord = await Db.OrdOrderSOs.FirstOrDefaultAsync(x => x.OrderSONoSys == no)
                ?? throw new MgBizException(MgErr.DMS_Ord_OrderSO_Approve, $"Không tìm thấy đơn hàng SO '{no}'.");
            if (ord.OrderStatus != "PENDING")
                throw new MgBizException(MgErr.DMS_Ord_OrderSO_Approve, $"Đơn '{no}' đang ở trạng thái '{ord.OrderStatus}', chỉ duyệt/hủy đơn PENDING.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var newStatus = rq.FlagAppr == "0" ? "CANCEL" : "APPROVE";
            ord.OrderStatus = newStatus;
            if (newStatus == "APPROVE") { ord.ApprDTimeUTC = now; ord.ApprBy = actor; } else { ord.CancelDTimeUTC = now; ord.CancelBy = actor; }
            ord.LogLUDTimeUTC = now; ord.LogLUBy = actor;
            foreach (var d in await Db.OrdOrderSODtls.Where(x => x.OrderSONoSys == no).ToListAsync()) d.OrderStatusDtl = newStatus;
            await SyncDmsOrderDocAsync("SO", no, delete: false, netId, orgId, actor, now, ord.CustomerCodeSys, ord.CustomerName, newStatus, ord.TotalValReceivables);
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Ord_OrderSO = new[] { ord } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Ord_OrderSO_Approve), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Ord_OrderSR_Approve(MgRQ_Ord_OrderSR? objRQ_Ord_OrderSR, string? ordOrderSR)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Ord_OrderSR);
        if (!string.IsNullOrWhiteSpace(ordOrderSR)) rq = DeserializePreservingOuter(ordOrderSR, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var no = (rq.orderSRNoSys ?? rq.Ord_OrderSR?.OrderSRNoSys ?? rq.Lst_Ord_OrderSR?.FirstOrDefault()?.OrderSRNoSys ?? "").Trim();
            var ord = await Db.OrdOrderSRs.FirstOrDefaultAsync(x => x.OrderSRNoSys == no)
                ?? throw new MgBizException(MgErr.DMS_Ord_OrderSR_Approve, $"Không tìm thấy đơn hàng SR '{no}'.");
            if (ord.OrderStatus != "PENDING")
                throw new MgBizException(MgErr.DMS_Ord_OrderSR_Approve, $"Đơn '{no}' đang ở trạng thái '{ord.OrderStatus}', chỉ duyệt/hủy đơn PENDING.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var newStatus = rq.FlagAppr == "0" ? "CANCEL" : "APPROVE";
            ord.OrderStatus = newStatus;
            if (newStatus == "APPROVE") { ord.ApprDTimeUTC = now; ord.ApprBy = actor; } else { ord.CancelDTimeUTC = now; ord.CancelBy = actor; }
            ord.LogLUDTimeUTC = now; ord.LogLUBy = actor;
            foreach (var d in await Db.OrdOrderSRDtls.Where(x => x.OrderSRNoSys == no).ToListAsync()) d.OrderStatusDtl = newStatus;
            await SyncDmsOrderDocAsync("SR", no, delete: false, netId, orgId, actor, now, ord.CustomerCodeSys, ord.CustomerName, newStatus, ord.TotalValReceivables);
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Ord_OrderSR = new[] { ord } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Ord_OrderSR_Approve), tid)); }
    }

    private async Task SyncDmsOrderDocAsync(string cat, string no, bool delete, string netId, string orgId, string actor, string now, string custSys = "", string custName = "", string status = "PENDING", double val = 0)
    {
        var doc = await Db.DmsOrderDocs.FirstOrDefaultAsync(x => x.OrderCategory == cat && x.OrderNoSys == no);
        if (delete) { if (doc != null) Db.DmsOrderDocs.Remove(doc); return; }
        if (doc == null)
            Db.DmsOrderDocs.Add(new DmsOrderDoc { OrderCategory = cat, OrderNoSys = no, OrderNo = no, OrderType = cat, NetworkID = netId, OrgID = orgId, CustomerCodeSys = custSys, CustomerName = custName, OrderStatus = status, CreateDTimeUTC = now, ApprDTimeUTC = status == "APPROVE" ? now : "", LogLUDTimeUTC = now, LogLUBy = actor });
        else
        {
            doc.CustomerCodeSys = custSys; doc.CustomerName = custName; doc.OrderStatus = status;
            if (status == "APPROVE") doc.ApprDTimeUTC = now;
            doc.LogLUDTimeUTC = now; doc.LogLUBy = actor;
        }
    }

    // ========================================================================
    // 20–25. Seq_Common / PrdPrice / PrdPriceDtl / IssueVoucher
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
            var type = string.IsNullOrWhiteSpace(rq.SequenceType) ? "DMS" : rq.SequenceType.Trim();
            var prefix = type.Length > 4 ? type[..4].ToUpperInvariant() : type.ToUpperInvariant();
            var seq = await NextSeqAsync(type, prefix, rq.Param_Prefix, rq.Param_Postfix);
            return PascalJson(BuildOkEntry(new MgRT_Seq_Common { c_K_DT_Sys = BuildSysInfo(tid), Lst_SeqCode = new() { seq } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Seq_Common_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_PrdPrice_Get(MgRQ_Mst_PrdPrice? objRQ_Mst_PrdPrice)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_PrdPrice);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        return await QueryPrdPriceCoreAsync(rq, tid, nameof(WA_Mst_PrdPrice_Get));
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_PrdPrice_GetByListCondition(string? strRQ_Mst_PrdPrice)
    {
        var rq = await ReadRequestOrBoundAsync<MgRQ_Mst_PrdPrice>(null);
        if (!string.IsNullOrWhiteSpace(strRQ_Mst_PrdPrice)) rq = DeserializePreservingOuter(strRQ_Mst_PrdPrice, rq);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        return await QueryPrdPriceCoreAsync(rq, tid, nameof(WA_Mst_PrdPrice_GetByListCondition));
    }

    private async Task<IActionResult> QueryPrdPriceCoreAsync(MgRQ_Mst_PrdPrice rq, string tid, string actionName)
    {
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstPrdPrices.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.prdPriceCode)) q = q.Where(x => x.PrdPriceCode == rq.prdPriceCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.prdPriceName))
            {
                var kw = $"%{rq.prdPriceName.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.PrdPriceName, kw));
            }
            var list = await q.OrderBy(x => x.PrdPriceCode).ToListAsync();
            var codes = list.Select(x => x.PrdPriceCode).ToList();
            var dtlQ = Db.MstPrdPriceDtls.AsNoTracking().Where(d => codes.Contains(d.PrdPriceCode));
            if (!string.IsNullOrWhiteSpace(rq.productCode)) dtlQ = dtlQ.Where(d => d.ProductCode == rq.productCode.Trim());
            var dtls = await dtlQ.ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_PrdPrice = list, Lst_Mst_PrdPriceDtl = dtls }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_PrdPriceDtl_Get(MgRQ_Mst_PrdPriceDtl? objRQ_Mst_PrdPriceDtl)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_PrdPriceDtl);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstPrdPriceDtls.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.prdPriceCode)) q = q.Where(x => x.PrdPriceCode == rq.prdPriceCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productCode)) q = q.Where(x => x.ProductCode == rq.productCode.Trim());
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_PrdPriceDtl = await q.OrderBy(x => x.PrdPriceCode).ToListAsync() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_PrdPriceDtl_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_IssueVoucher_Get(MgRQ_Mst_IssueVoucher? objRQ_Mst_IssueVoucher)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_IssueVoucher);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstIssueVouchers.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.issueCode)) q = q.Where(x => x.IssueCode == rq.issueCode.Trim() || x.IssueCodeSys == rq.issueCode.Trim());
            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            var sysCodes = list.Select(x => x.IssueCodeSys).ToList();
            var dtls = await Db.MstIssueVoucherDtls.AsNoTracking().Where(d => sysCodes.Contains(d.IssueCodeSys)).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_IssueVoucher = list, Lst_Mst_IssueVoucherDtl = dtls }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_IssueVoucher_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_IssueVoucherDtl_Get(MgRQ_Mst_IssueVoucherDtl? objRQ_Mst_IssueVoucherDtl)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_IssueVoucherDtl);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstIssueVoucherDtls.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.IssueCodeSys)) q = q.Where(x => x.IssueCodeSys == rq.IssueCodeSys.Trim());
            if (!string.IsNullOrWhiteSpace(rq.VoucherNo)) q = q.Where(x => x.VoucherID == rq.VoucherNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.lstVoucherID))
            {
                var ids = SplitStatusList(rq.lstVoucherID);
                if (ids.Count > 0) q = q.Where(x => ids.Contains(x.VoucherID));
            }
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_IssueVoucherDtl = await q.OrderBy(x => x.VoucherID).ToListAsync() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_IssueVoucherDtl_Get), tid)); }
    }

    // ========================================================================
    // 26–34. PaymentOrder / ProductCenter ApiUrl (public) / Solutions / CustomerSales / SysUser / OrderType
    // ========================================================================

    [HttpPost]
    public async Task<IActionResult> WA_Pmt_PaymentOrder_Get(MgRQ_Pmt_PaymentOrder? objRQ_Pmt_PaymentOrder)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Pmt_PaymentOrder);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.PmtPaymentOrders.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.pmtOrdNoSys)) q = q.Where(x => x.PmtOrdNoSys == rq.pmtOrdNoSys.Trim());
            if (!string.IsNullOrWhiteSpace(rq.orderNoSys)) q = q.Where(x => x.OrderNoSys == rq.orderNoSys.Trim());
            if (!string.IsNullOrWhiteSpace(rq.pmtStatus)) q = q.Where(x => x.PmtStatus == rq.pmtStatus.Trim());
            var list = await q.OrderByDescending(x => x.Id).ToListAsync();
            var nos = list.Select(x => x.PmtOrdNoSys).ToList();
            var vcs = await Db.PmtPaymentOrderVouchers.AsNoTracking().Where(v => nos.Contains(v.PmtOrdNoSys)).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Pmt_PaymentOrder = list, Lst_Pmt_PaymentOrderVoucher = vcs }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Pmt_PaymentOrder_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_MstSv_ProductCenter_ApiUrl_Get(MgRQ_MstSv_Sys_User? objRQ_MstSv_Sys_User)
    {
        // Public endpoint theo nguồn DMSController.cs:4553 (không ép Bearer, chỉ CheckGatewayAuthentication)
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_Sys_User);
        var (_, netId, _, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var net = await Db.MstSvNetworks.AsNoTracking().FirstOrDefaultAsync(x => x.NetworkID == netId);
            var url = Cfg["ProductCenterApiUrl"] ?? "https://minipim.onrender.com/api";
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), ApiUrl = url, ProductCenterApiUrl = url, WSUrlAddr = net?.WSUrlAddr ?? url }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_MstSv_ProductCenter_ApiUrl_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Pmt_PaymentOrder_Save(MgRQ_Pmt_PaymentOrder? objRQ_Pmt_PaymentOrder, string? paymentOrder, string? paymentOrderVoucher)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Pmt_PaymentOrder);
        if (!string.IsNullOrWhiteSpace(paymentOrder))
        {
            var po = TryDeserialize<PmtPaymentOrder>(paymentOrder);
            if (po != null) rq.Pmt_PaymentOrder = po;
            else rq = DeserializePreservingOuter(paymentOrder, rq);
        }
        if (!string.IsNullOrWhiteSpace(paymentOrderVoucher))
            rq.Lst_Pmt_PaymentOrderVoucher = TryDeserialize<List<PmtPaymentOrderVoucher>>(paymentOrderVoucher);

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var hdr = rq.Pmt_PaymentOrder ?? throw new MgBizException(MgErr.DMS_Pmt_PaymentOrder_Save, "Thiếu đối tượng Pmt_PaymentOrder.");
            if (hdr.PmtVal < 0) throw new MgBizException(MgErr.DMS_Pmt_PaymentOrder_Save, "Giá trị thanh toán (PmtVal) không hợp lệ.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var no = string.IsNullOrWhiteSpace(hdr.PmtOrdNoSys) ? await NextSeqAsync("PmtOrdNo", "PMT") : hdr.PmtOrdNoSys.Trim();
            var existing = await Db.PmtPaymentOrders.FirstOrDefaultAsync(x => x.PmtOrdNoSys == no);

            if (existing != null)
            {
                if (existing.PmtStatus == "PROCESSED") throw new MgBizException(MgErr.DMS_Pmt_PaymentOrder_Save, $"Phiếu thanh toán '{no}' đã xử lý.");
                if (hdr.PmtVal > 0) existing.PmtVal = hdr.PmtVal;
                if (!string.IsNullOrWhiteSpace(hdr.PmtMethodType)) existing.PmtMethodType = hdr.PmtMethodType;
                if (!string.IsNullOrWhiteSpace(hdr.OrderNoSys)) existing.OrderNoSys = hdr.OrderNoSys;
                if (!string.IsNullOrWhiteSpace(hdr.OrderNo)) existing.OrderNo = hdr.OrderNo;
                if (!string.IsNullOrWhiteSpace(hdr.Remark)) existing.Remark = hdr.Remark;
                existing.LUDTimeUTC = now; existing.LUBy = actor; existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
                hdr = existing;
                if (rq.Lst_Pmt_PaymentOrderVoucher != null)
                    Db.PmtPaymentOrderVouchers.RemoveRange(Db.PmtPaymentOrderVouchers.Where(v => v.PmtOrdNoSys == no));
            }
            else
            {
                hdr.Id = 0; hdr.PmtOrdNoSys = no; hdr.NetworkID = netId; hdr.OrgID = orgId;
                if (string.IsNullOrWhiteSpace(hdr.PmtStatus)) hdr.PmtStatus = "PENDING";
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor; hdr.LUDTimeUTC = now; hdr.LUBy = actor;
                hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.PmtPaymentOrders.Add(hdr);
            }

            var vcs = rq.Lst_Pmt_PaymentOrderVoucher ?? new List<PmtPaymentOrderVoucher>();
            foreach (var v in vcs)
            {
                v.Id = 0; v.PmtOrdNoSys = no; v.LogLUDTimeUTC = now; v.LogLUBy = actor;
                Db.PmtPaymentOrderVouchers.Add(v);
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Pmt_PaymentOrder = new[] { hdr }, Lst_Pmt_PaymentOrderVoucher = vcs }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Pmt_PaymentOrder_Save), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Pmt_PaymentOrder_Process(MgRQ_Pmt_PaymentOrder? objRQ_Pmt_PaymentOrder, string? paymentOrder)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Pmt_PaymentOrder);
        if (!string.IsNullOrWhiteSpace(paymentOrder)) rq = DeserializePreservingOuter(paymentOrder, rq);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var no = (rq.pmtOrdNoSys ?? rq.Pmt_PaymentOrder?.PmtOrdNoSys ?? "").Trim();
            var pmt = await Db.PmtPaymentOrders.FirstOrDefaultAsync(x => x.PmtOrdNoSys == no)
                ?? throw new MgBizException(MgErr.DMS_Pmt_PaymentOrder_Process, $"Không tìm thấy phiếu thanh toán '{no}'.");
            if (pmt.PmtStatus == "PROCESSED")
                throw new MgBizException(MgErr.DMS_Pmt_PaymentOrder_Process, $"Phiếu thanh toán '{no}' đã xử lý trước đó.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            pmt.PmtStatus = "PROCESSED";
            pmt.ProcessDTimeUTC = now; pmt.ProcessBy = actor;
            pmt.ApprDTimeUTC = now; pmt.ApprBy = actor;
            pmt.LogLUDTimeUTC = now; pmt.LogLUBy = actor;

            // Cộng dồn tiền đã thanh toán vào đơn SO / DL tương ứng
            if (!string.IsNullOrWhiteSpace(pmt.OrderNoSys))
            {
                var so = await Db.OrdOrderSOs.FirstOrDefaultAsync(x => x.OrderSONoSys == pmt.OrderNoSys);
                if (so != null) { so.TotalValPmt += pmt.PmtVal; so.TotalValRemain = Math.Max(0, so.TotalValReceivables - so.TotalValPmt); }
                var dl = await Db.OrdOrderDLs.FirstOrDefaultAsync(x => x.OrderDLNoSys == pmt.OrderNoSys);
                if (dl != null) { dl.TotalValPmt += pmt.PmtVal; dl.TotalValRemain = Math.Max(0, dl.TotalValReceivables - dl.TotalValPmt); }
            }

            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Pmt_PaymentOrder = new[] { pmt } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Pmt_PaymentOrder_Process), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> GetCurrentUserSolutions(MgRQ_Inos_LicOrgSolution? objRQ_Inos_LicOrgSolution)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inos_LicOrgSolution);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var list = await Db.InosLicOrgSolutions.AsNoTracking().Where(x => x.FlagCurrentUser == "1").ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inos_LicOrgSolution = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(GetCurrentUserSolutions), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> GetAllSolutions(MgRQ_Inos_LicOrgSolution? objRQ_Inos_LicOrgSolution)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inos_LicOrgSolution);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var list = await Db.InosLicOrgSolutions.AsNoTracking().ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inos_LicOrgSolution = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(GetAllSolutions), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Customer_Sales_Get(MgRQ_Customer_Sales? objRQ_Customer_Sales)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Customer_Sales);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.CustomerSales.AsNoTracking().Where(x => x.FlagActive == "1");
            if (rq.Customer_Sales != null)
            {
                if (!string.IsNullOrWhiteSpace(rq.Customer_Sales.CustomerCodeSys)) q = q.Where(x => x.CustomerCodeSys == rq.Customer_Sales.CustomerCodeSys.Trim());
                if (!string.IsNullOrWhiteSpace(rq.Customer_Sales.Month)) q = q.Where(x => x.Month == rq.Customer_Sales.Month.Trim());
            }
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Customer_Sales = await q.OrderByDescending(x => x.Month).ToListAsync() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Customer_Sales_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_GetForCurrentUser(MgRQ_Sys_User? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, authUser) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var ucode = !string.IsNullOrWhiteSpace(rq.userCode) ? rq.userCode.Trim() : (!string.IsNullOrWhiteSpace(rq.WAUserCode) ? rq.WAUserCode.Trim() : authUser);
            var users = (await Db.SysUserAccounts.AsNoTracking().Where(x => x.UserCode == ucode || x.EMail == ucode).ToListAsync())
                .Select(u => new SysUserAccount
                {
                    Id = u.Id, OrgId = u.OrgId, UserCode = u.UserCode, NetworkID = u.NetworkID, UserName = u.UserName,
                    UserPassword = "", PhoneNo = u.PhoneNo, EMail = u.EMail, MST = u.MST, OrganCode = u.OrganCode,
                    DepartmentCode = u.DepartmentCode, Position = u.Position, VerificationCode = "", Avatar = u.Avatar,
                    UUID = u.UUID, FlagDLAdmin = u.FlagDLAdmin, FlagSysAdmin = u.FlagSysAdmin, FlagNNTAdmin = u.FlagNNTAdmin,
                    FlagSaleAdmin = u.FlagSaleAdmin, OrgID = u.OrgID, CustomerCodeSys = u.CustomerCodeSys, CustomerCode = u.CustomerCode,
                    CustomerName = u.CustomerName, FlagActive = u.FlagActive, LogLUDTimeUTC = u.LogLUDTimeUTC, LogLUBy = u.LogLUBy,
                    ACId = u.ACId, ACAvatar = u.ACAvatar, ACEmail = u.ACEmail, ACLanguage = u.ACLanguage, ACName = u.ACName,
                    ACPhone = u.ACPhone, ACTimeZone = u.ACTimeZone
                }).ToList();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Sys_User = users }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Sys_User_GetForCurrentUser), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_OrderType_Get(MgRQ_Mst_OrderType? objRQ_Mst_OrderType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_OrderType);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstOrderTypes.AsNoTracking().Where(x => x.FlagActive == "1");
            if (rq.Mst_OrderType != null && !string.IsNullOrWhiteSpace(rq.Mst_OrderType.OrderType))
                q = q.Where(x => x.OrderType == rq.Mst_OrderType.OrderType.Trim());
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_OrderType = await q.OrderBy(x => x.OrderType).ToListAsync() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_OrderType_Get), tid)); }
    }
}
