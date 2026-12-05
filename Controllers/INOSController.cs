using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 INOSController.cs (6 POST actions) — Giải pháp Inos, Hồ sơ user hiện tại, Thông báo &amp; Phân quyền.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/INOSController.cs, InosCommon.cs, OS.Inos.cs
/// </summary>
public class INOSController : MgApiControllerBase
{
    private const string CtrlName = "INOS";

    public INOSController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    private void CheckGatewayOrConfig(MgWARQBase rq)
    {
        var gwUser = !string.IsNullOrEmpty(rq.GwUserCode) ? rq.GwUserCode : (Cfg["Biz_GwUserCode"] ?? Cfg["GwUserCode"] ?? "");
        var gwPass = !string.IsNullOrEmpty(rq.GwPassword) ? rq.GwPassword : (Cfg["Biz_GwPassword"] ?? Cfg["GwPassword"] ?? "");
        CheckGatewayAuthentication(gwUser, gwPass);
    }

    private static MgInosUserDto ToRedactedUser(InosUserProfile u) => new()
    {
        Id = u.InosUserId,
        Email = u.Email,
        Name = u.Name,
        Phone = u.Phone,
        Avatar = u.Avatar,
        Language = u.Language,
        TimeZone = u.TimeZone
    };

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? status)
    {
        var qNotif = Db.InosNotifications.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qNotif = qNotif.Where(x => EF.Functions.Like(x.SolutionCode, kw) || EF.Functions.Like(x.Detail, kw) || EF.Functions.Like(x.TypeCode, kw));
        }
        if (!string.IsNullOrWhiteSpace(status))
            qNotif = qNotif.Where(x => x.Status == status.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.Status = status ?? "";
        ViewBag.Solutions = await Db.InosLicOrgSolutions.AsNoTracking().OrderBy(x => x.SolutionCode).Take(50).ToListAsync();
        ViewBag.Notifications = await qNotif.OrderByDescending(x => x.NotificationId).Take(100).ToListAsync();
        ViewBag.Permissions = await Db.InosPermissions.AsNoTracking().OrderBy(x => x.Code).Take(100).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> GetCurrentUserSolutions(MgRQ_Inos_LicOrgSolution? objRQ_Inos_LicOrgSolution)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inos_LicOrgSolution);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayOrConfig(rq);
            var q = Db.InosLicOrgSolutions.AsNoTracking().Where(x => x.FlagCurrentUser == "1");
            if (!string.IsNullOrWhiteSpace(rq.WAUserCode))
            {
                var uc = rq.WAUserCode.Trim();
                q = q.Where(x => x.UserCode == uc || x.UserCode == "");
            }
            var list = await q.OrderBy(x => x.SolutionCode).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inos_LicOrgSolution = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(GetCurrentUserSolutions), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> GetAllSolutions(MgRQ_Inos_LicOrgSolution? objRQ_Inos_LicOrgSolution)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inos_LicOrgSolution);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayOrConfig(rq);
            var list = await Db.InosLicOrgSolutions.AsNoTracking().OrderBy(x => x.SolutionCode).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Inos_LicOrgSolution = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(GetAllSolutions), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> GetCurrentUser(MgRQ_InosUser? objRQ_InosUser)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_InosUser);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, authUser) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayOrConfig(rq);
            var explicitCode = !string.IsNullOrWhiteSpace(rq.WAUserCode) ? rq.WAUserCode.Trim()
                             : !string.IsNullOrWhiteSpace(rq.UserCode) ? rq.UserCode.Trim()
                             : null;

            var u = explicitCode != null
                ? await Db.InosUserProfiles.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.UserCode == explicitCode || x.Email == explicitCode))
                : await Db.InosUserProfiles.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.FlagDeleted != "1" && (x.AccessToken == token || x.UserCode == authUser || x.Email == authUser));

            if (u == null)
                throw new MgBizException(MgErr.Ecore_Inos_GetCurrentUser, "Không tìm thấy người dùng Inos hiện tại.");

            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), InosUser = ToRedactedUser(u) }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(GetCurrentUser), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> GetNotifications(MgRQ_Inos_Notification? objRQ_Inos_Notification)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inos_Notification);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayOrConfig(rq);
            var q = Db.InosNotifications.AsNoTracking().AsQueryable();
            if (long.TryParse(string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID, out var nid) && nid > 0)
                q = q.Where(x => x.NetworkId == nid);
            if (!string.IsNullOrWhiteSpace(rq.SolutionCode))
                q = q.Where(x => x.SolutionCode == rq.SolutionCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.Status) && !rq.Status.Trim().Equals("ALL", StringComparison.OrdinalIgnoreCase))
            {
                var st = rq.Status.Trim();
                q = q.Where(x => EF.Functions.Like(x.Status, st));
            }

            int.TryParse(string.IsNullOrWhiteSpace(rq.Ft_RecordStart) ? rq.pageIndex : rq.Ft_RecordStart, out var pageIndex);
            if (!int.TryParse(string.IsNullOrWhiteSpace(rq.Ft_RecordCount) ? rq.pageSize : rq.Ft_RecordCount, out var pageSize) || pageSize <= 0)
                pageSize = 20;
            if (pageIndex < 0) pageIndex = 0;

            var itemCount = await q.CountAsync();
            var unreadCount = await Db.InosNotifications.AsNoTracking().CountAsync(x => x.Status == "Unread");
            var pageCount = pageSize > 0 ? (int)Math.Ceiling(itemCount / (double)pageSize) : 1;
            var list = await q.OrderByDescending(x => x.NotificationId).Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();

            return PascalJson(BuildOkEntry(new
            {
                PageIndex = pageIndex,
                PageSize = pageSize,
                UnreadCount = unreadCount,
                PageCount = pageCount,
                ItemCount = itemCount,
                List = list
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(GetNotifications), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> UpdateNotificationStatus(MgRQ_Inos_Notification? objRQ_Inos_Notification)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Inos_Notification);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayOrConfig(rq);
            if (string.IsNullOrWhiteSpace(rq.notifications))
                throw new MgBizException(MgErr.Inos_UpdateNotificationStatus, "Thiếu danh sách notifications.");

            var items = TryDeserialize<List<MgInosNotificationUpdateItem>>(rq.notifications)
                ?? throw new MgBizException(MgErr.Inos_UpdateNotificationStatus, "Định dạng notifications JSON không hợp lệ.");

            var updated = new List<InosNotification>();
            foreach (var it in items)
            {
                var targetId = it.NotificationId > 0 ? it.NotificationId : it.Id;
                var row = await Db.InosNotifications.FirstOrDefaultAsync(x => x.NotificationId == targetId || x.Id == targetId);
                if (row == null) continue;
                row.Status = string.IsNullOrWhiteSpace(it.Status) ? "Read" : it.Status.Trim();
                updated.Add(row);
            }
            await Db.SaveChangesAsync();

            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), UpdatedCount = updated.Count, List = updated }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(UpdateNotificationStatus), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> GetUserPermissions(MgRQ_OrgUser? objRQ_OrgUser)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_OrgUser);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayOrConfig(rq);
            var q = Db.InosPermissions.AsNoTracking().Where(x => x.FlagActive == "1");
            if (rq.UserId > 0) q = q.Where(x => x.UserId == rq.UserId || x.UserId == 0);
            if (!string.IsNullOrWhiteSpace(rq.Role))
            {
                var r = rq.Role.Trim();
                q = q.Where(x => EF.Functions.Like(x.Role, r));
            }
            var list = await q.OrderBy(x => x.Code).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_InosPermission = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(GetUserPermissions), tid)); }
    }
}
