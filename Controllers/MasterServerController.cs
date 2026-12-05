using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MasterServerController.cs (8 POST actions) — Xác thực MasterServer, Inos User/Org, OrgInNetwork, Sequence &amp; Hệ thống ngoài.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MasterServerController.cs
/// </summary>
public class MasterServerController : MgApiControllerBase
{
    private const string CtrlName = "MasterServer";

    public MasterServerController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    private static MstSvSysUser RedactSysUser(MstSvSysUser u) => new()
    {
        Id = u.Id,
        OrgId = u.OrgId,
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

    private static MstSvInosUser RedactInosUser(MstSvInosUser u) => new()
    {
        Id = u.Id,
        OrgId = u.OrgId,
        MST = u.MST,
        Email = u.Email,
        Name = u.Name,
        Password = "",
        Language = u.Language,
        TimeZone = u.TimeZone,
        UUID = u.UUID,
        InosUserId = u.InosUserId,
        FlagEmailActivate = u.FlagEmailActivate,
        FlagAdmin = u.FlagAdmin,
        FlagEmailSend = u.FlagEmailSend,
        FlagActive = u.FlagActive,
        LogLUDTimeUTC = u.LogLUDTimeUTC,
        LogLUBy = u.LogLUBy
    };

    [HttpGet]
    public async Task<IActionResult> Index(string? q)
    {
        var qUsers = Db.MstSvSysUsers.AsNoTracking().AsQueryable();
        var qInosUsers = Db.MstSvInosUsers.AsNoTracking().AsQueryable();
        var qOrgs = Db.MstSvInosOrgs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qUsers = qUsers.Where(x => EF.Functions.Like(x.UserCode, kw) || EF.Functions.Like(x.UserName, kw));
            qInosUsers = qInosUsers.Where(x => EF.Functions.Like(x.Email, kw) || EF.Functions.Like(x.MST, kw));
            qOrgs = qOrgs.Where(x => EF.Functions.Like(x.MST, kw) || EF.Functions.Like(x.Name, kw));
        }

        ViewBag.Q = q ?? "";
        ViewBag.SysUsers = (await qUsers.OrderBy(x => x.UserCode).Take(50).ToListAsync()).Select(RedactSysUser).ToList();
        ViewBag.InosUsers = (await qInosUsers.OrderBy(x => x.Email).Take(50).ToListAsync()).Select(RedactInosUser).ToList();
        ViewBag.InosOrgs = await qOrgs.OrderBy(x => x.InosOrgId).Take(50).ToListAsync();
        ViewBag.OrgInNetworks = await Db.MstSvOrgInNetworks.AsNoTracking().OrderBy(x => x.OrgID).Take(50).ToListAsync();
        ViewBag.SysOutSides = await Db.MapNetworkSysOutSides.AsNoTracking().OrderBy(x => x.NetworkID).Take(50).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_MstSv_Sys_User_Login(MgRQ_MstSv_Sys_User_W6? objRQ_MstSv_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var uCode = rq.MstSv_Sys_User?.UserCode?.Trim() ?? rq.UserCode?.Trim() ?? rq.WAUserCode?.Trim() ?? "";
            var uPass = rq.MstSv_Sys_User?.UserPassword ?? rq.UserPassword ?? rq.WAUserPassword ?? "";
            if (string.IsNullOrWhiteSpace(uCode))
                throw new MgBizException(MgErr.MstSv_Sys_User_Login, "Thiếu UserCode.");
            if (string.IsNullOrEmpty(uPass))
                throw new MgBizException(MgErr.MstSv_Sys_User_Login_InvalidPassword, "Mật khẩu không được để trống.");

            var user = await Db.MstSvSysUsers.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == uCode)
                ?? throw new MgBizException(MgErr.MstSv_Sys_User_NotFound, $"Không tìm thấy tài khoản MasterServer '{uCode}'.");
            if (user.FlagActive != "1")
                throw new MgBizException(MgErr.MstSv_Sys_User_Login, $"Tài khoản '{uCode}' đang bị khóa.");
            if (!string.Equals(user.UserPassword, uPass, StringComparison.Ordinal))
                throw new MgBizException(MgErr.MstSv_Sys_User_Login_InvalidPassword, "Sai mật khẩu MasterServer.");

            return ServiceSuccess(new MgRT_MstSv_Sys_User
            {
                c_K_DT_Sys = BuildSysInfo(tid, uCode),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_MstSv_Sys_User = new List<MstSvSysUser> { RedactSysUser(user) }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_MstSv_Sys_User(), CtrlName, nameof(WA_MstSv_Sys_User_Login), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_MstSv_Sys_User_GetAccessToken(MgRQ_MstSv_Sys_User_W6? objRQ_MstSv_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var uCode = rq.MstSv_Sys_User?.UserCode?.Trim() ?? rq.UserCode?.Trim() ?? rq.WAUserCode?.Trim() ?? "";
            var uPass = rq.MstSv_Sys_User?.UserPassword ?? rq.UserPassword ?? rq.WAUserPassword ?? "";
            if (string.IsNullOrWhiteSpace(uCode) || string.IsNullOrEmpty(uPass))
                throw new MgBizException(MgErr.MstSv_Sys_User_GetAccessToken, "Thiếu thông tin xác thực cấp token.");

            var user = await Db.MstSvSysUsers.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == uCode && x.FlagActive == "1")
                ?? throw new MgBizException(MgErr.MstSv_Sys_User_NotFound, $"Không tìm thấy tài khoản '{uCode}'.");
            if (!string.Equals(user.UserPassword, uPass, StringComparison.Ordinal))
                throw new MgBizException(MgErr.MstSv_Sys_User_Login_InvalidPassword, "Sai mật khẩu.");

            var tokenHint = $"mstsv_tok_{Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16))}";
            return ServiceSuccess(new MgRT_MstSv_Sys_User
            {
                c_K_DT_Sys = BuildSysInfo(tid, tokenHint),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_MstSv_Sys_User = new List<MstSvSysUser> { RedactSysUser(user) }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_MstSv_Sys_User(), CtrlName, nameof(WA_MstSv_Sys_User_GetAccessToken), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_MstSv_Seq_Common_Get(MgRQ_Seq_Common? objRQ_Seq_Common)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_Common);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var seqType = rq.SequenceType?.Trim();
            if (string.IsNullOrWhiteSpace(seqType))
                throw new MgBizException(MgErr.MstSv_Seq_Common_Get, "Thiếu SequenceType.");

            var code = await NextSeqAsync(seqType, seqType.ToUpperInvariant(), rq.Param_Prefix, rq.Param_Postfix);
            return ServiceSuccess(new MgRT_Seq_Common
            {
                c_K_DT_Sys = BuildSysInfo(tid, code)
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Seq_Common(), CtrlName, nameof(WA_MstSv_Seq_Common_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_MstSv_Inos_User_Activate(MgRQ_MstSv_Inos_User? objRQ_MstSv_Inos_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_Inos_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var email = rq.MstSv_Inos_User?.Email?.Trim() ?? rq.Email?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(email))
                throw new MgBizException(MgErr.MstSv_Inos_User_Activate, "Thiếu Email người dùng Inos.");

            var user = await Db.MstSvInosUsers.FirstOrDefaultAsync(x => x.Email == email)
                ?? throw new MgBizException(MgErr.MstSv_Inos_User_NotFound, $"Không tìm thấy tài khoản Inos '{email}'.");

            user.FlagEmailActivate = "1";
            user.FlagActive = "1";
            user.LogLUDTimeUTC = NowUtcStr();
            user.LogLUBy = string.IsNullOrWhiteSpace(rq.WAUserCode) ? email : rq.WAUserCode.Trim();
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_MstSv_Inos_User
            {
                c_K_DT_Sys = BuildSysInfo(tid, email),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_MstSv_Inos_User = new List<MstSvInosUser> { RedactInosUser(user) }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_MstSv_Inos_User(), CtrlName, nameof(WA_MstSv_Inos_User_Activate), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_MstSv_Inos_Org_BuildAndCreate(MgRQ_MstSv_Inos_Org? objRQ_MstSv_Inos_Org)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_Inos_Org);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var input = rq.MstSv_Inos_Org ?? rq.Lst_MstSv_Inos_Org?.FirstOrDefault()
                ?? throw new MgBizException(MgErr.MstSv_Inos_Org_BuildAndCreate, "Thiếu thông tin MstSv_Inos_Org.");
            if (string.IsNullOrWhiteSpace(input.Name))
                throw new MgBizException(MgErr.MstSv_Inos_Org_BuildAndCreate, "Thiếu tên tổ chức (Name).");

            var orgCode = string.IsNullOrWhiteSpace(input.InosOrgId) ? await NextSeqAsync("INOSORG", "ORG") : input.InosOrgId.Trim();
            var existing = await Db.MstSvInosOrgs.FirstOrDefaultAsync(x => x.InosOrgId == orgCode);
            var now = NowUtcStr();
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            if (existing == null)
            {
                input.Id = 0;
                input.InosOrgId = orgCode;
                if (string.IsNullOrWhiteSpace(input.FlagActive)) input.FlagActive = "1";
                if (string.IsNullOrWhiteSpace(input.Enable)) input.Enable = "1";
                input.LogLUDTimeUTC = now;
                input.LogLUBy = actor;
                Db.MstSvInosOrgs.Add(input);
                existing = input;
            }
            else
            {
                existing.Name = input.Name.Trim();
                if (!string.IsNullOrWhiteSpace(input.MST)) existing.MST = input.MST.Trim();
                if (!string.IsNullOrWhiteSpace(input.Email)) existing.Email = input.Email.Trim();
                if (!string.IsNullOrWhiteSpace(input.PhoneNo)) existing.PhoneNo = input.PhoneNo.Trim();
                if (!string.IsNullOrWhiteSpace(input.BizType)) existing.BizType = input.BizType.Trim();
                if (!string.IsNullOrWhiteSpace(input.BizField)) existing.BizField = input.BizField.Trim();
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_MstSv_Inos_Org
            {
                c_K_DT_Sys = BuildSysInfo(tid, orgCode),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_MstSv_Inos_Org = new List<MstSvInosOrg> { existing }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_MstSv_Inos_Org(), CtrlName, nameof(WA_MstSv_Inos_Org_BuildAndCreate), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_MstSv_OrgInNetwork_GetOrgIDSln(MgRQ_MstSv_OrgInNetwork? objRQ_MstSv_OrgInNetwork)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_OrgInNetwork);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstSvOrgInNetworks.AsNoTracking().AsQueryable();
            var org = rq.MstSv_OrgInNetwork?.OrgID?.Trim();
            if (!string.IsNullOrWhiteSpace(org)) q = q.Where(x => x.OrgID == org);
            var net = rq.MstSv_OrgInNetwork?.NetworkID?.Trim() ?? rq.NetworkID?.Trim();
            if (!string.IsNullOrWhiteSpace(net)) q = q.Where(x => x.NetworkID == net);
            var mst = rq.MstSv_OrgInNetwork?.MST?.Trim();
            if (!string.IsNullOrWhiteSpace(mst)) q = q.Where(x => x.MST == mst);

            var list = await q.OrderBy(x => x.OrgID).ToListAsync();
            return ServiceSuccess(new MgRT_MstSv_OrgInNetwork
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = list.Count, MyTotal = list.Count },
                Lst_MstSv_OrgInNetwork = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_MstSv_OrgInNetwork(), CtrlName, nameof(WA_MstSv_OrgInNetwork_GetOrgIDSln), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_MstSv_OrgInNetwork_GetByOrgIDSln(MgRQ_MstSv_OrgInNetwork? objRQ_MstSv_OrgInNetwork)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_OrgInNetwork);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var sln = rq.MstSv_OrgInNetwork?.OrgIDSln?.Trim();
            var q = Db.MstSvOrgInNetworks.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(sln)) q = q.Where(x => x.OrgIDSln == sln);
            var net = rq.MstSv_OrgInNetwork?.NetworkID?.Trim();
            if (!string.IsNullOrWhiteSpace(net)) q = q.Where(x => x.NetworkID == net);

            var list = await q.OrderBy(x => x.OrgIDSln).ToListAsync();
            return ServiceSuccess(new MgRT_MstSv_OrgInNetwork
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = list.Count, MyTotal = list.Count },
                Lst_MstSv_OrgInNetwork = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_MstSv_OrgInNetwork(), CtrlName, nameof(WA_MstSv_OrgInNetwork_GetByOrgIDSln), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Map_Network_SysOutSide_GetBySysOS(MgRQ_Map_Network_SysOutSide? objRQ_Map_Network_SysOutSide)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Map_Network_SysOutSide);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MapNetworkSysOutSides.AsNoTracking().AsQueryable();
            var sysOs = rq.Map_Network_SysOutSide?.SysOSCode?.Trim();
            if (!string.IsNullOrWhiteSpace(sysOs)) q = q.Where(x => x.SysOSCode == sysOs);
            var net = rq.Map_Network_SysOutSide?.NetworkID?.Trim() ?? rq.NetworkID?.Trim();
            if (!string.IsNullOrWhiteSpace(net)) q = q.Where(x => x.NetworkID == net);

            var list = await q.OrderBy(x => x.NetworkID).ThenBy(x => x.SysOSCode).ToListAsync();
            return ServiceSuccess(new MgRT_Map_Network_SysOutSide
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = list.Count, MyTotal = list.Count },
                Lst_Map_Network_SysOutSide = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Map_Network_SysOutSide(), CtrlName, nameof(WA_Map_Network_SysOutSide_GetBySysOS), tid); }
    }
}
