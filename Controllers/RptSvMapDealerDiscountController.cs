using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 RptSvMapDealerDiscountController.cs (1 POST action) — Ánh xạ mã giảm giá đại lý ReportServer (Map_DealerDiscount).
/// Nguồn canonical: MG.MobileGate.Biz.Web/Controllers/RptSvMapDealerDiscountController.cs &amp; ReportServer.cs
/// </summary>
[Authorize(Policy = "ApiMutation")]
public class RptSvMapDealerDiscountController : MgApiControllerBase
{
    private const string CtrlName = "RptSvMapDealerDiscount";

    public RptSvMapDealerDiscountController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }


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
            var list = await q.OrderBy(x => x.DLCode).ThenBy(x => x.DiscountCode).Skip(start).Take(count).AsNoTracking().ToListAsync();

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
