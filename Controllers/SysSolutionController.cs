using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 SysSolutionController.cs (2 POST actions: Core + RptSv) — Danh mục Giải pháp Hệ thống (Sys_Solution).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/SysSolutionController.cs &amp; System.cs
/// </summary>
public class SysSolutionController : MgApiControllerBase
{
    private const string CtrlName = "SysSolution";

    public SysSolutionController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.SysSolutions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.SolutionCode, kw) || EF.Functions.Like(x.SolutionName, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Items = await qry.OrderBy(x => x.SolutionCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_Solution_Get(MgRQ_Sys_Solution? objRQ_Sys_Solution)
        => await GetSolutionsAsync(objRQ_Sys_Solution, nameof(WA_Sys_Solution_Get));

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_Solution_Get(MgRQ_Sys_Solution? objRQ_Sys_Solution)
        => await GetSolutionsAsync(objRQ_Sys_Solution, nameof(WA_RptSv_Sys_Solution_Get));

    private async Task<IActionResult> GetSolutionsAsync(MgRQ_Sys_Solution? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.SysSolutions.AsNoTracking().AsQueryable();

            var code = rq.Sys_Solution?.SolutionCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.SolutionCode == code);

            var flag = rq.Sys_Solution?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var kwRaw = !string.IsNullOrWhiteSpace(rq.keyword) ? rq.keyword.Trim() : rq.Sys_Solution?.SolutionName?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
            {
                var kw = $"%{kwRaw}%";
                q = q.Where(x => EF.Functions.Like(x.SolutionCode, kw) || EF.Functions.Like(x.SolutionName, kw));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.SolutionCode).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Sys_Solution
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Sys_Solution = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_Solution(), CtrlName, actionName, tid); }
    }
}
