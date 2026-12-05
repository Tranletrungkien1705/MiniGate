using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstProvinceController.cs (8 POST actions: Core + RptSv) — Danh mục Tỉnh/Thành phố (Mst_Province).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MstProvinceController.cs &amp; Master.cs
/// </summary>
public class MstProvinceController : MgApiControllerBase
{
    private const string CtrlName = "MstProvince";

    public MstProvinceController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.MstProvinces.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.ProvinceCode, kw) || EF.Functions.Like(x.ProvinceName, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Items = await qry.OrderBy(x => x.ProvinceCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public Task<IActionResult> WA_Mst_Province_Get(MgRQ_Mst_Province? objRQ_Mst_Province)
        => GetProvincesAsync(objRQ_Mst_Province, nameof(WA_Mst_Province_Get));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_Province_Get(MgRQ_Mst_Province? objRQ_Mst_Province)
        => GetProvincesAsync(objRQ_Mst_Province, nameof(WA_RptSv_Mst_Province_Get));

    [HttpPost]
    public Task<IActionResult> WA_Mst_Province_Create(MgRQ_Mst_Province? objRQ_Mst_Province)
        => CreateProvincesAsync(objRQ_Mst_Province, MgErr.Mst_Province_Create, nameof(WA_Mst_Province_Create));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_Province_Create(MgRQ_Mst_Province? objRQ_Mst_Province)
        => CreateProvincesAsync(objRQ_Mst_Province, MgErr.RptSv_Mst_Province_Create, nameof(WA_RptSv_Mst_Province_Create));

    [HttpPost]
    public Task<IActionResult> WA_Mst_Province_Update(MgRQ_Mst_Province? objRQ_Mst_Province)
        => UpdateProvincesAsync(objRQ_Mst_Province, MgErr.Mst_Province_Update, nameof(WA_Mst_Province_Update));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_Province_Update(MgRQ_Mst_Province? objRQ_Mst_Province)
        => UpdateProvincesAsync(objRQ_Mst_Province, MgErr.RptSv_Mst_Province_Update, nameof(WA_RptSv_Mst_Province_Update));

    [HttpPost]
    public Task<IActionResult> WA_Mst_Province_Delete(MgRQ_Mst_Province? objRQ_Mst_Province)
        => DeleteProvincesAsync(objRQ_Mst_Province, MgErr.Mst_Province_Delete, nameof(WA_Mst_Province_Delete));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_Province_Delete(MgRQ_Mst_Province? objRQ_Mst_Province)
        => DeleteProvincesAsync(objRQ_Mst_Province, MgErr.RptSv_Mst_Province_Delete, nameof(WA_RptSv_Mst_Province_Delete));

    private async Task<IActionResult> GetProvincesAsync(MgRQ_Mst_Province? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstProvinces.AsNoTracking().AsQueryable();

            var code = rq.Mst_Province?.ProvinceCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.ProvinceCode == code);
            var kwRaw = !string.IsNullOrWhiteSpace(rq.keyword) ? rq.keyword.Trim() : rq.Mst_Province?.ProvinceName?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
            {
                var kw = $"%{kwRaw}%";
                q = q.Where(x => EF.Functions.Like(x.ProvinceCode, kw) || EF.Functions.Like(x.ProvinceName, kw));
            }
            var flag = rq.Mst_Province?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.ProvinceCode).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Mst_Province
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_Province = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Province(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> CreateProvincesAsync(MgRQ_Mst_Province? bound, string errCode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstProvince>();
            if (rq.Mst_Province != null) items.Add(rq.Mst_Province);
            if (rq.Lst_Mst_Province != null) items.AddRange(rq.Lst_Mst_Province);
            if (items.Count == 0)
                throw new MgBizException(errCode, "Thiếu dữ liệu Mst_Province.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<MstProvince>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.ProvinceCode?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(code))
                        throw new MgBizException(MgErr.Mst_Province_InvalidCode, "Thiếu mã ProvinceCode.");

                    var name = it.ProvinceName?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(name))
                        throw new MgBizException(MgErr.Mst_Province_InvalidName_Create, "Thiếu tên ProvinceName.");

                    if (await Db.MstProvinces.AnyAsync(x => x.ProvinceCode == code)
                        || created.Any(x => string.Equals(x.ProvinceCode, code, StringComparison.OrdinalIgnoreCase)))
                        throw new MgBizException(MgErr.Mst_Province_Exist, $"Tỉnh/Thành phố '{code}' đã tồn tại.");

                    var entity = new MstProvince
                    {
                        ProvinceCode = code,
                        ProvinceName = name,
                        FlagActive = "1",
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    Db.MstProvinces.Add(entity);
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

            return ServiceSuccess(new MgRT_Mst_Province
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Mst_Province = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Province(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> UpdateProvincesAsync(MgRQ_Mst_Province? bound, string errCode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstProvince>();
            if (rq.Mst_Province != null) items.Add(rq.Mst_Province);
            if (rq.Lst_Mst_Province != null) items.AddRange(rq.Lst_Mst_Province);
            if (items.Count == 0)
                throw new MgBizException(errCode, "Thiếu dữ liệu cập nhật Mst_Province.");

            var cols = (rq.Ft_Cols_Upd ?? "").ToUpperInvariant();
            var hasCols = !string.IsNullOrWhiteSpace(cols);
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<MstProvince>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.ProvinceCode?.Trim() ?? "";
                    var existing = await Db.MstProvinces.FirstOrDefaultAsync(x => x.ProvinceCode == code)
                        ?? throw new MgBizException(MgErr.Mst_Province_NotFound, $"Không tìm thấy tỉnh/thành phố '{code}'.");

                    if (hasCols)
                    {
                        if (cols.Contains("MST_PROVINCE.PROVINCENAME"))
                        {
                            if (string.IsNullOrWhiteSpace(it.ProvinceName))
                                throw new MgBizException(MgErr.Mst_Province_InvalidName_Update, "ProvinceName không được rỗng.");
                            existing.ProvinceName = it.ProvinceName.Trim();
                        }
                        if (cols.Contains("MST_PROVINCE.FLAGACTIVE") && !string.IsNullOrWhiteSpace(it.FlagActive))
                            existing.FlagActive = it.FlagActive.Trim();
                    }
                    else
                    {
                        // Partial update anti-wipe
                        if (!string.IsNullOrWhiteSpace(it.ProvinceName)) existing.ProvinceName = it.ProvinceName.Trim();
                        if (!string.IsNullOrWhiteSpace(it.FlagActive)) existing.FlagActive = it.FlagActive.Trim();
                    }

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

            return ServiceSuccess(new MgRT_Mst_Province
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Mst_Province = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Province(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> DeleteProvincesAsync(MgRQ_Mst_Province? bound, string errCode, string actionName)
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
            if (!string.IsNullOrWhiteSpace(rq.Mst_Province?.ProvinceCode)) codes.Add(rq.Mst_Province.ProvinceCode.Trim());
            if (rq.Lst_Mst_Province != null)
                codes.AddRange(rq.Lst_Mst_Province.Where(x => !string.IsNullOrWhiteSpace(x.ProvinceCode)).Select(x => x.ProvinceCode.Trim()));
            codes = codes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (codes.Count == 0)
                throw new MgBizException(errCode, "Thiếu mã ProvinceCode để xóa.");

            await using var tx = await Db.Database.BeginTransactionAsync();
            List<MstProvince> targets;
            try
            {
                targets = await Db.MstProvinces.Where(x => codes.Contains(x.ProvinceCode)).ToListAsync();
                if (targets.Count == 0)
                    throw new MgBizException(MgErr.Mst_Province_NotFound, "Không tìm thấy tỉnh/thành phố cần xóa.");

                Db.MstProvinces.RemoveRange(targets);
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Mst_Province
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_Mst_Province = targets
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Province(), CtrlName, actionName, tid); }
    }
}
