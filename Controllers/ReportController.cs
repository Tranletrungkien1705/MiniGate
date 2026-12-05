using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 ReportController.cs (3 POST actions) — Báo cáo tình hình sử dụng hóa đơn (BC26/AC), Dashboard &amp; Bảng kê.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/ReportController.cs &amp; Report.cs
/// </summary>
public class ReportController : MgApiControllerBase
{
    private const string CtrlName = "Report";

    public ReportController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? mst, string? from, string? to, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.InvoiceTempInvoices.AsNoTracking().Where(x => x.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(mst))
            qry = qry.Where(x => x.MST == mst.Trim());

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var tpls = await qry.OrderBy(x => x.TInvoiceCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        var invQ = Db.InvoiceInvoices.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(mst)) invQ = invQ.Where(x => x.MST == mst.Trim());
        if (!string.IsNullOrWhiteSpace(from)) invQ = invQ.Where(x => string.Compare(x.InvoiceDateUTC, from.Trim()) >= 0);
        if (!string.IsNullOrWhiteSpace(to)) invQ = invQ.Where(x => string.Compare(x.InvoiceDateUTC, to.Trim()) <= 0);
        var invs = await invQ.Take(500).ToListAsync();

        ViewBag.MST = mst ?? "";
        ViewBag.From = from ?? "";
        ViewBag.To = to ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.ResultUsed = BuildResultUsedRows(tpls, invs, from);
        ViewBag.Licenses = await Db.InvoiceLicenses.AsNoTracking().Where(x => x.FlagActive == "1").Take(50).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Rpt_InvoiceInvoice_ResultUsed(MgRQ_Rpt_InvoiceInvoice_ResultUsed? objRQ_Rpt_InvoiceInvoice_ResultUsed)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Rpt_InvoiceInvoice_ResultUsed);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var tQ = Db.InvoiceTempInvoices.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.InvoiceType)) tQ = tQ.Where(x => x.InvoiceType == rq.InvoiceType.Trim());
            if (!string.IsNullOrWhiteSpace(rq.strSign)) tQ = tQ.Where(x => x.Sign == rq.strSign.Trim());
            if (!string.IsNullOrWhiteSpace(rq.FormNo)) tQ = tQ.Where(x => x.FormNo == rq.FormNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.MST)) tQ = tQ.Where(x => x.MST == rq.MST.Trim());

            var tpls = await tQ.OrderBy(x => x.TInvoiceCode).Take(500).ToListAsync();
            var tplCodes = tpls.Select(t => t.TInvoiceCode).ToList();

            var invQ = Db.InvoiceInvoices.AsNoTracking().Where(x => tplCodes.Contains(x.TInvoiceCode));
            if (!string.IsNullOrWhiteSpace(rq.ReportDTimeFrom))
                invQ = invQ.Where(x => string.Compare(x.InvoiceDateUTC, rq.ReportDTimeFrom.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.ReportDTimeTo))
                invQ = invQ.Where(x => string.Compare(x.InvoiceDateUTC, rq.ReportDTimeTo.Trim()) <= 0);
            var invs = await invQ.Take(500).ToListAsync();

            var rows = BuildResultUsedRows(tpls, invs, rq.ReportDTimeFrom);
            return ServiceSuccess(new MgRT_Rpt_InvoiceInvoice_ResultUsed
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = rows.Count, MyTotal = rows.Count },
                Lst_Rpt_InvoiceInvoice_ResultUsed = rows
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Rpt_InvoiceInvoice_ResultUsed(), CtrlName, nameof(WA_Rpt_InvoiceInvoice_ResultUsed), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Rpt_InvoiceForDashboard(MgRQ_Rpt_InvoiceForDashboard? objRQ_Rpt_InvoiceForDashboard)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Rpt_InvoiceForDashboard);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var invQ = Db.InvoiceInvoices.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.ReportDTimeFrom))
                invQ = invQ.Where(x => string.Compare(x.InvoiceDateUTC, rq.ReportDTimeFrom.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.ReportDTimeTo))
                invQ = invQ.Where(x => string.Compare(x.InvoiceDateUTC, rq.ReportDTimeTo.Trim()) <= 0);

            var invoices = await invQ.Take(500).ToListAsync();
            var licenses = await Db.InvoiceLicenses.AsNoTracking().Where(x => x.FlagActive == "1").Take(200).ToListAsync();

            var dash = invoices.GroupBy(x => x.MST).Select(g =>
            {
                var lic = licenses.FirstOrDefault(l => l.MST == g.Key);
                var issued = g.Count(i => i.InvoiceStatus == "ISSUED");
                var cancel = g.Count(i => i.InvoiceStatus == "CANCELED" || i.InvoiceStatus == "CANCEL");
                return new MgRpt_InvoiceForDashboard
                {
                    MST = g.Key,
                    ReportType = "SUMMARY",
                    TotalAmontAfterVAT = g.Sum(i => i.TotalValPmt),
                    TotalQtyInvoice = g.Count(),
                    TotalQty = lic?.TotalQty ?? g.Count(),
                    TotalQtyIssued = issued,
                    TotalQtyUsed = issued,
                    TotalQtyCancel = cancel,
                    QtyRemain = lic != null ? Math.Max(0, lic.TotalQty - lic.TotalQtyUsed) : 0
                };
            }).ToList();

            return ServiceSuccess(new MgRT_Rpt_InvoiceForDashboard
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = dash.Count, MyTotal = dash.Count },
                Lst_Rpt_InvoiceForDashboard = dash,
                Lst_Invoice_license = licenses
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Rpt_InvoiceForDashboard(), CtrlName, nameof(WA_Rpt_InvoiceForDashboard), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Rpt_InvoiceSummary_01(MgRQ_Rpt_InvoiceSummary_01? objRQ_Rpt_InvoiceSummary_01)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Rpt_InvoiceSummary_01);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var tQ = Db.InvoiceTempInvoices.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.InvoiceType)) tQ = tQ.Where(x => x.InvoiceType == rq.InvoiceType.Trim());
            if (!string.IsNullOrWhiteSpace(rq.strSign)) tQ = tQ.Where(x => x.Sign == rq.strSign.Trim());
            if (!string.IsNullOrWhiteSpace(rq.FormNo)) tQ = tQ.Where(x => x.FormNo == rq.FormNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.MST)) tQ = tQ.Where(x => x.MST == rq.MST.Trim());

            var tpls = await tQ.OrderBy(x => x.TInvoiceCode).Take(500).ToListAsync();
            var tplCodes = tpls.Select(t => t.TInvoiceCode).ToList();

            var invQ = Db.InvoiceInvoices.AsNoTracking().Where(x => tplCodes.Contains(x.TInvoiceCode));
            if (!string.IsNullOrWhiteSpace(rq.ReportDTimeFrom))
                invQ = invQ.Where(x => string.Compare(x.InvoiceDateUTC, rq.ReportDTimeFrom.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.ReportDTimeTo))
                invQ = invQ.Where(x => string.Compare(x.InvoiceDateUTC, rq.ReportDTimeTo.Trim()) <= 0);
            var invs = await invQ.Take(500).ToListAsync();

            var nntMsts = tpls.Select(t => t.MST).Distinct().ToList();
            var nntMap = await Db.MstNNTs.AsNoTracking()
                .Where(n => nntMsts.Contains(n.MST))
                .ToDictionaryAsync(n => n.MST, StringComparer.OrdinalIgnoreCase);

            var month = !string.IsNullOrWhiteSpace(rq.ReportDTimeFrom) && rq.ReportDTimeFrom.Trim().Length >= 7
                ? rq.ReportDTimeFrom.Trim()[..7]
                : DateTime.UtcNow.ToString("yyyy-MM");

            var rows = tpls.Select(t =>
            {
                var grp = invs.Where(i => i.TInvoiceCode == t.TInvoiceCode).ToList();
                var nos = grp.Select(i => double.TryParse(i.InvoiceNo, out var n) ? n : 0).Where(n => n > 0).ToList();
                var delList = grp.Where(i => i.InvoiceStatus == "DELETED").Select(i => i.InvoiceNo).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
                var usedCount = grp.Count(i => i.InvoiceStatus == "ISSUED" || i.InvoiceStatus == "CANCELED");
                nntMap.TryGetValue(t.MST, out var nnt);
                var startNo = t.StartInvoiceNo > 0 ? (double)t.StartInvoiceNo : 1;
                var endNo = t.EndInvoiceNo > 0 ? (double)t.EndInvoiceNo : startNo;
                return new MgRpt_InvoiceSummary_01
                {
                    Month = month,
                    InvoiceType = t.InvoiceType,
                    FormNo = t.FormNo,
                    Sign = t.Sign,
                    K2_TongSo_Start = nos.Count > 0 ? nos.Min() : 0,
                    K2_TongSo_End = nos.Count > 0 ? nos.Max() : 0,
                    K2_Total = grp.Count,
                    K2_TotalUsed = usedCount,
                    K2_TotalDel = delList.Count,
                    K2_ListInvoiceNoDel = string.Join(",", delList),
                    iti_MST = t.MST,
                    iti_TInvoiceName = t.TInvoiceName,
                    nnt_NNTFullName = nnt?.NNTFullName ?? "",
                    nnt_NNTAddress = nnt?.NNTAddress ?? "",
                    StartInvoiceNo = startNo,
                    EndInvoiceNo = endNo,
                    TotalIssued = Math.Max(0, endNo - startNo + 1)
                };
            }).ToList();

            return ServiceSuccess(new MgRT_Rpt_InvoiceSummary_01
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = rows.Count, MyTotal = rows.Count },
                Lst_Rpt_InvoiceSummary_01 = rows
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Rpt_InvoiceSummary_01(), CtrlName, nameof(WA_Rpt_InvoiceSummary_01), tid); }
    }

    private static List<MgRpt_InvoiceInvoice_ResultUsed> BuildResultUsedRows(
        List<InvoiceTempInvoice> tpls, List<InvoiceInvoice> invs, string? fromDate)
    {
        return tpls.Select(t =>
        {
            var grp = invs.Where(i => i.TInvoiceCode == t.TInvoiceCode).ToList();
            var nos = grp.Select(i => double.TryParse(i.InvoiceNo, out var n) ? n : 0).Where(n => n > 0).ToList();
            var delList = grp.Where(i => i.InvoiceStatus == "DELETED").Select(i => i.InvoiceNo).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
            var cancels = grp.Where(i => i.InvoiceStatus == "CANCELED" || i.InvoiceStatus == "CANCEL")
                .Select(i => double.TryParse(i.InvoiceNo, out var n) ? n : 0).Where(n => n > 0).ToList();
            var startNo = t.StartInvoiceNo > 0 ? (double)t.StartInvoiceNo : 1;
            var endNo = t.EndInvoiceNo > 0 ? (double)t.EndInvoiceNo : startNo;
            var totalIssued = Math.Max(0, endNo - startNo + 1);
            var usedCount = grp.Count(i => i.InvoiceStatus == "ISSUED");
            var maxUsed = nos.Count > 0 ? nos.Max() : startNo - 1;
            var remain = Math.Max(0, endNo - maxUsed);

            return new MgRpt_InvoiceInvoice_ResultUsed
            {
                TInvoiceCode = t.TInvoiceCode,
                InvoiceType = t.InvoiceType,
                InvoiceTypeName = t.TInvoiceName,
                FormNo = t.FormNo,
                Sign = t.Sign,
                K1_TongSo = totalIssued,
                K1_BeginPeriod_Start = startNo,
                K1_BeginPeriod_End = endNo,
                K1_InPeriod_Start = !string.IsNullOrWhiteSpace(fromDate) ? startNo : 0,
                K1_InPeriod_End = !string.IsNullOrWhiteSpace(fromDate) ? endNo : 0,
                K2_TongSo_Start = nos.Count > 0 ? nos.Min() : 0,
                K2_TongSo_End = nos.Count > 0 ? nos.Max() : 0,
                K2_Total = grp.Count,
                K2_TotalUsed = usedCount,
                K2_TotalDel = delList.Count,
                K2_ListInvoiceNoDel = string.Join(",", delList),
                K2_TotalCancel = cancels.Count,
                k2_CancelFrom = cancels.Count > 0 ? cancels.Min() : 0,
                k2_CancelTo = cancels.Count > 0 ? cancels.Max() : 0,
                K3_EndPeriod_Start = remain > 0 ? maxUsed + 1 : 0,
                K3_EndPeriod_End = remain > 0 ? endNo : 0,
                K3_EndPeriod_Remain = remain
            };
        }).ToList();
    }
}
