using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 RptSvSysUserInGroupController.cs (1 POST action) — Thành viên Nhóm người dùng ReportServer (RptSv_Sys_UserInGroup).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/RptSvSysUserInGroupController.cs &amp; RptSv.System.cs
/// </summary>
public class RptSvSysUserInGroupController : MgApiControllerBase
{
    private const string CtrlName = "RptSvSysUserInGroup";

    public RptSvSysUserInGroupController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? groupCode, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.RptSvSysUserInGroups.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(groupCode))
            qry = qry.Where(x => x.GroupCode == groupCode.Trim());
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.GroupCode, kw)
                              || EF.Functions.Like(x.UserCode, kw)
                              || EF.Functions.Like(x.su_UserName, kw));
        }

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.GroupCode = groupCode ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Items = await qry.OrderBy(x => x.GroupCode).ThenBy(x => x.UserCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        ViewBag.Groups = await Db.RptSvSysGroups.AsNoTracking().OrderBy(x => x.GroupCode).ToListAsync();
        ViewBag.Users = await Db.RptSvSysUsers.AsNoTracking().Where(x => x.FlagActive == "1").OrderBy(x => x.UserCode).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_UserInGroup_Save(MgRQ_RptSv_Sys_UserInGroup? objRQ_RptSv_Sys_UserInGroup)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Sys_UserInGroup);
        if (!string.IsNullOrWhiteSpace(rq.rptSvSysGroup) && rq.RptSv_Sys_Group == null) rq.RptSv_Sys_Group = TryDeserialize<RptSvSysGroup>(rq.rptSvSysGroup);
        if (!string.IsNullOrWhiteSpace(rq.rptSvSysUserInGroup) && rq.Lst_RptSv_Sys_UserInGroup == null) rq.Lst_RptSv_Sys_UserInGroup = TryDeserialize<List<RptSvSysUserInGroup>>(rq.rptSvSysUserInGroup);

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var gcode = rq.RptSv_Sys_Group?.GroupCode?.Trim()
                     ?? rq.Lst_RptSv_Sys_UserInGroup?.FirstOrDefault()?.GroupCode?.Trim()
                     ?? "";
            if (string.IsNullOrWhiteSpace(gcode))
                throw new MgBizException(MgErr.RptSv_Sys_Group_NotFound, "Thiếu mã GroupCode.");

            var grp = await Db.RptSvSysGroups.FirstOrDefaultAsync(x => x.GroupCode == gcode)
                ?? throw new MgBizException(MgErr.RptSv_Sys_Group_NotFound, $"Không tìm thấy nhóm ReportServer '{gcode}'.");

            if (rq.Lst_RptSv_Sys_UserInGroup == null)
                throw new MgBizException(MgErr.RptSv_Sys_UserInGroup_InputTblDtlNotFound, "Thiếu bảng chi tiết Lst_RptSv_Sys_UserInGroup.");

            var userCodes = rq.Lst_RptSv_Sys_UserInGroup
                .Where(x => !string.IsNullOrWhiteSpace(x.UserCode))
                .Select(x => x.UserCode.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var userMap = new Dictionary<string, RptSvSysUser>(StringComparer.OrdinalIgnoreCase);
            foreach (var uc in userCodes)
            {
                var u = await Db.RptSvSysUsers.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == uc);
                if (u == null)
                    throw new MgBizException(MgErr.RptSv_Sys_User_NotFound, $"Không tìm thấy người dùng ReportServer '{uc}'.");
                if (u.FlagActive != "1")
                    throw new MgBizException(MgErr.RptSv_Sys_User_FlagActiveNotMatched, $"Người dùng ReportServer '{uc}' không hoạt động.");
                userMap[uc] = u;
            }

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var saved = new List<RptSvSysUserInGroup>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                var existing = await Db.RptSvSysUserInGroups.Where(x => x.GroupCode == gcode).ToListAsync();
                if (existing.Count > 0)
                    Db.RptSvSysUserInGroups.RemoveRange(existing);

                foreach (var uc in userCodes)
                {
                    var u = userMap[uc];
                    var row = new RptSvSysUserInGroup
                    {
                        GroupCode = gcode,
                        UserCode = uc,
                        su_UserCode = u.UserCode,
                        su_UserName = u.UserName,
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    Db.RptSvSysUserInGroups.Add(row);
                    saved.Add(row);
                }

                grp.LogLUDTimeUTC = now;
                grp.LogLUBy = actor;
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_RptSv_Sys_UserInGroup
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = saved.Count, MyTotal = saved.Count },
                Lst_RptSv_Sys_UserInGroup = saved
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Sys_UserInGroup(), CtrlName, nameof(WA_RptSv_Sys_UserInGroup_Save), tid); }
    }
}
