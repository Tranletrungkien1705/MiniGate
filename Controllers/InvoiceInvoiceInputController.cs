using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% InvoiceInvoiceInputController.cs (3 POST actions) — Lưu, Truy vấn &amp; Xóa Hóa đơn đầu vào.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/InvoiceInvoiceInputController.cs
/// </summary>
public class InvoiceInvoiceInputController : MgApiControllerBase
{
    private const string CtrlName = "InvoiceInvoiceInput";

    public InvoiceInvoiceInputController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    // ========================================================================
    // Razor Admin UI (/InvoiceInvoiceInput)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? status)
    {
        var qry = Db.InvoiceInvoiceInputs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.InvoiceCode, kw) || EF.Functions.Like(x.InvoiceNo, kw) || EF.Functions.Like(x.CustomerNNTName, kw) || EF.Functions.Like(x.MST, kw));
        }
        if (!string.IsNullOrWhiteSpace(status))
            qry = qry.Where(x => x.InvoiceStatus == status.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.Status = status ?? "";
        ViewBag.Inputs = await qry.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_InvoiceInput_Get(MgRQ_Qinvoice_InvoiceInput? objRQ_Invoice_InvoiceInput)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_InvoiceInput);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvoiceInvoiceInputs.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.invoiceCode)) q = q.Where(x => x.InvoiceCode == rq.invoiceCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.invoiceStatus))
            {
                var sts = SplitStatusList(rq.invoiceStatus);
                if (sts.Count > 0) q = q.Where(x => sts.Contains(x.InvoiceStatus));
            }
            if (!string.IsNullOrWhiteSpace(rq.invoiceNo)) q = q.Where(x => EF.Functions.Like(x.InvoiceNo, $"%{rq.invoiceNo.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.mST)) q = q.Where(x => EF.Functions.Like(x.MST, $"%{rq.mST.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.customerNNTName)) q = q.Where(x => EF.Functions.Like(x.CustomerNNTName, $"%{rq.customerNNTName.Trim()}%"));

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var codes = list.Select(x => x.InvoiceCode).ToList();
            var dtls = codes.Count > 0 ? await Db.InvoiceInvoiceInputDtls.AsNoTracking().Where(x => codes.Contains(x.InvoiceCode)).OrderBy(x => x.Idx).ToListAsync() : new();

            return ServiceSuccess(new MgRT_Invoice_InvoiceInput
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Invoice_InvoiceInput = list,
                Lst_Invoice_InvoiceInputDtl = dtls
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_InvoiceInput(), CtrlName, nameof(WA_Invoice_InvoiceInput_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_InvoiceInput_Save(MgRQ_Qinvoice_InvoiceInput? objRQ_Invoice_InvoiceInput)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_InvoiceInput);
        var (_, netId, _, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var hdr = rq.Invoice_InvoiceInput ?? rq.Lst_Invoice_InvoiceInput?.FirstOrDefault()
                ?? throw new MgBizException(MgErr.Invoice_InvoiceInput_Save, "Thiếu đối tượng Invoice_InvoiceInput.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var code = string.IsNullOrWhiteSpace(hdr.InvoiceCode) ? await NextSeqAsync("INVINCODE", "IIN") : hdr.InvoiceCode.Trim();
            var existing = await Db.InvoiceInvoiceInputs.FirstOrDefaultAsync(x => x.InvoiceCode == code);

            if (existing == null)
            {
                hdr.Id = 0;
                hdr.InvoiceCode = code;
                if (string.IsNullOrWhiteSpace(hdr.NetworkID)) hdr.NetworkID = netId;
                if (string.IsNullOrWhiteSpace(hdr.InvoiceStatus)) hdr.InvoiceStatus = "PENDING";
                if (string.IsNullOrWhiteSpace(hdr.InvoiceDateUTC)) hdr.InvoiceDateUTC = now;
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor;
                hdr.LUDTimeUTC = now; hdr.LUBy = actor;
                hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.InvoiceInvoiceInputs.Add(hdr);
                existing = hdr;
            }
            else
            {
                if (existing.InvoiceStatus is "DELETED" or "CANCELED")
                    throw new MgBizException(MgErr.Invoice_InvoiceInput_Save, $"Hóa đơn đầu vào '{code}' ở trạng thái '{existing.InvoiceStatus}', không thể cập nhật.");
                if (!string.IsNullOrWhiteSpace(hdr.MST)) existing.MST = hdr.MST;
                if (!string.IsNullOrWhiteSpace(hdr.FormNo)) existing.FormNo = hdr.FormNo;
                if (!string.IsNullOrWhiteSpace(hdr.Sign)) existing.Sign = hdr.Sign;
                if (!string.IsNullOrWhiteSpace(hdr.InvoiceNo)) existing.InvoiceNo = hdr.InvoiceNo;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerNNTName)) existing.CustomerNNTName = hdr.CustomerNNTName;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerMST)) existing.CustomerMST = hdr.CustomerMST;
                if (hdr.TotalValInvoice > 0) existing.TotalValInvoice = hdr.TotalValInvoice;
                if (hdr.TotalValVAT > 0) existing.TotalValVAT = hdr.TotalValVAT;
                if (hdr.TotalValPmt > 0) existing.TotalValPmt = hdr.TotalValPmt;
                if (!string.IsNullOrWhiteSpace(hdr.Remark)) existing.Remark = hdr.Remark;
                if (!string.IsNullOrWhiteSpace(hdr.InvoiceStatus)) existing.InvoiceStatus = hdr.InvoiceStatus;
                existing.LUDTimeUTC = now; existing.LUBy = actor;
                existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
            }

            if (rq.Lst_Invoice_InvoiceInputDtl != null)
            {
                var oldDtls = await Db.InvoiceInvoiceInputDtls.Where(x => x.InvoiceCode == code).ToListAsync();
                if (oldDtls.Count > 0) Db.InvoiceInvoiceInputDtls.RemoveRange(oldDtls);
                var idx = 1;
                foreach (var d in rq.Lst_Invoice_InvoiceInputDtl)
                {
                    d.Id = 0;
                    d.InvoiceCode = code;
                    if (d.Idx <= 0) d.Idx = idx;
                    idx++;
                    if (string.IsNullOrWhiteSpace(d.NetworkID)) d.NetworkID = existing.NetworkID;
                    d.LogLUDTimeUTC = now; d.LogLUBy = actor;
                    Db.InvoiceInvoiceInputDtls.Add(d);
                }
            }

            await Db.SaveChangesAsync();
            var dtls = await Db.InvoiceInvoiceInputDtls.AsNoTracking().Where(x => x.InvoiceCode == code).OrderBy(x => x.Idx).ToListAsync();
            return ServiceSuccess(new MgRT_Invoice_InvoiceInput
            {
                c_K_DT_Sys = BuildSysInfo(tid, code),
                Lst_Invoice_InvoiceInput = new List<InvoiceInvoiceInput> { existing },
                Lst_Invoice_InvoiceInputDtl = dtls
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_InvoiceInput(), CtrlName, nameof(WA_Invoice_InvoiceInput_Save), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_InvoiceInput_Delete(MgRQ_Qinvoice_InvoiceInput? objRQ_Invoice_InvoiceInput)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_InvoiceInput);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = rq.Invoice_InvoiceInput?.InvoiceCode?.Trim()
                    ?? rq.Lst_Invoice_InvoiceInput?.FirstOrDefault()?.InvoiceCode?.Trim()
                    ?? rq.invoiceCode?.Trim();
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(MgErr.Invoice_InvoiceInput_Delete, "Thiếu InvoiceCode cần xóa.");

            var existing = await Db.InvoiceInvoiceInputs.FirstOrDefaultAsync(x => x.InvoiceCode == code)
                ?? throw new MgBizException(MgErr.Invoice_InvoiceInput_NotFound, $"Không tìm thấy hóa đơn đầu vào '{code}'.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            existing.InvoiceStatus = "DELETED";
            existing.DeleteDTimeUTC = now; existing.DeleteBy = actor;
            existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Invoice_InvoiceInput
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Invoice_InvoiceInput = new List<InvoiceInvoiceInput> { existing }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_InvoiceInput(), CtrlName, nameof(WA_Invoice_InvoiceInput_Delete), tid); }
    }
}
