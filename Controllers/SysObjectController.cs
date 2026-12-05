using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 SysObjectController.cs (2 POST actions: Core + RptSv) — Đối tượng phân quyền (Sys_Object &amp; RptSv_Sys_Object).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/SysObjectController.cs &amp; System.cs &amp; RptSv.System.cs
/// </summary>
public class SysObjectController : MgApiControllerBase
{
    private const string CtrlName = "SysObject";

    public SysObjectController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, string? scope, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;
        var useRptSv = string.Equals(scope, "rptsv", StringComparison.OrdinalIgnoreCase);

        if (useRptSv)
        {
            var qry = Db.RptSvSysObjects.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = $"%{q.Trim()}%";
                qry = qry.Where(x => EF.Functions.Like(x.ObjectCode, kw)
                                  || EF.Functions.Like(x.ObjectName, kw)
                                  || EF.Functions.Like(x.ServiceCode, kw));
            }
            if (!string.IsNullOrWhiteSpace(flagActive))
                qry = qry.Where(x => x.FlagActive == flagActive.Trim());

            var total = await qry.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            if (page > totalPages) page = totalPages;

            ViewBag.RptItems = await qry.OrderBy(x => x.ObjectCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            ViewBag.CoreItems = new List<SysObject>();
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalCount = total;
        }
        else
        {
            var qry = Db.SysObjects.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = $"%{q.Trim()}%";
                qry = qry.Where(x => EF.Functions.Like(x.ObjectCode, kw)
                                  || EF.Functions.Like(x.ObjectName, kw)
                                  || EF.Functions.Like(x.ServiceCode, kw));
            }
            if (!string.IsNullOrWhiteSpace(flagActive))
                qry = qry.Where(x => x.FlagActive == flagActive.Trim());

            var total = await qry.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            if (page > totalPages) page = totalPages;

            ViewBag.CoreItems = await qry.OrderBy(x => x.ObjectCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            ViewBag.RptItems = new List<RptSvSysObject>();
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalCount = total;
        }

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Scope = useRptSv ? "rptsv" : "core";
        ViewBag.Page = page;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_Object_Get(MgRQ_Sys_Object? objRQ_Sys_Object)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_Object);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.SysObjects.AsNoTracking().AsQueryable();

            var code = rq.Sys_Object?.ObjectCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.ObjectCode == code);

            var svc = rq.Sys_Object?.ServiceCode?.Trim();
            if (!string.IsNullOrWhiteSpace(svc)) q = q.Where(x => x.ServiceCode == svc);

            var objType = rq.Sys_Object?.ObjectType?.Trim();
            if (!string.IsNullOrWhiteSpace(objType)) q = q.Where(x => x.ObjectType == objType);

            var flag = rq.Sys_Object?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var kwRaw = !string.IsNullOrWhiteSpace(rq.keyword) ? rq.keyword.Trim() : rq.Sys_Object?.ObjectName?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
            {
                var kw = $"%{kwRaw}%";
                q = q.Where(x => EF.Functions.Like(x.ObjectCode, kw) || EF.Functions.Like(x.ObjectName, kw));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.ObjectCode).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Sys_Object
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Sys_Object = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Sys_Object(), CtrlName, nameof(WA_Sys_Object_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Sys_Object_Get(MgRQ_RptSv_Sys_Object? objRQ_RptSv_Sys_Object)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Sys_Object);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.RptSvSysObjects.AsNoTracking().AsQueryable();

            var code = rq.RptSv_Sys_Object?.ObjectCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.ObjectCode == code);

            var svc = rq.RptSv_Sys_Object?.ServiceCode?.Trim();
            if (!string.IsNullOrWhiteSpace(svc)) q = q.Where(x => x.ServiceCode == svc);

            var objType = rq.RptSv_Sys_Object?.ObjectType?.Trim();
            if (!string.IsNullOrWhiteSpace(objType)) q = q.Where(x => x.ObjectType == objType);

            var flag = rq.RptSv_Sys_Object?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var kwRaw = !string.IsNullOrWhiteSpace(rq.keyword) ? rq.keyword.Trim() : rq.RptSv_Sys_Object?.ObjectName?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
            {
                var kw = $"%{kwRaw}%";
                q = q.Where(x => EF.Functions.Like(x.ObjectCode, kw) || EF.Functions.Like(x.ObjectName, kw));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.ObjectCode).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_RptSv_Sys_Object
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_RptSv_Sys_Object = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Sys_Object(), CtrlName, nameof(WA_RptSv_Sys_Object_Get), tid); }
    }
}
