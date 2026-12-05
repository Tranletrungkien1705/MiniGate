using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 RptSvSysAccessController.cs (2 POST actions) — Phân quyền Truy cập Nhóm ReportServer (RptSv_Sys_Access).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/RptSvSysAccessController.cs &amp; RptSv.System.cs
/// </summary>
public class RptSvSysAccessController : MgApiControllerBase
{
    private const string CtrlName = "RptSvSysAccess";

    public RptSvSysAccessController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? groupCode, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.RptSvSysAccesses.AsNoTracking().AsQueryable();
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
        ViewBag.Groups = await Db.RptSvSysGroups.AsNoTracking().OrderBy(x => x.GroupCode).ToListAsync();
        ViewBag.Objects = await Db.RptSvSysObjects.AsNoTracking().Where(x => x.FlagActive == "1").OrderBy(x => x.ObjectCode).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_Access_Get(MgRQ_RptSv_Sys_Access? objRQ_RptSv_Sys_Access)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Sys_Access);
        if (!string.IsNullOrWhiteSpace(rq.rptSvSysGroup) && rq.RptSv_Sys_Group == null) rq.RptSv_Sys_Group = TryDeserialize<RptSvSysGroup>(rq.rptSvSysGroup);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.RptSvSysAccesses.AsNoTracking().AsQueryable();

            var gcode = rq.RptSv_Sys_Group?.GroupCode?.Trim() ?? rq.RptSv_Sys_Access?.GroupCode?.Trim();
            if (!string.IsNullOrWhiteSpace(gcode)) q = q.Where(x => x.GroupCode == gcode);

            var ocode = rq.RptSv_Sys_Access?.ObjectCode?.Trim();
            if (!string.IsNullOrWhiteSpace(ocode)) q = q.Where(x => x.ObjectCode == ocode);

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
                var objMap = await Db.RptSvSysObjects.AsNoTracking()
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

            return ServiceSuccess(new MgRT_RptSv_Sys_Access
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_RptSv_Sys_Access = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Sys_Access(), CtrlName, nameof(WA_RptSv_Sys_Access_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_Access_Save(MgRQ_RptSv_Sys_Access? objRQ_RptSv_Sys_Access)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Sys_Access);
        if (!string.IsNullOrWhiteSpace(rq.rptSvSysGroup) && rq.RptSv_Sys_Group == null) rq.RptSv_Sys_Group = TryDeserialize<RptSvSysGroup>(rq.rptSvSysGroup);
        if (!string.IsNullOrWhiteSpace(rq.rptSvSysAccess) && rq.Lst_RptSv_Sys_Access == null) rq.Lst_RptSv_Sys_Access = TryDeserialize<List<RptSvSysAccess>>(rq.rptSvSysAccess);

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var gcode = rq.RptSv_Sys_Group?.GroupCode?.Trim()
                     ?? rq.RptSv_Sys_Access?.GroupCode?.Trim()
                     ?? rq.Lst_RptSv_Sys_Access?.FirstOrDefault()?.GroupCode?.Trim()
                     ?? "";
            if (string.IsNullOrWhiteSpace(gcode))
                throw new MgBizException(MgErr.RptSv_Sys_Group_NotFound, "Thiếu mã GroupCode.");

            var grp = await Db.RptSvSysGroups.FirstOrDefaultAsync(x => x.GroupCode == gcode)
                ?? throw new MgBizException(MgErr.RptSv_Sys_Group_NotFound, $"Không tìm thấy nhóm ReportServer '{gcode}'.");

            if (rq.Lst_RptSv_Sys_Access == null)
                throw new MgBizException(MgErr.RptSv_Sys_Access_InputTblDtlNotFound, "Thiếu bảng chi tiết Lst_RptSv_Sys_Access.");

            var objCodes = rq.Lst_RptSv_Sys_Access
                .Where(x => !string.IsNullOrWhiteSpace(x.ObjectCode))
                .Select(x => x.ObjectCode.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var objMap = new Dictionary<string, RptSvSysObject>(StringComparer.OrdinalIgnoreCase);
            foreach (var oc in objCodes)
            {
                var obj = await Db.RptSvSysObjects.AsNoTracking().FirstOrDefaultAsync(o => o.ObjectCode == oc);
                if (obj == null)
                    throw new MgBizException(MgErr.RptSv_Sys_Object_NotFound, $"Không tìm thấy đối tượng ReportServer '{oc}'.");
                if (obj.FlagActive != "1")
                    throw new MgBizException(MgErr.RptSv_Sys_Object_FlagActiveNotMatched, $"Đối tượng ReportServer '{oc}' không hoạt động.");
                objMap[oc] = obj;
            }

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var saved = new List<RptSvSysAccess>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                var existing = await Db.RptSvSysAccesses.Where(x => x.GroupCode == gcode).ToListAsync();
                if (existing.Count > 0)
                    Db.RptSvSysAccesses.RemoveRange(existing);

                foreach (var oc in objCodes)
                {
                    var obj = objMap[oc];
                    var row = new RptSvSysAccess
                    {
                        GroupCode = gcode,
                        ObjectCode = oc,
                        so_ObjectCode = obj.ObjectCode,
                        so_ObjectName = obj.ObjectName,
                        so_ServiceCode = obj.ServiceCode,
                        so_ObjectType = obj.ObjectType,
                        so_FlagExecModal = obj.FlagExecModal,
                        so_FlagActive = obj.FlagActive,
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    Db.RptSvSysAccesses.Add(row);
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

            return ServiceSuccess(new MgRT_RptSv_Sys_Access
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = saved.Count, MyTotal = saved.Count },
                Lst_RptSv_Sys_Access = saved
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Sys_Access(), CtrlName, nameof(WA_RptSv_Sys_Access_Save), tid); }
    }
}
