using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 RptSvMapDealerDiscountController.cs (1 POST action) — Ánh xạ mã giảm giá đại lý ReportServer (Map_DealerDiscount).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/RptSvMapDealerDiscountController.cs &amp; ReportServer.cs
/// </summary>
public class RptSvMapDealerDiscountController : MgApiControllerBase
{
    private const string CtrlName = "RptSvMapDealerDiscount";

    public RptSvMapDealerDiscountController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.MapDealerDiscounts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.DLCode, kw) || EF.Functions.Like(x.DiscountCode, kw));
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
        ViewBag.Items = await qry.OrderBy(x => x.DLCode).ThenBy(x => x.DiscountCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Map_DealerDiscount_Get(MgRQ_Map_DealerDiscount? objRQ_Map_DealerDiscount)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Map_DealerDiscount);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MapDealerDiscounts.AsNoTracking().AsQueryable();

            var dl = rq.Map_DealerDiscount?.DLCode?.Trim();
            if (!string.IsNullOrWhiteSpace(dl)) q = q.Where(x => EF.Functions.Like(x.DLCode, $"%{dl}%"));

            var dc = rq.Map_DealerDiscount?.DiscountCode?.Trim();
            if (!string.IsNullOrWhiteSpace(dc)) q = q.Where(x => EF.Functions.Like(x.DiscountCode, $"%{dc}%"));

            var flag = rq.Map_DealerDiscount?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag) && (string.IsNullOrWhiteSpace(dl) && string.IsNullOrWhiteSpace(dc) || flag != "1"))
                q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.DLCode).ThenBy(x => x.DiscountCode).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Map_DealerDiscount
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Map_DealerDiscount = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Map_DealerDiscount(), CtrlName, nameof(WA_RptSv_Map_DealerDiscount_Get), tid); }
    }
}
