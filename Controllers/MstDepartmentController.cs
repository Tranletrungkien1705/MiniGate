using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstDepartmentController.cs (4 POST actions) — Danh mục Phòng ban / Bộ phận (Mst_Department).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MstDepartmentController.cs &amp; Master.cs
/// </summary>
public class MstDepartmentController : MgApiControllerBase
{
    private const string CtrlName = "MstDepartment";

    public MstDepartmentController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.MstDepartments.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.DepartmentCode, kw)
                              || EF.Functions.Like(x.DepartmentName, kw)
                              || EF.Functions.Like(x.MST, kw));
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
        ViewBag.Items = await qry.OrderBy(x => x.DepartmentBUCode).ThenBy(x => x.DepartmentCode)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Department_Get(MgRQ_Mst_Department? objRQ_Mst_Department)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Department);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstDepartments.AsNoTracking().AsQueryable();

            var code = rq.Mst_Department?.DepartmentCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.DepartmentCode == code);
            var parent = rq.Mst_Department?.DepartmentCodeParent?.Trim();
            if (!string.IsNullOrWhiteSpace(parent)) q = q.Where(x => x.DepartmentCodeParent == parent);
            var mst = rq.Mst_Department?.MST?.Trim();
            if (!string.IsNullOrWhiteSpace(mst)) q = q.Where(x => x.MST == mst);
            var name = rq.Mst_Department?.DepartmentName?.Trim();
            if (!string.IsNullOrWhiteSpace(name)) q = q.Where(x => EF.Functions.Like(x.DepartmentName, $"%{name}%"));
            var flag = rq.Mst_Department?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.DepartmentBUCode).ThenBy(x => x.DepartmentCode).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Mst_Department
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_Department = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Department(), CtrlName, nameof(WA_Mst_Department_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Department_Create(MgRQ_Mst_Department? objRQ_Mst_Department)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Department);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstDepartment>();
            if (rq.Mst_Department != null) items.Add(rq.Mst_Department);
            if (rq.Lst_Mst_Department != null) items.AddRange(rq.Lst_Mst_Department);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_Department_Create, "Thiếu dữ liệu Mst_Department.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<MstDepartment>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.DepartmentCode?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(code))
                        throw new MgBizException(MgErr.Mst_Department_InvalidCode, "Thiếu mã DepartmentCode.");

                    var name = it.DepartmentName?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(name))
                        throw new MgBizException(MgErr.Mst_Department_InvalidName_Create, "Thiếu tên DepartmentName.");

                    if (await Db.MstDepartments.AnyAsync(x => x.DepartmentCode == code)
                        || created.Any(x => string.Equals(x.DepartmentCode, code, StringComparison.OrdinalIgnoreCase)))
                        throw new MgBizException(MgErr.Mst_Department_Exist, $"Phòng ban '{code}' đã tồn tại.");

                    var parentCode = it.DepartmentCodeParent?.Trim() ?? "";
                    string buCode = code;
                    string level = "1";
                    if (!string.IsNullOrWhiteSpace(parentCode))
                    {
                        var parent = await Db.MstDepartments.AsNoTracking().FirstOrDefaultAsync(x => x.DepartmentCode == parentCode && x.FlagActive == "1")
                            ?? created.FirstOrDefault(x => string.Equals(x.DepartmentCode, parentCode, StringComparison.OrdinalIgnoreCase))
                            ?? throw new MgBizException(MgErr.Mst_Department_NotFound, $"Không tìm thấy phòng ban cha '{parentCode}' đang hoạt động.");
                        buCode = string.IsNullOrWhiteSpace(parent.DepartmentBUCode) ? $"{parentCode}.{code}" : $"{parent.DepartmentBUCode}.{code}";
                        level = (int.TryParse(parent.DepartmentLevel, out var pl) ? pl + 1 : 2).ToString();
                    }

                    var entity = new MstDepartment
                    {
                        DepartmentCode = code,
                        NetworkID = string.IsNullOrWhiteSpace(it.NetworkID) ? (string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim()) : it.NetworkID.Trim(),
                        DepartmentCodeParent = parentCode,
                        DepartmentBUCode = buCode,
                        DepartmentBUPattern = $"{buCode}%",
                        DepartmentLevel = level,
                        MST = it.MST?.Trim() ?? "",
                        DepartmentName = name,
                        FlagActive = "1",
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    Db.MstDepartments.Add(entity);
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

            return ServiceSuccess(new MgRT_Mst_Department
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Mst_Department = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Department(), CtrlName, nameof(WA_Mst_Department_Create), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Department_Update(MgRQ_Mst_Department? objRQ_Mst_Department)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Department);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstDepartment>();
            if (rq.Mst_Department != null) items.Add(rq.Mst_Department);
            if (rq.Lst_Mst_Department != null) items.AddRange(rq.Lst_Mst_Department);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_Department_Update, "Thiếu dữ liệu cập nhật Mst_Department.");

            var colSet = ParseColsSet(rq.Ft_Cols_Upd);
            var hasCols = colSet.Count > 0;
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<MstDepartment>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.DepartmentCode?.Trim() ?? "";
                    var existing = await Db.MstDepartments.FirstOrDefaultAsync(x => x.DepartmentCode == code)
                        ?? throw new MgBizException(MgErr.Mst_Department_NotFound, $"Không tìm thấy phòng ban '{code}'.");

                    var parentTouched = false;
                    if (hasCols)
                    {
                        if (HasCol(colSet, "MST_DEPARTMENT.DEPARTMENTNAME"))
                        {
                            if (string.IsNullOrWhiteSpace(it.DepartmentName))
                                throw new MgBizException(MgErr.Mst_Department_InvalidName_Update, "DepartmentName không được rỗng.");
                            existing.DepartmentName = it.DepartmentName.Trim();
                        }
                        if (HasCol(colSet, "MST_DEPARTMENT.MST"))
                            existing.MST = (it.MST ?? "").Trim();
                        if (HasCol(colSet, "MST_DEPARTMENT.DEPARTMENTCODEPARENT"))
                        {
                            existing.DepartmentCodeParent = (it.DepartmentCodeParent ?? "").Trim();
                            parentTouched = true;
                        }
                        if (HasCol(colSet, "MST_DEPARTMENT.FLAGACTIVE") && !string.IsNullOrWhiteSpace(it.FlagActive))
                            existing.FlagActive = it.FlagActive.Trim();
                    }
                    else
                    {
                        // Partial update anti-wipe
                        if (!string.IsNullOrWhiteSpace(it.DepartmentName)) existing.DepartmentName = it.DepartmentName.Trim();
                        if (!string.IsNullOrWhiteSpace(it.MST)) existing.MST = it.MST.Trim();
                        if (!string.IsNullOrWhiteSpace(it.DepartmentCodeParent))
                        {
                            existing.DepartmentCodeParent = it.DepartmentCodeParent.Trim();
                            parentTouched = true;
                        }
                        if (!string.IsNullOrWhiteSpace(it.FlagActive)) existing.FlagActive = it.FlagActive.Trim();
                    }

                    if (parentTouched)
                    {
                        var pCode = existing.DepartmentCodeParent;
                        if (string.Equals(pCode, code, StringComparison.OrdinalIgnoreCase))
                            throw new MgBizException(MgErr.Mst_Department_Update, "DepartmentCodeParent không thể trỏ vào chính nó.");

                        if (string.IsNullOrWhiteSpace(pCode))
                        {
                            existing.DepartmentBUCode = code;
                            existing.DepartmentBUPattern = $"{code}%";
                            existing.DepartmentLevel = "1";
                        }
                        else
                        {
                            var parent = await Db.MstDepartments.AsNoTracking().FirstOrDefaultAsync(x => x.DepartmentCode == pCode && x.FlagActive == "1")
                                ?? throw new MgBizException(MgErr.Mst_Department_NotFound, $"Không tìm thấy phòng ban cha '{pCode}' đang hoạt động.");
                            existing.DepartmentBUCode = string.IsNullOrWhiteSpace(parent.DepartmentBUCode) ? $"{pCode}.{code}" : $"{parent.DepartmentBUCode}.{code}";
                            existing.DepartmentBUPattern = $"{existing.DepartmentBUCode}%";
                            existing.DepartmentLevel = (int.TryParse(parent.DepartmentLevel, out var pl) ? pl + 1 : 2).ToString();
                        }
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

            return ServiceSuccess(new MgRT_Mst_Department
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Mst_Department = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Department(), CtrlName, nameof(WA_Mst_Department_Update), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Department_Delete(MgRQ_Mst_Department? objRQ_Mst_Department)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Department);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var codes = new List<string>();
            if (!string.IsNullOrWhiteSpace(rq.Mst_Department?.DepartmentCode)) codes.Add(rq.Mst_Department.DepartmentCode.Trim());
            if (rq.Lst_Mst_Department != null)
                codes.AddRange(rq.Lst_Mst_Department.Where(x => !string.IsNullOrWhiteSpace(x.DepartmentCode)).Select(x => x.DepartmentCode.Trim()));
            codes = codes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (codes.Count == 0)
                throw new MgBizException(MgErr.Mst_Department_Delete, "Thiếu mã DepartmentCode để xóa.");

            await using var tx = await Db.Database.BeginTransactionAsync();
            List<MstDepartment> targets;
            try
            {
                targets = await Db.MstDepartments.Where(x => codes.Contains(x.DepartmentCode)).ToListAsync();
                if (targets.Count == 0)
                    throw new MgBizException(MgErr.Mst_Department_NotFound, "Không tìm thấy phòng ban cần xóa.");

                Db.MstDepartments.RemoveRange(targets);
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Mst_Department
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_Mst_Department = targets
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Department(), CtrlName, nameof(WA_Mst_Department_Delete), tid); }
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
