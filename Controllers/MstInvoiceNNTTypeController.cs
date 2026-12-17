using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstInvoiceNNTTypeController.cs (1 POST action) — Danh mục Loại người nộp thuế hóa đơn (Mst_InvoiceNNTType).
/// Nguồn canonical: MG.MobileGate.Biz.Web/Controllers/MstInvoiceNNTTypeController.cs &amp; Master.cs
/// </summary>
[Authorize(Policy = "ApiMutation")]
public class MstInvoiceNNTTypeController : MgApiControllerBase
{
    private const string CtrlName = "MstInvoiceNNTType";

    public MstInvoiceNNTTypeController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }


    [HttpPost]
    public async Task<IActionResult> WA_Mst_InvoiceNNTType_Get(MgRQ_Mst_InvoiceNNTType? objRQ_Mst_InvoiceNNTType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_InvoiceNNTType);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstInvoiceNNTTypes.AsNoTracking().AsQueryable();

            var code = rq.Mst_InvoiceNNTType?.InvoiceNNTTypeCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.InvoiceNNTTypeCode == code);

            var kwRaw = !string.IsNullOrWhiteSpace(rq.keyword) ? rq.keyword.Trim() : rq.Mst_InvoiceNNTType?.Desc?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
            {
                var kw = $"%{kwRaw}%";
                q = q.Where(x => EF.Functions.Like(x.InvoiceNNTTypeCode, kw) || EF.Functions.Like(x.Desc, kw));
            }

            var flag = rq.Mst_InvoiceNNTType?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.InvoiceNNTTypeCode).Skip(start).Take(count).AsNoTracking().ToListAsync();

            return ServiceSuccess(new MgRT_Mst_InvoiceNNTType
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_InvoiceNNTType = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_InvoiceNNTType(), CtrlName, nameof(WA_Mst_InvoiceNNTType_Get), tid); }
    }
}
