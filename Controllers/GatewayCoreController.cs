using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;
using MiniGate.Services;

namespace MiniGate.Controllers;

/// <summary>
/// API Core Cổng xác thực &amp; Danh sách đen (20 POST actions) — Tài khoản Inos SSO, Token, Đăng ký/Kích hoạt Mobile, Hồ sơ, Firebase &amp; Blacklist.
/// Route chuẩn: <c>/api/v1/gateway/core/{Action}</c>.
/// </summary>
[Authorize(Policy = "ApiMutation")]
[Route("api/v1/gateway/core/[action]")]
public class GatewayCoreController : MgApiControllerBase
{
    private const string CtrlName = "GatewayCore";

    public GatewayCoreController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    // API mở khi chưa đăng nhập và mã chỉ có 6 số: sai 5 lần thì hủy mã để không dò được.
    // shortcut: đếm trong bộ nhớ từng máy chủ, chạy nhiều máy chủ thì chuyển sang cột trong bảng.
    private static readonly ConcurrentDictionary<string, int> CodeFails = new();

    private async Task CheckCodeAsync(InosUserProfile u, string code, string message)
    {
        var key = $"{u.OrgId}:{u.UserCode}";
        if (!string.IsNullOrEmpty(u.VerificationCode) && !TenantContext.IsBlockedSampleKey(code) && string.Equals(u.VerificationCode, code, StringComparison.Ordinal))
        {
            CodeFails.TryRemove(key, out _);
            return;
        }
        if (CodeFails.AddOrUpdate(key, 1, (_, n) => n + 1) >= 5)
        {
            CodeFails.TryRemove(key, out _);
            u.VerificationCode = "";
            await Db.SaveChangesAsync();
        }
        throw new MgBizException(MgErr.GatewayCore_Inos_ResetPassword_InvalidCode, message);
    }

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
                    .FirstOrDefaultAsync(x => x.FlagDeleted != "1" && ((token != null && x.AccessToken == token) || x.UserCode == authUser || x.Email == authUser));
            if (u == null)
                throw new MgBizException(MgErr.GatewayCore_Inos_GetCurrentUser, "Không tìm thấy người dùng hiện tại.");
            return PascalJson(BuildOkEntry(new { InosUser = ToDto(u) }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_GetCurrentUser), tid)); }
    }

    [HttpPost]
    [AllowAnonymous]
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
                throw new MgBizException(MgErr.GatewayCore_Inos_RequestToken, "Thiếu UserCode hoặc Password.");

            var blocked = await Db.MstUserBlackLists.AsNoTracking().AnyAsync(x => x.UserCode == code && x.FlagActive == "1");
            if (blocked)
                throw new MgBizException(MgErr.GatewayCore_Inos_RequestToken, $"Tài khoản '{code}' nằm trong danh sách đen.");

            var cLower = code.ToLowerInvariant();
            var u = await Db.InosUserProfiles.FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.UserCode.ToLower() == cLower || (x.Email != "" && x.Email.ToLower() == cLower)));
            if (u == null || !VerifyLogin(u.Password, pwd, code))
                throw new MgBizException(MgErr.GatewayCore_Inos_RequestToken, "Thông tin đăng nhập Inos không hợp lệ.");
            if (u.FlagActive != "1")
                throw new MgBizException(MgErr.GatewayCore_Inos_RequestToken, $"Tài khoản '{code}' chưa kích hoạt.");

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

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Inos_InitToken(MgRQ_Inos_Sys_User? objRQ_Inos_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inos_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var rt = rq.Refresh_token?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(rt) || TenantContext.IsBlockedSampleKey(rt))
                throw new MgBizException(MgErr.GatewayCore_Inos_InitToken, "Thiếu Refresh_token.");

            var u = await Db.InosUserProfiles.FirstOrDefaultAsync(x => x.FlagDeleted != "1" && x.FlagActive == "1" && x.RefreshToken == rt)
                ?? throw new MgBizException(MgErr.GatewayCore_Inos_InitToken, "Refresh_token không hợp lệ hoặc đã hết hạn.");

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
                throw new MgBizException(MgErr.GatewayCore_Inos_GetUser, "Thiếu Email/UserCode/Id.");
            var u = await Db.InosUserProfiles.AsNoTracking()
                .FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.Email == key || x.UserCode == key || x.InosUserId == key))
                ?? throw new MgBizException(MgErr.GatewayCore_Inos_GetUser, $"Không tìm thấy người dùng '{key}'.");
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
                throw new MgBizException(MgErr.GatewayCore_Inos_CheckUserExist_Invalid, "Mã người dùng không hợp lệ.");
            var u = await Db.InosUserProfiles.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Email == key || x.UserCode == key || x.InosUserId == key)
                ?? throw new MgBizException(MgErr.GatewayCore_Inos_CheckUserExist_Invalid, $"Không tồn tại tài khoản '{key}'.");
            if (u.FlagDeleted == "1")
                throw new MgBizException(MgErr.GatewayCore_Inos_CheckUserExist_Deleted, $"Tài khoản '{key}' đã bị xóa.");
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
                ?? throw new MgBizException(MgErr.GatewayCore_Inos_GetUser, $"Không tìm thấy người dùng '{key}'.");
            return PascalJson(BuildOkEntry(new { InosUser = ToDto(u) }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_GetUserInfor), tid)); }
    }

    [HttpPost]
    [AllowAnonymous]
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
                throw new MgBizException(MgErr.GatewayCore_Inos_RegisterMobile, "Thiếu UserCode hoặc Password đăng ký.");

            var lower = code.ToLowerInvariant();
            var dup = await Db.InosUserProfiles.AnyAsync(x => (x.UserCode.ToLower() == lower || x.Email.ToLower() == lower) && x.FlagDeleted != "1");
            if (dup)
                throw new MgBizException(MgErr.GatewayCore_Inos_RegisterMobile, $"Tài khoản '{code}' đã tồn tại.");

            var now = NowUtcStr();
            var prof = new InosUserProfile
            {
                InosUserId = $"INOS-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                UserCode = code,
                Email = code.Contains('@') ? code : $"{code}@inos.local",
                Name = string.IsNullOrWhiteSpace(rq.Name) ? code : rq.Name.Trim(),
                Password = MgPasswordHelper.Hash(pwd),
                Language = string.IsNullOrWhiteSpace(rq.Language) ? "vi" : rq.Language.Trim(),
                TimeZone = rq.TimeZone == 0 ? 7 : rq.TimeZone,
                VerificationCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString(), // không nhận mã do người đăng ký tự đặt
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
                    Message = "Đã ghi nhận đăng ký. Tài khoản dùng được sau khi quản trị viên duyệt."
                }
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_RegisterMobile), tid)); }
    }

    [HttpPost]
    [AllowAnonymous]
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
                throw new MgBizException(MgErr.GatewayCore_Inos_ActivateMobile, "Thiếu Email/UserCode hoặc mã kích hoạt.");

            var u = await Db.InosUserProfiles.FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.Email == key || x.UserCode == key))
                ?? throw new MgBizException(MgErr.GatewayCore_Inos_ActivateMobile, $"Không tìm thấy tài khoản '{key}'.");
            if (u.FlagActive == "1")
                throw new MgBizException(MgErr.GatewayCore_Inos_ActivateMobile_EmailActivated, "Tài khoản đã được kích hoạt trước đó.");
            await CheckCodeAsync(u, code, "Mã kích hoạt không đúng.");

            u.FlagActive = "1";
            u.VerificationCode = "";
            u.LogLUDTimeUTC = NowUtcStr();
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { InosUser = ToDto(u) }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_ActivateMobile), tid)); }
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Inos_SendForgotPasswordEmail(MgRQ_InosUser? objRQ_InosUser)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InosUser);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var email = rq.Email?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(email))
                throw new MgBizException(MgErr.GatewayCore_Inos_SendForgotPasswordEmail_NotExist, "Thiếu Email.");
            return await IssueCodeAsync(await Db.InosUserProfiles.FirstOrDefaultAsync(x => x.FlagDeleted != "1" && x.Email == email));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_SendForgotPasswordEmail), tid)); }
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Inos_SendForgotPassword(MgRQ_InosUser? objRQ_InosUser)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InosUser);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var key = rq.UserCode?.Trim() ?? rq.Email?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(key))
                throw new MgBizException(MgErr.GatewayCore_Inos_SendForgotPassword_NotExist, "Thiếu UserCode.");
            return await IssueCodeAsync(await Db.InosUserProfiles.FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.UserCode == key || x.Email == key)));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_SendForgotPassword), tid)); }
    }

    // Khách gọi được: trả cùng một câu dù tài khoản có hay không, không trả hồ sơ. App chưa gửi được email nên mã chỉ nằm ở máy chủ.
    private async Task<IActionResult> IssueCodeAsync(InosUserProfile? u)
    {
        if (u != null)
        {
            u.VerificationCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            u.LogLUDTimeUTC = NowUtcStr();
            await Db.SaveChangesAsync();
        }
        return PascalJson(BuildOkEntry(new { Message = "Hãy nhờ quản trị viên đặt lại mật khẩu, hoặc đăng nhập bằng MiniSSO." }));
    }

    [HttpPost]
    [AllowAnonymous]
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
                throw new MgBizException(MgErr.GatewayCore_Inos_ResetPassword_InvalidCode, "Thiếu thông tin đặt lại mật khẩu.");

            var u = await Db.InosUserProfiles.FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.Email == key || x.UserCode == key))
                ?? throw new MgBizException(MgErr.GatewayCore_Inos_ResetPassword_InvalidCode, "Mã xác thực đặt lại mật khẩu không hợp lệ.");
            if (!DateTime.TryParse(u.LogLUDTimeUTC, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var sentAt) || sentAt < DateTime.UtcNow.AddMinutes(-15))
                throw new MgBizException(MgErr.GatewayCore_Inos_ResetPassword_InvalidCode, "Mã xác thực đã hết hạn. Hãy yêu cầu mã mới.");
            await CheckCodeAsync(u, code, "Mã xác thực đặt lại mật khẩu không hợp lệ.");

            u.Password = MgPasswordHelper.Hash(newPwd);
            u.VerificationCode = "";
            u.LogLUDTimeUTC = NowUtcStr();
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { InosUser = ToDto(u) }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Inos_ResetPassword), tid)); }
    }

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
                ?? throw new MgBizException(MgErr.GatewayCore_Inos_GetUser, $"Không tìm thấy tài khoản '{key}'.");
            u.VerificationCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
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

    // Khóa kết nối của hệ thống khác vẫn sửa được như cũ; phiên MiniSSO thì phải là chính chủ hoặc quản trị viên.
    private async Task<bool> MayEditAsync(InosUserProfile u, string? token, string authUser)
    {
        var session = User.Identities.FirstOrDefault(i => i.IsAuthenticated && i.AuthenticationType != "ApiKey");
        if (session == null && token?.Split('.').Length != 3) return true;
        var mine = new[] { authUser, session?.FindFirst("email")?.Value, session?.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value };
        if (mine.Any(m => !string.IsNullOrWhiteSpace(m) && (m.Equals(u.UserCode, StringComparison.OrdinalIgnoreCase) || m.Equals(u.Email, StringComparison.OrdinalIgnoreCase)))) return true;
        var auth = HttpContext.RequestServices?.GetService(typeof(IAuthorizationService)) as IAuthorizationService;
        return auth != null && (await auth.AuthorizeAsync(User, "GateAdmin")).Succeeded;
    }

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
                ?? throw new MgBizException(MgErr.GatewayCore_Inos_EditProfile, $"Không tìm thấy tài khoản '{code}'.");
            if (!await MayEditAsync(u, token, authUser))
                throw new MgBizException(MgErr.GatewayCore_Inos_EditProfile, "Bạn chỉ sửa được hồ sơ của mình.");

            if (rq.ChangePassword)
            {
                if (string.IsNullOrEmpty(rq.OldPassword) || !MgPasswordHelper.Verify(u.Password, rq.OldPassword) || string.IsNullOrEmpty(rq.NewPassword))
                    throw new MgBizException(MgErr.GatewayCore_Inos_EditProfile, "Mật khẩu cũ hoặc mật khẩu mới không hợp lệ.");
                u.Password = MgPasswordHelper.Hash(rq.NewPassword);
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

    [HttpPost, AllowAnonymous] public Task<IActionResult> Inos_RequestTokenExternal(MgRQ_ExternalLoginResult? rq) => RequestExternalAsync(rq, nameof(Inos_RequestTokenExternal));
    [HttpPost, AllowAnonymous] public Task<IActionResult> Inos_RequestTokenExternalByUserCode(MgRQ_ExternalLoginResult? rq) => RequestExternalAsync(rq, nameof(Inos_RequestTokenExternalByUserCode));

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
                throw new MgBizException(MgErr.GatewayCore_Inos_RequestToken, "Thiếu thông tin xác thực ngoài (provider/authCode/identity).");

            var key = !string.IsNullOrWhiteSpace(identity) ? identity : $"{provider}_{rq.authCode!.Trim()}";
            var blocked = await Db.MstUserBlackLists.AsNoTracking().AnyAsync(x => x.UserCode == key && x.FlagActive == "1");
            if (blocked)
                throw new MgBizException(MgErr.GatewayCore_Inos_RequestToken, $"Tài khoản '{key}' nằm trong danh sách đen.");

            var u = await Db.InosUserProfiles.FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.UserCode == key || x.Email == key));
            if (u != null)
            {
                if (u.FlagActive != "1")
                    throw new MgBizException(MgErr.GatewayCore_Inos_RequestToken, $"Tài khoản '{key}' chưa kích hoạt.");
                if (!VerifyLogin(u.Password, exPwd, key))
                    throw new MgBizException(MgErr.GatewayCore_Inos_RequestToken, "Xác thực ngoài không hợp lệ (sai hoặc thiếu exPassword).");
            }
            else
            {
                if (actionName == nameof(Inos_RequestTokenExternalByUserCode) || string.IsNullOrWhiteSpace(rq.authCode) || string.IsNullOrEmpty(exPwd))
                    throw new MgBizException(MgErr.GatewayCore_Inos_RequestToken, "Không tìm thấy tài khoản hoặc thiếu thông tin xác thực ngoài.");

                var now = NowUtcStr();
                u = new InosUserProfile
                {
                    InosUserId = $"INOS-EXT-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                    UserCode = key,
                    Email = key.Contains('@') ? key : $"{key}@external.local",
                    Name = key,
                    Password = MgPasswordHelper.Hash(exPwd),
                    Provider = provider,
                    OrgID = orgId,
                    NetworkID = netId,
                    FlagActive = "0", // không kiểm được authCode với nhà cung cấp nên phải chờ quản trị viên duyệt
                    FlagDeleted = "0",
                    CreateDTimeUTC = now,
                    LogLUDTimeUTC = now
                };
                Db.InosUserProfiles.Add(u);
                await Db.SaveChangesAsync();
                throw new MgBizException(MgErr.GatewayCore_Inos_RequestToken, "Đã ghi nhận đăng ký. Tài khoản dùng được sau khi quản trị viên duyệt.");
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
                throw new MgBizException(MgErr.GatewayCore_Inos_RegisterFirebaseAccount, "Thiếu FbKey.");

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
                throw new MgBizException(MgErr.GatewayCore_Inos_RemoveFirebaseAccount, "Thiếu FbKey cần gỡ.");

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
                ?? throw new MgBizException(MgErr.GatewayCore_Mst_UserBlackList_Save, "Thiếu Mst_UserBlackList.");
            var code = item.UserCode?.Trim();
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(MgErr.GatewayCore_Mst_UserBlackList_Save, "Thiếu UserCode.");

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
