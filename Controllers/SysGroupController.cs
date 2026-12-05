using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 SysGroupController.cs (4 POST actions) — Danh mục Nhóm người dùng (Sys_Group).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/SysGroupController.cs &amp; System.cs
/// </summary>
public class SysGroupController : MgApiControllerBase
{
    private const string CtrlName = "SysGroup";

    public SysGroupController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.SysGroups.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.GroupCode, kw)
                              || EF.Functions.Like(x.GroupName, kw)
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
        ViewBag.Items = await qry.OrderBy(x => x.GroupCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_Group_Get(MgRQ_Sys_Group? objRQ_Sys_Group)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_Group);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.SysGroups.AsNoTracking().AsQueryable();

            var code = rq.Sys_Group?.GroupCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.GroupCode == code);

            var mst = rq.Sys_Group?.MST?.Trim();
            if (!string.IsNullOrWhiteSpace(mst)) q = q.Where(x => x.MST == mst);

            var kwRaw = !string.IsNullOrWhiteSpace(rq.keyword) ? rq.keyword.Trim() : rq.Sys_Group?.GroupName?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
            {
                var kw = $"%{kwRaw}%";
                q = q.Where(x => EF.Functions.Like(x.GroupCode, kw) || EF.Functions.Like(x.GroupName, kw));
            }

            var flag = rq.Sys_Group?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.GroupCode).Skip(start).Take(count).ToListAsync();

            var usersInGroup = new List<SysUserInGroup>();
            if (!string.IsNullOrWhiteSpace(rq.Rt_Cols_Sys_UserInGroup))
            {
                var groupCodes = list.Select(g => g.GroupCode).ToList();
                if (groupCodes.Count > 0)
                {
                    usersInGroup = await Db.SysUserInGroups.AsNoTracking()
                        .Where(u => groupCodes.Contains(u.GroupCode))
                        .OrderBy(u => u.GroupCode).ThenBy(u => u.UserCode)
                        .ToListAsync();
                }
            }

            return ServiceSuccess(new MgRT_Sys_Group
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Sys_Group = list,
                Lst_Sys_UserInGroup = usersInGroup
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_Group(), CtrlName, nameof(WA_Sys_Group_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_Group_Create(MgRQ_Sys_Group? objRQ_Sys_Group)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_Group);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<SysGroup>();
            if (rq.Sys_Group != null) items.Add(rq.Sys_Group);
            if (rq.Lst_Sys_Group != null) items.AddRange(rq.Lst_Sys_Group);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Sys_Group_Create, "Thiếu dữ liệu Sys_Group.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<SysGroup>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.GroupCode?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(code))
                        throw new MgBizException(MgErr.Sys_Group_InvalidCode, "Thiếu mã GroupCode.");

                    var name = it.GroupName?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(name))
                        throw new MgBizException(MgErr.Sys_Group_InvalidName_Create, "Thiếu tên GroupName.");

                    if (await Db.SysGroups.AnyAsync(x => x.GroupCode == code)
                        || created.Any(x => string.Equals(x.GroupCode, code, StringComparison.OrdinalIgnoreCase)))
                        throw new MgBizException(MgErr.Sys_Group_Exist, $"Nhóm '{code}' đã tồn tại.");

                    var entity = new SysGroup
                    {
                        GroupCode = code,
                        NetworkID = string.IsNullOrWhiteSpace(it.NetworkID) ? (string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim()) : it.NetworkID.Trim(),
                        GroupName = name,
                        MST = it.MST?.Trim() ?? "",
                        FlagActive = "1",
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    Db.SysGroups.Add(entity);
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

            return ServiceSuccess(new MgRT_Sys_Group
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Sys_Group = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_Group(), CtrlName, nameof(WA_Sys_Group_Create), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_Group_Update(MgRQ_Sys_Group? objRQ_Sys_Group)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_Group);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<SysGroup>();
            if (rq.Sys_Group != null) items.Add(rq.Sys_Group);
            if (rq.Lst_Sys_Group != null) items.AddRange(rq.Lst_Sys_Group);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Sys_Group_Update, "Thiếu dữ liệu cập nhật Sys_Group.");

            var colSet = ParseColsSet(rq.Ft_Cols_Upd);
            var hasCols = colSet.Count > 0;
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<SysGroup>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.GroupCode?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(code))
                        throw new MgBizException(MgErr.Sys_Group_InvalidName_Update, "Thiếu mã GroupCode.");

                    var existing = await Db.SysGroups.FirstOrDefaultAsync(x => x.GroupCode == code)
                        ?? throw new MgBizException(MgErr.Sys_Group_NotFound, $"Không tìm thấy nhóm '{code}'.");

                    if (hasCols)
                    {
                        if (HasCol(colSet, "SYS_GROUP.GROUPNAME"))
                        {
                            if (string.IsNullOrWhiteSpace(it.GroupName))
                                throw new MgBizException(MgErr.Sys_Group_InvalidName_Update, "GroupName không được rỗng.");
                            existing.GroupName = it.GroupName.Trim();
                        }
                        if (HasCol(colSet, "SYS_GROUP.MST")) existing.MST = (it.MST ?? "").Trim();
                        if (HasCol(colSet, "SYS_GROUP.FLAGACTIVE") && !string.IsNullOrWhiteSpace(it.FlagActive))
                            existing.FlagActive = it.FlagActive.Trim();
                    }
                    else
                    {
                        // Partial update anti-wipe
                        if (!string.IsNullOrWhiteSpace(it.GroupName)) existing.GroupName = it.GroupName.Trim();
                        if (!string.IsNullOrWhiteSpace(it.MST)) existing.MST = it.MST.Trim();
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

            return ServiceSuccess(new MgRT_Sys_Group
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Sys_Group = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_Group(), CtrlName, nameof(WA_Sys_Group_Update), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_Group_Delete(MgRQ_Sys_Group? objRQ_Sys_Group)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_Group);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var codes = new List<string>();
            if (!string.IsNullOrWhiteSpace(rq.Sys_Group?.GroupCode)) codes.Add(rq.Sys_Group.GroupCode.Trim());
            if (rq.Lst_Sys_Group != null)
                codes.AddRange(rq.Lst_Sys_Group.Where(x => !string.IsNullOrWhiteSpace(x.GroupCode)).Select(x => x.GroupCode.Trim()));
            codes = codes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (codes.Count == 0)
                throw new MgBizException(MgErr.Sys_Group_Delete, "Thiếu mã GroupCode để xóa.");

            await using var tx = await Db.Database.BeginTransactionAsync();
            List<SysGroup> targets;
            try
            {
                targets = await Db.SysGroups.Where(x => codes.Contains(x.GroupCode)).ToListAsync();
                if (targets.Count == 0)
                    throw new MgBizException(MgErr.Sys_Group_NotFound, "Không tìm thấy nhóm cần xóa.");

                var userInGroups = await Db.SysUserInGroups.Where(u => codes.Contains(u.GroupCode)).ToListAsync();
                if (userInGroups.Count > 0)
                    Db.SysUserInGroups.RemoveRange(userInGroups);

                Db.SysGroups.RemoveRange(targets);
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Sys_Group
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_Sys_Group = targets
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_Group(), CtrlName, nameof(WA_Sys_Group_Delete), tid); }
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
