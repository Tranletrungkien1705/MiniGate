using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstInvoiceTypeController.cs (2 POST actions: Core + RptSv) — Danh mục Loại hóa đơn (Mst_InvoiceType).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MstInvoiceTypeController.cs &amp; Master.cs &amp; ReportServer.cs
/// </summary>
public class MstInvoiceTypeController : MgApiControllerBase
{
    private const string CtrlName = "MstInvoiceType";

    public MstInvoiceTypeController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, string? ttType, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.MstInvoiceTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.InvoiceType, kw) || EF.Functions.Like(x.InvoiceTypeName, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());
        if (!string.IsNullOrWhiteSpace(ttType))
            qry = qry.Where(x => x.TTType == ttType.Trim());

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.TTType = ttType ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Items = await qry.OrderBy(x => x.InvoiceType).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public Task<IActionResult> WA_Mst_InvoiceType_Get(MgRQ_Mst_InvoiceType? objRQ_Mst_InvoiceType)
        => GetInvoiceTypesAsync(objRQ_Mst_InvoiceType, nameof(WA_Mst_InvoiceType_Get));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_InvoiceType_Get(MgRQ_Mst_InvoiceType? objRQ_Mst_InvoiceType)
        => GetInvoiceTypesAsync(objRQ_Mst_InvoiceType, nameof(WA_RptSv_Mst_InvoiceType_Get));

    private async Task<IActionResult> GetInvoiceTypesAsync(MgRQ_Mst_InvoiceType? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstInvoiceTypes.AsNoTracking().AsQueryable();

            var code = rq.Mst_InvoiceType?.InvoiceType?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.InvoiceType == code);

            var ttType = rq.Mst_InvoiceType?.TTType?.Trim();
            if (!string.IsNullOrWhiteSpace(ttType)) q = q.Where(x => x.TTType == ttType);

            var kwRaw = !string.IsNullOrWhiteSpace(rq.keyword) ? rq.keyword.Trim() : rq.Mst_InvoiceType?.InvoiceTypeName?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
            {
                var kw = $"%{kwRaw}%";
                q = q.Where(x => EF.Functions.Like(x.InvoiceType, kw) || EF.Functions.Like(x.InvoiceTypeName, kw));
            }

            var flag = rq.Mst_InvoiceType?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.InvoiceType).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Mst_InvoiceType
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_InvoiceType = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_InvoiceType(), CtrlName, actionName, tid); }
    }
}
