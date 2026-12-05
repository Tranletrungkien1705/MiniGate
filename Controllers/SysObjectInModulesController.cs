using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 SysObjectInModulesController.cs (4 POST actions: Core + RptSv) — Ánh xạ đối tượng trong phân hệ (Sys_ObjectInModules).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/SysObjectInModulesController.cs &amp; System.cs
/// </summary>
public class SysObjectInModulesController : MgApiControllerBase
{
    private const string CtrlName = "SysObjectInModules";

    public SysObjectInModulesController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? moduleCode, string? scope, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;
        var useRptSv = string.Equals(scope, "rptsv", StringComparison.OrdinalIgnoreCase);

        var qry = Db.SysObjectInModules.AsNoTracking().AsQueryable();
        var scopeFlag = useRptSv ? "1" : "0";
        var scopeModCodes = await Db.SysModules.AsNoTracking()
            .Where(m => m.FlagRptSv == scopeFlag)
            .Select(m => m.ModuleCode)
            .ToListAsync();
        if (!string.IsNullOrWhiteSpace(scope))
            qry = qry.Where(x => scopeModCodes.Contains(x.ModuleCode));
        if (!string.IsNullOrWhiteSpace(moduleCode))
            qry = qry.Where(x => x.ModuleCode == moduleCode.Trim());
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.ModuleCode, kw) || EF.Functions.Like(x.ObjectCode, kw));
        }

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.ModuleCode = moduleCode ?? "";
        ViewBag.Scope = useRptSv ? "rptsv" : "core";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Items = await qry.OrderBy(x => x.ModuleCode).ThenBy(x => x.ObjectCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        ViewBag.Modules = await Db.SysModules.AsNoTracking().OrderBy(x => x.ModuleCode).ToListAsync();
        ViewBag.Objects = await Db.SysObjects.AsNoTracking().Where(x => x.FlagActive == "1").OrderBy(x => x.ObjectCode).ToListAsync();
        ViewBag.RptObjects = await Db.RptSvSysObjects.AsNoTracking().Where(x => x.FlagActive == "1").OrderBy(x => x.ObjectCode).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_ObjectInModules_Get(MgRQ_Sys_ObjectInModules? objRQ_Sys_ObjectInModules)
        => await GetAsync(objRQ_Sys_ObjectInModules, flagRptSv: "0", nameof(WA_Sys_ObjectInModules_Get));

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_ObjectInModules_Get(MgRQ_Sys_ObjectInModules? objRQ_Sys_ObjectInModules)
        => await GetAsync(objRQ_Sys_ObjectInModules, flagRptSv: "1", nameof(WA_RptSv_Sys_ObjectInModules_Get));

    [HttpPost]
    public async Task<IActionResult> WA_Sys_ObjectInModules_Save(MgRQ_Sys_ObjectInModules? objRQ_Sys_ObjectInModules)
        => await SaveAsync(objRQ_Sys_ObjectInModules, flagRptSv: "0", nameof(WA_Sys_ObjectInModules_Save));

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_ObjectInModules_Save(MgRQ_Sys_ObjectInModules? objRQ_Sys_ObjectInModules)
        => await SaveAsync(objRQ_Sys_ObjectInModules, flagRptSv: "1", nameof(WA_RptSv_Sys_ObjectInModules_Save));

    private async Task<IActionResult> GetAsync(MgRQ_Sys_ObjectInModules? bound, string flagRptSv, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.SysObjectInModules.AsNoTracking().AsQueryable();

            var modCodesInScope = await Db.SysModules.AsNoTracking()
                .Where(m => m.FlagRptSv == flagRptSv)
                .Select(m => m.ModuleCode)
                .ToListAsync();
            q = q.Where(x => modCodesInScope.Contains(x.ModuleCode));

            var modCode = !string.IsNullOrWhiteSpace(rq.Sys_Modules?.ModuleCode)
                ? rq.Sys_Modules.ModuleCode.Trim()
                : rq.Sys_ObjectInModules?.ModuleCode?.Trim();
            if (!string.IsNullOrWhiteSpace(modCode)) q = q.Where(x => x.ModuleCode == modCode);

            var objCode = rq.Sys_ObjectInModules?.ObjectCode?.Trim();
            if (!string.IsNullOrWhiteSpace(objCode)) q = q.Where(x => x.ObjectCode == objCode);

            if (!string.IsNullOrWhiteSpace(rq.keyword))
            {
                var kw = $"%{rq.keyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.ModuleCode, kw) || EF.Functions.Like(x.ObjectCode, kw));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.ObjectCode).ThenBy(x => x.ModuleCode).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Sys_ObjectInModules
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Sys_ObjectInModules = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_ObjectInModules(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> SaveAsync(MgRQ_Sys_ObjectInModules? bound, string flagRptSv, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var modCode = rq.Sys_Modules?.ModuleCode?.Trim()
                       ?? rq.Sys_ObjectInModules?.ModuleCode?.Trim()
                       ?? rq.Lst_Sys_ObjectInModules?.FirstOrDefault()?.ModuleCode?.Trim()
                       ?? "";
            if (string.IsNullOrWhiteSpace(modCode))
                throw new MgBizException(MgErr.Sys_Modules_NotFound, "Thiếu ModuleCode.");

            var mod = await Db.SysModules.FirstOrDefaultAsync(m => m.ModuleCode == modCode && m.FlagRptSv == flagRptSv)
                ?? throw new MgBizException(MgErr.Sys_Modules_NotFound, $"Không tìm thấy module '{modCode}' (FlagRptSv={flagRptSv}).");

            if (rq.Lst_Sys_ObjectInModules == null)
                throw new MgBizException(MgErr.Sys_ObjectInModules_InputTblDtlNotFound, "Thiếu bảng chi tiết Lst_Sys_ObjectInModules.");

            var objCodes = rq.Lst_Sys_ObjectInModules
                .Where(x => !string.IsNullOrWhiteSpace(x.ObjectCode))
                .Select(x => x.ObjectCode.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var oc in objCodes)
            {
                if (flagRptSv == "1")
                {
                    var obj = await Db.RptSvSysObjects.AsNoTracking().FirstOrDefaultAsync(x => x.ObjectCode == oc);
                    if (obj == null)
                        throw new MgBizException(MgErr.RptSv_Sys_Object_NotFound, $"Không tìm thấy RptSv_Sys_Object '{oc}'.");
                    if (obj.FlagActive != "1")
                        throw new MgBizException(MgErr.RptSv_Sys_Object_FlagActiveNotMatched, $"RptSv_Sys_Object '{oc}' không hoạt động.");
                }
                else
                {
                    var obj = await Db.SysObjects.AsNoTracking().FirstOrDefaultAsync(x => x.ObjectCode == oc);
                    if (obj == null)
                        throw new MgBizException(MgErr.Sys_Object_NotFound, $"Không tìm thấy Sys_Object '{oc}'.");
                    if (obj.FlagActive != "1")
                        throw new MgBizException(MgErr.Sys_Object_FlagActiveNotMatched, $"Sys_Object '{oc}' không hoạt động.");
                }
            }

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var saved = new List<SysObjectInModules>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                var existing = await Db.SysObjectInModules.Where(x => x.ModuleCode == modCode).ToListAsync();
                if (existing.Count > 0)
                    Db.SysObjectInModules.RemoveRange(existing);

                foreach (var oc in objCodes)
                {
                    var row = new SysObjectInModules
                    {
                        ModuleCode = modCode,
                        ObjectCode = oc,
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    Db.SysObjectInModules.Add(row);
                    saved.Add(row);
                }

                mod.LogLUDTimeUTC = now;
                mod.LogLUBy = actor;
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Sys_ObjectInModules
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = saved.Count, MyTotal = saved.Count },
                Lst_Sys_ObjectInModules = saved
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_ObjectInModules(), CtrlName, actionName, tid); }
    }
}
