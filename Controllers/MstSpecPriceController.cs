using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstSpecPriceController &amp; OS_PrdCenter_MstSpecPriceController — Bảng giá đặc tả sản phẩm (Mst_SpecPrice).
/// </summary>
[Authorize(Policy = "ApiMutation")]
public class MstSpecPriceController : MgApiControllerBase
{
    private const string CtrlName = "MstSpecPrice";
    public MstSpecPriceController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpPost]
    [HttpPost("/OS_PrdCenter_MstSpecPrice/WA_OS_PrdCenter_Mst_SpecPrice_Get")]
    [HttpGet("/api/v1/mobile-catalog/spec-prices")]
    public async Task<IActionResult> WA_Mst_SpecPrice_Get(MgRQ_Mst_SpecPrice? objRQ_Mst_SpecPrice = null)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_SpecPrice);
        var tid = GetNextTId();
        try
        {
            if (HttpContext?.Request?.Method == "POST")
                CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);

            var q = Db.MstSpecPrices.AsNoTracking().AsQueryable();
            var spec = !string.IsNullOrWhiteSpace(rq.specCode) ? rq.specCode.Trim() : rq.Mst_SpecPrice?.SpecCode?.Trim();
            if (!string.IsNullOrWhiteSpace(spec)) q = q.Where(x => x.SpecCode == spec);
            var unit = !string.IsNullOrWhiteSpace(rq.unitCode) ? rq.unitCode.Trim() : rq.Mst_SpecPrice?.UnitCode?.Trim();
            if (!string.IsNullOrWhiteSpace(unit)) q = q.Where(x => x.UnitCode == unit);
            var active = !string.IsNullOrWhiteSpace(rq.flagActive) ? rq.flagActive.Trim() : rq.Mst_SpecPrice?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(active)) q = q.Where(x => x.FlagActive == active);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.SpecCode).ThenBy(x => x.UnitCode).Skip(start).Take(count).AsNoTracking().ToListAsync();

            return ServiceSuccess(new MgRT_Mst_SpecPrice
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_SpecPrice = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_SpecPrice(), CtrlName, nameof(WA_Mst_SpecPrice_Get), tid); }
    }

    [HttpPost]
    [HttpPost("/OS_PrdCenter_MstSpecPrice/WA_OS_PrdCenter_Mst_SpecPrice_Create")]
    [HttpPost("/api/v1/mobile-catalog/spec-prices")]
    public async Task<IActionResult> WA_Mst_SpecPrice_Create([FromBody] MgRQ_Mst_SpecPrice? objRQ_Mst_SpecPrice)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_SpecPrice);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstSpecPrice>();
            if (rq.Mst_SpecPrice != null) items.Add(rq.Mst_SpecPrice);
            if (rq.Lst_Mst_SpecPrice != null) items.AddRange(rq.Lst_Mst_SpecPrice);
            if (items.Count == 0) throw new MgBizException(MgErrW13.Mst_SpecPrice_Create, "Thiếu dữ liệu Mst_SpecPrice.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var saved = new List<MstSpecPrice>();

            foreach (var it in items)
            {
                var spec = it.SpecCode?.Trim() ?? "";
                var unit = string.IsNullOrWhiteSpace(it.UnitCode) ? "CAI" : it.UnitCode.Trim();
                if (string.IsNullOrWhiteSpace(spec)) throw new MgBizException(MgErrW13.Mst_SpecPrice_Create, "SpecCode là bắt buộc.");

                var existing = await Db.MstSpecPrices.FirstOrDefaultAsync(x => x.SpecCode == spec && x.UnitCode == unit);
                if (existing != null)
                {
                    existing.BuyPrice = it.BuyPrice;
                    existing.SellPrice = it.SellPrice;
                    existing.DiscountVND = it.DiscountVND;
                    existing.VATRateCode = string.IsNullOrWhiteSpace(it.VATRateCode) ? existing.VATRateCode : it.VATRateCode.Trim();
                    existing.FlagActive = string.IsNullOrWhiteSpace(it.FlagActive) ? "1" : it.FlagActive.Trim();
                    existing.Remark = it.Remark?.Trim() ?? existing.Remark;
                    existing.LogLUDTimeUTC = now;
                    existing.LogLUBy = actor;
                    saved.Add(existing);
                    continue;
                }

                it.Id = 0;
                it.SpecCode = spec;
                it.UnitCode = unit;
                it.OrgID = string.IsNullOrWhiteSpace(it.OrgID) ? orgId : it.OrgID.Trim();
                it.NetworkID = string.IsNullOrWhiteSpace(it.NetworkID) ? netId : it.NetworkID.Trim();
                it.FlagActive = string.IsNullOrWhiteSpace(it.FlagActive) ? "1" : it.FlagActive.Trim();
                it.LogLUDTimeUTC = now;
                it.LogLUBy = actor;
                Db.MstSpecPrices.Add(it);
                saved.Add(it);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_SpecPrice
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = saved.Count, MyTotal = saved.Count },
                Lst_Mst_SpecPrice = saved
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_SpecPrice(), CtrlName, nameof(WA_Mst_SpecPrice_Create), tid); }
    }

    [HttpPost]
    [HttpPost("/OS_PrdCenter_MstSpecPrice/WA_OS_PrdCenter_Mst_SpecPrice_Update")]
    [HttpPut("/api/v1/mobile-catalog/spec-prices")]
    public async Task<IActionResult> WA_Mst_SpecPrice_Update([FromBody] MgRQ_Mst_SpecPrice? objRQ_Mst_SpecPrice)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_SpecPrice);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var it = rq.Mst_SpecPrice ?? throw new MgBizException(MgErrW13.Mst_SpecPrice_Update, "Thiếu Mst_SpecPrice.");
            var spec = it.SpecCode?.Trim() ?? "";
            var unit = string.IsNullOrWhiteSpace(it.UnitCode) ? "CAI" : it.UnitCode.Trim();
            var existing = await Db.MstSpecPrices.FirstOrDefaultAsync(x => x.SpecCode == spec && x.UnitCode == unit)
                ?? throw new MgBizException(MgErrW13.Mst_SpecPrice_NotFound, $"Không tìm thấy giá cho '{spec}/{unit}'.");

            var cols = Wave12Helper.ParseColsSet(rq.Ft_Cols_Upd);
            var hasCols = cols.Count > 0;
            if (!hasCols || Wave12Helper.HasCol(cols, "Mst_SpecPrice.BuyPrice")) existing.BuyPrice = it.BuyPrice;
            if (!hasCols || Wave12Helper.HasCol(cols, "Mst_SpecPrice.SellPrice")) existing.SellPrice = it.SellPrice;
            if (!hasCols || Wave12Helper.HasCol(cols, "Mst_SpecPrice.DiscountVND")) existing.DiscountVND = it.DiscountVND;
            if ((!hasCols || Wave12Helper.HasCol(cols, "Mst_SpecPrice.VATRateCode")) && !string.IsNullOrWhiteSpace(it.VATRateCode)) existing.VATRateCode = it.VATRateCode.Trim();
            if ((!hasCols || Wave12Helper.HasCol(cols, "Mst_SpecPrice.FlagActive")) && !string.IsNullOrWhiteSpace(it.FlagActive)) existing.FlagActive = it.FlagActive.Trim();
            if ((!hasCols || Wave12Helper.HasCol(cols, "Mst_SpecPrice.Remark")) && it.Remark != null) existing.Remark = it.Remark.Trim();

            existing.LogLUDTimeUTC = NowUtcStr();
            existing.LogLUBy = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_SpecPrice
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_Mst_SpecPrice = [existing]
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_SpecPrice(), CtrlName, nameof(WA_Mst_SpecPrice_Update), tid); }
    }

    [HttpPost]
    [HttpPost("/OS_PrdCenter_MstSpecPrice/WA_OS_PrdCenter_Mst_SpecPrice_Delete")]
    public async Task<IActionResult> WA_Mst_SpecPrice_Delete([FromBody] MgRQ_Mst_SpecPrice? objRQ_Mst_SpecPrice)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_SpecPrice);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var spec = (rq.Mst_SpecPrice?.SpecCode ?? rq.specCode)?.Trim() ?? "";
            var unit = (rq.Mst_SpecPrice?.UnitCode ?? rq.unitCode)?.Trim();
            var q = Db.MstSpecPrices.Where(x => x.SpecCode == spec);
            if (!string.IsNullOrWhiteSpace(unit)) q = q.Where(x => x.UnitCode == unit);
            var targets = await q.ToListAsync();
            if (targets.Count == 0) throw new MgBizException(MgErrW13.Mst_SpecPrice_NotFound, $"Không tìm thấy bảng giá cho '{spec}'.");

            Db.MstSpecPrices.RemoveRange(targets);
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_SpecPrice
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_Mst_SpecPrice = targets
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_SpecPrice(), CtrlName, nameof(WA_Mst_SpecPrice_Delete), tid); }
    }
}
