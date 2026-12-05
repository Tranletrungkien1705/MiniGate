using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% RptSvSysUserController.cs (8 POST actions) — Quản lý Tài khoản ReportServer, Đăng nhập, Đổi mật khẩu & Tổng hợp báo cáo.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/RptSvSysUserController.cs
/// </summary>
public class RptSvSysUserController : MgApiControllerBase
{
    private const string CtrlName = "RptSvSysUser";

    public RptSvSysUserController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    private static RptSvSysUser Redact(RptSvSysUser u) => new()
    {
        Id = u.Id, OrgId = u.OrgId, UserCode = u.UserCode, NetworkID = u.NetworkID, DLCode = u.DLCode,
        UserName = u.UserName, UserPassword = "", PhoneNo = u.PhoneNo, UserID = u.UserID,
        md_DLBUCode = u.md_DLBUCode, md_DLBUPattern = u.md_DLBUPattern, FlagSysAdmin = u.FlagSysAdmin,
        FlagRanking = u.FlagRanking, FlagActive = u.FlagActive, LogLUDTimeUTC = u.LogLUDTimeUTC, LogLUBy = u.LogLUBy
    };

    private async Task<MgRT_RptSv_Sys_User> BuildRptUserResultAsync(RptSvSysUser user, string tid)
    {
        var groups = await Db.RptSvSysUserInGroups.AsNoTracking().Where(x => x.UserCode == user.UserCode).ToListAsync();
        var gCodes = groups.Select(x => x.GroupCode).ToList();
        var accesses = await Db.RptSvSysAccesses.AsNoTracking().Where(x => gCodes.Contains(x.GroupCode)).ToListAsync();
        return new MgRT_RptSv_Sys_User
        {
            c_K_DT_Sys = BuildSysInfo(tid),
            Lst_RptSv_Sys_User = new List<RptSvSysUser> { Redact(user) },
            Lst_RptSv_Sys_UserInGroup = groups,
            Lst_RptSv_Sys_Access = accesses
        };
    }

    // ========================================================================
    // Razor Admin UI (/RptSvSysUser)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive)
    {
        var qry = Db.RptSvSysUsers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.UserCode, kw) || EF.Functions.Like(x.UserName, kw) || EF.Functions.Like(x.DLCode, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Users = (await qry.OrderBy(x => x.UserCode).Take(100).ToListAsync()).Select(Redact).ToList();
        ViewBag.Groups = await Db.RptSvSysGroups.AsNoTracking().OrderBy(x => x.GroupCode).ToListAsync();
        return View();
    }

    // ========================================================================
    // 1. WA_RptSv_Sys_User_Login
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_User_Login(MgRQ_RptSv_Sys_User? objRQ_RptSv_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var uCode = rq.RptSv_Sys_User?.UserCode?.Trim() ?? rq.WAUserCode?.Trim() ?? "";
            var uPass = rq.RptSv_Sys_User?.UserPassword ?? rq.WAUserPassword ?? "";
            if (string.IsNullOrWhiteSpace(uCode))
                throw new MgBizException(MgErr.RptSv_Sys_User_Login, "Thiếu UserCode.");
            if (string.IsNullOrEmpty(uPass))
                throw new MgBizException(MgErr.RptSv_Sys_User_Login_InvalidPassword, "Mật khẩu không được để trống.");

            var user = await Db.RptSvSysUsers.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == uCode && x.FlagActive == "1");
            if (user == null || !string.Equals(user.UserPassword, uPass, StringComparison.Ordinal))
                throw new MgBizException(MgErr.RptSv_Sys_User_Login_InvalidPassword, $"Sai thông tin đăng nhập ReportServer '{uCode}'.");

            return ServiceSuccess(await BuildRptUserResultAsync(user, tid));
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Sys_User(), CtrlName, nameof(WA_RptSv_Sys_User_Login), tid); }
    }

    // ========================================================================
    // 2. WA_RptSv_Sys_User_Get
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_User_Get(MgRQ_RptSv_Sys_User? objRQ_RptSv_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.RptSvSysUsers.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.RptSv_Sys_User?.UserCode))
                q = q.Where(x => x.UserCode == rq.RptSv_Sys_User.UserCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.RptSv_Sys_User?.DLCode))
                q = q.Where(x => x.DLCode == rq.RptSv_Sys_User.DLCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.RptSv_Sys_User?.FlagActive))
                q = q.Where(x => x.FlagActive == rq.RptSv_Sys_User.FlagActive.Trim());

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = (await q.OrderBy(x => x.UserCode).Skip(start).Take(count).ToListAsync()).Select(Redact).ToList();
            var codes = list.Select(x => x.UserCode).ToList();
            var groups = await Db.RptSvSysUserInGroups.AsNoTracking().Where(x => codes.Contains(x.UserCode)).ToListAsync();

            return ServiceSuccess(new MgRT_RptSv_Sys_User
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_RptSv_Sys_User = list,
                Lst_RptSv_Sys_UserInGroup = groups
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Sys_User(), CtrlName, nameof(WA_RptSv_Sys_User_Get), tid); }
    }

    // ========================================================================
    // 3. WA_RptSv_Sys_User_GetForCurrentUser
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_User_GetForCurrentUser(MgRQ_RptSv_Sys_User? objRQ_RptSv_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var uCode = rq.WAUserCode?.Trim() ?? rq.RptSv_Sys_User?.UserCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(uCode))
                throw new MgBizException(MgErr.RptSv_Sys_User_GetForCurrentUser, "Thiếu WAUserCode.");

            var user = await Db.RptSvSysUsers.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == uCode && x.FlagActive == "1")
                ?? throw new MgBizException(MgErr.RptSv_Sys_User_GetForCurrentUser, $"Không tìm thấy tài khoản ReportServer '{uCode}'.");

            return ServiceSuccess(await BuildRptUserResultAsync(user, tid));
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Sys_User(), CtrlName, nameof(WA_RptSv_Sys_User_GetForCurrentUser), tid); }
    }

    // ========================================================================
    // 4. WA_RptSv_Sys_User_ChangePassword
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_User_ChangePassword(MgRQ_RptSv_Sys_User? objRQ_RptSv_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var inp = rq.RptSv_Sys_User ?? throw new MgBizException(MgErr.RptSv_Sys_User_ChangePassword, "Thiếu đối tượng RptSv_Sys_User.");
            var uCode = inp.UserCode?.Trim() ?? rq.WAUserCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(uCode))
                throw new MgBizException(MgErr.RptSv_Sys_User_ChangePassword, "Thiếu UserCode.");
            if (string.IsNullOrEmpty(inp.UserPasswordNew))
                throw new MgBizException(MgErr.RptSv_Sys_User_ChangePassword, "Thiếu UserPasswordNew.");

            var user = await Db.RptSvSysUsers.FirstOrDefaultAsync(x => x.UserCode == uCode)
                ?? throw new MgBizException(MgErr.RptSv_Sys_User_ChangePassword, $"Không tìm thấy tài khoản '{uCode}'.");

            var oldPwd = inp.UserPassword ?? rq.WAUserPassword ?? "";
            if (string.IsNullOrEmpty(oldPwd) || !string.Equals(user.UserPassword, oldPwd, StringComparison.Ordinal))
                throw new MgBizException(MgErr.RptSv_Sys_User_Login_InvalidPassword, "Mật khẩu cũ không đúng.");

            user.UserPassword = inp.UserPasswordNew;
            user.LogLUDTimeUTC = NowUtcStr();
            user.LogLUBy = string.IsNullOrWhiteSpace(rq.WAUserCode) ? uCode : rq.WAUserCode.Trim();
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_RptSv_Sys_User { c_K_DT_Sys = BuildSysInfo(tid), Lst_RptSv_Sys_User = new List<RptSvSysUser> { Redact(user) } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Sys_User(), CtrlName, nameof(WA_RptSv_Sys_User_ChangePassword), tid); }
    }

    // ========================================================================
    // 5. WA_RptSv_Sys_User_Create
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_User_Create(MgRQ_RptSv_Sys_User? objRQ_RptSv_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Sys_User);
        var (_, netId, _, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var inp = rq.RptSv_Sys_User ?? throw new MgBizException(MgErr.RptSv_Sys_User_Create, "Thiếu đối tượng RptSv_Sys_User.");
            var uCode = inp.UserCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(uCode))
                throw new MgBizException(MgErr.RptSv_Sys_User_Create_InvalidUserCode, "Thiếu UserCode.");
            if (await Db.RptSvSysUsers.AnyAsync(x => x.UserCode == uCode))
                throw new MgBizException(MgErr.RptSv_Sys_User_Create, $"Tài khoản ReportServer '{uCode}' đã tồn tại.");

            var entity = new RptSvSysUser
            {
                UserCode = uCode,
                NetworkID = string.IsNullOrWhiteSpace(inp.NetworkID) ? (rq.NetworkID ?? netId) : inp.NetworkID.Trim(),
                DLCode = inp.DLCode ?? "",
                UserName = inp.UserName ?? uCode,
                UserPassword = inp.UserPassword ?? "",
                PhoneNo = inp.PhoneNo ?? "",
                UserID = string.IsNullOrWhiteSpace(inp.UserID) ? uCode : inp.UserID.Trim(),
                md_DLBUCode = inp.md_DLBUCode ?? inp.DLCode ?? "",
                md_DLBUPattern = inp.md_DLBUPattern ?? "",
                FlagSysAdmin = string.IsNullOrWhiteSpace(inp.FlagSysAdmin) ? "0" : inp.FlagSysAdmin,
                FlagRanking = string.IsNullOrWhiteSpace(inp.FlagRanking) ? "0" : inp.FlagRanking,
                FlagActive = string.IsNullOrWhiteSpace(inp.FlagActive) ? "1" : inp.FlagActive,
                LogLUDTimeUTC = NowUtcStr(),
                LogLUBy = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim()
            };
            Db.RptSvSysUsers.Add(entity);
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_RptSv_Sys_User { c_K_DT_Sys = BuildSysInfo(tid), Lst_RptSv_Sys_User = new List<RptSvSysUser> { Redact(entity) } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Sys_User(), CtrlName, nameof(WA_RptSv_Sys_User_Create), tid); }
    }

    // ========================================================================
    // 6. WA_RptSv_Sys_User_Update (Partial Update Anti-Wipe)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_User_Update(MgRQ_RptSv_Sys_User? objRQ_RptSv_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var inp = rq.RptSv_Sys_User ?? throw new MgBizException(MgErr.RptSv_Sys_User_Update, "Thiếu đối tượng RptSv_Sys_User.");
            var uCode = inp.UserCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(uCode))
                throw new MgBizException(MgErr.RptSv_Sys_User_Update, "Thiếu UserCode cần cập nhật.");

            var user = await Db.RptSvSysUsers.FirstOrDefaultAsync(x => x.UserCode == uCode)
                ?? throw new MgBizException(MgErr.RptSv_Sys_User_Update, $"Không tìm thấy tài khoản '{uCode}'.");

            if (inp.UserName != null) user.UserName = inp.UserName;
            if (!string.IsNullOrEmpty(inp.UserPassword)) user.UserPassword = inp.UserPassword;
            if (inp.DLCode != null) user.DLCode = inp.DLCode;
            if (inp.PhoneNo != null) user.PhoneNo = inp.PhoneNo;
            if (inp.UserID != null) user.UserID = inp.UserID;
            if (inp.md_DLBUCode != null) user.md_DLBUCode = inp.md_DLBUCode;
            if (inp.md_DLBUPattern != null) user.md_DLBUPattern = inp.md_DLBUPattern;
            if (inp.FlagSysAdmin != null) user.FlagSysAdmin = inp.FlagSysAdmin;
            if (inp.FlagRanking != null) user.FlagRanking = inp.FlagRanking;
            if (inp.FlagActive != null) user.FlagActive = inp.FlagActive;

            user.LogLUDTimeUTC = NowUtcStr();
            user.LogLUBy = string.IsNullOrWhiteSpace(rq.WAUserCode) ? uCode : rq.WAUserCode.Trim();
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_RptSv_Sys_User { c_K_DT_Sys = BuildSysInfo(tid), Lst_RptSv_Sys_User = new List<RptSvSysUser> { Redact(user) } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Sys_User(), CtrlName, nameof(WA_RptSv_Sys_User_Update), tid); }
    }

    // ========================================================================
    // 7. WA_RptSv_Sys_User_Delete
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_User_Delete(MgRQ_RptSv_Sys_User? objRQ_RptSv_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var uCode = rq.RptSv_Sys_User?.UserCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(uCode))
                throw new MgBizException(MgErr.RptSv_Sys_User_Delete, "Thiếu UserCode cần xóa.");

            var user = await Db.RptSvSysUsers.FirstOrDefaultAsync(x => x.UserCode == uCode)
                ?? throw new MgBizException(MgErr.RptSv_Sys_User_Delete, $"Không tìm thấy tài khoản '{uCode}'.");

            user.FlagActive = "0";
            user.LogLUDTimeUTC = NowUtcStr();
            user.LogLUBy = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_RptSv_Sys_User { c_K_DT_Sys = BuildSysInfo(tid), Lst_RptSv_Sys_User = new List<RptSvSysUser> { Redact(user) } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Sys_User(), CtrlName, nameof(WA_RptSv_Sys_User_Delete), tid); }
    }

    // ========================================================================
    // 8. WA_Rpt_RptSvSysUserSummary_01
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Rpt_RptSvSysUserSummary_01(MgRQ_RptSv_Sys_User? objRQ_RptSv_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.RptSvSysUsers.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.RptSv_Sys_User?.UserCode))
                q = q.Where(x => x.UserCode == rq.RptSv_Sys_User.UserCode.Trim());
            var list = (await q.OrderBy(x => x.UserCode).ToListAsync()).Select(Redact).ToList();
            return ServiceSuccess(new MgRT_RptSv_Sys_User
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = list.Count, MyTotal = list.Count },
                Lst_RptSv_Sys_User = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Sys_User(), CtrlName, nameof(WA_Rpt_RptSvSysUserSummary_01), tid); }
    }
}
