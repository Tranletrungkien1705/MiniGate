using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 SysUserInGroupController.cs (class Sys_UserInGroupController, 1 POST action) — Thành viên Nhóm người dùng (Sys_UserInGroup).
/// Nguồn canonical: MG.MobileGate.Biz.Web/Controllers/SysUserInGroupController.cs &amp; System.cs
/// </summary>
[Authorize(Policy = "ApiMutation")]
public class SysUserInGroupController : MgApiControllerBase
{
    private const string CtrlName = "SysUserInGroup";

    public SysUserInGroupController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpPost("/SysUserInGroup/WA_Sys_UserInGroup_Save")]
    [HttpPost("/Sys_UserInGroup/WA_Sys_UserInGroup_Save")]
    public async Task<IActionResult> WA_Sys_UserInGroup_Save(MgRQ_Sys_UserInGroup? objRQ_Sys_UserInGroup)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_UserInGroup);
        if (!string.IsNullOrWhiteSpace(rq.sysGroup) && rq.Sys_Group == null) rq.Sys_Group = TryDeserialize<SysGroup>(rq.sysGroup);
        if (!string.IsNullOrWhiteSpace(rq.sysUserInGroup) && rq.Lst_Sys_UserInGroup == null) rq.Lst_Sys_UserInGroup = TryDeserialize<List<SysUserInGroup>>(rq.sysUserInGroup);

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var gcode = rq.Sys_Group?.GroupCode?.Trim()
                     ?? rq.Lst_Sys_UserInGroup?.FirstOrDefault()?.GroupCode?.Trim()
                     ?? "";
            if (string.IsNullOrWhiteSpace(gcode))
                throw new MgBizException(MgErr.Sys_Group_NotFound, "Thiếu mã GroupCode.");

            var grp = await Db.SysGroups.FirstOrDefaultAsync(x => x.GroupCode == gcode)
                ?? throw new MgBizException(MgErr.Sys_Group_NotFound, $"Không tìm thấy nhóm '{gcode}'.");

            if (rq.Lst_Sys_UserInGroup == null)
                throw new MgBizException(MgErr.Sys_UserInGroup_InputTblDtlNotFound, "Thiếu bảng chi tiết Lst_Sys_UserInGroup.");

            var userCodes = rq.Lst_Sys_UserInGroup
                .Where(x => !string.IsNullOrWhiteSpace(x.UserCode))
                .Select(x => x.UserCode.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var userMap = new Dictionary<string, SysUserAccount>(StringComparer.OrdinalIgnoreCase);
            foreach (var uc in userCodes)
            {
                var u = await Db.SysUserAccounts.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == uc);
                if (u == null)
                    throw new MgBizException(MgErr.Sys_User_UserCodeNotFound, $"Không tìm thấy người dùng '{uc}'.");
                if (u.FlagActive != "1")
                    throw new MgBizException(MgErr.Sys_User_FlagActiveNotMatched, $"Người dùng '{uc}' không hoạt động.");
                userMap[uc] = u;
            }

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var saved = new List<SysUserInGroup>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                var existing = await Db.SysUserInGroups.Where(x => x.GroupCode == gcode).ToListAsync();
                if (existing.Count > 0)
                    Db.SysUserInGroups.RemoveRange(existing);

                foreach (var uc in userCodes)
                {
                    var u = userMap[uc];
                    var row = new SysUserInGroup
                    {
                        GroupCode = gcode,
                        UserCode = uc,
                        MST = string.IsNullOrWhiteSpace(u.MST) ? grp.MST : u.MST,
                        su_UserCode = u.UserCode,
                        su_UserName = u.UserName,
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    Db.SysUserInGroups.Add(row);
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

            return ServiceSuccess(new MgRT_Sys_UserInGroup
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = saved.Count, MyTotal = saved.Count },
                Lst_Sys_UserInGroup = saved
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_UserInGroup(), CtrlName, nameof(WA_Sys_UserInGroup_Save), tid); }
    }
}
