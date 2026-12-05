using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstBrandController.cs (4 POST actions) — Danh mục Thương hiệu (Mst_Brand).
/// Nguồn canonical: idN.MobileGate.Biz.WebDev/Controllers/MstBrandController.cs &amp; ProductCenter.MasterData.cs
/// </summary>
public class MstBrandController : MgApiControllerBase
{
    private const string CtrlName = "MstBrand";

    public MstBrandController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive)
    {
        var qry = Db.MstBrands.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.BrandCode, kw) || EF.Functions.Like(x.BrandName, kw) || EF.Functions.Like(x.NetworkBrandCode, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Items = await qry.OrderBy(x => x.BrandCode).Take(100).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Brand_Get(MgRQ_Mst_Brand? objRQ_Mst_Brand)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Brand);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstBrands.AsNoTracking().AsQueryable();

            var code = !string.IsNullOrWhiteSpace(rq.brandCode) ? rq.brandCode.Trim() : rq.Mst_Brand?.BrandCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.BrandCode == code);

            var kwRaw = !string.IsNullOrWhiteSpace(rq.brandKeyword) ? rq.brandKeyword.Trim() : rq.Mst_Brand?.BrandName?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
            {
                var kw = $"%{kwRaw}%";
                q = q.Where(x => EF.Functions.Like(x.BrandCode, kw) || EF.Functions.Like(x.BrandName, kw));
            }
            if (!string.IsNullOrWhiteSpace(rq.Mst_Brand?.OrgID)) q = q.Where(x => x.OrgID == rq.Mst_Brand.OrgID.Trim());
            if (!string.IsNullOrWhiteSpace(rq.Mst_Brand?.FlagActive)) q = q.Where(x => x.FlagActive == rq.Mst_Brand.FlagActive.Trim());

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.BrandCode).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Mst_Brand
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_Brand = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Brand(), CtrlName, nameof(WA_Mst_Brand_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Brand_Create(MgRQ_Mst_Brand? objRQ_Mst_Brand)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Brand);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstBrand>();
            if (rq.Mst_Brand != null) items.Add(rq.Mst_Brand);
            if (rq.Lst_Mst_Brand != null) items.AddRange(rq.Lst_Mst_Brand);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_Brand_Create, "Thiếu dữ liệu Mst_Brand.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<MstBrand>();

            foreach (var it in items)
            {
                var code = it.BrandCode?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(code))
                    throw new MgBizException(MgErr.Mst_Brand_InvalidCode, "Thiếu mã BrandCode.");
                var name = it.BrandName?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(name))
                    throw new MgBizException(MgErr.Mst_Brand_InvalidName_Create, "Thiếu tên BrandName.");
                if (await Db.MstBrands.AnyAsync(x => x.BrandCode == code))
                    throw new MgBizException(MgErr.Mst_Brand_Exist, $"Thương hiệu '{code}' đã tồn tại.");

                it.Id = 0;
                it.BrandCode = code;
                it.BrandName = name;
                if (string.IsNullOrWhiteSpace(it.OrgID)) it.OrgID = string.IsNullOrWhiteSpace(rq.OrgID) ? orgId : rq.OrgID.Trim();
                if (string.IsNullOrWhiteSpace(it.NetworkID)) it.NetworkID = string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim();
                if (string.IsNullOrWhiteSpace(it.NetworkBrandCode)) it.NetworkBrandCode = code;
                it.FlagActive = "1";
                it.LogLUDTimeUTC = now;
                it.LogLUBy = actor;
                Db.MstBrands.Add(it);
                created.Add(it);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_Brand
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Mst_Brand = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Brand(), CtrlName, nameof(WA_Mst_Brand_Create), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Brand_Update(MgRQ_Mst_Brand? objRQ_Mst_Brand)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Brand);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstBrand>();
            if (rq.Mst_Brand != null) items.Add(rq.Mst_Brand);
            if (rq.Lst_Mst_Brand != null) items.AddRange(rq.Lst_Mst_Brand);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_Brand_Update, "Thiếu dữ liệu cập nhật Mst_Brand.");

            var cols = (rq.Ft_Cols_Upd ?? "").ToUpperInvariant();
            var hasCols = !string.IsNullOrWhiteSpace(cols);
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<MstBrand>();

            foreach (var it in items)
            {
                var code = it.BrandCode?.Trim() ?? "";
                var existing = await Db.MstBrands.FirstOrDefaultAsync(x => x.BrandCode == code)
                    ?? throw new MgBizException(MgErr.Mst_Brand_NotFound, $"Không tìm thấy thương hiệu '{code}'.");

                if (hasCols)
                {
                    if (cols.Contains("MST_BRAND.BRANDNAME"))
                    {
                        if (string.IsNullOrWhiteSpace(it.BrandName))
                            throw new MgBizException(MgErr.Mst_Brand_InvalidName_Update, "BrandName không được rỗng.");
                        existing.BrandName = it.BrandName.Trim();
                    }
                    if (cols.Contains("MST_BRAND.NETWORKBRANDCODE") && !string.IsNullOrWhiteSpace(it.NetworkBrandCode))
                        existing.NetworkBrandCode = it.NetworkBrandCode.Trim();
                    if (cols.Contains("MST_BRAND.REMARK"))
                        existing.Remark = (it.Remark ?? "").Trim();
                    if (cols.Contains("MST_BRAND.FLAGACTIVE") && !string.IsNullOrWhiteSpace(it.FlagActive))
                        existing.FlagActive = it.FlagActive.Trim();
                }
                else
                {
                    // Partial update anti-wipe
                    if (!string.IsNullOrWhiteSpace(it.BrandName)) existing.BrandName = it.BrandName.Trim();
                    if (!string.IsNullOrWhiteSpace(it.NetworkBrandCode)) existing.NetworkBrandCode = it.NetworkBrandCode.Trim();
                    if (!string.IsNullOrWhiteSpace(it.Remark)) existing.Remark = it.Remark.Trim();
                    if (!string.IsNullOrWhiteSpace(it.FlagActive)) existing.FlagActive = it.FlagActive.Trim();
                }
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
                updated.Add(existing);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_Brand
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Mst_Brand = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Brand(), CtrlName, nameof(WA_Mst_Brand_Update), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Brand_Delete(MgRQ_Mst_Brand? objRQ_Mst_Brand)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Brand);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var codes = new List<string>();
            if (!string.IsNullOrWhiteSpace(rq.Mst_Brand?.BrandCode)) codes.Add(rq.Mst_Brand.BrandCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.brandCode)) codes.Add(rq.brandCode.Trim());
            if (rq.Lst_Mst_Brand != null)
                codes.AddRange(rq.Lst_Mst_Brand.Where(x => !string.IsNullOrWhiteSpace(x.BrandCode)).Select(x => x.BrandCode.Trim()));
            codes = codes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (codes.Count == 0)
                throw new MgBizException(MgErr.Mst_Brand_Delete, "Thiếu mã BrandCode để xóa.");

            var targets = await Db.MstBrands.Where(x => codes.Contains(x.BrandCode)).ToListAsync();
            if (targets.Count == 0)
                throw new MgBizException(MgErr.Mst_Brand_NotFound, "Không tìm thấy thương hiệu cần xóa.");

            Db.MstBrands.RemoveRange(targets);
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_Brand
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_Mst_Brand = targets
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Brand(), CtrlName, nameof(WA_Mst_Brand_Delete), tid); }
    }
}
