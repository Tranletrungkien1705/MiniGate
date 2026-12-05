using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% SysUserController.cs (10 POST actions) — Quản lý Tài khoản hệ thống, Đăng nhập, Đổi mật khẩu & Phân nhóm.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/SysUserController.cs
/// </summary>
public class SysUserController : MgApiControllerBase
{
    private const string CtrlName = "SysUser";

    public SysUserController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    private static SysUserAccount Redact(SysUserAccount u) => new()
    {
        Id = u.Id, OrgId = u.OrgId, UserCode = u.UserCode, NetworkID = u.NetworkID, UserName = u.UserName,
        UserPassword = "", PhoneNo = u.PhoneNo, EMail = u.EMail, MST = u.MST, OrganCode = u.OrganCode,
        DepartmentCode = u.DepartmentCode, Position = u.Position, VerificationCode = "", Avatar = u.Avatar,
        UUID = u.UUID, FlagDLAdmin = u.FlagDLAdmin, FlagSysAdmin = u.FlagSysAdmin, FlagNNTAdmin = u.FlagNNTAdmin,
        FlagSaleAdmin = u.FlagSaleAdmin, OrgID = u.OrgID, CustomerCodeSys = u.CustomerCodeSys, CustomerCode = u.CustomerCode,
        CustomerName = u.CustomerName, FlagActive = u.FlagActive, LogLUDTimeUTC = u.LogLUDTimeUTC, LogLUBy = u.LogLUBy,
        ACId = u.ACId, ACAvatar = u.ACAvatar, ACEmail = u.ACEmail, ACLanguage = u.ACLanguage, ACName = u.ACName,
        ACPhone = u.ACPhone, ACTimeZone = u.ACTimeZone, mo_OrganCode = u.mo_OrganCode, mo_OrganName = u.mo_OrganName,
        mdept_DepartmentCode = u.mdept_DepartmentCode, mdept_DepartmentName = u.mdept_DepartmentName,
        mnnt_DealerType = u.mnnt_DealerType, ctitctg_CustomerGrpCode = u.ctitctg_CustomerGrpCode
    };

    private async Task<MgRT_Sys_User> BuildUserResultAsync(SysUserAccount user, string tid)
    {
        var groups = await Db.SysUserInGroups.AsNoTracking().Where(x => x.UserCode == user.UserCode).ToListAsync();
        var groupCodes = groups.Select(x => x.GroupCode).ToList();
        var accesses = await Db.SysAccesses.AsNoTracking().Where(x => groupCodes.Contains(x.GroupCode)).ToListAsync();
        var objInMod = await Db.SysObjectInModules.AsNoTracking().ToListAsync();
        return new MgRT_Sys_User
        {
            c_K_DT_Sys = BuildSysInfo(tid),
            UrlBase = $"{Request?.Scheme}://{Request?.Host}",
            Lst_Sys_User = new List<SysUserAccount> { Redact(user) },
            Lst_Sys_UserInGroup = groups,
            Lst_Sys_Access = accesses,
            Lst_Sys_ObjectInModules = objInMod
        };
    }

    // ========================================================================
    // Razor Admin UI (/SysUser)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive)
    {
        var qry = Db.SysUserAccounts.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.UserCode, kw) || EF.Functions.Like(x.UserName, kw) || EF.Functions.Like(x.EMail, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Users = (await qry.OrderBy(x => x.UserCode).Take(100).ToListAsync()).Select(Redact).ToList();
        ViewBag.Groups = await Db.SysGroups.AsNoTracking().OrderBy(x => x.GroupCode).ToListAsync();
        return View();
    }

    // ========================================================================
    // 1. WA_Sys_User_Login
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_Login(MgRQ_Sys_User_W4? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var uCode = rq.Sys_User?.UserCode?.Trim() ?? rq.userCode?.Trim() ?? rq.WAUserCode?.Trim() ?? "";
            var uPass = rq.Sys_User?.UserPassword ?? rq.WAUserPassword ?? "";
            if (string.IsNullOrWhiteSpace(uCode))
                throw new MgBizException(MgErr.Sys_User_Login, "Thiếu UserCode.");
            if (string.IsNullOrEmpty(uPass))
                throw new MgBizException(MgErr.Sys_User_Login_InvalidPassword, "Mật khẩu không được để trống.");

            var user = await Db.SysUserAccounts.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == uCode);
            if (user == null)
                throw new MgBizException(MgErr.Sys_User_UserCodeNotFound, $"Không tìm thấy tài khoản '{uCode}'.");
            if (user.FlagActive != "1")
                throw new MgBizException(MgErr.Sys_User_FlagActiveNotMatched, $"Tài khoản '{uCode}' đang bị khóa.");
            if (!string.Equals(user.UserPassword, uPass, StringComparison.Ordinal))
                throw new MgBizException(MgErr.Sys_User_Login_InvalidPassword, "Sai mật khẩu đăng nhập.");

            return ServiceSuccess(await BuildUserResultAsync(user, tid));
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_User(), CtrlName, nameof(WA_Sys_User_Login), tid); }
    }

    // ========================================================================
    // 2. WA_Sys_User_RefreshToken
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_RefreshToken(MgRQ_Sys_User_W4? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var uCode = rq.WAUserCode?.Trim() ?? rq.Sys_User?.UserCode?.Trim() ?? rq.userCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(uCode))
                throw new MgBizException(MgErr.Sys_User_RefreshToken, "Thiếu WAUserCode.");

            var user = await Db.SysUserAccounts.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == uCode && x.FlagActive == "1")
                ?? throw new MgBizException(MgErr.Sys_User_UserCodeNotFound, $"Không tìm thấy tài khoản hoạt động '{uCode}'.");

            return ServiceSuccess(await BuildUserResultAsync(user, tid));
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_User(), CtrlName, nameof(WA_Sys_User_RefreshToken), tid); }
    }

    // ========================================================================
    // 3. WA_Sys_User_Get
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_Get(MgRQ_Sys_User_W4? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.SysUserAccounts.AsNoTracking();
            var uCode = rq.Sys_User?.UserCode?.Trim() ?? rq.userCode?.Trim();
            if (!string.IsNullOrWhiteSpace(uCode))
                q = q.Where(x => x.UserCode == uCode);
            if (!string.IsNullOrWhiteSpace(rq.Sys_User?.FlagActive))
                q = q.Where(x => x.FlagActive == rq.Sys_User.FlagActive.Trim());
            if (!string.IsNullOrWhiteSpace(rq.customerCodeSys))
                q = q.Where(x => x.CustomerCodeSys == rq.customerCodeSys.Trim());
            if (!string.IsNullOrWhiteSpace(rq.keyword))
            {
                var kw = $"%{rq.keyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.UserCode, kw) || EF.Functions.Like(x.UserName, kw) || EF.Functions.Like(x.EMail, kw));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = (await q.OrderBy(x => x.UserCode).Skip(start).Take(count).ToListAsync()).Select(Redact).ToList();
            var codes = list.Select(x => x.UserCode).ToList();
            var groups = await Db.SysUserInGroups.AsNoTracking().Where(x => codes.Contains(x.UserCode)).ToListAsync();

            return ServiceSuccess(new MgRT_Sys_User
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                UrlBase = $"{Request?.Scheme}://{Request?.Host}",
                Lst_Sys_User = list,
                Lst_Sys_UserInGroup = groups
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_User(), CtrlName, nameof(WA_Sys_User_Get), tid); }
    }

    // ========================================================================
    // 4. WA_Sys_User_GetForCurrentUser
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_GetForCurrentUser(MgRQ_Sys_User_W4? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var uCode = rq.WAUserCode?.Trim() ?? rq.Sys_User?.UserCode?.Trim() ?? rq.userCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(uCode))
                throw new MgBizException(MgErr.Sys_User_GetForCurrentUser, "Thiếu WAUserCode.");

            var user = await Db.SysUserAccounts.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == uCode && x.FlagActive == "1")
                ?? throw new MgBizException(MgErr.Sys_User_UserCodeNotFound, $"Không tìm thấy tài khoản '{uCode}'.");

            return ServiceSuccess(await BuildUserResultAsync(user, tid));
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_User(), CtrlName, nameof(WA_Sys_User_GetForCurrentUser), tid); }
    }

    // ========================================================================
    // 5. WA_Sys_User_ChangePassword
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_ChangePassword(MgRQ_Sys_User_W4? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var inp = rq.Sys_User ?? throw new MgBizException(MgErr.Sys_User_ChangePassword, "Thiếu đối tượng Sys_User.");
            var uCode = inp.UserCode?.Trim() ?? rq.WAUserCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(uCode))
                throw new MgBizException(MgErr.Sys_User_ChangePassword, "Thiếu UserCode.");
            if (string.IsNullOrEmpty(inp.UserPasswordNew))
                throw new MgBizException(MgErr.Sys_User_ChangePassword, "Thiếu mật khẩu mới UserPasswordNew.");

            var user = await Db.SysUserAccounts.FirstOrDefaultAsync(x => x.UserCode == uCode)
                ?? throw new MgBizException(MgErr.Sys_User_UserCodeNotFound, $"Không tìm thấy tài khoản '{uCode}'.");

            var oldPwd = inp.UserPassword ?? rq.WAUserPassword ?? "";
            if (string.IsNullOrEmpty(oldPwd) || !string.Equals(user.UserPassword, oldPwd, StringComparison.Ordinal))
                throw new MgBizException(MgErr.Sys_User_ChangePassword_InvalidOld, "Mật khẩu cũ không đúng.");

            user.UserPassword = inp.UserPasswordNew;
            user.LogLUDTimeUTC = NowUtcStr();
            user.LogLUBy = rq.WAUserCode?.Trim() ?? uCode;
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Sys_User { c_K_DT_Sys = BuildSysInfo(tid), Lst_Sys_User = new List<SysUserAccount> { Redact(user) } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_User(), CtrlName, nameof(WA_Sys_User_ChangePassword), tid); }
    }

    // ========================================================================
    // 6. WA_Sys_User_Create
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_Create(MgRQ_Sys_User_W4? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        var (_, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var inp = rq.Sys_User ?? throw new MgBizException(MgErr.Sys_User_Create, "Thiếu đối tượng Sys_User.");
            var uCode = inp.UserCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(uCode))
                throw new MgBizException(MgErr.Sys_User_Create_InvalidUserCode, "Thiếu UserCode.");
            if (await Db.SysUserAccounts.AnyAsync(x => x.UserCode == uCode))
                throw new MgBizException(MgErr.Sys_User_UserCodeExist, $"Tài khoản '{uCode}' đã tồn tại.");

            var now = NowUtcStr();
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var entity = new SysUserAccount
            {
                UserCode = uCode,
                NetworkID = string.IsNullOrWhiteSpace(inp.NetworkID) ? (rq.NetworkID ?? netId) : inp.NetworkID.Trim(),
                OrgID = string.IsNullOrWhiteSpace(inp.OrgID) ? (rq.OrgID ?? orgId) : inp.OrgID.Trim(),
                UserName = inp.UserName ?? uCode,
                UserPassword = inp.UserPassword ?? "",
                PhoneNo = inp.PhoneNo ?? "",
                EMail = inp.EMail ?? "",
                MST = inp.MST ?? "",
                OrganCode = inp.OrganCode ?? "",
                DepartmentCode = inp.DepartmentCode ?? "",
                Position = inp.Position ?? "",
                VerificationCode = inp.VerificationCode ?? "",
                Avatar = inp.Avatar ?? "",
                UUID = inp.UUID ?? "",
                FlagDLAdmin = string.IsNullOrWhiteSpace(inp.FlagDLAdmin) ? "0" : inp.FlagDLAdmin,
                FlagSysAdmin = string.IsNullOrWhiteSpace(inp.FlagSysAdmin) ? "0" : inp.FlagSysAdmin,
                FlagNNTAdmin = string.IsNullOrWhiteSpace(inp.FlagNNTAdmin) ? "0" : inp.FlagNNTAdmin,
                FlagSaleAdmin = string.IsNullOrWhiteSpace(inp.FlagSaleAdmin) ? "0" : inp.FlagSaleAdmin,
                CustomerCodeSys = inp.CustomerCodeSys ?? "",
                CustomerCode = inp.CustomerCode ?? "",
                CustomerName = inp.CustomerName ?? "",
                FlagActive = string.IsNullOrWhiteSpace(inp.FlagActive) ? "1" : inp.FlagActive,
                ACId = inp.ACId ?? "",
                ACAvatar = inp.ACAvatar ?? "",
                ACEmail = inp.ACEmail ?? "",
                ACLanguage = string.IsNullOrWhiteSpace(inp.ACLanguage) ? "vi" : inp.ACLanguage,
                ACName = inp.ACName ?? "",
                ACPhone = inp.ACPhone ?? "",
                ACTimeZone = string.IsNullOrWhiteSpace(inp.ACTimeZone) ? "7" : inp.ACTimeZone,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            Db.SysUserAccounts.Add(entity);
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Sys_User { c_K_DT_Sys = BuildSysInfo(tid), Lst_Sys_User = new List<SysUserAccount> { Redact(entity) } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_User(), CtrlName, nameof(WA_Sys_User_Create), tid); }
    }

    // ========================================================================
    // 7. WA_Sys_User_Activate
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_Activate(MgRQ_Sys_User_W4? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var uCode = rq.Sys_User?.UserCode?.Trim() ?? rq.userCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(uCode))
                throw new MgBizException(MgErr.Sys_User_Activate, "Thiếu UserCode cần kích hoạt.");

            var user = await Db.SysUserAccounts.FirstOrDefaultAsync(x => x.UserCode == uCode)
                ?? throw new MgBizException(MgErr.Sys_User_UserCodeNotFound, $"Không tìm thấy tài khoản '{uCode}'.");

            user.FlagActive = "1";
            user.LogLUDTimeUTC = NowUtcStr();
            user.LogLUBy = string.IsNullOrWhiteSpace(rq.WAUserCode) ? uCode : rq.WAUserCode.Trim();
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Sys_User { c_K_DT_Sys = BuildSysInfo(tid), Lst_Sys_User = new List<SysUserAccount> { Redact(user) } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_User(), CtrlName, nameof(WA_Sys_User_Activate), tid); }
    }

    // ========================================================================
    // 8. WA_Sys_User_Update (Partial Update Anti-Wipe)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_Update(MgRQ_Sys_User_W4? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var inp = rq.Sys_User ?? throw new MgBizException(MgErr.Sys_User_Update, "Thiếu đối tượng Sys_User.");
            var uCode = inp.UserCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(uCode))
                throw new MgBizException(MgErr.Sys_User_Update, "Thiếu UserCode cần cập nhật.");

            var user = await Db.SysUserAccounts.FirstOrDefaultAsync(x => x.UserCode == uCode)
                ?? throw new MgBizException(MgErr.Sys_User_UserCodeNotFound, $"Không tìm thấy tài khoản '{uCode}'.");

            if (inp.UserName != null) user.UserName = inp.UserName;
            if (!string.IsNullOrEmpty(inp.UserPassword)) user.UserPassword = inp.UserPassword;
            if (inp.PhoneNo != null) user.PhoneNo = inp.PhoneNo;
            if (inp.EMail != null) user.EMail = inp.EMail;
            if (inp.MST != null) user.MST = inp.MST;
            if (inp.OrganCode != null) user.OrganCode = inp.OrganCode;
            if (inp.DepartmentCode != null) user.DepartmentCode = inp.DepartmentCode;
            if (inp.Position != null) user.Position = inp.Position;
            if (inp.Avatar != null) user.Avatar = inp.Avatar;
            if (inp.UUID != null) user.UUID = inp.UUID;
            if (inp.FlagDLAdmin != null) user.FlagDLAdmin = inp.FlagDLAdmin;
            if (inp.FlagSysAdmin != null) user.FlagSysAdmin = inp.FlagSysAdmin;
            if (inp.FlagNNTAdmin != null) user.FlagNNTAdmin = inp.FlagNNTAdmin;
            if (inp.FlagSaleAdmin != null) user.FlagSaleAdmin = inp.FlagSaleAdmin;
            if (inp.CustomerCodeSys != null) user.CustomerCodeSys = inp.CustomerCodeSys;
            if (inp.CustomerCode != null) user.CustomerCode = inp.CustomerCode;
            if (inp.CustomerName != null) user.CustomerName = inp.CustomerName;
            if (inp.FlagActive != null) user.FlagActive = inp.FlagActive;
            if (inp.ACLanguage != null) user.ACLanguage = inp.ACLanguage;
            if (inp.ACName != null) user.ACName = inp.ACName;
            if (inp.ACPhone != null) user.ACPhone = inp.ACPhone;
            if (inp.ACTimeZone != null) user.ACTimeZone = inp.ACTimeZone;

            user.LogLUDTimeUTC = NowUtcStr();
            user.LogLUBy = string.IsNullOrWhiteSpace(rq.WAUserCode) ? uCode : rq.WAUserCode.Trim();
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Sys_User { c_K_DT_Sys = BuildSysInfo(tid), Lst_Sys_User = new List<SysUserAccount> { Redact(user) } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_User(), CtrlName, nameof(WA_Sys_User_Update), tid); }
    }

    // ========================================================================
    // 9. WA_Sys_User_Delete
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_Delete(MgRQ_Sys_User_W4? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var uCode = rq.Sys_User?.UserCode?.Trim() ?? rq.userCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(uCode))
                throw new MgBizException(MgErr.Sys_User_Delete, "Thiếu UserCode cần xóa.");

            var user = await Db.SysUserAccounts.FirstOrDefaultAsync(x => x.UserCode == uCode)
                ?? throw new MgBizException(MgErr.Sys_User_UserCodeNotFound, $"Không tìm thấy tài khoản '{uCode}'.");

            user.FlagActive = "0";
            user.LogLUDTimeUTC = NowUtcStr();
            user.LogLUBy = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Sys_User { c_K_DT_Sys = BuildSysInfo(tid), Lst_Sys_User = new List<SysUserAccount> { Redact(user) } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_User(), CtrlName, nameof(WA_Sys_User_Delete), tid); }
    }

    // ========================================================================
    // 10. WA_Mix_Sys_User_Get
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Mix_Sys_User_Get(MgRQ_Sys_User_W4? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.SysUserAccounts.IgnoreQueryFilters().AsNoTracking();
            var uCode = rq.Sys_User?.UserCode?.Trim() ?? rq.userCode?.Trim();
            if (!string.IsNullOrWhiteSpace(uCode))
                q = q.Where(x => x.UserCode == uCode);
            if (!string.IsNullOrWhiteSpace(rq.orgIdSearch))
                q = q.Where(x => x.OrgID == rq.orgIdSearch.Trim());
            if (!string.IsNullOrWhiteSpace(rq.keyword))
            {
                var kw = $"%{rq.keyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.UserCode, kw) || EF.Functions.Like(x.UserName, kw));
            }
            var (start, count) = ParsePaging(rq);
            var list = (await q.OrderBy(x => x.UserCode).Skip(start).Take(count).ToListAsync()).Select(Redact).ToList();
            return ServiceSuccess(new MgRT_Sys_User { c_K_DT_Sys = BuildSysInfo(tid), Lst_Sys_User = list });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_User(), CtrlName, nameof(WA_Mix_Sys_User_Get), tid); }
    }
}
