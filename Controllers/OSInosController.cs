using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 OSInosController.cs (15 POST actions) — Gói dịch vụ, Tổ chức, Bản quyền, Giải pháp, Đơn hàng &amp; Xác thực Email/User Inos.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/OSInosController.cs &amp; OS.Inos.cs &amp; OS.Inos.1.cs
/// </summary>
public class OSInosController : MgApiControllerBase
{
    private const string CtrlName = "OSInos";

    public OSInosController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 15;

        var pkgQ = Db.OSInosPackages.AsNoTracking().AsQueryable();
        var orgQ = Db.OSInosOrgs.AsNoTracking().AsQueryable();
        var ordQ = Db.OSInosLicOrders.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = Wave12Helper.EscapeLikePattern(q);
            pkgQ = pkgQ.Where(x => EF.Functions.Like(x.Name, pat, "\\") || EF.Functions.Like(x.Description, pat, "\\"));
            orgQ = orgQ.Where(x => EF.Functions.Like(x.Name, pat, "\\") || EF.Functions.Like(x.Email, pat, "\\"));
            ordQ = ordQ.Where(x => EF.Functions.Like(x.InosOrgId, pat, "\\") || EF.Functions.Like(x.DiscountCode, pat, "\\"));
        }

        var total = await ordQ.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Packages = await pkgQ.OrderBy(x => x.Id).Take(50).ToListAsync();
        ViewBag.Orgs = await orgQ.OrderBy(x => x.Id).Take(50).ToListAsync();
        ViewBag.Orders = await ordQ.OrderByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        ViewBag.Discounts = await Db.OSInosDiscountCodes.AsNoTracking().OrderBy(x => x.Code).Take(50).ToListAsync();
        return View();
    }

    // 1-2. Package Get (Core + RptSv)
    [HttpPost]
    public Task<IActionResult> WA_OS_Inos_Package_Get(MgRQ_OS_Inos_Package? objRQ_OS_Inos_Package)
        => GetPackagesAsync(objRQ_OS_Inos_Package, nameof(WA_OS_Inos_Package_Get));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_OS_Inos_Package_Get(MgRQ_OS_Inos_Package? objRQ_OS_Inos_Package)
        => GetPackagesAsync(objRQ_OS_Inos_Package, nameof(WA_RptSv_OS_Inos_Package_Get));

    private async Task<IActionResult> GetPackagesAsync(MgRQ_OS_Inos_Package? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.OSInosPackages.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.OS_Inos_Package?.OrgID))
                q = q.Where(x => x.OrgID == rq.OS_Inos_Package.OrgID.Trim());
            if (!string.IsNullOrWhiteSpace(rq.keyword))
            {
                var pat = Wave12Helper.EscapeLikePattern(rq.keyword);
                q = q.Where(x => EF.Functions.Like(x.Name, pat, "\\") || EF.Functions.Like(x.Description, pat, "\\"));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.Id).Skip(start).Take(count).ToListAsync();
            return ServiceSuccess(new MgRT_OS_Inos_Package
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_OS_Inos_Package = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS_Inos_Package(), CtrlName, actionName, tid); }
    }

    // 3. GetMyOrgList
    [HttpPost]
    public async Task<IActionResult> WA_OS_Inos_Org_GetMyOrgList(MgRQ_OS_Inos_Org? objRQ_OS_Inos_Org)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_OS_Inos_Org);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.OSInosOrgs.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.OS_Inos_Org?.Name))
            {
                var pat = Wave12Helper.EscapeLikePattern(rq.OS_Inos_Org.Name);
                q = q.Where(x => EF.Functions.Like(x.Name, pat, "\\"));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.Id).Skip(start).Take(count).ToListAsync();
            var orgIds = list.Select(o => o.Id.ToString()).ToList();
            var existingNetOrgs = await Db.MstSvOrgInNetworks.AsNoTracking()
                .Where(n => n.FlagActive == "1" && orgIds.Contains(n.OrgID))
                .Select(n => n.OrgID)
                .ToListAsync();
            var netSet = existingNetOrgs.ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var o in list)
                o.FlagNetworkExist = netSet.Contains(o.Id.ToString()) ? "1" : o.FlagNetworkExist;

            return ServiceSuccess(new MgRT_OS_Inos_Org
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_OS_Inos_Org = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS_Inos_Org(), CtrlName, nameof(WA_OS_Inos_Org_GetMyOrgList), tid); }
    }

    // 4. OrgLicense_GetAndSave
    [HttpPost]
    public async Task<IActionResult> WA_OS_Inos_OrgLicense_GetAndSave(MgRQ_OS_Inos_OrgLicense? objRQ_OS_Inos_OrgLicense)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_OS_Inos_OrgLicense);
        var (token, _, hdrOrgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, hdrOrgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var targetOrgId = rq.OS_Inos_OrgLicense?.OrgID?.Trim();
            if (string.IsNullOrWhiteSpace(targetOrgId)) targetOrgId = string.IsNullOrWhiteSpace(rq.OrgID) ? hdrOrgId : rq.OrgID.Trim();

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                if (rq.OS_Inos_OrgLicense != null && !string.IsNullOrWhiteSpace(rq.OS_Inos_OrgLicense.PackageId))
                {
                    var pkgIdStr = rq.OS_Inos_OrgLicense.PackageId.Trim();
                    var existing = await Db.OSInosOrgLicenses.FirstOrDefaultAsync(x => x.OrgID == targetOrgId && x.PackageId == pkgIdStr);
                    if (existing == null)
                    {
                        existing = new OSInosOrgLicense
                        {
                            OrgID = targetOrgId,
                            PackageId = pkgIdStr,
                            StartDate = string.IsNullOrWhiteSpace(rq.OS_Inos_OrgLicense.StartDate) ? DateTime.UtcNow.ToString("yyyy-MM-dd") : rq.OS_Inos_OrgLicense.StartDate.Trim(),
                            EndDate = string.IsNullOrWhiteSpace(rq.OS_Inos_OrgLicense.EndDate) ? DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-dd") : rq.OS_Inos_OrgLicense.EndDate.Trim(),
                            LicStatus = string.IsNullOrWhiteSpace(rq.OS_Inos_OrgLicense.LicStatus) ? "1" : rq.OS_Inos_OrgLicense.LicStatus.Trim(),
                            LogLUDTimeUTC = now,
                            LogLUBy = actor
                        };
                        Db.OSInosOrgLicenses.Add(existing);
                    }
                    else
                    {
                        if (!string.IsNullOrWhiteSpace(rq.OS_Inos_OrgLicense.StartDate)) existing.StartDate = rq.OS_Inos_OrgLicense.StartDate.Trim();
                        if (!string.IsNullOrWhiteSpace(rq.OS_Inos_OrgLicense.EndDate)) existing.EndDate = rq.OS_Inos_OrgLicense.EndDate.Trim();
                        if (!string.IsNullOrWhiteSpace(rq.OS_Inos_OrgLicense.LicStatus)) existing.LicStatus = rq.OS_Inos_OrgLicense.LicStatus.Trim();
                        existing.LogLUDTimeUTC = now;
                        existing.LogLUBy = actor;
                    }
                }
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                throw;
            }

            var lics = await Db.OSInosOrgLicenses.AsNoTracking().Where(x => x.OrgID == targetOrgId).ToListAsync();
            var pkgs = await Db.OSInosPackages.AsNoTracking().Where(x => x.FlagActive == "1").ToListAsync();
            var slns = await Db.OSInosOrgSolutions.AsNoTracking().Where(x => x.OrgID == targetOrgId).ToListAsync();
            var mods = await Db.OSInosModules.AsNoTracking().Where(x => x.OrgID == targetOrgId).ToListAsync();
            var hists = await Db.InvoiceLicenseCreHists.AsNoTracking().Where(x => x.OrgID == targetOrgId).ToListAsync();

            return ServiceSuccess(new MgRT_OS_Inos_OrgLicense
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = lics.Count, MyTotal = lics.Count },
                Lst_OS_Inos_OrgLicense = lics,
                Lst_OS_Inos_Package = pkgs,
                Lst_OS_Inos_OrgSolution = slns,
                Lst_OS_Inos_Modules = mods,
                Lst_Invoice_licenseCreHist = hists
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS_Inos_OrgLicense(), CtrlName, nameof(WA_OS_Inos_OrgLicense_GetAndSave), tid); }
    }

    // 5. OrgSolution_GetAndSave
    [HttpPost]
    public async Task<IActionResult> WA_OS_Inos_OrgSolution_GetAndSave(MgRQ_OS_Inos_OrgSolution? objRQ_OS_Inos_OrgSolution)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_OS_Inos_OrgSolution);
        var (token, _, hdrOrgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, hdrOrgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var targetOrgId = rq.OS_Inos_OrgSolution?.OrgID?.Trim();
            if (string.IsNullOrWhiteSpace(targetOrgId)) targetOrgId = string.IsNullOrWhiteSpace(rq.OrgID) ? hdrOrgId : rq.OrgID.Trim();
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                if (rq.OS_Inos_OrgSolution != null && !string.IsNullOrWhiteSpace(rq.OS_Inos_OrgSolution.SolutionCode))
                {
                    var sCode = rq.OS_Inos_OrgSolution.SolutionCode.Trim();
                    var sln = await Db.OSInosOrgSolutions.FirstOrDefaultAsync(x => x.OrgID == targetOrgId && x.SolutionCode == sCode);
                    if (sln == null)
                    {
                        Db.OSInosOrgSolutions.Add(new OSInosOrgSolution
                        {
                            OrgID = targetOrgId,
                            SolutionCode = sCode,
                            LicId = rq.OS_Inos_OrgSolution.LicId?.Trim() ?? "1",
                            PackageId = rq.OS_Inos_OrgSolution.PackageId?.Trim() ?? "1",
                            Name = rq.OS_Inos_OrgSolution.Name?.Trim() ?? sCode,
                            Domain = rq.OS_Inos_OrgSolution.Domain?.Trim() ?? "",
                            Price = rq.OS_Inos_OrgSolution.Price,
                            Description = rq.OS_Inos_OrgSolution.Description?.Trim() ?? "",
                            Detail = rq.OS_Inos_OrgSolution.Detail?.Trim() ?? "",
                            LogLUDTimeUTC = now,
                            LogLUBy = actor
                        });
                    }
                    else
                    {
                        if (!string.IsNullOrWhiteSpace(rq.OS_Inos_OrgSolution.Name)) sln.Name = rq.OS_Inos_OrgSolution.Name.Trim();
                        if (!string.IsNullOrWhiteSpace(rq.OS_Inos_OrgSolution.Domain)) sln.Domain = rq.OS_Inos_OrgSolution.Domain.Trim();
                        sln.LogLUDTimeUTC = now;
                        sln.LogLUBy = actor;
                    }
                }

                if (rq.OS_Inos_Modules != null && !string.IsNullOrWhiteSpace(rq.OS_Inos_Modules.ModulesCode))
                {
                    var mCode = rq.OS_Inos_Modules.ModulesCode.Trim();
                    var mod = await Db.OSInosModules.FirstOrDefaultAsync(x => x.OrgID == targetOrgId && x.ModulesCode == mCode);
                    if (mod == null)
                    {
                        Db.OSInosModules.Add(new OSInosModule
                        {
                            OrgID = targetOrgId,
                            ModulesCode = mCode,
                            ModulesCount = rq.OS_Inos_Modules.ModulesCount,
                            LicId = rq.OS_Inos_Modules.LicId?.Trim() ?? "1",
                            PackageId = rq.OS_Inos_Modules.PackageId?.Trim() ?? "1",
                            Name = rq.OS_Inos_Modules.Name?.Trim() ?? mCode,
                            Price = rq.OS_Inos_Modules.Price,
                            LogLUDTimeUTC = now,
                            LogLUBy = actor
                        });
                    }
                    else
                    {
                        mod.ModulesCount = rq.OS_Inos_Modules.ModulesCount;
                        mod.LogLUDTimeUTC = now;
                        mod.LogLUBy = actor;
                    }
                }

                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                throw;
            }

            var slns = await Db.OSInosOrgSolutions.AsNoTracking().Where(x => x.OrgID == targetOrgId).ToListAsync();
            var mods = await Db.OSInosModules.AsNoTracking().Where(x => x.OrgID == targetOrgId).ToListAsync();

            return ServiceSuccess(new MgRT_OS_Inos_OrgSolution
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = slns.Count, MyTotal = slns.Count },
                Lst_OS_Inos_OrgSolution = slns,
                Lst_OS_Inos_Modules = mods
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS_Inos_OrgSolution(), CtrlName, nameof(WA_OS_Inos_OrgSolution_GetAndSave), tid); }
    }

    // 6. Org_Create
    [HttpPost]
    public async Task<IActionResult> WA_OS_Inos_Org_Create(MgRQ_OS_Inos_Org? objRQ_OS_Inos_Org)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_OS_Inos_Org);
        var (token, _, hdrOrgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, hdrOrgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var inp = rq.OS_Inos_Org;
            var name = inp?.Name?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(name))
                throw new MgBizException(MgErrW12.OS_Inos_Org_Create, "Thiếu tên tổ chức (Name).");

            var bizType = rq.iNOS_Mst_BizType?.BizType?.Trim() ?? inp?.BizType?.Trim() ?? "";
            var bizField = rq.iNOS_Mst_BizField?.BizFieldCode?.Trim() ?? inp?.BizField?.Trim() ?? "";
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();

            OSInosOrg entity;
            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                entity = new OSInosOrg
                {
                    ParentId = string.IsNullOrWhiteSpace(inp?.ParentId) ? "0" : inp.ParentId.Trim(),
                    Name = name,
                    BizType = bizType,
                    BizField = bizField,
                    OrgSize = inp?.OrgSize?.Trim() ?? "",
                    ContactName = inp?.ContactName?.Trim() ?? "",
                    Email = inp?.Email?.Trim() ?? "",
                    PhoneNo = inp?.PhoneNo?.Trim() ?? "",
                    Description = inp?.Description?.Trim() ?? "",
                    Enable = string.IsNullOrWhiteSpace(inp?.Enable) ? "1" : inp.Enable.Trim(),
                    CurrentUserRole = "OWNER",
                    FlagActive = "1",
                    FlagNetworkExist = "0",
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                };
                Db.OSInosOrgs.Add(entity);
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                throw;
            }

            var bTypes = string.IsNullOrWhiteSpace(bizType)
                ? new List<InosMstBizType>()
                : await Db.InosMstBizTypes.AsNoTracking().Where(x => x.BizType == bizType).ToListAsync();
            var bFields = string.IsNullOrWhiteSpace(bizField)
                ? new List<InosMstBizField>()
                : await Db.InosMstBizFields.AsNoTracking().Where(x => x.BizFieldCode == bizField).ToListAsync();

            return ServiceSuccess(new MgRT_OS_Inos_Org
            {
                c_K_DT_Sys = BuildSysInfo(tid, entity.Id.ToString()),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_OS_Inos_Org = new List<OSInosOrg> { entity },
                Lst_iNOS_Mst_BizType = bTypes,
                Lst_iNOS_Mst_BizField = bFields
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS_Inos_Org(), CtrlName, nameof(WA_OS_Inos_Org_Create), tid); }
    }

    // 7. SendEmailVerificationEmail
    [HttpPost]
    public async Task<IActionResult> WA_OS_Inos_SendEmailVerificationEmail(MgRQ_VerificationEmail? objRQ_VerificationEmail)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_VerificationEmail);
        var (token, _, hdrOrgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, hdrOrgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var email = rq.VerificationEmail?.email?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
                throw new MgBizException(MgErrW12.Inos_AccountService_SendEmailVerificationEmail, "Email không hợp lệ.");

            var vCode = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
            var subj = string.IsNullOrWhiteSpace(rq.VerificationEmail?.emailSubject) ? "Xác thực tài khoản Inos" : rq.VerificationEmail.emailSubject.Trim();
            var now = NowUtcStr();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                Db.OSVerificationEmails.Add(new OSVerificationEmail
                {
                    email = email,
                    emailSubject = subj,
                    emailTemplate = rq.VerificationEmail?.emailTemplate ?? "",
                    code = vCode,
                    IsVerified = false,
                    LogLUDTimeUTC = now
                });
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                throw;
            }

            return ServiceSuccess(new MgRT_VerificationEmail
            {
                c_K_DT_Sys = BuildSysInfo(tid, email),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_VerificationEmail = new List<MgVerificationEmailDto>
                {
                    new() { email = email, emailSubject = subj, IsVerified = false }
                }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_VerificationEmail(), CtrlName, nameof(WA_OS_Inos_SendEmailVerificationEmail), tid); }
    }

    // 8. VerifyEmail
    [HttpPost]
    public async Task<IActionResult> WA_OS_Inos_VerifyEmail(MgRQ_VerificationEmail? objRQ_VerificationEmail)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_VerificationEmail);
        var (token, _, hdrOrgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, hdrOrgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var email = rq.VerificationEmail?.email?.Trim() ?? "";
            var code = rq.VerificationEmail?.code?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(code))
                throw new MgBizException(MgErrW12.Inos_AccountService_VerifyEmail, "Thiếu email hoặc mã xác thực.");

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                var rec = await Db.OSVerificationEmails
                    .OrderByDescending(x => x.Id)
                    .FirstOrDefaultAsync(x => x.email == email && x.code == code);
                if (rec == null)
                    throw new MgBizException(MgErrW12.Inos_AccountService_VerifyEmail, "Mã xác thực email không đúng.");

                rec.IsVerified = true;
                rec.LogLUDTimeUTC = NowUtcStr();
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                throw;
            }

            return ServiceSuccess(new MgRT_VerificationEmail
            {
                c_K_DT_Sys = BuildSysInfo(tid, "VERIFIED"),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_VerificationEmail = new List<MgVerificationEmailDto>
                {
                    new() { email = email, IsVerified = true }
                }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_VerificationEmail(), CtrlName, nameof(WA_OS_Inos_VerifyEmail), tid); }
    }

    // 9. User_Create
    [HttpPost]
    public async Task<IActionResult> WA_OS_Inos_User_Create(MgRQ_OS_Inos_User? objRQ_OS_Inos_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_OS_Inos_User);
        var (token, _, hdrOrgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, actorUser) = await CheckAuthorizeAsync(token, hdrOrgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var inp = rq.OS_Inos_User
                ?? throw new MgBizException(MgErrW12.WAS_OS_Inos_User_Create, "Thiếu dữ liệu OS_Inos_User.");

            var email = inp.Email?.Trim() ?? "";
            var name = inp.Name?.Trim() ?? "";
            var pwd = inp.Password ?? "";
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(pwd))
                throw new MgBizException(MgErrW12.Inos_AccountService_CreateUser, "Email, Name và Password không được để trống.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? actorUser : rq.WAUserCode.Trim();
            var now = NowUtcStr();

            OSInosUser entity;
            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                if (await Db.OSInosUsers.AnyAsync(x => x.Email == email))
                    throw new MgBizException(MgErrW12.Inos_AccountService_CreateUser, $"Email '{email}' đã tồn tại.");

                var hash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(pwd)));
                entity = new OSInosUser
                {
                    Name = name,
                    Email = email,
                    Language = string.IsNullOrWhiteSpace(inp.Language) ? "vi" : inp.Language.Trim(),
                    TimeZone = inp.TimeZone == 0 ? 7 : inp.TimeZone,
                    Password = hash,
                    VerificationCode = inp.VerificationCode?.Trim() ?? "",
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                };
                Db.OSInosUsers.Add(entity);
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                throw;
            }

            return ServiceSuccess(new MgRT_OS_Inos_User
            {
                c_K_DT_Sys = BuildSysInfo(tid, entity.Id.ToString()),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_OS_Inos_User = new List<OSInosUser> { entity }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS_Inos_User(), CtrlName, nameof(WA_OS_Inos_User_Create), tid); }
    }

    // 10 & 13. OrderService_GetDiscountCode (Core + RptSv)
    [HttpPost]
    public Task<IActionResult> WA_OS_Inos_OrderService_GetDiscountCode(MgRQ_OS_Inos_LicOrder? objRQ_OS_Inos_LicOrder)
        => GetDiscountCodeAsync(objRQ_OS_Inos_LicOrder, nameof(WA_OS_Inos_OrderService_GetDiscountCode));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_OS_Inos_OrderService_GetDiscountCode(MgRQ_OS_Inos_LicOrder? objRQ_OS_Inos_LicOrder)
        => GetDiscountCodeAsync(objRQ_OS_Inos_LicOrder, nameof(WA_RptSv_OS_Inos_OrderService_GetDiscountCode));

    private async Task<IActionResult> GetDiscountCodeAsync(MgRQ_OS_Inos_LicOrder? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = rq.Inos_LicOrder?.DiscountCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(MgErrW12.Inos_OrderService_GetDiscountCode, "Thiếu DiscountCode.");

            var dc = await Db.OSInosDiscountCodes.AsNoTracking().FirstOrDefaultAsync(x => x.Code == code);
            if (dc == null || !dc.Enabled || dc.RemainQty <= 0)
                throw new MgBizException(MgErrW12.Inos_OrderService_GetDiscountCode, $"Mã giảm giá '{code}' không hợp lệ hoặc đã hết lượt.");

            DateTime.TryParse(dc.EffectDateFrom, out var dFrom);
            DateTime.TryParse(dc.EffectDateTo, out var dTo);
            var dType = string.Equals(dc.DiscountType, "Absolute", StringComparison.OrdinalIgnoreCase)
                ? MgInos_DiscountCodeTypes.Absolute
                : MgInos_DiscountCodeTypes.Percent;

            return ServiceSuccess(new MgRT_OS_Inos_LicOrder
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Inos_DiscountCode = new MgInos_DiscountCodeDto
                {
                    Code = dc.Code,
                    RemainQty = dc.RemainQty,
                    DiscountType = dType,
                    DiscountAmount = dc.DiscountAmount,
                    Description = dc.Description,
                    Enabled = dc.Enabled,
                    EffectDateFrom = dFrom,
                    EffectDateTo = dTo
                }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS_Inos_LicOrder(), CtrlName, actionName, tid); }
    }

    // 11 & 14. OrderService_CreateOrder (Core + RptSv)
    [HttpPost]
    public Task<IActionResult> WA_OS_Inos_OrderService_CreateOrder(MgRQ_OS_Inos_LicOrder? objRQ_OS_Inos_LicOrder)
        => CreateOrderAsync(objRQ_OS_Inos_LicOrder, nameof(WA_OS_Inos_OrderService_CreateOrder));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_OS_Inos_OrderService_CreateOrder(MgRQ_OS_Inos_LicOrder? objRQ_OS_Inos_LicOrder)
        => CreateOrderAsync(objRQ_OS_Inos_LicOrder, nameof(WA_RptSv_OS_Inos_OrderService_CreateOrder));

    private async Task<IActionResult> CreateOrderAsync(MgRQ_OS_Inos_LicOrder? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, hdrOrgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, hdrOrgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var inp = rq.Inos_LicOrder
                ?? throw new MgBizException(MgErrW12.Inos_OrderService_CreateOrder, "Thiếu thông tin đơn hàng Inos_LicOrder.");
            if (inp.Inos_DetailList == null || inp.Inos_DetailList.Count == 0)
                throw new MgBizException(MgErrW12.Inos_OrderService_CreateOrder, "Đơn hàng phải có ít nhất 1 gói dịch vụ.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var inosOrgId = string.IsNullOrWhiteSpace(inp.OrgId) ? hdrOrgId : inp.OrgId.Trim();

            OSInosLicOrder order;
            var dtlDtos = new List<MgInos_LicOrderDetailDto>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                var pkgIds = inp.Inos_DetailList.Select(d => d.PackageId).Distinct().ToList();
                var pkgs = await Db.OSInosPackages.Where(p => pkgIds.Contains(p.Id) && p.FlagActive == "1").ToDictionaryAsync(p => p.Id);
                if (pkgs.Count == 0)
                    throw new MgBizException(MgErrW12.Inos_OrderService_CreateOrder, "Không tìm thấy gói dịch vụ hợp lệ.");

                double gross = 0;
                foreach (var d in inp.Inos_DetailList)
                {
                    if (!pkgs.TryGetValue(d.PackageId, out var pkg))
                        throw new MgBizException(MgErrW12.Inos_OrderService_CreateOrder, $"PackageId '{d.PackageId}' không tồn tại hoặc đã khóa.");
                    gross += pkg.Price;
                }

                double discount = 0;
                var dCode = inp.DiscountCode?.Trim() ?? "";
                if (!string.IsNullOrWhiteSpace(dCode))
                {
                    var dc = await Db.OSInosDiscountCodes.FirstOrDefaultAsync(x => x.Code == dCode);
                    if (dc == null || !dc.Enabled || dc.RemainQty <= 0)
                        throw new MgBizException(MgErrW12.Inos_OrderService_GetDiscountCode, $"Mã giảm giá '{dCode}' không hợp lệ.");
                    discount = string.Equals(dc.DiscountType, "Absolute", StringComparison.OrdinalIgnoreCase)
                        ? dc.DiscountAmount
                        : gross * (dc.DiscountAmount / 100.0);
                    dc.RemainQty--;
                }

                var totalCost = Math.Max(0, gross - discount);
                order = new OSInosLicOrder
                {
                    InosOrgId = inosOrgId,
                    DiscountCode = dCode,
                    TotalCost = totalCost,
                    PaymentCode = string.IsNullOrWhiteSpace(inp.PaymentCode) ? $"PAY_{DateTime.UtcNow:yyyyMMddHHmmss}" : inp.PaymentCode.Trim(),
                    PaymentStatusDesc = string.IsNullOrWhiteSpace(inp.PaymentStatusDesc) ? "Chờ thanh toán" : inp.PaymentStatusDesc.Trim(),
                    Status = "Pending",
                    CreateDTime = now,
                    CreateUserId = actor,
                    Remark = inp.Remark?.Trim() ?? ""
                };
                Db.OSInosLicOrders.Add(order);
                await Db.SaveChangesAsync();

                foreach (var d in inp.Inos_DetailList)
                {
                    var pkg = pkgs[d.PackageId];
                    var lic = new OSInosOrgLicense
                    {
                        OrgID = inosOrgId,
                        PackageId = pkg.Id.ToString(),
                        StartDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                        EndDate = DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-dd"),
                        LicStatus = "0",
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    Db.OSInosOrgLicenses.Add(lic);
                    await Db.SaveChangesAsync();

                    var dtl = new OSInosLicOrderDetail
                    {
                        OrderId = order.Id,
                        LicId = lic.Id.ToString(),
                        PackageId = pkg.Id.ToString(),
                        OrderType = d.OrderType.ToString()
                    };
                    Db.OSInosLicOrderDetails.Add(dtl);

                    dtlDtos.Add(new MgInos_LicOrderDetailDto
                    {
                        LicId = lic.Id,
                        PackageId = pkg.Id,
                        OrderType = d.OrderType,
                        Lic = new MgInos_OrgLicenseDto
                        {
                            Id = lic.Id,
                            OrgId = lic.OrgID,
                            PackageId = pkg.Id,
                            StartDate = lic.StartDate,
                            EndDate = lic.EndDate,
                            Status = MgInos_LicenseStatuses.Pending,
                            Package = pkg
                        }
                    });
                }

                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                throw;
            }

            return ServiceSuccess(new MgRT_OS_Inos_LicOrder
            {
                c_K_DT_Sys = BuildSysInfo(tid, order.Id.ToString()),
                Inos_LicOrder = new MgInos_LicOrderDto
                {
                    Id = order.Id,
                    OrgId = order.InosOrgId,
                    DiscountCode = order.DiscountCode,
                    TotalCost = order.TotalCost,
                    PaymentCode = order.PaymentCode,
                    PaymentStatusDesc = order.PaymentStatusDesc,
                    Status = MgInos_LicOrderStatuses.Pending,
                    CreateDTime = DateTime.UtcNow,
                    CreateUserId = order.CreateUserId,
                    Remark = order.Remark,
                    Inos_DetailList = dtlDtos
                }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS_Inos_LicOrder(), CtrlName, actionName, tid); }
    }

    // 12 & 15. OrderService_CheckOrderStatus (Core + RptSv)
    [HttpPost]
    public Task<IActionResult> WA_OS_Inos_OrderService_CheckOrderStatus(MgRQ_OS_Inos_LicOrder? objRQ_OS_Inos_LicOrder)
        => CheckOrderStatusAsync(objRQ_OS_Inos_LicOrder, nameof(WA_OS_Inos_OrderService_CheckOrderStatus));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_OS_Inos_OrderService_CheckOrderStatus(MgRQ_OS_Inos_LicOrder? objRQ_OS_Inos_LicOrder)
        => CheckOrderStatusAsync(objRQ_OS_Inos_LicOrder, nameof(WA_RptSv_OS_Inos_OrderService_CheckOrderStatus));

    private async Task<IActionResult> CheckOrderStatusAsync(MgRQ_OS_Inos_LicOrder? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var orderId = rq.Inos_LicOrder?.Id ?? 0;
            if (orderId <= 0)
                throw new MgBizException(MgErrW12.Inos_OrderService_CheckOrderStatus, "Thiếu Id đơn hàng Inos.");

            var ord = await Db.OSInosLicOrders.AsNoTracking().FirstOrDefaultAsync(x => x.Id == orderId)
                ?? throw new MgBizException(MgErrW12.Inos_OrderService_CheckOrderStatus, $"Không tìm thấy đơn hàng '{orderId}'.");

            var dtls = await Db.OSInosLicOrderDetails.AsNoTracking().Where(d => d.OrderId == ord.Id).ToListAsync();
            var pkgIds = dtls.Select(d => int.TryParse(d.PackageId, out var pid) ? pid : 0).Where(pid => pid > 0).Distinct().ToList();
            var licIds = dtls.Select(d => int.TryParse(d.LicId, out var lid) ? lid : 0).Where(lid => lid > 0).Distinct().ToList();
            var pkgs = await Db.OSInosPackages.AsNoTracking().Where(p => pkgIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
            var lics = await Db.OSInosOrgLicenses.AsNoTracking().Where(l => licIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id);

            Enum.TryParse<MgInos_LicOrderStatuses>(ord.Status, ignoreCase: true, out var ordStatus);
            if (ordStatus == 0) ordStatus = MgInos_LicOrderStatuses.Pending;
            DateTime.TryParse(ord.CreateDTime, out var cDt);
            DateTime.TryParse(ord.ApproveDTime, out var aDt);

            return ServiceSuccess(new MgRT_OS_Inos_LicOrder
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Inos_LicOrder = new MgInos_LicOrderDto
                {
                    Id = ord.Id,
                    OrgId = ord.InosOrgId,
                    DiscountCode = ord.DiscountCode,
                    TotalCost = ord.TotalCost,
                    PaymentCode = ord.PaymentCode,
                    PaymentStatusDesc = ord.PaymentStatusDesc,
                    Status = ordStatus,
                    CreateDTime = cDt,
                    ApproveDTime = aDt,
                    CreateUserId = ord.CreateUserId,
                    Remark = ord.Remark,
                    Inos_DetailList = dtls.Select(d =>
                    {
                        int.TryParse(d.PackageId, out var pid);
                        int.TryParse(d.LicId, out var lid);
                        pkgs.TryGetValue(pid, out var pkg);
                        lics.TryGetValue(lid, out var lic);
                        return new MgInos_LicOrderDetailDto
                        {
                            LicId = lid,
                            PackageId = pid,
                            OrderType = MgInos_LicOrderTypes.RegisterLic,
                            Lic = lic == null ? null : new MgInos_OrgLicenseDto
                            {
                                Id = lic.Id,
                                OrgId = lic.OrgID,
                                PackageId = pid,
                                StartDate = lic.StartDate,
                                EndDate = lic.EndDate,
                                Status = lic.LicStatus == "1" ? MgInos_LicenseStatuses.Active : MgInos_LicenseStatuses.Pending,
                                Package = pkg
                            }
                        };
                    }).ToList()
                }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS_Inos_LicOrder(), CtrlName, actionName, tid); }
    }
}
