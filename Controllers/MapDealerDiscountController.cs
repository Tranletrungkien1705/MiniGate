using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MapDealerDiscountController.cs (1 POST action) — Ánh xạ mã giảm giá đại lý.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MapDealerDiscountController.cs
/// </summary>
public class MapDealerDiscountController : MgApiControllerBase
{
    private const string CtrlName = "MapDealerDiscount";

    public MapDealerDiscountController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive)
    {
        var qry = Db.MapDealerDiscounts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.DLCode, kw) || EF.Functions.Like(x.DiscountCode, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Items = await qry.OrderBy(x => x.DLCode).ThenBy(x => x.DiscountCode).Take(100).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Map_DealerDiscount_Get(MgRQ_Map_DealerDiscount? objRQ_Map_DealerDiscount)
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
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.DLCode).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Map_DealerDiscount
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Map_DealerDiscount = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Map_DealerDiscount(), CtrlName, nameof(WA_Map_DealerDiscount_Get), tid); }
    }
}
