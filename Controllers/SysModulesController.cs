using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% SysModulesController.cs (8 POST actions) — Quản lý Module Hệ thống & Module ReportServer.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/SysModulesController.cs
/// </summary>
public class SysModulesController : MgApiControllerBase
{
    private const string CtrlName = "SysModules";

    public SysModulesController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    // ========================================================================
    // Razor Admin UI (/SysModules)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagRptSv)
    {
        var qry = Db.SysModules.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.ModuleCode, kw) || EF.Functions.Like(x.ModuleName, kw) || EF.Functions.Like(x.SolutionCode, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagRptSv))
            qry = qry.Where(x => x.FlagRptSv == flagRptSv.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.FlagRptSv = flagRptSv ?? "";
        ViewBag.Modules = await qry.OrderBy(x => x.FlagRptSv).ThenBy(x => x.ModuleCode).ToListAsync();
        ViewBag.Solutions = await Db.SysSolutions.AsNoTracking().OrderBy(x => x.SolutionCode).ToListAsync();
        return View();
    }

    // ========================================================================
    // 1-4. Core Sys_Modules (Get / Create / Update / Delete)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Sys_Modules_Get(MgRQ_Sys_Modules? objRQ_Sys_Modules)
        => await GetModulesAsync(objRQ_Sys_Modules, flagRptSv: "0", nameof(WA_Sys_Modules_Get));

    [HttpPost]
    public async Task<IActionResult> WA_Sys_Modules_Create(MgRQ_Sys_Modules? objRQ_Sys_Modules)
        => await CreateModuleAsync(objRQ_Sys_Modules, flagRptSv: "0", MgErr.Sys_Modules_Create, nameof(WA_Sys_Modules_Create));

    [HttpPost]
    public async Task<IActionResult> WA_Sys_Modules_Update(MgRQ_Sys_Modules? objRQ_Sys_Modules)
        => await UpdateModuleAsync(objRQ_Sys_Modules, flagRptSv: "0", MgErr.Sys_Modules_Update, nameof(WA_Sys_Modules_Update));

    [HttpPost]
    public async Task<IActionResult> WA_Sys_Modules_Delete(MgRQ_Sys_Modules? objRQ_Sys_Modules)
        => await DeleteModuleAsync(objRQ_Sys_Modules, flagRptSv: "0", MgErr.Sys_Modules_Delete, nameof(WA_Sys_Modules_Delete));

    // ========================================================================
    // 5-8. ReportServer Sys_Modules (Get / Create / Update / Delete)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_Modules_Get(MgRQ_Sys_Modules? objRQ_Sys_Modules)
        => await GetModulesAsync(objRQ_Sys_Modules, flagRptSv: "1", nameof(WA_RptSv_Sys_Modules_Get));

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_Modules_Create(MgRQ_Sys_Modules? objRQ_Sys_Modules)
        => await CreateModuleAsync(objRQ_Sys_Modules, flagRptSv: "1", MgErr.RptSv_Sys_Modules_Create, nameof(WA_RptSv_Sys_Modules_Create));

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_Modules_Update(MgRQ_Sys_Modules? objRQ_Sys_Modules)
        => await UpdateModuleAsync(objRQ_Sys_Modules, flagRptSv: "1", MgErr.RptSv_Sys_Modules_Update, nameof(WA_RptSv_Sys_Modules_Update));

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_Modules_Delete(MgRQ_Sys_Modules? objRQ_Sys_Modules)
        => await DeleteModuleAsync(objRQ_Sys_Modules, flagRptSv: "1", MgErr.RptSv_Sys_Modules_Delete, nameof(WA_RptSv_Sys_Modules_Delete));

    private async Task<IActionResult> GetModulesAsync(MgRQ_Sys_Modules? bound, string flagRptSv, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.SysModules.AsNoTracking().Where(x => x.FlagRptSv == flagRptSv);
            if (!string.IsNullOrWhiteSpace(rq.Sys_Modules?.ModuleCode))
                q = q.Where(x => x.ModuleCode == rq.Sys_Modules.ModuleCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.Sys_Modules?.SolutionCode))
                q = q.Where(x => x.SolutionCode == rq.Sys_Modules.SolutionCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.Sys_Modules?.FlagActive))
                q = q.Where(x => x.FlagActive == rq.Sys_Modules.FlagActive.Trim());

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.ModuleCode).Skip(start).Take(count).ToListAsync();
            return ServiceSuccess(new MgRT_Sys_Modules
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Sys_Modules = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_Modules(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> CreateModuleAsync(MgRQ_Sys_Modules? bound, string flagRptSv, string errCode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (_, netId, _, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var inp = rq.Sys_Modules ?? throw new MgBizException(errCode, "Thiếu đối tượng Sys_Modules.");
            var code = inp.ModuleCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(errCode, "Thiếu ModuleCode.");
            if (await Db.SysModules.AnyAsync(x => x.ModuleCode == code && x.FlagRptSv == flagRptSv))
                throw new MgBizException(errCode, $"Module '{code}' đã tồn tại.");

            var solCode = inp.SolutionCode?.Trim() ?? "QINVOICE";
            var sol = await Db.SysSolutions.AsNoTracking().FirstOrDefaultAsync(x => x.SolutionCode == solCode);
            var now = NowUtcStr();
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var entity = new SysModules
            {
                ModuleCode = code,
                NetworkID = string.IsNullOrWhiteSpace(inp.NetworkID) ? (rq.NetworkID ?? netId) : inp.NetworkID.Trim(),
                SolutionCode = solCode,
                ModuleName = inp.ModuleName ?? code,
                Description = inp.Description ?? "",
                QtyInvoice = inp.QtyInvoice ?? 0,
                ValCapacity = inp.ValCapacity ?? 0,
                FlagActive = string.IsNullOrWhiteSpace(inp.FlagActive) ? "1" : inp.FlagActive,
                FlagRptSv = flagRptSv,
                ss_SolutionCode = solCode,
                ss_SolutionName = inp.ss_SolutionName ?? sol?.SolutionName ?? solCode,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            Db.SysModules.Add(entity);
            await Db.SaveChangesAsync();
            return ServiceSuccess(new MgRT_Sys_Modules { c_K_DT_Sys = BuildSysInfo(tid), Lst_Sys_Modules = new List<SysModules> { entity } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_Modules(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> UpdateModuleAsync(MgRQ_Sys_Modules? bound, string flagRptSv, string errCode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var inp = rq.Sys_Modules ?? throw new MgBizException(errCode, "Thiếu đối tượng Sys_Modules.");
            var code = inp.ModuleCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(errCode, "Thiếu ModuleCode cần cập nhật.");

            var mod = await Db.SysModules.FirstOrDefaultAsync(x => x.ModuleCode == code && x.FlagRptSv == flagRptSv)
                ?? throw new MgBizException(errCode, $"Không tìm thấy module '{code}'.");

            if (inp.ModuleName != null) mod.ModuleName = inp.ModuleName;
            if (inp.Description != null) mod.Description = inp.Description;
            if (inp.SolutionCode != null) { mod.SolutionCode = inp.SolutionCode; mod.ss_SolutionCode = inp.SolutionCode; }
            if (inp.QtyInvoice.HasValue) mod.QtyInvoice = inp.QtyInvoice.Value;
            if (inp.ValCapacity.HasValue) mod.ValCapacity = inp.ValCapacity.Value;
            if (inp.FlagActive != null) mod.FlagActive = inp.FlagActive;
            if (inp.ss_SolutionName != null) mod.ss_SolutionName = inp.ss_SolutionName;

            mod.LogLUDTimeUTC = NowUtcStr();
            mod.LogLUBy = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            await Db.SaveChangesAsync();
            return ServiceSuccess(new MgRT_Sys_Modules { c_K_DT_Sys = BuildSysInfo(tid), Lst_Sys_Modules = new List<SysModules> { mod } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_Modules(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> DeleteModuleAsync(MgRQ_Sys_Modules? bound, string flagRptSv, string errCode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = rq.Sys_Modules?.ModuleCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(errCode, "Thiếu ModuleCode cần xóa.");

            var mod = await Db.SysModules.FirstOrDefaultAsync(x => x.ModuleCode == code && x.FlagRptSv == flagRptSv)
                ?? throw new MgBizException(errCode, $"Không tìm thấy module '{code}'.");

            mod.FlagActive = "0";
            mod.LogLUDTimeUTC = NowUtcStr();
            mod.LogLUBy = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            await Db.SaveChangesAsync();
            return ServiceSuccess(new MgRT_Sys_Modules { c_K_DT_Sys = BuildSysInfo(tid), Lst_Sys_Modules = new List<SysModules> { mod } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_Modules(), CtrlName, actionName, tid); }
    }
}
