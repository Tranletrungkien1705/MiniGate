using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 OS_MstSvTVAN_MstSv_Sys_UserController.cs (1 POST action) — Đăng nhập MasterServer OutSide TVAN.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/OS_MstSvTVAN_MstSv_Sys_UserController.cs &amp; OS_MstServerTVAN20.cs
/// </summary>
public class OS_MstSvTVAN_MstSv_Sys_UserController : MgApiControllerBase
{
    private const string CtrlName = "OS_MstSvTVAN_MstSv_Sys_User";

    public OS_MstSvTVAN_MstSv_Sys_UserController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.MstSvSysUsers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = Wave12Helper.EscapeLikePattern(q);
            qry = qry.Where(x => EF.Functions.Like(x.UserCode, pat, "\\")
                              || EF.Functions.Like(x.UserName, pat, "\\")
                              || EF.Functions.Like(x.UserEmail, pat, "\\"));
        }

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Items = (await qry.OrderBy(x => x.UserCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync())
            .Select(Redact).ToList();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_OS_MstSvTVAN_MstSv_Sys_User_Login(MgRQ_OS_MstSvTVAN_MstSv_Sys_User? objRQ_OS_MstSvTVAN_MstSv_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_OS_MstSvTVAN_MstSv_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var uCode = rq.OS_MstSvTVAN_MstSv_Sys_User?.UserCode?.Trim() ?? rq.WAUserCode?.Trim() ?? "";
            var uPass = rq.OS_MstSvTVAN_MstSv_Sys_User?.UserPassword ?? rq.WAUserPassword ?? "";
            if (string.IsNullOrWhiteSpace(uCode))
                throw new MgBizException(MgErrW12.WAS_OS_MstSvTVAN_MstSv_Sys_User_Login, "Thiếu UserCode.");
            if (string.IsNullOrEmpty(uPass))
                throw new MgBizException(MgErr.MstSv_Sys_User_Login_InvalidPassword, "Thiếu mật khẩu.");

            var user = await Db.MstSvSysUsers.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == uCode)
                ?? throw new MgBizException(MgErr.MstSv_Sys_User_NotFound, $"Không tìm thấy tài khoản '{uCode}'.");
            if (user.FlagActive != "1")
                throw new MgBizException(MgErrW12.WAS_OS_MstSvTVAN_MstSv_Sys_User_Login, $"Tài khoản '{uCode}' đã bị khóa.");
            if (!string.Equals(user.UserPassword, uPass, StringComparison.Ordinal))
                throw new MgBizException(MgErr.MstSv_Sys_User_Login_InvalidPassword, "Sai mật khẩu MasterServer.");

            var sessionToken = $"ostvan_{Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16))}";
            return ServiceSuccess(new MgRT_OS_MstSvTVAN_MstSv_Sys_User
            {
                c_K_DT_Sys = BuildSysInfo(tid, sessionToken),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_MstSv_Sys_User = new List<MstSvSysUser> { Redact(user) }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS_MstSvTVAN_MstSv_Sys_User(), CtrlName, nameof(WA_OS_MstSvTVAN_MstSv_Sys_User_Login), tid); }
    }

    private static MstSvSysUser Redact(MstSvSysUser u) => new()
    {
        Id = u.Id,
        UserCode = u.UserCode,
        UserName = u.UserName,
        UserPassword = "",
        UserEmail = u.UserEmail,
        CreateDTimeUTC = u.CreateDTimeUTC,
        EffDTimeUTC = u.EffDTimeUTC,
        FlagActive = u.FlagActive,
        LogLUDTimeUTC = u.LogLUDTimeUTC,
        LogLUBy = u.LogLUBy
    };
}
