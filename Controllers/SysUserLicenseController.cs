using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 SysUserLicenseController.cs (1 POST action) — Đồng bộ Bản quyền Người dùng &amp; Tổ chức (Sys_UserLicense / Sys_UserLicenseModules / Sys_OrgLicenseModules).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/SysUserLicenseController.cs &amp; System.cs
/// </summary>
public class SysUserLicenseController : MgApiControllerBase
{
    private const string CtrlName = "SysUserLicense";

    public SysUserLicenseController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.SysUserLicenses.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.UserCode, kw) || EF.Functions.Like(x.NetworkID, kw));
        }

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Licenses = await qry.OrderBy(x => x.UserCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        ViewBag.UserModules = await Db.SysUserLicenseModules.AsNoTracking().OrderBy(x => x.UserCode).ThenBy(x => x.ModuleCode).ToListAsync();
        ViewBag.OrgModules = await Db.SysOrgLicenseModules.AsNoTracking().OrderBy(x => x.OrgID).ThenBy(x => x.ModuleCode).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_UserLicense_Save(MgRQ_Sys_UserLicense? objRQ_Sys_UserLicense)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_UserLicense);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, authUser) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var userCode = !string.IsNullOrWhiteSpace(rq.WAUserCode) ? rq.WAUserCode.Trim() : authUser;
            if (string.IsNullOrWhiteSpace(userCode))
                throw new MgBizException(MgErr.Sys_User_UserCodeNotFound, "Thiếu WAUserCode.");

            var userAcc = await Db.SysUserAccounts.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == userCode);
            if (userAcc == null)
                throw new MgBizException(MgErr.Sys_User_UserCodeNotFound, $"Không tìm thấy người dùng '{userCode}'.");
            if (userAcc.FlagActive != "1")
                throw new MgBizException(MgErr.Sys_User_FlagActiveNotMatched, $"Người dùng '{userCode}' không hoạt động.");

            var effNet = !string.IsNullOrWhiteSpace(rq.NetworkID) ? rq.NetworkID.Trim()
                       : !string.IsNullOrWhiteSpace(userAcc.NetworkID) ? userAcc.NetworkID : netId;
            var effOrg = !string.IsNullOrWhiteSpace(rq.OrgID) ? rq.OrgID.Trim() : orgId;

            var pwdRaw = rq.WAUserPassword ?? "";
            var pwdEncode = string.IsNullOrEmpty(pwdRaw) ? "" : Convert.ToBase64String(Encoding.UTF8.GetBytes(pwdRaw));
            var pwdHash = string.IsNullOrEmpty(pwdRaw) ? "" : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(pwdRaw))).ToLowerInvariant();
            var now = NowUtcStr();

            var activeModules = await Db.SysModules.AsNoTracking()
                .Where(m => m.FlagActive == "1" && m.FlagRptSv == "0")
                .OrderBy(m => m.ModuleCode)
                .ToListAsync();

            SysUserLicense licenseRow;
            var userModRows = new List<SysUserLicenseModule>();
            var orgModRows = new List<SysOrgLicenseModule>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                var existingLic = await Db.SysUserLicenses.FirstOrDefaultAsync(x => x.UserCode == userCode);
                if (existingLic != null)
                {
                    existingLic.NetworkID = effNet;
                    if (!string.IsNullOrEmpty(pwdRaw))
                    {
                        existingLic.UserPasswordEncode = pwdEncode;
                        existingLic.UserPasswordHash = pwdHash;
                    }
                    existingLic.LastAccessDTimeUTC = now;
                    existingLic.LogLUDTimeUTC = now;
                    existingLic.LogLUBy = userCode;
                    licenseRow = existingLic;
                }
                else
                {
                    licenseRow = new SysUserLicense
                    {
                        UserCode = userCode,
                        NetworkID = effNet,
                        UserPasswordEncode = pwdEncode,
                        UserPasswordHash = pwdHash,
                        LastAccessDTimeUTC = now,
                        LogLUDTimeUTC = now,
                        LogLUBy = userCode
                    };
                    Db.SysUserLicenses.Add(licenseRow);
                }

                var oldUserMods = await Db.SysUserLicenseModules.Where(x => x.UserCode == userCode).ToListAsync();
                if (oldUserMods.Count > 0) Db.SysUserLicenseModules.RemoveRange(oldUserMods);

                foreach (var m in activeModules)
                {
                    var um = new SysUserLicenseModule
                    {
                        UserCode = userCode,
                        ModuleCode = m.ModuleCode,
                        NetworkID = effNet,
                        LogLUDTimeUTC = now,
                        LogLUBy = userCode
                    };
                    Db.SysUserLicenseModules.Add(um);
                    userModRows.Add(um);

                    var existingOrgMod = await Db.SysOrgLicenseModules
                        .FirstOrDefaultAsync(x => x.OrgID == effOrg && x.ModuleCode == m.ModuleCode);
                    if (existingOrgMod != null)
                    {
                        existingOrgMod.NetworkID = effNet;
                        existingOrgMod.Qty = m.QtyInvoice > 0 ? m.QtyInvoice : existingOrgMod.Qty;
                        existingOrgMod.LogLUDTimeUTC = now;
                        existingOrgMod.LogLUBy = userCode;
                        orgModRows.Add(existingOrgMod);
                    }
                    else
                    {
                        var om = new SysOrgLicenseModule
                        {
                            OrgID = effOrg,
                            ModuleCode = m.ModuleCode,
                            NetworkID = effNet,
                            Qty = m.QtyInvoice > 0 ? m.QtyInvoice : 1,
                            LogLUDTimeUTC = now,
                            LogLUBy = userCode
                        };
                        Db.SysOrgLicenseModules.Add(om);
                        orgModRows.Add(om);
                    }
                }

                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            // Redact password/hash fields explicitly before returning
            var safeLic = new SysUserLicense
            {
                Id = licenseRow.Id,
                UserCode = licenseRow.UserCode,
                NetworkID = licenseRow.NetworkID,
                UserPasswordEncode = "",
                UserPasswordHash = "",
                LastAccessDTimeUTC = licenseRow.LastAccessDTimeUTC,
                LogLUDTimeUTC = licenseRow.LogLUDTimeUTC,
                LogLUBy = licenseRow.LogLUBy
            };

            return ServiceSuccess(new MgRT_Sys_UserLicense
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = userModRows.Count, MyTotal = userModRows.Count },
                Lst_Sys_UserLicense = new List<SysUserLicense> { safeLic },
                Lst_Sys_UserLicenseModules = userModRows,
                Lst_Sys_OrgLicenseModules = orgModRows
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_UserLicense(), CtrlName, nameof(WA_Sys_UserLicense_Save), tid); }
    }
}
