using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% EcoreController.cs (20 POST actions) — Tài khoản Inos SSO, Token, Đăng ký/Kích hoạt Mobile, Hồ sơ, Firebase &amp; Blacklist.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/EcoreController.cs
/// </summary>
public class EcoreController : MgApiControllerBase
{
    private const string CtrlName = "Ecore";

    public EcoreController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    private static MgInosUserDto ToDto(InosUserProfile u) => new()
    {
        Id = u.InosUserId,
        Email = u.Email,
        Name = u.Name,
        Phone = u.Phone,
        Avatar = u.Avatar,
        Language = u.Language,
        TimeZone = u.TimeZone
    };

    private static MstUserBlackList RedactBlackList(MstUserBlackList b) => new()
    {
        Id = b.Id,
        UserCode = b.UserCode,
        NetworkID = b.NetworkID,
        ProviderCode = b.ProviderCode,
        UserName = b.UserName,
        UserPassword = "",
        PhoneNo = b.PhoneNo,
        EMail = b.EMail,
        UUID = b.UUID,
        FlagActive = b.FlagActive,
        LogLUDTimeUTC = b.LogLUDTimeUTC,
        LogLUBy = b.LogLUBy
    };

    // ========================================================================
    // Razor Admin UI (/Ecore)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index(string? q)
    {
        var qry = Db.InosUserProfiles.AsNoTracking().Where(x => x.FlagDeleted != "1");
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.UserCode, kw) || EF.Functions.Like(x.Email, kw) || EF.Functions.Like(x.Name, kw));
        }
        ViewBag.Q = q ?? "";
        ViewBag.Users = (await qry.OrderBy(x => x.UserCode).Take(100).ToListAsync()).Select(ToDto).ToList();
        ViewBag.BlackList = (await Db.MstUserBlackLists.AsNoTracking().OrderByDescending(x => x.Id).Take(50).ToListAsync()).Select(RedactBlackList).ToList();
        ViewBag.FirebaseCount = await Db.InosFirebaseAccounts.AsNoTracking().CountAsync(x => x.FlagActive == "1");
        return View();
    }

    // ========================================================================
    // 1. Inos_GetCurrentUser
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> Inos_GetCurrentUser(MgRQ_InosUser? objRQ_InosUser)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InosUser);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, authUser) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var explicitCode = !string.IsNullOrWhiteSpace(rq.WAUserCode) ? rq.WAUserCode.Trim()
                             : !string.IsNullOrWhiteSpace(rq.UserCode) ? rq.UserCode.Trim()
                             : null;
            var u = explicitCode != null
                ? await Db.InosUserProfiles.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.UserCode == explicitCode || x.Email == explicitCode))
                : await Db.InosUserProfiles.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.AccessToken == token || x.UserCode == authUser || x.Email == authUser));
            if (u == null)
                throw new MgBizException(MgErr.Ecore_Inos_GetCurrentUser, "Không tìm thấy người dùng hiện tại.");
            return PascalJson(BuildOkEntry(new { InosUser = ToDto(u) }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_GetCurrentUser), tid)); }
    }

    // ========================================================================
    // 2. Inos_RequestToken (Đăng nhập theo UserCode + Password)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> Inos_RequestToken(MgRQ_Inos_Sys_User? objRQ_Inos_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inos_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = rq.UserCode?.Trim() ?? "";
            var pwd = rq.Password ?? "";
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrEmpty(pwd))
                throw new MgBizException(MgErr.Ecore_Inos_RequestToken, "Thiếu UserCode hoặc Password.");

            var blocked = await Db.MstUserBlackLists.AsNoTracking().AnyAsync(x => x.UserCode == code && x.FlagActive == "1");
            if (blocked)
                throw new MgBizException(MgErr.Ecore_Inos_RequestToken, $"Tài khoản '{code}' nằm trong danh sách đen.");

            var u = await Db.InosUserProfiles.FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.UserCode == code || x.Email == code));
            if (u == null || string.IsNullOrEmpty(u.Password) || u.Password != pwd)
                throw new MgBizException(MgErr.Ecore_Inos_RequestToken, "Thông tin đăng nhập Inos không hợp lệ.");
            if (u.FlagActive != "1")
                throw new MgBizException(MgErr.Ecore_Inos_RequestToken, $"Tài khoản '{code}' chưa kích hoạt.");

            var access = $"inos_at_{Guid.NewGuid():N}";
            var refresh = $"inos_rt_{Guid.NewGuid():N}";
            u.AccessToken = access;
            u.RefreshToken = refresh;
            u.LogLUDTimeUTC = NowUtcStr();
            await Db.SaveChangesAsync();

            return PascalJson(BuildOkEntry(new
            {
                AccessToken = access,
                RefreshToken = refresh,
                token_type = "bearer",
                expires_in = 36000L
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_RequestToken), tid)); }
    }

    // ========================================================================
    // 3. Inos_InitToken (Làm mới token theo Refresh_token)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> Inos_InitToken(MgRQ_Inos_Sys_User? objRQ_Inos_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inos_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var rt = rq.Refresh_token?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(rt))
                throw new MgBizException(MgErr.Ecore_Inos_InitToken, "Thiếu Refresh_token.");

            var u = await Db.InosUserProfiles.FirstOrDefaultAsync(x => x.FlagDeleted != "1" && x.FlagActive == "1" && x.RefreshToken == rt)
                ?? throw new MgBizException(MgErr.Ecore_Inos_InitToken, "Refresh_token không hợp lệ hoặc đã hết hạn.");

            var access = $"inos_at_{Guid.NewGuid():N}";
            var refresh = $"inos_rt_{Guid.NewGuid():N}";
            u.AccessToken = access;
            u.RefreshToken = refresh;
            u.LogLUDTimeUTC = NowUtcStr();
            await Db.SaveChangesAsync();

            return PascalJson(BuildOkEntry(new
            {
                AccessToken = access,
                RefreshToken = refresh,
                token_type = "bearer",
                expires_in = 36000L
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_InitToken), tid)); }
    }

    // ========================================================================
    // 4-6. Inos_GetUser / Inos_CheckUserExist / Inos_GetUserInfor
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> Inos_GetUser(MgRQ_InosUser? objRQ_InosUser)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InosUser);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var key = rq.Email?.Trim() ?? rq.UserCode?.Trim() ?? rq.Id?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(key))
                throw new MgBizException(MgErr.Ecore_Inos_GetUser, "Thiếu Email/UserCode/Id.");
            var u = await Db.InosUserProfiles.AsNoTracking()
                .FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.Email == key || x.UserCode == key || x.InosUserId == key))
                ?? throw new MgBizException(MgErr.Ecore_Inos_GetUser, $"Không tìm thấy người dùng '{key}'.");
            return PascalJson(BuildOkEntry(new { InosUser = ToDto(u) }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_GetUser), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Inos_CheckUserExist(MgRQ_InosUser? objRQ_InosUser)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InosUser);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var key = rq.Email?.Trim() ?? rq.UserCode?.Trim() ?? rq.Id?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(key))
                throw new MgBizException(MgErr.Ecore_Inos_CheckUserExist_Invalid, "Mã người dùng không hợp lệ.");
            var u = await Db.InosUserProfiles.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Email == key || x.UserCode == key || x.InosUserId == key)
                ?? throw new MgBizException(MgErr.Ecore_Inos_CheckUserExist_Invalid, $"Không tồn tại tài khoản '{key}'.");
            if (u.FlagDeleted == "1")
                throw new MgBizException(MgErr.Ecore_Inos_CheckUserExist_Deleted, $"Tài khoản '{key}' đã bị xóa.");
            return PascalJson(BuildOkEntry(new { InosUser = ToDto(u) }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_CheckUserExist), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Inos_GetUserInfor(MgRQ_InosUser? objRQ_InosUser)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InosUser);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, authUser) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var key = rq.Email?.Trim() ?? rq.UserCode?.Trim() ?? rq.Id?.Trim() ?? authUser;
            var u = await Db.InosUserProfiles.AsNoTracking()
                .FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.Email == key || x.UserCode == key || x.InosUserId == key))
                ?? throw new MgBizException(MgErr.Ecore_Inos_GetUser, $"Không tìm thấy người dùng '{key}'.");
            return PascalJson(BuildOkEntry(new { InosUser = ToDto(u) }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_GetUserInfor), tid)); }
    }

    // ========================================================================
    // 7-11. RegisterMobile / ActivateMobile / SendForgotPassword* / ResetPassword
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> Inos_RegisterMobile(MgRQ_InosCreateUserModel? objRQ_InosCreateUserModel)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InosCreateUserModel);
        var (_, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = rq.UserCode?.Trim() ?? "";
            var pwd = rq.Password ?? "";
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrEmpty(pwd))
                throw new MgBizException(MgErr.Ecore_Inos_RegisterMobile, "Thiếu UserCode hoặc Password đăng ký.");

            var dup = await Db.InosUserProfiles.AnyAsync(x => x.UserCode == code && x.FlagDeleted != "1");
            if (dup)
                throw new MgBizException(MgErr.Ecore_Inos_RegisterMobile, $"Tài khoản '{code}' đã tồn tại.");

            var now = NowUtcStr();
            var verify = string.IsNullOrWhiteSpace(rq.VerificationCode) ? Random.Shared.Next(100000, 999999).ToString() : rq.VerificationCode.Trim();
            var prof = new InosUserProfile
            {
                InosUserId = $"INOS-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                UserCode = code,
                Email = code.Contains('@') ? code : $"{code}@inos.local",
                Name = string.IsNullOrWhiteSpace(rq.Name) ? code : rq.Name.Trim(),
                Password = pwd,
                Language = string.IsNullOrWhiteSpace(rq.Language) ? "vi" : rq.Language.Trim(),
                TimeZone = rq.TimeZone == 0 ? 7 : rq.TimeZone,
                VerificationCode = verify,
                OrgID = orgId,
                NetworkID = netId,
                FlagActive = "0",
                FlagDeleted = "0",
                CreateDTimeUTC = now,
                LogLUDTimeUTC = now
            };
            Db.InosUserProfiles.Add(prof);
            await Db.SaveChangesAsync();

            return PascalJson(BuildOkEntry(new
            {
                InosRemindViewModel = new MgInosRemindViewModel
                {
                    UserCode = prof.UserCode,
                    Name = prof.Name,
                    Message = "Đăng ký tài khoản thành công, vui lòng kiểm tra mã kích hoạt."
                }
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_RegisterMobile), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Inos_ActivateMobile(MgRQ_InosUser? objRQ_InosUser)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InosUser);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var key = rq.Email?.Trim() ?? rq.UserCode?.Trim() ?? "";
            var code = rq.Code?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(code))
                throw new MgBizException(MgErr.Ecore_Inos_ActivateMobile, "Thiếu Email/UserCode hoặc mã kích hoạt.");

            var u = await Db.InosUserProfiles.FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.Email == key || x.UserCode == key))
                ?? throw new MgBizException(MgErr.Ecore_Inos_ActivateMobile, $"Không tìm thấy tài khoản '{key}'.");
            if (u.FlagActive == "1")
                throw new MgBizException(MgErr.Ecore_Inos_ActivateMobile_EmailActivated, "Tài khoản đã được kích hoạt trước đó.");
            if (!string.Equals(u.VerificationCode, code, StringComparison.Ordinal))
                throw new MgBizException(MgErr.Ecore_Inos_ResetPassword_InvalidCode, "Mã kích hoạt không đúng.");

            u.FlagActive = "1";
            u.VerificationCode = "";
            u.LogLUDTimeUTC = NowUtcStr();
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { InosUser = ToDto(u) }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_ActivateMobile), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Inos_SendForgotPasswordEmail(MgRQ_InosUser? objRQ_InosUser)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InosUser);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var email = rq.Email?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(email))
                throw new MgBizException(MgErr.Ecore_Inos_SendForgotPasswordEmail_NotExist, "Thiếu Email.");
            var u = await Db.InosUserProfiles.FirstOrDefaultAsync(x => x.FlagDeleted != "1" && x.Email == email)
                ?? throw new MgBizException(MgErr.Ecore_Inos_SendForgotPasswordEmail_NotExist, $"Email '{email}' không tồn tại.");
            u.VerificationCode = Random.Shared.Next(100000, 999999).ToString();
            u.LogLUDTimeUTC = NowUtcStr();
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { InosUser = ToDto(u) }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_SendForgotPasswordEmail), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Inos_SendForgotPassword(MgRQ_InosUser? objRQ_InosUser)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InosUser);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var key = rq.UserCode?.Trim() ?? rq.Email?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(key))
                throw new MgBizException(MgErr.Ecore_Inos_SendForgotPassword_NotExist, "Thiếu UserCode.");
            var u = await Db.InosUserProfiles.FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.UserCode == key || x.Email == key))
                ?? throw new MgBizException(MgErr.Ecore_Inos_SendForgotPassword_NotExist, $"Tài khoản '{key}' không tồn tại.");
            u.VerificationCode = Random.Shared.Next(100000, 999999).ToString();
            u.LogLUDTimeUTC = NowUtcStr();
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { InosUser = ToDto(u) }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_SendForgotPassword), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Inos_ResetPassword(MgRQ_InosUser? objRQ_InosUser)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InosUser);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var key = rq.Email?.Trim() ?? rq.UserCode?.Trim() ?? "";
            var code = rq.Code?.Trim() ?? "";
            var newPwd = rq.Password ?? "";
            if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(code) || string.IsNullOrEmpty(newPwd))
                throw new MgBizException(MgErr.Ecore_Inos_ResetPassword_InvalidCode, "Thiếu thông tin đặt lại mật khẩu.");

            var u = await Db.InosUserProfiles.FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.Email == key || x.UserCode == key))
                ?? throw new MgBizException(MgErr.Ecore_Inos_ResetPassword_InvalidCode, $"Tài khoản '{key}' không tồn tại.");
            if (string.IsNullOrEmpty(u.VerificationCode) || !string.Equals(u.VerificationCode, code, StringComparison.Ordinal))
                throw new MgBizException(MgErr.Ecore_Inos_ResetPassword_InvalidCode, "Mã xác thực đặt lại mật khẩu không hợp lệ.");

            u.Password = newPwd;
            u.VerificationCode = "";
            u.LogLUDTimeUTC = NowUtcStr();
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { InosUser = ToDto(u) }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_ResetPassword), tid)); }
    }

    // ========================================================================
    // 12-15. GetUserOrg / SendUserVerification / EditProfile / EditProfileUserCode
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> Inos_GetUserOrg(MgRQ_InosUser? objRQ_InosUser)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InosUser);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var targetOrg = !string.IsNullOrWhiteSpace(rq.OrgID) ? rq.OrgID.Trim() : orgId;
            var list = await Db.InosUserProfiles.AsNoTracking()
                .Where(x => x.FlagDeleted != "1" && x.OrgID == targetOrg)
                .OrderBy(x => x.UserCode).Take(200).ToListAsync();
            var dtoList = list.Select(ToDto).ToList();
            return PascalJson(BuildOkEntry(new { InosUser = dtoList.FirstOrDefault(), Lst_InosUser = dtoList }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_GetUserOrg), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Inos_SendUserVerification(MgRQ_InosUser? objRQ_InosUser)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InosUser);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, authUser) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var key = rq.Email?.Trim() ?? rq.UserCode?.Trim() ?? authUser;
            var u = await Db.InosUserProfiles.FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.Email == key || x.UserCode == key))
                ?? throw new MgBizException(MgErr.Ecore_Inos_GetUser, $"Không tìm thấy tài khoản '{key}'.");
            u.VerificationCode = Random.Shared.Next(100000, 999999).ToString();
            u.LogLUDTimeUTC = NowUtcStr();
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { InosUser = ToDto(u) }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_SendUserVerification), tid)); }
    }

    [HttpPost]
    public Task<IActionResult> Inos_EditProfile(MgRQ_InosEditProfileModel? rq) => EditProfileAsync(rq, nameof(Inos_EditProfile));
    [HttpPost]
    public Task<IActionResult> Inos_EditProfileUserCode(MgRQ_InosEditProfileModel? rq) => EditProfileAsync(rq, nameof(Inos_EditProfileUserCode));

    private async Task<IActionResult> EditProfileAsync(MgRQ_InosEditProfileModel? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, authUser) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = !string.IsNullOrWhiteSpace(rq.UserCode) ? rq.UserCode.Trim()
                     : !string.IsNullOrWhiteSpace(rq.WAUserCode) ? rq.WAUserCode.Trim()
                     : authUser;
            var u = await Db.InosUserProfiles.FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.UserCode == code || x.Email == code))
                ?? throw new MgBizException(MgErr.Ecore_Inos_EditProfile, $"Không tìm thấy tài khoản '{code}'.");

            if (rq.ChangePassword)
            {
                if (string.IsNullOrEmpty(rq.OldPassword) || u.Password != rq.OldPassword || string.IsNullOrEmpty(rq.NewPassword))
                    throw new MgBizException(MgErr.Ecore_Inos_EditProfile, "Mật khẩu cũ hoặc mật khẩu mới không hợp lệ.");
                u.Password = rq.NewPassword;
            }
            if (rq.ChangeName && !string.IsNullOrWhiteSpace(rq.Name)) u.Name = rq.Name.Trim();
            if (rq.ChangePhone && !string.IsNullOrWhiteSpace(rq.Phone)) u.Phone = rq.Phone.Trim();
            if (rq.ChangeLanguage && !string.IsNullOrWhiteSpace(rq.Language)) u.Language = rq.Language.Trim();
            if (rq.ChangeTimeZone && rq.TimeZone != 0) u.TimeZone = rq.TimeZone;
            if (rq.ChangeAvatar && !string.IsNullOrWhiteSpace(rq.AvatarBase64)) u.Avatar = $"/avatars/{u.UserCode}.png";
            u.LogLUDTimeUTC = NowUtcStr();
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { InosUser = ToDto(u) }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ========================================================================
    // 16-17. External Token
    // ========================================================================
    [HttpPost] public Task<IActionResult> Inos_RequestTokenExternal(MgRQ_ExternalLoginResult? rq) => RequestExternalAsync(rq, nameof(Inos_RequestTokenExternal));
    [HttpPost] public Task<IActionResult> Inos_RequestTokenExternalByUserCode(MgRQ_ExternalLoginResult? rq) => RequestExternalAsync(rq, nameof(Inos_RequestTokenExternalByUserCode));

    private async Task<IActionResult> RequestExternalAsync(MgRQ_ExternalLoginResult? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (_, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var provider = rq.provider?.Trim() ?? "";
            var identity = rq.identity?.Trim() ?? "";
            var exPwd = rq.exPassword ?? "";
            if (string.IsNullOrWhiteSpace(provider) || (string.IsNullOrWhiteSpace(rq.authCode) && string.IsNullOrWhiteSpace(identity)))
                throw new MgBizException(MgErr.Ecore_Inos_RequestToken, "Thiếu thông tin xác thực ngoài (provider/authCode/identity).");

            var key = !string.IsNullOrWhiteSpace(identity) ? identity : $"{provider}_{rq.authCode!.Trim()}";
            var blocked = await Db.MstUserBlackLists.AsNoTracking().AnyAsync(x => x.UserCode == key && x.FlagActive == "1");
            if (blocked)
                throw new MgBizException(MgErr.Ecore_Inos_RequestToken, $"Tài khoản '{key}' nằm trong danh sách đen.");

            var u = await Db.InosUserProfiles.FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.UserCode == key || x.Email == key));
            if (u != null)
            {
                if (u.FlagActive != "1")
                    throw new MgBizException(MgErr.Ecore_Inos_RequestToken, $"Tài khoản '{key}' chưa kích hoạt.");
                if (string.IsNullOrEmpty(u.Password) || !string.Equals(u.Password, exPwd, StringComparison.Ordinal))
                    throw new MgBizException(MgErr.Ecore_Inos_RequestToken, "Xác thực ngoài không hợp lệ (sai hoặc thiếu exPassword).");
            }
            else
            {
                if (actionName == nameof(Inos_RequestTokenExternalByUserCode) || string.IsNullOrWhiteSpace(rq.authCode) || string.IsNullOrEmpty(exPwd))
                    throw new MgBizException(MgErr.Ecore_Inos_RequestToken, "Không tìm thấy tài khoản hoặc thiếu thông tin xác thực ngoài.");

                var now = NowUtcStr();
                u = new InosUserProfile
                {
                    InosUserId = $"INOS-EXT-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                    UserCode = key,
                    Email = key.Contains('@') ? key : $"{key}@external.local",
                    Name = key,
                    Password = exPwd,
                    Provider = provider,
                    OrgID = orgId,
                    NetworkID = netId,
                    FlagActive = "1",
                    FlagDeleted = "0",
                    CreateDTimeUTC = now,
                    LogLUDTimeUTC = now
                };
                Db.InosUserProfiles.Add(u);
            }
            u.AccessToken = $"inos_ext_at_{Guid.NewGuid():N}";
            u.RefreshToken = $"inos_ext_rt_{Guid.NewGuid():N}";
            u.LogLUDTimeUTC = NowUtcStr();
            await Db.SaveChangesAsync();

            return PascalJson(BuildOkEntry(new
            {
                ExternalLoginResult = new MgExternalLoginResult
                {
                    Provider = provider,
                    AccessToken = u.AccessToken,
                    RefreshToken = u.RefreshToken,
                    User = ToDto(u)
                }
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ========================================================================
    // 18-19. Firebase Register / Remove
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> Inos_RegisterFirebaseAccount(MgRQ_Inos_Notification? objRQ_Inos_Notification)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inos_Notification);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var sol = rq.SolutionCode?.Trim() ?? "INBRAND";
            var fbKey = rq.FbKey?.Trim() ?? "";
            var userCode = rq.WAUserCode?.Trim() ?? "kien";
            if (string.IsNullOrWhiteSpace(fbKey))
                throw new MgBizException(MgErr.Ecore_Inos_RegisterFirebaseAccount, "Thiếu FbKey.");

            var existing = await Db.InosFirebaseAccounts.FirstOrDefaultAsync(x => x.SolutionCode == sol && x.FbKey == fbKey);
            if (existing == null)
            {
                Db.InosFirebaseAccounts.Add(new InosFirebaseAccount
                {
                    UserCode = userCode, SolutionCode = sol, FbKey = fbKey,
                    FlagActive = "1", OrgID = orgId, NetworkID = netId, LogLUDTimeUTC = NowUtcStr()
                });
            }
            else
            {
                existing.UserCode = userCode;
                existing.FlagActive = "1";
                existing.LogLUDTimeUTC = NowUtcStr();
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { Inos_Return = 1 }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_RegisterFirebaseAccount), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Inos_RemoveFirebaseAccount(MgRQ_Inos_Notification? objRQ_Inos_Notification)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inos_Notification);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var sol = rq.SolutionCode?.Trim() ?? "INBRAND";
            var fbKey = rq.FbKey?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(fbKey))
                throw new MgBizException(MgErr.Ecore_Inos_RemoveFirebaseAccount, "Thiếu FbKey cần gỡ.");

            var existing = await Db.InosFirebaseAccounts.FirstOrDefaultAsync(x => x.SolutionCode == sol && x.FbKey == fbKey);
            if (existing != null)
            {
                existing.FlagActive = "0";
                existing.LogLUDTimeUTC = NowUtcStr();
                await Db.SaveChangesAsync();
            }
            return PascalJson(BuildOkEntry(new { Inos_Return = 1 }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_RemoveFirebaseAccount), tid)); }
    }

    // ========================================================================
    // 20. WA_Mst_UserBlackList_Save
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Mst_UserBlackList_Save(MgRQ_Mst_UserBlackList? objRQ_Mst_UserBlackList, string? strRQ_Mst_UserBlackList)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_UserBlackList);
        if (!string.IsNullOrWhiteSpace(strRQ_Mst_UserBlackList))
            rq = DeserializePreservingOuter(strRQ_Mst_UserBlackList, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var item = rq.Mst_UserBlackList
                ?? throw new MgBizException(MgErr.Ecore_Mst_UserBlackList_Save, "Thiếu Mst_UserBlackList.");
            var code = item.UserCode?.Trim();
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(MgErr.Ecore_Mst_UserBlackList_Save, "Thiếu UserCode.");

            var now = NowUtcStr();
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var existing = await Db.MstUserBlackLists.FirstOrDefaultAsync(x => x.UserCode == code);
            if (rq.FlagIsDelete == "1")
            {
                if (existing != null)
                {
                    Db.MstUserBlackLists.Remove(existing);
                    await Db.SaveChangesAsync();
                }
                return PascalJson(BuildOkEntry(new { Lst_Mst_UserBlackList = Array.Empty<MstUserBlackList>() }));
            }

            if (existing == null)
            {
                item.Id = 0;
                item.UserCode = code;
                if (string.IsNullOrWhiteSpace(item.NetworkID)) item.NetworkID = netId;
                if (string.IsNullOrWhiteSpace(item.FlagActive)) item.FlagActive = "1";
                item.LogLUDTimeUTC = now; item.LogLUBy = actor;
                Db.MstUserBlackLists.Add(item);
                existing = item;
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(item.ProviderCode)) existing.ProviderCode = item.ProviderCode;
                if (!string.IsNullOrWhiteSpace(item.UserName)) existing.UserName = item.UserName;
                if (!string.IsNullOrWhiteSpace(item.PhoneNo)) existing.PhoneNo = item.PhoneNo;
                if (!string.IsNullOrWhiteSpace(item.EMail)) existing.EMail = item.EMail;
                if (!string.IsNullOrWhiteSpace(item.UUID)) existing.UUID = item.UUID;
                if (!string.IsNullOrWhiteSpace(item.FlagActive)) existing.FlagActive = item.FlagActive;
                existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { Lst_Mst_UserBlackList = new[] { RedactBlackList(existing) } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_UserBlackList_Save), tid)); }
    }
}
