using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 RptSvRptInvoiceSummary01Controller.cs (2 POST actions) — Lưu &amp; Tra cứu Tổng hợp sử dụng hóa đơn ReportServer.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/RptSvRptInvoiceSummary01Controller.cs &amp; ReportServer.cs
/// </summary>
public class RptSvRptInvoiceSummary01Controller : MgApiControllerBase
{
    private const string CtrlName = "RptSvRptInvoiceSummary01";

    public RptSvRptInvoiceSummary01Controller(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? month, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.RptSvRptInvoiceSummary01s.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = Wave12Helper.EscapeLikePattern(q);
            qry = qry.Where(x => EF.Functions.Like(x.MST, pat, "\\")
                              || EF.Functions.Like(x.NNTFullName, pat, "\\")
                              || EF.Functions.Like(x.FormNo, pat, "\\")
                              || EF.Functions.Like(x.Sign, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(month))
            qry = qry.Where(x => x.Month == month.Trim());

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.Month = month ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Items = await qry.OrderByDescending(x => x.Month).ThenBy(x => x.MST).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Rpt_InvoiceSummary_01_Add(MgRQ_RptSv_Rpt_InvoiceSummary_01? objRQ_RptSv_Rpt_InvoiceSummary_01)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Rpt_InvoiceSummary_01);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var it = rq.RptSv_Rpt_InvoiceSummary_01
                ?? throw new MgBizException(MgErrW12.WAS_RptSv_Rpt_InvoiceSummary_01_Add, "Thiếu dữ liệu RptSv_Rpt_InvoiceSummary_01.");

            var month = it.Month?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(month))
                throw new MgBizException(MgErrW12.RptSv_Rpt_InvoiceSummary_01_Add_InvalidMonth, "Thiếu tháng báo cáo (Month).");
            var mst = it.MST?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(mst))
                throw new MgBizException(MgErrW12.RptSv_Rpt_InvoiceSummary_01_Add_InvalidMST, "Thiếu mã số thuế (MST).");
            var formNo = it.FormNo?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(formNo))
                throw new MgBizException(MgErrW12.RptSv_Rpt_InvoiceSummary_01_Add_InvalidFormNo, "Thiếu mẫu số (FormNo).");
            var sign = it.Sign?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(sign))
                throw new MgBizException(MgErrW12.RptSv_Rpt_InvoiceSummary_01_Add_InvalidSign, "Thiếu ký hiệu (Sign).");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();

            RptSvRptInvoiceSummary01 entity;
            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                if (await Db.RptSvRptInvoiceSummary01s.AnyAsync(x => x.Month == month && x.MST == mst && x.FormNo == formNo && x.Sign == sign))
                    throw new MgBizException(MgErrW12.RptSv_Rpt_InvoiceSummary_01_CheckDB_MonthExist, $"Báo cáo tháng '{month}' cho '{mst}/{formNo}/{sign}' đã tồn tại.");

                entity = new RptSvRptInvoiceSummary01
                {
                    Month = month,
                    MST = mst,
                    FormNo = formNo,
                    Sign = sign,
                    InvoiceType = it.InvoiceType?.Trim() ?? "",
                    NNTFullName = it.NNTFullName?.Trim() ?? "",
                    NNTAddress = it.NNTAddress?.Trim() ?? "",
                    StartInvoiceNo = it.StartInvoiceNo,
                    EndInvoiceNo = it.EndInvoiceNo,
                    TotalIssued = it.TotalIssued > 0 ? it.TotalIssued : Math.Max(0, it.EndInvoiceNo - it.StartInvoiceNo + 1),
                    InvoiceNoFrom = it.InvoiceNoFrom?.Trim() ?? "",
                    InvoiceNoTo = it.InvoiceNoTo?.Trim() ?? "",
                    InvoiceTotal = it.InvoiceTotal,
                    TotalUsed = it.TotalUsed,
                    TotalDel = it.TotalDel,
                    ListInvoiceNoDel = it.ListInvoiceNoDel?.Trim() ?? "",
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                };
                Db.RptSvRptInvoiceSummary01s.Add(entity);
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                throw;
            }

            return ServiceSuccess(new MgRT_RptSv_Rpt_InvoiceSummary_01
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_RptSv_Rpt_InvoiceSummary_01 = new List<RptSvRptInvoiceSummary01> { entity }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Rpt_InvoiceSummary_01(), CtrlName, nameof(WA_RptSv_Rpt_InvoiceSummary_01_Add), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Rpt_InvoiceSummary_01_Get(MgRQ_RptSv_Rpt_InvoiceSummary_01? objRQ_RptSv_Rpt_InvoiceSummary_01)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_RptSv_Rpt_InvoiceSummary_01);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.RptSvRptInvoiceSummary01s.AsNoTracking().AsQueryable();

            var it = rq.RptSv_Rpt_InvoiceSummary_01;
            if (!string.IsNullOrWhiteSpace(it?.Month)) q = q.Where(x => x.Month == it.Month.Trim());
            if (!string.IsNullOrWhiteSpace(it?.MST)) q = q.Where(x => x.MST == it.MST.Trim());
            if (!string.IsNullOrWhiteSpace(it?.FormNo)) q = q.Where(x => x.FormNo == it.FormNo.Trim());
            if (!string.IsNullOrWhiteSpace(it?.Sign)) q = q.Where(x => x.Sign == it.Sign.Trim());
            if (!string.IsNullOrWhiteSpace(rq.keyword))
            {
                var pat = Wave12Helper.EscapeLikePattern(rq.keyword);
                q = q.Where(x => EF.Functions.Like(x.MST, pat, "\\") || EF.Functions.Like(x.NNTFullName, pat, "\\"));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.Month).ThenBy(x => x.MST).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_RptSv_Rpt_InvoiceSummary_01
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_RptSv_Rpt_InvoiceSummary_01 = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_RptSv_Rpt_InvoiceSummary_01(), CtrlName, nameof(WA_RptSv_Rpt_InvoiceSummary_01_Get), tid); }
    }
}
