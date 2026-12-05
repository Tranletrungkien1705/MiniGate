using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% InvoiceInvoiceController.cs (32 POST actions) — Vòng đời đầy đủ Hóa đơn điện tử (Root/Adj/Replace/Alloc/Approve/Issue/Cancel/Delete/Change/OSDMS/OS).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/InvoiceInvoiceController.cs
/// </summary>
public class InvoiceInvoiceController : MgApiControllerBase
{
    private const string CtrlName = "InvoiceInvoice";

    public InvoiceInvoiceController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    // ========================================================================
    // Razor Admin UI (/InvoiceInvoice)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? status)
    {
        var qry = Db.InvoiceInvoices.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.InvoiceCode, kw) || EF.Functions.Like(x.InvoiceNo, kw) || EF.Functions.Like(x.CustomerNNTName, kw) || EF.Functions.Like(x.MST, kw));
        }
        if (!string.IsNullOrWhiteSpace(status))
            qry = qry.Where(x => x.InvoiceStatus == status.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.Status = status ?? "";
        ViewBag.Invoices = await qry.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        return View();
    }

    // ========================================================================
    // Shared helpers
    // ========================================================================
    private async Task<IActionResult> QueryAsync(MgRQ_Qinvoice_Invoice? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvoiceInvoices.AsNoTracking();
            var code = rq.invoiceCode?.Trim() ?? rq.Invoice_Invoice?.InvoiceCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.InvoiceCode == code);
            if (!string.IsNullOrWhiteSpace(rq.invoiceStatus))
            {
                var sts = SplitStatusList(rq.invoiceStatus);
                if (sts.Count > 0) q = q.Where(x => sts.Contains(x.InvoiceStatus));
            }
            if (!string.IsNullOrWhiteSpace(rq.mST)) q = q.Where(x => EF.Functions.Like(x.MST, $"%{rq.mST.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.invoiceNo)) q = q.Where(x => EF.Functions.Like(x.InvoiceNo, $"%{rq.invoiceNo.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.formNo)) q = q.Where(x => EF.Functions.Like(x.FormNo, $"%{rq.formNo.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.sign)) q = q.Where(x => EF.Functions.Like(x.Sign, $"%{rq.sign.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.customerNNTName))
            {
                var cname = $"%{rq.customerNNTName.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.CustomerNNTName, cname) || EF.Functions.Like(x.CustomerNNTBuyerName, cname));
            }
            if (!string.IsNullOrWhiteSpace(rq.invoiceDateUTCForm)) q = q.Where(x => string.Compare(x.InvoiceDateUTC, rq.invoiceDateUTCForm.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.invoiceDateUTCTo)) q = q.Where(x => string.Compare(x.InvoiceDateUTC, rq.invoiceDateUTCTo.Trim()) <= 0);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var codes = list.Select(x => x.InvoiceCode).ToList();
            var dtls = codes.Count > 0 ? await Db.InvoiceInvoiceDtls.AsNoTracking().Where(x => codes.Contains(x.InvoiceCode)).OrderBy(x => x.Idx).ToListAsync() : new();

            return ServiceSuccess(new MgRT_Invoice_Invoice
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Invoice_Invoice = list,
                Lst_Invoice_InvoiceDtl = dtls
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_Invoice(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> SaveCoreAsync(MgRQ_Qinvoice_Invoice? bound, string actionName, string errCode,
        string? adjType, bool doAlloc, bool doApprove, bool doIssue, bool allowBlank = false)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (_, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var hdr = rq.Invoice_Invoice ?? rq.Lst_Invoice_Invoice?.FirstOrDefault();
            if (hdr == null)
            {
                if (!allowBlank)
                    throw new MgBizException(errCode, "Thiếu đối tượng Invoice_Invoice.");
                hdr = new InvoiceInvoice();
            }

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var code = string.IsNullOrWhiteSpace(hdr.InvoiceCode)
                ? await NextSeqAsync("INVOICECODE", "INV")
                : hdr.InvoiceCode.Trim();

            var existing = await Db.InvoiceInvoices.FirstOrDefaultAsync(x => x.InvoiceCode == code);
            if (existing == null)
            {
                hdr.Id = 0;
                hdr.InvoiceCode = code;
                if (string.IsNullOrWhiteSpace(hdr.NetworkID)) hdr.NetworkID = netId;
                if (string.IsNullOrWhiteSpace(hdr.OrgID)) hdr.OrgID = orgId;
                if (!string.IsNullOrWhiteSpace(adjType)) hdr.InvoiceAdjType = adjType;
                if (string.IsNullOrWhiteSpace(hdr.InvoiceDateUTC)) hdr.InvoiceDateUTC = now;
                if (string.IsNullOrWhiteSpace(hdr.InvoiceStatus)) hdr.InvoiceStatus = "PENDING";
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor;
                hdr.LUDTimeUTC = now; hdr.LUBy = actor;
                hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.InvoiceInvoices.Add(hdr);
                existing = hdr;
            }
            else
            {
                if (existing.InvoiceStatus is "ISSUED" or "CANCELED" or "CANCEL" or "DELETED")
                    throw new MgBizException(MgErr.Invoice_Invoice_StatusNotMatched, $"Hóa đơn '{code}' đang ở trạng thái '{existing.InvoiceStatus}', không thể ghi đè.");
                if (!string.IsNullOrWhiteSpace(hdr.MST)) existing.MST = hdr.MST;
                if (!string.IsNullOrWhiteSpace(hdr.RefNo)) existing.RefNo = hdr.RefNo;
                if (!string.IsNullOrWhiteSpace(hdr.FormNo)) existing.FormNo = hdr.FormNo;
                if (!string.IsNullOrWhiteSpace(hdr.Sign)) existing.Sign = hdr.Sign;
                if (!string.IsNullOrWhiteSpace(hdr.SourceInvoiceCode)) existing.SourceInvoiceCode = hdr.SourceInvoiceCode;
                if (!string.IsNullOrWhiteSpace(adjType)) existing.InvoiceAdjType = adjType;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerNNTCode)) existing.CustomerNNTCode = hdr.CustomerNNTCode;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerNNTName)) existing.CustomerNNTName = hdr.CustomerNNTName;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerNNTAddress)) existing.CustomerNNTAddress = hdr.CustomerNNTAddress;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerMST)) existing.CustomerMST = hdr.CustomerMST;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerNNTEmail)) existing.CustomerNNTEmail = hdr.CustomerNNTEmail;
                if (!string.IsNullOrWhiteSpace(hdr.TInvoiceCode)) existing.TInvoiceCode = hdr.TInvoiceCode;
                if (hdr.TotalValInvoice > 0) existing.TotalValInvoice = hdr.TotalValInvoice;
                if (hdr.TotalValVAT > 0) existing.TotalValVAT = hdr.TotalValVAT;
                if (hdr.TotalValPmt > 0) existing.TotalValPmt = hdr.TotalValPmt;
                if (!string.IsNullOrWhiteSpace(hdr.Remark)) existing.Remark = hdr.Remark;
                existing.LUDTimeUTC = now; existing.LUBy = actor;
                existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
            }

            if (rq.Lst_Invoice_InvoiceDtl != null)
            {
                var oldDtls = await Db.InvoiceInvoiceDtls.Where(x => x.InvoiceCode == code).ToListAsync();
                if (oldDtls.Count > 0) Db.InvoiceInvoiceDtls.RemoveRange(oldDtls);
                var idx = 1;
                foreach (var d in rq.Lst_Invoice_InvoiceDtl)
                {
                    d.Id = 0;
                    d.InvoiceCode = code;
                    if (d.Idx <= 0) d.Idx = idx;
                    idx++;
                    if (string.IsNullOrWhiteSpace(d.NetworkID)) d.NetworkID = existing.NetworkID;
                    d.LogLUDTimeUTC = now; d.LogLUBy = actor;
                    Db.InvoiceInvoiceDtls.Add(d);
                }
            }

            if (doAlloc)
            {
                if (string.IsNullOrWhiteSpace(existing.InvoiceNo))
                {
                    var seq = await NextSeqAsync("INVOICENO", "");
                    existing.InvoiceNo = seq.Length >= 7 ? seq[^7..] : seq.PadLeft(7, '0');
                }
                existing.InvoiceNoDTimeUTC = now; existing.InvoiceNoBy = actor;
                if (existing.InvoiceStatus == "PENDING") existing.InvoiceStatus = "ALLOCATED";
            }
            if (doApprove)
            {
                existing.ApprDTimeUTC = now; existing.ApprBy = actor;
                if (existing.InvoiceStatus is "PENDING" or "ALLOCATED") existing.InvoiceStatus = "APPROVED";
            }
            if (doIssue)
            {
                if (string.IsNullOrWhiteSpace(existing.InvoiceNo))
                {
                    var seq = await NextSeqAsync("INVOICENO", "");
                    existing.InvoiceNo = seq.Length >= 7 ? seq[^7..] : seq.PadLeft(7, '0');
                    existing.InvoiceNoDTimeUTC = now; existing.InvoiceNoBy = actor;
                }
                existing.IssuedDTimeUTC = now; existing.IssuedBy = actor;
                existing.InvoiceStatus = "ISSUED";
            }

            await Db.SaveChangesAsync();
            var dtls = await Db.InvoiceInvoiceDtls.AsNoTracking().Where(x => x.InvoiceCode == code).OrderBy(x => x.Idx).ToListAsync();
            return ServiceSuccess(new MgRT_Invoice_Invoice
            {
                c_K_DT_Sys = BuildSysInfo(tid, code),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_Invoice_Invoice = new List<InvoiceInvoice> { existing },
                Lst_Invoice_InvoiceDtl = dtls
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_Invoice(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> TransitionAsync(MgRQ_Qinvoice_Invoice? bound, string actionName, string errCode, Func<InvoiceInvoice, string, string, Task> apply)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var targets = new List<string>();
            if (!string.IsNullOrWhiteSpace(rq.Invoice_Invoice?.InvoiceCode)) targets.Add(rq.Invoice_Invoice.InvoiceCode.Trim());
            if (rq.Lst_Invoice_Invoice != null)
                targets.AddRange(rq.Lst_Invoice_Invoice.Where(x => !string.IsNullOrWhiteSpace(x.InvoiceCode)).Select(x => x.InvoiceCode.Trim()));
            if (!string.IsNullOrWhiteSpace(rq.invoiceCode)) targets.Add(rq.invoiceCode.Trim());
            targets = targets.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (targets.Count == 0)
                throw new MgBizException(errCode, "Thiếu InvoiceCode.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<InvoiceInvoice>();
            foreach (var code in targets)
            {
                var inv = await Db.InvoiceInvoices.FirstOrDefaultAsync(x => x.InvoiceCode == code)
                    ?? throw new MgBizException(MgErr.Qinvoice_Invoice_NotFound, $"Không tìm thấy hóa đơn '{code}'.");
                await apply(inv, actor, now);
                inv.LUDTimeUTC = now; inv.LUBy = actor;
                inv.LogLUDTimeUTC = now; inv.LogLUBy = actor;
                updated.Add(inv);
            }
            await Db.SaveChangesAsync();
            return ServiceSuccess(new MgRT_Invoice_Invoice
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Invoice_Invoice = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_Invoice(), CtrlName, actionName, tid); }
    }

    // ========================================================================
    // 1-3. Get / GetNoSession / OS_Get
    // ========================================================================
    [HttpPost] public Task<IActionResult> WA_Invoice_Invoice_Get(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => QueryAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_Get));
    [HttpPost] public Task<IActionResult> WA_Invoice_Invoice_GetNoSession(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => QueryAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_GetNoSession));
    [HttpPost] public Task<IActionResult> WA_OS_Invoice_Invoice_Get(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => QueryAsync(objRQ_Invoice_Invoice, nameof(WA_OS_Invoice_Invoice_Get));

    // ========================================================================
    // 4-15. Save variants & Calc
    // ========================================================================
    [HttpPost] public Task<IActionResult> WA_Invoice_Invoice_Save_Root(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => SaveCoreAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_Save_Root), MgErr.Invoice_Invoice_Save_Root, null, false, false, false);
    [HttpPost] public Task<IActionResult> WA_Invoice_Invoice_Save_Adj(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => SaveCoreAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_Save_Adj), MgErr.Invoice_Invoice_Save_Adj, "ADJUST", false, false, false);
    [HttpPost] public Task<IActionResult> WA_Invoice_Invoice_Save_Replace(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => SaveCoreAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_Save_Replace), MgErr.Invoice_Invoice_Save_Replace, "REPLACE", false, false, false);
    [HttpPost] public Task<IActionResult> WA_Invoice_Invoice_SaveAndAllocatedInv(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => SaveCoreAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_SaveAndAllocatedInv), MgErr.Invoice_Invoice_SaveAndAllocatedInv, null, true, false, false);
    [HttpPost] public Task<IActionResult> WA_Invoice_Invoice_AllocatedAndApprovedAndIssued(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => SaveCoreAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_AllocatedAndApprovedAndIssued), MgErr.Invoice_Invoice_AllocatedAndApprovedAndIssued, null, true, true, true);

    [HttpPost] public Task<IActionResult> WA_OSDMS_Invoice_Invoice_SaveAndAllocatedAndApprovedAndIssued(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => SaveCoreAsync(objRQ_Invoice_Invoice, nameof(WA_OSDMS_Invoice_Invoice_SaveAndAllocatedAndApprovedAndIssued), MgErr.Invoice_OSDMS_SaveAll, null, true, true, true);
    [HttpPost] public Task<IActionResult> WA_OSDMS_Invoice_Invoice_SaveReplaceAndAllocatedAndApprovedAndIssued(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => SaveCoreAsync(objRQ_Invoice_Invoice, nameof(WA_OSDMS_Invoice_Invoice_SaveReplaceAndAllocatedAndApprovedAndIssued), MgErr.Invoice_OSDMS_SaveReplaceAll, "REPLACE", true, true, true);
    [HttpPost] public Task<IActionResult> WA_OSDMS_Invoice_Invoice_SaveAdjAndAllocatedAndApprovedAndIssued(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => SaveCoreAsync(objRQ_Invoice_Invoice, nameof(WA_OSDMS_Invoice_Invoice_SaveAdjAndAllocatedAndApprovedAndIssued), MgErr.Invoice_OSDMS_SaveAdjAll, "ADJUST", true, true, true);

    [HttpPost] public Task<IActionResult> WA_OS_Invoice_Invoice_Save_Root(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => SaveCoreAsync(objRQ_Invoice_Invoice, nameof(WA_OS_Invoice_Invoice_Save_Root), MgErr.Invoice_Invoice_Save_Root, null, false, false, false);
    [HttpPost] public Task<IActionResult> WA_OS_Invoice_Invoice_SaveAndAllocatedInv(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => SaveCoreAsync(objRQ_Invoice_Invoice, nameof(WA_OS_Invoice_Invoice_SaveAndAllocatedInv), MgErr.Invoice_Invoice_SaveAndAllocatedInv, null, true, false, false);
    [HttpPost] public Task<IActionResult> WA_OS_Invoice_Invoice_SaveBlankAndAllocatedInv(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => SaveCoreAsync(objRQ_Invoice_Invoice, nameof(WA_OS_Invoice_Invoice_SaveBlankAndAllocatedInv), MgErr.Invoice_Invoice_SaveAndAllocatedInv, null, true, false, false, allowBlank: true);
    [HttpPost] public Task<IActionResult> WA_OS_Invoice_Invoice_SaveAdjAndAllocatedInv(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => SaveCoreAsync(objRQ_Invoice_Invoice, nameof(WA_OS_Invoice_Invoice_SaveAdjAndAllocatedInv), MgErr.Invoice_Invoice_Save_Adj, "ADJUST", true, false, false);
    [HttpPost] public Task<IActionResult> WA_OS_Invoice_Invoice_SaveReplaceAndAllocatedInv(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => SaveCoreAsync(objRQ_Invoice_Invoice, nameof(WA_OS_Invoice_Invoice_SaveReplaceAndAllocatedInv), MgErr.Invoice_Invoice_Save_Replace, "REPLACE", true, false, false);

    [HttpPost] public Task<IActionResult> WA_Invoice_Invoice_Calc(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => CalcCoreAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_Calc));
    [HttpPost] public Task<IActionResult> WA_OSDMS_Invoice_Invoice_Calc(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice) => CalcCoreAsync(objRQ_Invoice_Invoice, nameof(WA_OSDMS_Invoice_Invoice_Calc));

    private async Task<IActionResult> CalcCoreAsync(MgRQ_Qinvoice_Invoice? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var list = rq.Lst_Invoice_Invoice ?? (rq.Invoice_Invoice != null ? new List<InvoiceInvoice> { rq.Invoice_Invoice } : new List<InvoiceInvoice>());
            var dtls = rq.Lst_Invoice_InvoiceDtl ?? new List<InvoiceInvoiceDtl>();
            var calc = new List<MgInvoiceCalcItem>();
            foreach (var inv in list)
            {
                if (dtls.Count > 0)
                {
                    inv.TotalValInvoice = dtls.Sum(d => d.ValInvoice > 0 ? d.ValInvoice : d.Qty * d.UnitPrice);
                    inv.TotalValVAT = dtls.Sum(d => d.ValTax > 0 ? d.ValTax : (d.ValInvoice > 0 ? d.ValInvoice : d.Qty * d.UnitPrice) * d.VATRate / 100.0);
                    inv.TotalValPmt = inv.TotalValInvoice + inv.TotalValVAT;
                }
                calc.Add(new MgInvoiceCalcItem { InvoiceCode = inv.InvoiceCode, ErrorCode = "0", ErrorDetail = "OK" });
            }
            return ServiceSuccess(new MgRT_Invoice_Invoice
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Invoice_Invoice = list,
                Lst_Invoice_InvoiceDtl = dtls,
                Lst_Invoice_InvoiceCalc = calc
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_Invoice(), CtrlName, actionName, tid); }
    }

    // ========================================================================
    // 16-32. Lifecycle state transitions & updates
    // ========================================================================
    [HttpPost]
    public Task<IActionResult> WA_Invoice_Invoice_AllocatedInv(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
        => TransitionAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_AllocatedInv), MgErr.Invoice_Invoice_AllocatedInv, async (inv, actor, now) =>
        {
            if (inv.InvoiceStatus is "CANCELED" or "CANCEL" or "DELETED")
                throw new MgBizException(MgErr.Invoice_Invoice_StatusNotMatched, $"Không thể cấp số cho hóa đơn '{inv.InvoiceStatus}'.");
            if (string.IsNullOrWhiteSpace(inv.InvoiceNo))
            {
                var seq = await NextSeqAsync("INVOICENO", "");
                inv.InvoiceNo = seq.Length >= 7 ? seq[^7..] : seq.PadLeft(7, '0');
            }
            inv.InvoiceNoDTimeUTC = now; inv.InvoiceNoBy = actor;
            if (inv.InvoiceStatus == "PENDING") inv.InvoiceStatus = "ALLOCATED";
        });

    [HttpPost]
    public Task<IActionResult> WA_Invoice_Invoice_Approved(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
        => ApproveCoreAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_Approved));

    [HttpPost]
    public Task<IActionResult> WA_Invoice_Invoice_ApprovedMulti(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
        => ApproveCoreAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_ApprovedMulti));

    private Task<IActionResult> ApproveCoreAsync(MgRQ_Qinvoice_Invoice? rq, string actionName)
        => TransitionAsync(rq, actionName, MgErr.Invoice_Invoice_Approved, (inv, actor, now) =>
        {
            if (inv.InvoiceStatus is "CANCELED" or "CANCEL" or "DELETED" or "ISSUED")
                throw new MgBizException(MgErr.Invoice_Invoice_StatusNotMatched, $"Không thể duyệt hóa đơn ở trạng thái '{inv.InvoiceStatus}'.");
            inv.ApprDTimeUTC = now; inv.ApprBy = actor;
            inv.InvoiceStatus = "APPROVED";
            return Task.CompletedTask;
        });

    [HttpPost]
    public Task<IActionResult> WA_Invoice_Invoice_Issued(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
        => IssueCoreAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_Issued), false);

    [HttpPost]
    public Task<IActionResult> WA_Invoice_Invoice_ApprovedAndIssued(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
        => IssueCoreAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_ApprovedAndIssued), true);

    private Task<IActionResult> IssueCoreAsync(MgRQ_Qinvoice_Invoice? rq, string actionName, bool alsoApprove)
        => TransitionAsync(rq, actionName, MgErr.Invoice_Invoice_Issued, async (inv, actor, now) =>
        {
            if (inv.InvoiceStatus is "CANCELED" or "CANCEL" or "DELETED")
                throw new MgBizException(MgErr.Invoice_Invoice_StatusNotMatched, $"Không thể phát hành hóa đơn ở trạng thái '{inv.InvoiceStatus}'.");
            if (!alsoApprove && inv.InvoiceStatus != "APPROVED")
                throw new MgBizException(MgErr.Invoice_Invoice_StatusNotMatched, $"Chỉ được phát hành hóa đơn đã APPROVED (hiện tại: '{inv.InvoiceStatus}').");
            if (string.IsNullOrWhiteSpace(inv.InvoiceNo))
            {
                var seq = await NextSeqAsync("INVOICENO", "");
                inv.InvoiceNo = seq.Length >= 7 ? seq[^7..] : seq.PadLeft(7, '0');
                inv.InvoiceNoDTimeUTC = now; inv.InvoiceNoBy = actor;
            }
            if (alsoApprove && string.IsNullOrWhiteSpace(inv.ApprDTimeUTC))
            {
                inv.ApprDTimeUTC = now; inv.ApprBy = actor;
            }
            inv.IssuedDTimeUTC = now; inv.IssuedBy = actor;
            inv.InvoiceStatus = "ISSUED";
        });

    [HttpPost]
    public Task<IActionResult> WA_Invoice_Invoice_Cancel(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
        => CancelCoreAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_Cancel));

    [HttpPost]
    public Task<IActionResult> WA_OS_Invoice_Invoice_Cancel(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
        => CancelCoreAsync(objRQ_Invoice_Invoice, nameof(WA_OS_Invoice_Invoice_Cancel));

    private Task<IActionResult> CancelCoreAsync(MgRQ_Qinvoice_Invoice? rq, string actionName)
        => TransitionAsync(rq, actionName, MgErr.Invoice_Invoice_Cancel, (inv, actor, now) =>
        {
            if (inv.InvoiceStatus is not ("PENDING" or "APPROVED"))
                throw new MgBizException(MgErr.Invoice_Invoice_Cancel, $"Chỉ được hủy hóa đơn ở trạng thái PENDING hoặc APPROVED (hiện tại: '{inv.InvoiceStatus}').");
            inv.CancelDTimeUTC = now; inv.CancelBy = actor;
            inv.InvoiceStatus = "CANCELED";
            return Task.CompletedTask;
        });

    [HttpPost]
    public Task<IActionResult> WA_Invoice_Invoice_Deleted(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
        => DeleteCoreAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_Deleted));

    [HttpPost]
    public Task<IActionResult> WA_OS_Invoice_Invoice_Deleted(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
        => DeleteCoreAsync(objRQ_Invoice_Invoice, nameof(WA_OS_Invoice_Invoice_Deleted));

    private Task<IActionResult> DeleteCoreAsync(MgRQ_Qinvoice_Invoice? rq, string actionName)
        => TransitionAsync(rq, actionName, MgErr.Invoice_Invoice_Deleted, (inv, actor, now) =>
        {
            if (inv.InvoiceStatus != "ISSUED")
                throw new MgBizException(MgErr.Invoice_Invoice_Deleted, $"Chỉ được xóa bỏ hóa đơn đã phát hành ISSUED (hiện tại: '{inv.InvoiceStatus}').");
            inv.DeleteDTimeUTC = now; inv.DeleteBy = actor;
            inv.InvoiceStatus = "DELETED";
            return Task.CompletedTask;
        });

    [HttpPost]
    public Task<IActionResult> WA_Invoice_Invoice_Change(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
        => TransitionAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_Change), MgErr.Invoice_Invoice_Change, (inv, actor, now) =>
        {
            inv.FlagChange = "0";
            inv.ChangeDTimeUTC = now; inv.ChangeBy = actor;
            return Task.CompletedTask;
        });

    [HttpPost]
    public Task<IActionResult> WA_Invoice_Invoice_UpdMailSentDTimeUTC(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
        => TransitionAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_UpdMailSentDTimeUTC), MgErr.Invoice_Invoice_UpdMailSentDTimeUTC, (inv, actor, now) =>
        {
            inv.SendEmailDTimeUTC = now; inv.SendEmailBy = actor;
            inv.MailSentDTimeUTC = now;
            return Task.CompletedTask;
        });

    [HttpPost]
    public Task<IActionResult> WA_Invoice_Invoice_Upd(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
        => UpdAfterAllocCoreAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_Upd));

    [HttpPost]
    public Task<IActionResult> WA_Invoice_Invoice_UpdAfterAllocated(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
        => UpdAfterAllocCoreAsync(objRQ_Invoice_Invoice, nameof(WA_Invoice_Invoice_UpdAfterAllocated));

    [HttpPost]
    public Task<IActionResult> WA_OS_Invoice_Invoice_UpdAfterAllocated(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
        => UpdAfterAllocCoreAsync(objRQ_Invoice_Invoice, nameof(WA_OS_Invoice_Invoice_UpdAfterAllocated));

    private async Task<IActionResult> UpdAfterAllocCoreAsync(MgRQ_Qinvoice_Invoice? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var hdr = rq.Invoice_Invoice ?? rq.Lst_Invoice_Invoice?.FirstOrDefault()
                ?? throw new MgBizException(MgErr.Invoice_Invoice_Save_Root, "Thiếu Invoice_Invoice.");
            var code = hdr.InvoiceCode?.Trim();
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(MgErr.Invoice_Invoice_Save_Root, "Thiếu InvoiceCode.");

            var inv = await Db.InvoiceInvoices.FirstOrDefaultAsync(x => x.InvoiceCode == code)
                ?? throw new MgBizException(MgErr.Qinvoice_Invoice_NotFound, $"Không tìm thấy hóa đơn '{code}'.");
            if (inv.InvoiceStatus is "CANCELED" or "CANCEL" or "DELETED")
                throw new MgBizException(MgErr.Invoice_Invoice_StatusNotMatched, $"Không thể cập nhật hóa đơn trạng thái '{inv.InvoiceStatus}'.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            if (!string.IsNullOrWhiteSpace(hdr.InvoiceFilePath)) inv.InvoiceFilePath = hdr.InvoiceFilePath;
            if (!string.IsNullOrWhiteSpace(hdr.InvoicePDFFilePath)) inv.InvoicePDFFilePath = hdr.InvoicePDFFilePath;
            if (!string.IsNullOrWhiteSpace(hdr.InvoiceFileSpec)) inv.InvoiceFileSpec = hdr.InvoiceFileSpec;
            if (!string.IsNullOrWhiteSpace(hdr.InvoiceVerifyCQTCode)) inv.InvoiceVerifyCQTCode = hdr.InvoiceVerifyCQTCode;
            if (!string.IsNullOrWhiteSpace(hdr.Remark)) inv.Remark = hdr.Remark;
            if (!string.IsNullOrWhiteSpace(hdr.SignDTimeUTC)) inv.SignDTimeUTC = hdr.SignDTimeUTC;
            inv.LUDTimeUTC = now; inv.LUBy = actor;
            inv.LogLUDTimeUTC = now; inv.LogLUBy = actor;
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Invoice_Invoice
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Invoice_Invoice = new List<InvoiceInvoice> { inv }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_Invoice(), CtrlName, actionName, tid); }
    }
}
