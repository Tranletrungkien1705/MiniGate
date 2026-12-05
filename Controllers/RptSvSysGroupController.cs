using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 RptSvSysGroupController.cs (4 POST actions) — Danh mục Nhóm người dùng ReportServer (RptSv_Sys_Group).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/RptSvSysGroupController.cs &amp; RptSv.System.cs
/// </summary>
public class RptSvSysGroupController : MgApiControllerBase
{
    private const string CtrlName = "RptSvSysGroup";

    public RptSvSysGroupController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.RptSvSysGroups.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.GroupCode, kw) || EF.Functions.Like(x.GroupName, kw));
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
        ViewBag.Items = await qry.OrderBy(x => x.GroupCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_Group_Get(MgRQ_RptSv_Sys_Group? objRQ_RptSv_Sys_Group)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Sys_Group);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.RptSvSysGroups.AsNoTracking().AsQueryable();

            var code = rq.RptSv_Sys_Group?.GroupCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.GroupCode == code);

            var kwRaw = !string.IsNullOrWhiteSpace(rq.keyword) ? rq.keyword.Trim() : rq.RptSv_Sys_Group?.GroupName?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
            {
                var kw = $"%{kwRaw}%";
                q = q.Where(x => EF.Functions.Like(x.GroupCode, kw) || EF.Functions.Like(x.GroupName, kw));
            }

            var flag = rq.RptSv_Sys_Group?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag) && (string.IsNullOrWhiteSpace(code) || flag != "1"))
                q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.GroupCode).Skip(start).Take(count).ToListAsync();

            var usersInGroup = new List<RptSvSysUserInGroup>();
            if (!string.IsNullOrWhiteSpace(rq.Rt_Cols_RptSv_Sys_UserInGroup))
            {
                var groupCodes = list.Select(g => g.GroupCode).ToList();
                if (groupCodes.Count > 0)
                {
                    usersInGroup = await Db.RptSvSysUserInGroups.AsNoTracking()
                        .Where(u => groupCodes.Contains(u.GroupCode))
                        .OrderBy(u => u.GroupCode).ThenBy(u => u.UserCode)
                        .ToListAsync();

                    if (usersInGroup.Count > 0)
                    {
                        var uCodes = usersInGroup.Select(u => u.UserCode).Distinct().ToList();
                        var uMap = await Db.RptSvSysUsers.AsNoTracking()
                            .Where(u => uCodes.Contains(u.UserCode))
                            .ToDictionaryAsync(u => u.UserCode, StringComparer.OrdinalIgnoreCase);

                        foreach (var uig in usersInGroup)
                        {
                            if (uMap.TryGetValue(uig.UserCode, out var rsu))
                            {
                                uig.su_UserCode = rsu.UserCode;
                                uig.su_UserName = rsu.UserName;
                            }
                        }
                    }
                }
            }

            return ServiceSuccess(new MgRT_RptSv_Sys_Group
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_RptSv_Sys_Group = list,
                Lst_RptSv_Sys_UserInGroup = usersInGroup
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Sys_Group(), CtrlName, nameof(WA_RptSv_Sys_Group_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_Group_Create(MgRQ_RptSv_Sys_Group? objRQ_RptSv_Sys_Group)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Sys_Group);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<RptSvSysGroup>();
            if (rq.RptSv_Sys_Group != null) items.Add(rq.RptSv_Sys_Group);
            if (rq.Lst_RptSv_Sys_Group != null) items.AddRange(rq.Lst_RptSv_Sys_Group);
            if (items.Count == 0)
                throw new MgBizException(MgErr.RptSv_Sys_Group_Create, "Thiếu dữ liệu RptSv_Sys_Group.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<RptSvSysGroup>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.GroupCode?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(code))
                        throw new MgBizException(MgErr.RptSv_Sys_Group_InvalidCode, "Thiếu mã GroupCode.");

                    var name = it.GroupName?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(name))
                        throw new MgBizException(MgErr.RptSv_Sys_Group_InvalidName_Create, "Thiếu tên GroupName.");

                    if (await Db.RptSvSysGroups.AnyAsync(x => x.GroupCode == code)
                        || created.Any(x => string.Equals(x.GroupCode, code, StringComparison.OrdinalIgnoreCase)))
                        throw new MgBizException(MgErr.RptSv_Sys_Group_Exist, $"Nhóm ReportServer '{code}' đã tồn tại.");

                    var entity = new RptSvSysGroup
                    {
                        GroupCode = code,
                        GroupName = name,
                        FlagActive = "1",
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    Db.RptSvSysGroups.Add(entity);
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

            return ServiceSuccess(new MgRT_RptSv_Sys_Group
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_RptSv_Sys_Group = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Sys_Group(), CtrlName, nameof(WA_RptSv_Sys_Group_Create), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_Group_Update(MgRQ_RptSv_Sys_Group? objRQ_RptSv_Sys_Group)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Sys_Group);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<RptSvSysGroup>();
            if (rq.RptSv_Sys_Group != null) items.Add(rq.RptSv_Sys_Group);
            if (rq.Lst_RptSv_Sys_Group != null) items.AddRange(rq.Lst_RptSv_Sys_Group);
            if (items.Count == 0)
                throw new MgBizException(MgErr.RptSv_Sys_Group_Update, "Thiếu dữ liệu cập nhật RptSv_Sys_Group.");

            var colSet = ParseColsSet(rq.Ft_Cols_Upd);
            var hasCols = colSet.Count > 0;
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<RptSvSysGroup>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.GroupCode?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(code))
                        throw new MgBizException(MgErr.RptSv_Sys_Group_NotFound, "Thiếu mã GroupCode.");

                    var existing = await Db.RptSvSysGroups.FirstOrDefaultAsync(x => x.GroupCode == code)
                        ?? throw new MgBizException(MgErr.RptSv_Sys_Group_NotFound, $"Không tìm thấy nhóm ReportServer '{code}'.");

                    if (hasCols)
                    {
                        if (HasCol(colSet, "RPTSV_SYS_GROUP.GROUPNAME"))
                        {
                            if (string.IsNullOrWhiteSpace(it.GroupName))
                                throw new MgBizException(MgErr.RptSv_Sys_Group_InvalidName_Update, "GroupName không được rỗng.");
                            existing.GroupName = it.GroupName.Trim();
                        }
                        if (HasCol(colSet, "RPTSV_SYS_GROUP.FLAGACTIVE") && !string.IsNullOrWhiteSpace(it.FlagActive))
                            existing.FlagActive = it.FlagActive.Trim();
                    }
                    else
                    {
                        // Partial update anti-wipe
                        if (!string.IsNullOrWhiteSpace(it.GroupName)) existing.GroupName = it.GroupName.Trim();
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

            return ServiceSuccess(new MgRT_RptSv_Sys_Group
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_RptSv_Sys_Group = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Sys_Group(), CtrlName, nameof(WA_RptSv_Sys_Group_Update), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_Group_Delete(MgRQ_RptSv_Sys_Group? objRQ_RptSv_Sys_Group)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Sys_Group);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var codes = new List<string>();
            if (!string.IsNullOrWhiteSpace(rq.RptSv_Sys_Group?.GroupCode)) codes.Add(rq.RptSv_Sys_Group.GroupCode.Trim());
            if (rq.Lst_RptSv_Sys_Group != null)
                codes.AddRange(rq.Lst_RptSv_Sys_Group.Where(x => !string.IsNullOrWhiteSpace(x.GroupCode)).Select(x => x.GroupCode.Trim()));
            codes = codes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (codes.Count == 0)
                throw new MgBizException(MgErr.RptSv_Sys_Group_Delete, "Thiếu mã GroupCode để xóa.");

            await using var tx = await Db.Database.BeginTransactionAsync();
            List<RptSvSysGroup> targets;
            try
            {
                targets = await Db.RptSvSysGroups.Where(x => codes.Contains(x.GroupCode)).ToListAsync();
                if (targets.Count == 0)
                    throw new MgBizException(MgErr.RptSv_Sys_Group_NotFound, "Không tìm thấy nhóm ReportServer cần xóa.");

                var userInGroups = await Db.RptSvSysUserInGroups.Where(u => codes.Contains(u.GroupCode)).ToListAsync();
                if (userInGroups.Count > 0)
                    Db.RptSvSysUserInGroups.RemoveRange(userInGroups);

                var accesses = await Db.RptSvSysAccesses.Where(a => codes.Contains(a.GroupCode)).ToListAsync();
                if (accesses.Count > 0)
                    Db.RptSvSysAccesses.RemoveRange(accesses);

                Db.RptSvSysGroups.RemoveRange(targets);
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_RptSv_Sys_Group
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_RptSv_Sys_Group = targets
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Sys_Group(), CtrlName, nameof(WA_RptSv_Sys_Group_Delete), tid); }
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
