using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstPaymentMethodsController.cs (2 POST actions: Core + RptSv) — Danh mục Phương thức thanh toán (Mst_PaymentMethods).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MstPaymentMethodsController.cs &amp; Master.cs &amp; ReportServer.cs
/// </summary>
public class MstPaymentMethodsController : MgApiControllerBase
{
    private const string CtrlName = "MstPaymentMethods";

    public MstPaymentMethodsController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.MstPaymentMethods.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.PaymentMethodCode, kw) || EF.Functions.Like(x.PaymentMethodName, kw));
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
        ViewBag.Items = await qry.OrderBy(x => x.PaymentMethodCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public Task<IActionResult> WA_Mst_PaymentMethods_Get(MgRQ_Mst_PaymentMethods? objRQ_Mst_PaymentMethods)
        => GetPaymentMethodsAsync(objRQ_Mst_PaymentMethods, nameof(WA_Mst_PaymentMethods_Get));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_PaymentMethods_Get(MgRQ_Mst_PaymentMethods? objRQ_Mst_PaymentMethods)
        => GetPaymentMethodsAsync(objRQ_Mst_PaymentMethods, nameof(WA_RptSv_Mst_PaymentMethods_Get));

    private async Task<IActionResult> GetPaymentMethodsAsync(MgRQ_Mst_PaymentMethods? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstPaymentMethods.AsNoTracking().AsQueryable();

            var code = rq.Mst_PaymentMethods?.PaymentMethodCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.PaymentMethodCode == code);

            var kwRaw = !string.IsNullOrWhiteSpace(rq.keyword) ? rq.keyword.Trim() : rq.Mst_PaymentMethods?.PaymentMethodName?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
            {
                var kw = $"%{kwRaw}%";
                q = q.Where(x => EF.Functions.Like(x.PaymentMethodCode, kw) || EF.Functions.Like(x.PaymentMethodName, kw));
            }

            var flag = rq.Mst_PaymentMethods?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.PaymentMethodCode).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Mst_PaymentMethods
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_PaymentMethods = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_PaymentMethods(), CtrlName, actionName, tid); }
    }
}
