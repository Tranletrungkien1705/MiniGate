using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% QinvoiceController.cs (14 POST actions) — Hóa đơn điện tử Qinvoice, Hóa đơn đầu vào, Dashboard & Đăng nhập MasterServer.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/QinvoiceController.cs
/// </summary>
public class QinvoiceController : MgApiControllerBase
{
    private const string CtrlName = "Qinvoice";

    public QinvoiceController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    // ========================================================================
    // Razor Admin UI (/Qinvoice)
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
        ViewBag.InputInvoices = await Db.InvoiceInvoiceInputs.AsNoTracking().OrderByDescending(x => x.Id).Take(50).ToListAsync();
        ViewBag.InvoiceTypes = await Db.MstInvoiceTypes.AsNoTracking().OrderBy(x => x.InvoiceType).ToListAsync();
        ViewBag.Licenses = await Db.InvoiceLicenses.AsNoTracking().OrderBy(x => x.MST).ToListAsync();
        return View();
    }

    private async Task<MgRQ_Qinvoice_Invoice> ReadQinvoiceBodyAsync(MgRQ_Qinvoice_Invoice? bound, string? strRQ_Invoice_Invoice, string? waUserCode)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        if (!string.IsNullOrWhiteSpace(strRQ_Invoice_Invoice))
            rq = DeserializePreservingOuter(strRQ_Invoice_Invoice, rq);
        if (!string.IsNullOrWhiteSpace(waUserCode))
            rq.WAUserCode = waUserCode.Trim();
        return rq;
    }

    // ========================================================================
    // 1-2. Invoice_Invoice Get & Search
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_MobileGate_Invoice_Invoice_Get(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_Invoice);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        return await QueryInvoicesAsync(rq, tid, nameof(WA_MobileGate_Invoice_Invoice_Get));
    }

    [HttpPost]
    public async Task<IActionResult> WA_MobileGate_Invoice_Invoice_Search(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_Invoice);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        return await QueryInvoicesAsync(rq, tid, nameof(WA_MobileGate_Invoice_Invoice_Search));
    }

    private async Task<IActionResult> QueryInvoicesAsync(MgRQ_Qinvoice_Invoice rq, string tid, string actionName)
    {
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvoiceInvoices.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.invoiceCode))
                q = q.Where(x => x.InvoiceCode == rq.invoiceCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.invoiceStatus))
            {
                var sts = SplitStatusList(rq.invoiceStatus);
                if (sts.Count > 0) q = q.Where(x => sts.Contains(x.InvoiceStatus));
            }
            if (!string.IsNullOrWhiteSpace(rq.invoiceNo))
                q = q.Where(x => EF.Functions.Like(x.InvoiceNo, $"%{rq.invoiceNo.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.formNo))
                q = q.Where(x => EF.Functions.Like(x.FormNo, $"%{rq.formNo.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.sign))
                q = q.Where(x => EF.Functions.Like(x.Sign, $"%{rq.sign.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.invoiceType))
            {
                var types = SplitStatusList(rq.invoiceType);
                if (types.Count > 1) q = q.Where(x => types.Contains(x.iti_InvoiceType.ToUpper()));
                else q = q.Where(x => x.iti_InvoiceType == rq.invoiceType.Trim());
            }
            if (!string.IsNullOrWhiteSpace(rq.refNo))
                q = q.Where(x => EF.Functions.Like(x.RefNo, $"%{rq.refNo.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.mST))
                q = q.Where(x => EF.Functions.Like(x.MST, $"%{rq.mST.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.customerNNTCode))
                q = q.Where(x => x.CustomerNNTCode == rq.customerNNTCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.customerNNTName))
            {
                var cname = $"%{rq.customerNNTName.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.CustomerNNTName, cname) || EF.Functions.Like(x.CustomerNNTBuyerName, cname));
            }
            if (!string.IsNullOrWhiteSpace(rq.customerMST))
                q = q.Where(x => EF.Functions.Like(x.CustomerMST, $"%{rq.customerMST.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.sourceInvoiceCode))
            {
                var srcs = rq.sourceInvoiceCode.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim().Trim('\'', '"')).Where(s => s.Length > 0).ToList();
                if (srcs.Count > 1) q = q.Where(x => srcs.Contains(x.SourceInvoiceCode));
                else q = q.Where(x => x.SourceInvoiceCode == rq.sourceInvoiceCode.Trim());
            }
            if (!string.IsNullOrWhiteSpace(rq.createDTimeUTCForm))
                q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.createDTimeUTCForm.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.createDTimeUTCTo))
                q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.createDTimeUTCTo.Trim()) <= 0);
            if (!string.IsNullOrWhiteSpace(rq.invoiceDateUTCForm))
                q = q.Where(x => string.Compare(x.InvoiceDateUTC, rq.invoiceDateUTCForm.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.invoiceDateUTCTo))
                q = q.Where(x => string.Compare(x.InvoiceDateUTC, rq.invoiceDateUTCTo.Trim()) <= 0);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var codes = list.Select(x => x.InvoiceCode).ToList();
            var dtls = await Db.InvoiceInvoiceDtls.AsNoTracking().Where(x => codes.Contains(x.InvoiceCode)).OrderBy(x => x.Idx).ToListAsync();

            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Invoice_Invoice = list,
                Lst_Invoice_InvoiceDtl = dtls,
                Lst_Invoice_InvoicePrd = Array.Empty<object>(),
                Lst_Invoice_InvoiceCalc = Array.Empty<object>()
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ========================================================================
    // 3. WA_MobileGate_Invoice_Invoice_AllocatedInv (Cấp số hóa đơn)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_MobileGate_Invoice_Invoice_AllocatedInv(
        string? strRQ_Invoice_Invoice, string? WAUserCode, MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
    {
        var rq = await ReadQinvoiceBodyAsync(objRQ_Invoice_Invoice, strRQ_Invoice_Invoice, WAUserCode);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = rq.Invoice_Invoice?.InvoiceCode?.Trim();
            if (string.IsNullOrWhiteSpace(code)) code = rq.Lst_Invoice_Invoice?.FirstOrDefault()?.InvoiceCode?.Trim();
            if (string.IsNullOrWhiteSpace(code)) code = rq.invoiceCode?.Trim();
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(MgErr.Qinvoice_Invoice_AllocatedInv, "Thiếu InvoiceCode cần cấp số.");

            var inv = await Db.InvoiceInvoices.FirstOrDefaultAsync(x => x.InvoiceCode == code)
                ?? throw new MgBizException(MgErr.Qinvoice_Invoice_NotFound, $"Không tìm thấy hóa đơn '{code}'.");
            if (inv.InvoiceStatus is "CANCELED" or "CANCEL" or "DELETED")
                throw new MgBizException(MgErr.Qinvoice_Invoice_AllocatedInv_NotAllow, $"Không thể cấp số cho hóa đơn trạng thái '{inv.InvoiceStatus}'.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            if (string.IsNullOrWhiteSpace(inv.InvoiceNo))
            {
                var seq = await NextSeqAsync("INVOICENO", "");
                inv.InvoiceNo = seq.Length >= 7 ? seq[^7..] : seq.PadLeft(7, '0');
            }
            inv.InvoiceNoDTimeUTC = now;
            inv.InvoiceNoBy = actor;
            if (inv.InvoiceStatus == "PENDING" || inv.InvoiceStatus == "DRAFT" || string.IsNullOrWhiteSpace(inv.InvoiceStatus))
                inv.InvoiceStatus = "ALLOCATED";
            inv.LUDTimeUTC = now; inv.LUBy = actor;
            inv.LogLUDTimeUTC = now; inv.LogLUBy = actor;

            await Db.SaveChangesAsync();
            var dtls = await Db.InvoiceInvoiceDtls.AsNoTracking().Where(x => x.InvoiceCode == code).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Invoice_Invoice = new[] { inv },
                Lst_Invoice_InvoiceDtl = dtls
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_MobileGate_Invoice_Invoice_AllocatedInv), tid)); }
    }

    // ========================================================================
    // 4. WA_MobileGate_Invoice_Invoice_Cancel (Hủy hóa đơn)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_MobileGate_Invoice_Invoice_Cancel(
        string? strRQ_Invoice_Invoice, string? WAUserCode, MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
    {
        var rq = await ReadQinvoiceBodyAsync(objRQ_Invoice_Invoice, strRQ_Invoice_Invoice, WAUserCode);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = rq.Invoice_Invoice?.InvoiceCode?.Trim();
            if (string.IsNullOrWhiteSpace(code)) code = rq.Lst_Invoice_Invoice?.FirstOrDefault()?.InvoiceCode?.Trim();
            if (string.IsNullOrWhiteSpace(code)) code = rq.invoiceCode?.Trim();
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(MgErr.Qinvoice_Invoice_Cancel, "Thiếu InvoiceCode cần hủy.");

            var inv = await Db.InvoiceInvoices.FirstOrDefaultAsync(x => x.InvoiceCode == code)
                ?? throw new MgBizException(MgErr.Qinvoice_Invoice_NotFound, $"Không tìm thấy hóa đơn '{code}'.");
            if (inv.InvoiceStatus is not ("PENDING" or "APPROVED"))
                throw new MgBizException(MgErr.Qinvoice_Invoice_Cancel, $"Chỉ được hủy hóa đơn ở trạng thái PENDING hoặc APPROVED (hiện tại: '{inv.InvoiceStatus}').");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            inv.InvoiceStatus = "CANCELED";
            inv.CancelDTimeUTC = now;
            inv.CancelBy = actor;
            if (!string.IsNullOrWhiteSpace(rq.Invoice_Invoice?.DeleteReason))
                inv.DeleteReason = rq.Invoice_Invoice.DeleteReason;
            inv.LUDTimeUTC = now; inv.LUBy = actor;
            inv.LogLUDTimeUTC = now; inv.LogLUBy = actor;

            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Invoice_Invoice = new[] { inv }
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_MobileGate_Invoice_Invoice_Cancel), tid)); }
    }

    // ========================================================================
    // 5. WA_MobileGate_Invoice_Invoice_Save (Lưu / Cập nhật / Xóa hóa đơn)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_MobileGate_Invoice_Invoice_Save(
        string? strRQ_Invoice_Invoice, string? WAUserCode, MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
    {
        var rq = await ReadQinvoiceBodyAsync(objRQ_Invoice_Invoice, strRQ_Invoice_Invoice, WAUserCode);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var hdr = rq.Invoice_Invoice ?? rq.Lst_Invoice_Invoice?.FirstOrDefault()
                ?? throw new MgBizException(MgErr.Qinvoice_Invoice_Save, "Thiếu đối tượng Invoice_Invoice.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var code = string.IsNullOrWhiteSpace(hdr.InvoiceCode)
                ? await NextSeqAsync("INVOICECODE", "INV")
                : hdr.InvoiceCode.Trim();

            var existing = await Db.InvoiceInvoices.FirstOrDefaultAsync(x => x.InvoiceCode == code);
            if (rq.FlagIsDelete == "1")
            {
                if (existing == null)
                    throw new MgBizException(MgErr.Qinvoice_Invoice_NotFound, $"Không tìm thấy hóa đơn '{code}'.");
                if (existing.InvoiceStatus is "ISSUED" or "CANCELED" or "CANCEL" or "DELETED")
                    throw new MgBizException(MgErr.Qinvoice_Invoice_Save, $"Hóa đơn '{code}' ở trạng thái '{existing.InvoiceStatus}', không thể xóa.");
                existing.InvoiceStatus = "DELETED";
                existing.DeleteDTimeUTC = now;
                existing.DeleteBy = actor;
                if (!string.IsNullOrWhiteSpace(hdr.DeleteReason)) existing.DeleteReason = hdr.DeleteReason;
                existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
                await Db.SaveChangesAsync();
                return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Invoice_Invoice = new[] { existing } }));
            }

            if (existing == null)
            {
                hdr.Id = 0;
                hdr.InvoiceCode = code;
                if (string.IsNullOrWhiteSpace(hdr.NetworkID)) hdr.NetworkID = netId;
                if (string.IsNullOrWhiteSpace(hdr.OrgID)) hdr.OrgID = orgId;
                if (string.IsNullOrWhiteSpace(hdr.InvoiceStatus)) hdr.InvoiceStatus = "PENDING";
                if (string.IsNullOrWhiteSpace(hdr.InvoiceDateUTC)) hdr.InvoiceDateUTC = now;
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor;
                hdr.LUDTimeUTC = now; hdr.LUBy = actor;
                hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.InvoiceInvoices.Add(hdr);
                existing = hdr;
            }
            else
            {
                if (existing.InvoiceStatus is "ISSUED" or "CANCELED" or "CANCEL" or "DELETED")
                    throw new MgBizException(MgErr.Qinvoice_Invoice_Save, $"Hóa đơn '{code}' ở trạng thái '{existing.InvoiceStatus}', không thể chỉnh sửa.");
                // Partial update anti-wipe: chỉ cập nhật trường có giá trị
                if (!string.IsNullOrWhiteSpace(hdr.MST)) existing.MST = hdr.MST;
                if (!string.IsNullOrWhiteSpace(hdr.RefNo)) existing.RefNo = hdr.RefNo;
                if (!string.IsNullOrWhiteSpace(hdr.FormNo)) existing.FormNo = hdr.FormNo;
                if (!string.IsNullOrWhiteSpace(hdr.Sign)) existing.Sign = hdr.Sign;
                if (!string.IsNullOrWhiteSpace(hdr.PaymentMethodCode)) existing.PaymentMethodCode = hdr.PaymentMethodCode;
                if (!string.IsNullOrWhiteSpace(hdr.InvoiceDateUTC)) existing.InvoiceDateUTC = hdr.InvoiceDateUTC;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerNNTCode)) existing.CustomerNNTCode = hdr.CustomerNNTCode;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerNNTName)) existing.CustomerNNTName = hdr.CustomerNNTName;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerNNTAddress)) existing.CustomerNNTAddress = hdr.CustomerNNTAddress;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerNNTPhone)) existing.CustomerNNTPhone = hdr.CustomerNNTPhone;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerNNTEmail)) existing.CustomerNNTEmail = hdr.CustomerNNTEmail;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerNNTBuyerName)) existing.CustomerNNTBuyerName = hdr.CustomerNNTBuyerName;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerMST)) existing.CustomerMST = hdr.CustomerMST;
                if (!string.IsNullOrWhiteSpace(hdr.TInvoiceCode)) existing.TInvoiceCode = hdr.TInvoiceCode;
                if (!string.IsNullOrWhiteSpace(hdr.InvoiceNo)) existing.InvoiceNo = hdr.InvoiceNo;
                if (!string.IsNullOrWhiteSpace(hdr.EmailSend)) existing.EmailSend = hdr.EmailSend;
                if (!string.IsNullOrWhiteSpace(hdr.CurrencyCode)) existing.CurrencyCode = hdr.CurrencyCode;
                if (hdr.CurrencyRate > 0) existing.CurrencyRate = hdr.CurrencyRate;
                if (hdr.TotalValInvoice > 0) existing.TotalValInvoice = hdr.TotalValInvoice;
                if (hdr.TotalValVAT > 0) existing.TotalValVAT = hdr.TotalValVAT;
                if (hdr.TotalValPmt > 0) existing.TotalValPmt = hdr.TotalValPmt;
                if (hdr.TotalValFees > 0) existing.TotalValFees = hdr.TotalValFees;
                if (hdr.TotalValDiscount > 0) existing.TotalValDiscount = hdr.TotalValDiscount;
                if (!string.IsNullOrWhiteSpace(hdr.OrderNo)) existing.OrderNo = hdr.OrderNo;
                if (!string.IsNullOrWhiteSpace(hdr.OrderType)) existing.OrderType = hdr.OrderType;
                if (!string.IsNullOrWhiteSpace(hdr.Remark)) existing.Remark = hdr.Remark;
                if (!string.IsNullOrWhiteSpace(hdr.InvoiceStatus)) existing.InvoiceStatus = hdr.InvoiceStatus;
                existing.LUDTimeUTC = now; existing.LUBy = actor;
                existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
            }

            if (rq.Lst_Invoice_InvoiceDtl != null && rq.Lst_Invoice_InvoiceDtl.Count > 0)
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

            await Db.SaveChangesAsync();
            var dtls = await Db.InvoiceInvoiceDtls.AsNoTracking().Where(x => x.InvoiceCode == code).OrderBy(x => x.Idx).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Invoice_Invoice = new[] { existing },
                Lst_Invoice_InvoiceDtl = dtls
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_MobileGate_Invoice_Invoice_Save), tid)); }
    }

    // ========================================================================
    // 6. WA_MobileGate_Invoice_Invoice_Issued (Phát hành hóa đơn)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_MobileGate_Invoice_Invoice_Issued(
        string? strRQ_Invoice_Invoice, string? WAUserCode, MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
    {
        var rq = await ReadQinvoiceBodyAsync(objRQ_Invoice_Invoice, strRQ_Invoice_Invoice, WAUserCode);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = rq.Invoice_Invoice?.InvoiceCode?.Trim();
            if (string.IsNullOrWhiteSpace(code)) code = rq.Lst_Invoice_Invoice?.FirstOrDefault()?.InvoiceCode?.Trim();
            if (string.IsNullOrWhiteSpace(code)) code = rq.invoiceCode?.Trim();
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(MgErr.Qinvoice_Invoice_Issued, "Thiếu InvoiceCode cần phát hành.");

            var inv = await Db.InvoiceInvoices.FirstOrDefaultAsync(x => x.InvoiceCode == code)
                ?? throw new MgBizException(MgErr.Qinvoice_Invoice_NotFound, $"Không tìm thấy hóa đơn '{code}'.");
            if (inv.InvoiceStatus is "CANCELED" or "CANCEL" or "DELETED")
                throw new MgBizException(MgErr.Qinvoice_Invoice_Issued, $"Không thể phát hành hóa đơn trạng thái '{inv.InvoiceStatus}'.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            if (string.IsNullOrWhiteSpace(inv.InvoiceNo))
            {
                var seq = await NextSeqAsync("INVOICENO", "");
                inv.InvoiceNo = seq.Length >= 7 ? seq[^7..] : seq.PadLeft(7, '0');
                inv.InvoiceNoDTimeUTC = now;
                inv.InvoiceNoBy = actor;
            }
            var wasIssued = inv.InvoiceStatus == "ISSUED";
            inv.InvoiceStatus = "ISSUED";
            inv.IssuedDTimeUTC = now;
            inv.IssuedBy = actor;
            inv.SignDTimeUTC = string.IsNullOrWhiteSpace(inv.SignDTimeUTC) ? now : inv.SignDTimeUTC;
            inv.SignBy = string.IsNullOrWhiteSpace(inv.SignBy) ? actor : inv.SignBy;
            inv.LUDTimeUTC = now; inv.LUBy = actor;
            inv.LogLUDTimeUTC = now; inv.LogLUBy = actor;

            if (!wasIssued && !string.IsNullOrWhiteSpace(inv.MST))
            {
                var lic = await Db.InvoiceLicenses.FirstOrDefaultAsync(x => x.MST == inv.MST);
                if (lic != null)
                {
                    lic.TotalQtyIssued += 1;
                    lic.TotalQtyUsed += 1;
                    if (lic.Qty > 0) lic.Qty -= 1;
                    lic.LogLUDTimeUTC = now; lic.LogLUBy = actor;
                }
            }

            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Invoice_Invoice = new[] { inv } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_MobileGate_Invoice_Invoice_Issued), tid)); }
    }

    // ========================================================================
    // 7-9. WA_Mst_NNT_Get, WA_Mst_InvoiceType_Get, WA_Mst_InvoiceType_Search
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Mst_NNT_Get(MgRQ_Qinvoice_Mst_NNT? objRQ_Mst_NNT)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_NNT);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstNNTs.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.mST))
                q = q.Where(x => x.MST == rq.mST.Trim());
            var (start, count) = ParsePaging(rq);
            var list = await q.OrderBy(x => x.Id).Skip(start).Take(count).ToListAsync();
            foreach (var n in list) { n.UserPassword = ""; n.UserPasswordRepeat = ""; }
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_NNT = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_NNT_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_InvoiceType_Get(MgRQ_Qinvoice_Mst_InvoiceType? objRQ_Mst_InvoiceType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_InvoiceType);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        return await QueryInvoiceTypesAsync(rq, tid, nameof(WA_Mst_InvoiceType_Get));
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_InvoiceType_Search(MgRQ_Qinvoice_Mst_InvoiceType? objRQ_Mst_InvoiceType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_InvoiceType);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        return await QueryInvoiceTypesAsync(rq, tid, nameof(WA_Mst_InvoiceType_Search));
    }

    private async Task<IActionResult> QueryInvoiceTypesAsync(MgRQ_Qinvoice_Mst_InvoiceType rq, string tid, string actionName)
    {
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstInvoiceTypes.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.invoiceType))
            {
                var types = SplitStatusList(rq.invoiceType);
                if (types.Count > 0) q = q.Where(x => types.Contains(x.InvoiceType));
            }
            var list = await q.OrderBy(x => x.InvoiceType).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_InvoiceType = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ========================================================================
    // 10-11. WA_Rpt_InvoiceForDashboard & WA_Sys_User_GetForCurrentUser
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Rpt_InvoiceForDashboard(MgRQ_Qinvoice_Rpt_Dashboard? objRQ_Rpt_InvoiceForDashboard)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Rpt_InvoiceForDashboard);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var invQ = Db.InvoiceInvoices.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.ReportDTimeFrom))
                invQ = invQ.Where(x => string.Compare(x.InvoiceDateUTC, rq.ReportDTimeFrom.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.ReportDTimeTo))
                invQ = invQ.Where(x => string.Compare(x.InvoiceDateUTC, rq.ReportDTimeTo.Trim()) <= 0);

            var invoices = await invQ.ToListAsync();
            var licenses = await Db.InvoiceLicenses.AsNoTracking().Where(x => x.FlagActive == "1").ToListAsync();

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

            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Rpt_InvoiceForDashboard = dash,
                Lst_Invoice_license = licenses
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Rpt_InvoiceForDashboard), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_GetForCurrentUser(MgRQ_Sys_User_W4? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = !string.IsNullOrWhiteSpace(rq.WAUserCode) ? rq.WAUserCode.Trim()
                : !string.IsNullOrWhiteSpace(rq.userCode) ? rq.userCode.Trim() : user;
            var users = await Db.SysUserAccounts.AsNoTracking().Where(x => x.UserCode == code && x.FlagActive == "1")
                .Select(u => new SysUserAccount
                {
                    Id = u.Id, OrgId = u.OrgId, UserCode = u.UserCode, NetworkID = u.NetworkID, UserName = u.UserName,
                    UserPassword = "", PhoneNo = u.PhoneNo, EMail = u.EMail, MST = u.MST, OrganCode = u.OrganCode,
                    DepartmentCode = u.DepartmentCode, Position = u.Position, VerificationCode = "", Avatar = u.Avatar,
                    UUID = u.UUID, FlagDLAdmin = u.FlagDLAdmin, FlagSysAdmin = u.FlagSysAdmin, FlagNNTAdmin = u.FlagNNTAdmin,
                    FlagSaleAdmin = u.FlagSaleAdmin, OrgID = u.OrgID, CustomerCodeSys = u.CustomerCodeSys, CustomerCode = u.CustomerCode,
                    CustomerName = u.CustomerName, FlagActive = u.FlagActive, LogLUDTimeUTC = u.LogLUDTimeUTC, LogLUBy = u.LogLUBy,
                    ACId = u.ACId, ACAvatar = u.ACAvatar, ACEmail = u.ACEmail, ACLanguage = u.ACLanguage, ACName = u.ACName,
                    ACPhone = u.ACPhone, ACTimeZone = u.ACTimeZone
                }).ToListAsync();
            var userGroups = await Db.SysUserInGroups.AsNoTracking().Where(x => x.UserCode == code).ToListAsync();
            var groupCodes = userGroups.Select(x => x.GroupCode).ToList();
            var accesses = await Db.SysAccesses.AsNoTracking().Where(x => groupCodes.Contains(x.GroupCode)).ToListAsync();
            var objInMod = await Db.SysObjectInModules.AsNoTracking().ToListAsync();

            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Sys_User = users,
                Lst_Sys_UserInGroup = userGroups,
                Lst_Sys_Access = accesses,
                Lst_Sys_ObjectInModules = objInMod
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Sys_User_GetForCurrentUser), tid)); }
    }

    // ========================================================================
    // 12-13. Invoice_InvoiceInput Get & Search
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_MobileGate_Invoice_InvoiceInput_Get(MgRQ_Qinvoice_InvoiceInput? objRQ_Invoice_InvoiceInput)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_InvoiceInput);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        return await QueryInvoiceInputsAsync(rq, tid, nameof(WA_MobileGate_Invoice_InvoiceInput_Get));
    }

    [HttpPost]
    public async Task<IActionResult> WA_MobileGate_Invoice_InvoiceInput_Search(MgRQ_Qinvoice_InvoiceInput? objRQ_Invoice_InvoiceInput)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_InvoiceInput);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        return await QueryInvoiceInputsAsync(rq, tid, nameof(WA_MobileGate_Invoice_InvoiceInput_Search));
    }

    private async Task<IActionResult> QueryInvoiceInputsAsync(MgRQ_Qinvoice_InvoiceInput rq, string tid, string actionName)
    {
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvoiceInvoiceInputs.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.invoiceCode))
                q = q.Where(x => x.InvoiceCode == rq.invoiceCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.invoiceStatus))
            {
                var sts = SplitStatusList(rq.invoiceStatus);
                if (sts.Count > 0) q = q.Where(x => sts.Contains(x.InvoiceStatus));
            }
            if (!string.IsNullOrWhiteSpace(rq.invoiceNo))
                q = q.Where(x => EF.Functions.Like(x.InvoiceNo, $"%{rq.invoiceNo.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.formNo))
                q = q.Where(x => EF.Functions.Like(x.FormNo, $"%{rq.formNo.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.sign))
                q = q.Where(x => EF.Functions.Like(x.Sign, $"%{rq.sign.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.refNo))
                q = q.Where(x => EF.Functions.Like(x.RefNo, $"%{rq.refNo.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.mST))
                q = q.Where(x => x.MST == rq.mST.Trim());
            if (!string.IsNullOrWhiteSpace(rq.nNTFullName))
                q = q.Where(x => EF.Functions.Like(x.NNTFullName, $"%{rq.nNTFullName.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.customerNNTName))
                q = q.Where(x => EF.Functions.Like(x.CustomerNNTName, $"%{rq.customerNNTName.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.customerMST))
                q = q.Where(x => EF.Functions.Like(x.CustomerMST, $"%{rq.customerMST.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.invoiceDateUTCForm))
                q = q.Where(x => string.Compare(x.InvoiceDateUTC, rq.invoiceDateUTCForm.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.invoiceDateUTCTo))
                q = q.Where(x => string.Compare(x.InvoiceDateUTC, rq.invoiceDateUTCTo.Trim()) <= 0);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var codes = list.Select(x => x.InvoiceCode).ToList();
            var dtls = await Db.InvoiceInvoiceInputDtls.AsNoTracking().Where(x => codes.Contains(x.InvoiceCode)).OrderBy(x => x.Idx).ToListAsync();

            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Invoice_InvoiceInput = list,
                Lst_Invoice_InvoiceInputDtl = dtls
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ========================================================================
    // 14. WA_MstSv_Sys_User_Login (Public — nguồn QinvoiceController.cs:2677)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_MstSv_Sys_User_Login(MgRQ_MstSv_Sys_User? objRQ_MstSv_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var uCode = rq.MstSv_Sys_User?.UserCode?.Trim() ?? rq.WAUserCode?.Trim() ?? "";
            var uPass = rq.MstSv_Sys_User?.UserPassword ?? rq.WAUserPassword ?? "";
            if (string.IsNullOrWhiteSpace(uCode) || string.IsNullOrEmpty(uPass))
                throw new MgBizException(MgErr.Qinvoice_MstSv_Sys_User_Login, "Thiếu UserCode hoặc mật khẩu đăng nhập.");

            var user = await Db.MstSvSysUsers.AsNoTracking()
                .FirstOrDefaultAsync(x => x.UserCode == uCode && x.FlagActive == "1");
            if (user == null || !string.Equals(user.UserPassword, uPass, StringComparison.Ordinal))
                throw new MgBizException(MgErr.Qinvoice_MstSv_Sys_User_Login, $"Sai thông tin đăng nhập MasterServer '{uCode}'.");

            var safeUser = new MstSvSysUser
            {
                Id = user.Id, OrgId = user.OrgId, UserCode = user.UserCode, UserName = user.UserName, UserPassword = "",
                UserEmail = user.UserEmail, CreateDTimeUTC = user.CreateDTimeUTC, EffDTimeUTC = user.EffDTimeUTC,
                FlagActive = user.FlagActive, LogLUDTimeUTC = user.LogLUDTimeUTC, LogLUBy = user.LogLUBy
            };
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_MstSv_Sys_User = new[] { safeUser }
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_MstSv_Sys_User_Login), tid)); }
    }
}
