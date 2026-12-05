using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstDistrictController.cs (8 POST actions: Core + RptSv) — Danh mục Quận/Huyện (Mst_District).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MstDistrictController.cs &amp; Master.cs
/// </summary>
public class MstDistrictController : MgApiControllerBase
{
    private const string CtrlName = "MstDistrict";

    public MstDistrictController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? provinceCode, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.MstDistricts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.DistrictCode, kw)
                              || EF.Functions.Like(x.DistrictName, kw)
                              || EF.Functions.Like(x.ProvinceCode, kw));
        }
        if (!string.IsNullOrWhiteSpace(provinceCode))
            qry = qry.Where(x => x.ProvinceCode == provinceCode.Trim());
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.ProvinceCode = provinceCode ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Provinces = await Db.MstProvinces.AsNoTracking().OrderBy(x => x.ProvinceCode).ToListAsync();
        ViewBag.Items = await qry.OrderBy(x => x.ProvinceCode).ThenBy(x => x.DistrictCode)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public Task<IActionResult> WA_Mst_District_Get(MgRQ_Mst_District? objRQ_Mst_District)
        => GetDistrictsAsync(objRQ_Mst_District, nameof(WA_Mst_District_Get));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_District_Get(MgRQ_Mst_District? objRQ_Mst_District)
        => GetDistrictsAsync(objRQ_Mst_District, nameof(WA_RptSv_Mst_District_Get));

    [HttpPost]
    public Task<IActionResult> WA_Mst_District_Create(MgRQ_Mst_District? objRQ_Mst_District)
        => CreateDistrictsAsync(objRQ_Mst_District, MgErr.Mst_District_Create, nameof(WA_Mst_District_Create));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_District_Create(MgRQ_Mst_District? objRQ_Mst_District)
        => CreateDistrictsAsync(objRQ_Mst_District, MgErr.RptSv_Mst_District_Create, nameof(WA_RptSv_Mst_District_Create));

    [HttpPost]
    public Task<IActionResult> WA_Mst_District_Update(MgRQ_Mst_District? objRQ_Mst_District)
        => UpdateDistrictsAsync(objRQ_Mst_District, MgErr.Mst_District_Update, nameof(WA_Mst_District_Update));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_District_Update(MgRQ_Mst_District? objRQ_Mst_District)
        => UpdateDistrictsAsync(objRQ_Mst_District, MgErr.RptSv_Mst_District_Update, nameof(WA_RptSv_Mst_District_Update));

    [HttpPost]
    public Task<IActionResult> WA_Mst_District_Delete(MgRQ_Mst_District? objRQ_Mst_District)
        => DeleteDistrictsAsync(objRQ_Mst_District, MgErr.Mst_District_Delete, nameof(WA_Mst_District_Delete));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_District_Delete(MgRQ_Mst_District? objRQ_Mst_District)
        => DeleteDistrictsAsync(objRQ_Mst_District, MgErr.RptSv_Mst_District_Delete, nameof(WA_RptSv_Mst_District_Delete));

    private async Task<IActionResult> GetDistrictsAsync(MgRQ_Mst_District? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstDistricts.AsNoTracking().AsQueryable();

            var code = rq.Mst_District?.DistrictCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.DistrictCode == code);
            var prov = !string.IsNullOrWhiteSpace(rq.provinceCode) ? rq.provinceCode.Trim() : rq.Mst_District?.ProvinceCode?.Trim();
            if (!string.IsNullOrWhiteSpace(prov)) q = q.Where(x => x.ProvinceCode == prov);
            var kwRaw = !string.IsNullOrWhiteSpace(rq.keyword) ? rq.keyword.Trim() : rq.Mst_District?.DistrictName?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
            {
                var kw = $"%{kwRaw}%";
                q = q.Where(x => EF.Functions.Like(x.DistrictCode, kw) || EF.Functions.Like(x.DistrictName, kw));
            }
            var flag = rq.Mst_District?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.ProvinceCode).ThenBy(x => x.DistrictCode).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Mst_District
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_District = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_District(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> CreateDistrictsAsync(MgRQ_Mst_District? bound, string errCode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstDistrict>();
            if (rq.Mst_District != null) items.Add(rq.Mst_District);
            if (rq.Lst_Mst_District != null) items.AddRange(rq.Lst_Mst_District);
            if (items.Count == 0)
                throw new MgBizException(errCode, "Thiếu dữ liệu Mst_District.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<MstDistrict>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.DistrictCode?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(code))
                        throw new MgBizException(MgErr.Mst_District_InvalidCode, "Thiếu mã DistrictCode.");

                    var name = it.DistrictName?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(name))
                        throw new MgBizException(MgErr.Mst_District_InvalidName_Create, "Thiếu tên DistrictName.");

                    var provCode = it.ProvinceCode?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(provCode))
                        throw new MgBizException(errCode, "Thiếu mã ProvinceCode.");
                    if (!await Db.MstProvinces.AnyAsync(x => x.ProvinceCode == provCode && x.FlagActive == "1"))
                        throw new MgBizException(MgErr.Mst_Province_NotFound, $"Không tìm thấy tỉnh/thành phố '{provCode}' đang hoạt động.");

                    if (await Db.MstDistricts.AnyAsync(x => x.DistrictCode == code)
                        || created.Any(x => string.Equals(x.DistrictCode, code, StringComparison.OrdinalIgnoreCase)))
                        throw new MgBizException(MgErr.Mst_District_Exist, $"Quận/Huyện '{code}' đã tồn tại.");

                    var entity = new MstDistrict
                    {
                        DistrictCode = code,
                        ProvinceCode = provCode,
                        DistrictName = name,
                        FlagActive = "1",
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    Db.MstDistricts.Add(entity);
                    created.Add(entity);
                }

                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Mst_District
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Mst_District = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_District(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> UpdateDistrictsAsync(MgRQ_Mst_District? bound, string errCode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstDistrict>();
            if (rq.Mst_District != null) items.Add(rq.Mst_District);
            if (rq.Lst_Mst_District != null) items.AddRange(rq.Lst_Mst_District);
            if (items.Count == 0)
                throw new MgBizException(errCode, "Thiếu dữ liệu cập nhật Mst_District.");

            var colSet = ParseColsSet(rq.Ft_Cols_Upd);
            var hasCols = colSet.Count > 0;
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<MstDistrict>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.DistrictCode?.Trim() ?? "";
                    var existing = await Db.MstDistricts.FirstOrDefaultAsync(x => x.DistrictCode == code)
                        ?? throw new MgBizException(MgErr.Mst_District_NotFound, $"Không tìm thấy quận/huyện '{code}'.");

                    var provTouched = false;
                    if (hasCols)
                    {
                        if (HasCol(colSet, "MST_DISTRICT.DISTRICTNAME"))
                        {
                            if (string.IsNullOrWhiteSpace(it.DistrictName))
                                throw new MgBizException(MgErr.Mst_District_InvalidName_Update, "DistrictName không được rỗng.");
                            existing.DistrictName = it.DistrictName.Trim();
                        }
                        if (HasCol(colSet, "MST_DISTRICT.PROVINCECODE"))
                        {
                            if (string.IsNullOrWhiteSpace(it.ProvinceCode))
                                throw new MgBizException(MgErr.Mst_Province_NotFound, "ProvinceCode không được rỗng.");
                            existing.ProvinceCode = it.ProvinceCode.Trim();
                            provTouched = true;
                        }
                        if (HasCol(colSet, "MST_DISTRICT.FLAGACTIVE") && !string.IsNullOrWhiteSpace(it.FlagActive))
                            existing.FlagActive = it.FlagActive.Trim();
                    }
                    else
                    {
                        // Partial update anti-wipe
                        if (!string.IsNullOrWhiteSpace(it.DistrictName)) existing.DistrictName = it.DistrictName.Trim();
                        if (!string.IsNullOrWhiteSpace(it.ProvinceCode))
                        {
                            existing.ProvinceCode = it.ProvinceCode.Trim();
                            provTouched = true;
                        }
                        if (!string.IsNullOrWhiteSpace(it.FlagActive)) existing.FlagActive = it.FlagActive.Trim();
                    }

                    if (provTouched && !await Db.MstProvinces.AnyAsync(x => x.ProvinceCode == existing.ProvinceCode && x.FlagActive == "1"))
                        throw new MgBizException(MgErr.Mst_Province_NotFound, $"Không tìm thấy tỉnh/thành phố '{existing.ProvinceCode}' đang hoạt động.");

                    existing.LogLUDTimeUTC = now;
                    existing.LogLUBy = actor;
                    updated.Add(existing);
                }

                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Mst_District
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Mst_District = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_District(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> DeleteDistrictsAsync(MgRQ_Mst_District? bound, string errCode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var codes = new List<string>();
            if (!string.IsNullOrWhiteSpace(rq.Mst_District?.DistrictCode)) codes.Add(rq.Mst_District.DistrictCode.Trim());
            if (rq.Lst_Mst_District != null)
                codes.AddRange(rq.Lst_Mst_District.Where(x => !string.IsNullOrWhiteSpace(x.DistrictCode)).Select(x => x.DistrictCode.Trim()));
            codes = codes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (codes.Count == 0)
                throw new MgBizException(errCode, "Thiếu mã DistrictCode để xóa.");

            await using var tx = await Db.Database.BeginTransactionAsync();
            List<MstDistrict> targets;
            try
            {
                targets = await Db.MstDistricts.Where(x => codes.Contains(x.DistrictCode)).ToListAsync();
                if (targets.Count == 0)
                    throw new MgBizException(MgErr.Mst_District_NotFound, "Không tìm thấy quận/huyện cần xóa.");

                Db.MstDistricts.RemoveRange(targets);
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Mst_District
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_Mst_District = targets
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_District(), CtrlName, actionName, tid); }
    }

    private static HashSet<string> ParseColsSet(string? raw)
        => string.IsNullOrWhiteSpace(raw)
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : raw.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                 .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static bool HasCol(HashSet<string> cols, string fullName)
    {
        var shortName = fullName.Contains('.') ? fullName[(fullName.IndexOf('.') + 1)..] : fullName;
        return cols.Contains(fullName) || cols.Contains(shortName);
    }
}
