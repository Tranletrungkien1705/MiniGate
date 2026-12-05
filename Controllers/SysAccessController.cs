using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 SysAccessController.cs (2 POST actions) — Phân quyền Truy cập Nhóm (Sys_Access).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/SysAccessController.cs &amp; System.cs
/// </summary>
public class SysAccessController : MgApiControllerBase
{
    private const string CtrlName = "SysAccess";

    public SysAccessController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? groupCode, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.SysAccesses.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(groupCode))
            qry = qry.Where(x => x.GroupCode == groupCode.Trim());
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.GroupCode, kw)
                              || EF.Functions.Like(x.ObjectCode, kw)
                              || EF.Functions.Like(x.so_ObjectName, kw));
        }

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.GroupCode = groupCode ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Items = await qry.OrderBy(x => x.GroupCode).ThenBy(x => x.ObjectCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        ViewBag.Groups = await Db.SysGroups.AsNoTracking().OrderBy(x => x.GroupCode).ToListAsync();
        ViewBag.Objects = await Db.SysObjects.AsNoTracking().Where(x => x.FlagActive == "1").OrderBy(x => x.ObjectCode).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_Access_Get(MgRQ_Sys_Access? objRQ_Sys_Access)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_Access);
        if (!string.IsNullOrWhiteSpace(rq.sysGroup) && rq.Sys_Group == null) rq.Sys_Group = TryDeserialize<SysGroup>(rq.sysGroup);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.SysAccesses.AsNoTracking().AsQueryable();

            var gcode = rq.Sys_Group?.GroupCode?.Trim() ?? rq.Sys_Access?.GroupCode?.Trim();
            if (!string.IsNullOrWhiteSpace(gcode)) q = q.Where(x => x.GroupCode == gcode);

            var ocode = rq.Sys_Access?.ObjectCode?.Trim();
            if (!string.IsNullOrWhiteSpace(ocode)) q = q.Where(x => x.ObjectCode == ocode);

            var orgIdFilter = rq.Sys_Access?.OrgID?.Trim();
            if (!string.IsNullOrWhiteSpace(orgIdFilter)) q = q.Where(x => x.OrgID == orgIdFilter);

            if (!string.IsNullOrWhiteSpace(rq.keyword))
            {
                var kw = $"%{rq.keyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.GroupCode, kw)
                              || EF.Functions.Like(x.ObjectCode, kw)
                              || EF.Functions.Like(x.so_ObjectName, kw));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.GroupCode).ThenBy(x => x.ObjectCode).Skip(start).Take(count).ToListAsync();

            if (list.Count > 0)
            {
                var objCodes = list.Select(x => x.ObjectCode).Distinct().ToList();
                var objMap = await Db.SysObjects.AsNoTracking()
                    .Where(o => objCodes.Contains(o.ObjectCode))
                    .ToDictionaryAsync(o => o.ObjectCode, StringComparer.OrdinalIgnoreCase);

                foreach (var a in list)
                {
                    if (objMap.TryGetValue(a.ObjectCode, out var o))
                    {
                        a.so_ObjectCode = o.ObjectCode;
                        a.so_ObjectName = o.ObjectName;
                        a.so_ServiceCode = o.ServiceCode;
                        a.so_ObjectType = o.ObjectType;
                        a.so_FlagExecModal = o.FlagExecModal;
                        a.so_FlagActive = o.FlagActive;
                    }
                }
            }

            return ServiceSuccess(new MgRT_Sys_Access
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Sys_Access = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_Access(), CtrlName, nameof(WA_Sys_Access_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_Access_Save(MgRQ_Sys_Access? objRQ_Sys_Access)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_Access);
        if (!string.IsNullOrWhiteSpace(rq.sysGroup)) rq.Sys_Group = TryDeserialize<SysGroup>(rq.sysGroup);
        if (!string.IsNullOrWhiteSpace(rq.sysAccess)) rq.Lst_Sys_Access = TryDeserialize<List<SysAccess>>(rq.sysAccess);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var gcode = rq.Sys_Group?.GroupCode?.Trim()
                     ?? rq.Sys_Access?.GroupCode?.Trim()
                     ?? rq.Lst_Sys_Access?.FirstOrDefault()?.GroupCode?.Trim()
                     ?? "";
            if (string.IsNullOrWhiteSpace(gcode))
                throw new MgBizException(MgErr.Sys_Group_NotFound, "Thiếu mã GroupCode.");

            var grp = await Db.SysGroups.FirstOrDefaultAsync(x => x.GroupCode == gcode)
                ?? throw new MgBizException(MgErr.Sys_Group_NotFound, $"Không tìm thấy nhóm '{gcode}'.");

            if (rq.Lst_Sys_Access == null)
                throw new MgBizException(MgErr.Sys_Access_InputTblDtlNotFound, "Thiếu bảng chi tiết Lst_Sys_Access.");

            var objCodes = rq.Lst_Sys_Access
                .Where(x => !string.IsNullOrWhiteSpace(x.ObjectCode))
                .Select(x => x.ObjectCode.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var objMap = new Dictionary<string, SysObject>(StringComparer.OrdinalIgnoreCase);
            foreach (var oc in objCodes)
            {
                var obj = await Db.SysObjects.AsNoTracking().FirstOrDefaultAsync(o => o.ObjectCode == oc);
                if (obj == null)
                    throw new MgBizException(MgErr.Sys_Object_NotFound, $"Không tìm thấy đối tượng '{oc}'.");
                if (obj.FlagActive != "1")
                    throw new MgBizException(MgErr.Sys_Object_FlagActiveNotMatched, $"Đối tượng '{oc}' không hoạt động.");
                objMap[oc] = obj;
            }

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var effOrg = string.IsNullOrWhiteSpace(rq.OrgID) ? orgId : rq.OrgID.Trim();
            var saved = new List<SysAccess>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                var existing = await Db.SysAccesses.Where(x => x.GroupCode == gcode).ToListAsync();
                if (existing.Count > 0)
                    Db.SysAccesses.RemoveRange(existing);

                foreach (var oc in objCodes)
                {
                    var obj = objMap[oc];
                    var row = new SysAccess
                    {
                        GroupCode = gcode,
                        ObjectCode = oc,
                        OrgID = effOrg,
                        LogLUDTimeUTC = now,
                        LogLUBy = actor,
                        so_ObjectCode = obj.ObjectCode,
                        so_ObjectName = obj.ObjectName,
                        so_ServiceCode = obj.ServiceCode,
                        so_ObjectType = obj.ObjectType,
                        so_FlagExecModal = obj.FlagExecModal,
                        so_FlagActive = obj.FlagActive
                    };
                    Db.SysAccesses.Add(row);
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

            return ServiceSuccess(new MgRT_Sys_Access
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = saved.Count, MyTotal = saved.Count },
                Lst_Sys_Access = saved
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_Access(), CtrlName, nameof(WA_Sys_Access_Save), tid); }
    }
}
