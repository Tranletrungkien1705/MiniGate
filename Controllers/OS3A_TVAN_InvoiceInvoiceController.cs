using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 OS3A_TVAN_InvoiceInvoiceController.cs (2 POST actions) — Tích hợp lấy hóa đơn đã phát hành &amp; cập nhật cờ đẩy 3A.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/OS3A_TVAN_InvoiceInvoiceController.cs &amp; OS3A_Invoice.cs &amp; Invoice.cs
/// </summary>
public class OS3A_TVAN_InvoiceInvoiceController : MgApiControllerBase
{
    private const string CtrlName = "OS3A_TVAN_InvoiceInvoice";

    public OS3A_TVAN_InvoiceInvoiceController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagPush, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.InvoiceInvoices.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = Wave12Helper.EscapeLikePattern(q);
            qry = qry.Where(x => EF.Functions.Like(x.InvoiceCode, pat, "\\")
                              || EF.Functions.Like(x.MST, pat, "\\")
                              || EF.Functions.Like(x.CustomerNNTName, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(flagPush))
            qry = qry.Where(x => x.FlagPushOutSite == flagPush.Trim());

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.FlagPush = flagPush ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Items = await qry.OrderByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_OS3A_TVAN_InvoiceInvoice_Get(MgRQ_OS3A_TVAN_Invoice_Invoice? objRQ_OS3A_TVAN_Invoice_Invoice)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_OS3A_TVAN_Invoice_Invoice);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvoiceInvoices.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(rq.MST)) q = q.Where(x => x.MST == rq.MST.Trim());
            if (!string.IsNullOrWhiteSpace(rq.InvoiceCode)) q = q.Where(x => x.InvoiceCode == rq.InvoiceCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.InvoiceDateUTCFrom))
                q = q.Where(x => string.Compare(x.InvoiceDateUTC, rq.InvoiceDateUTCFrom.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.InvoiceDateUTCTo))
                q = q.Where(x => string.Compare(x.InvoiceDateUTC, rq.InvoiceDateUTCTo.Trim()) <= 0);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var codes = list.Select(x => x.InvoiceCode).ToList();

            var dtls = codes.Count > 0
                ? await Db.InvoiceInvoiceDtls.AsNoTracking()
                    .Where(x => codes.Contains(x.InvoiceCode))
                    .OrderBy(x => x.Idx)
                    .ToListAsync()
                : new List<InvoiceInvoiceDtl>();

            return ServiceSuccess(new MgRT_OS3A_TVAN_Invoice_Invoice
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Invoice_Invoice = list.Select(x => new MgOS3A_TVAN_Invoice_Invoice
                {
                    InvoiceCode = x.InvoiceCode,
                    InvoiceNo = x.InvoiceNo,
                    CustomerNNTCode = x.CustomerNNTCode,
                    CustomerNNTBuyerName = x.CustomerNNTBuyerName,
                    CustomerNNTName = x.CustomerNNTName,
                    CustomerNNTAddress = x.CustomerNNTAddress,
                    CustomerMST = x.CustomerMST,
                    Remark = x.Remark,
                    CurrencyCode = x.CurrencyCode,
                    CurrencyRate = x.CurrencyRate,
                    TotalValInvoice = x.TotalValInvoice,
                    TotalValVAT = x.TotalValVAT,
                    InvoiceCF9 = x.InvoiceCF9,
                    InvoiceCF10 = x.InvoiceCF10,
                    TotalValPmt = x.TotalValPmt,
                    CreateBy = x.CreateBy,
                    InvoiceDateUTC = x.InvoiceDateUTC,
                    CreateDTimeUTC = x.CreateDTimeUTC,
                    Sign = x.Sign,
                    PaymentMethodCode = x.PaymentMethodCode,
                    InvoiceStatus = x.InvoiceStatus
                }).ToList(),
                Lst_Invoice_InvoiceDtl = dtls.Select(d => new MgOS3A_TVAN_Invoice_InvoiceDtl
                {
                    InvoiceCode = d.InvoiceCode,
                    InventoryCode = d.InventoryCode,
                    SpecCode = d.SpecCode,
                    SpecName = d.SpecName,
                    Remark = d.Remark,
                    UnitCode = d.UnitCode,
                    Qty = d.Qty,
                    UnitPrice = d.UnitPrice,
                    ValInvoice = d.ValInvoice,
                    ValTax = d.ValTax,
                    DiscountRate = d.DiscountRate,
                    ValDiscount = d.ValDiscount,
                    VATRateCode = d.VATRateCode,
                    VATRate = d.VATRate,
                    Idx = d.Idx,
                    ProductID = d.ProductID,
                    InvoiceDCF5 = d.InvoiceDCF5
                }).ToList()
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS3A_TVAN_Invoice_Invoice(), CtrlName, nameof(WA_OS3A_TVAN_InvoiceInvoice_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_OS3A_Invoice_Invoice_Issued_UpdFlagPushOutSite(MgRQ_OS3A_TVAN_Invoice_Invoice? objRQ_OS3A_TVAN_Invoice_Invoice)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_OS3A_TVAN_Invoice_Invoice);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = rq.InvoiceCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(MgErrW12.WAS_OS3A_Invoice_Invoice_Issued_UpdFlagPushOutSite, "Thiếu InvoiceCode.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();

            InvoiceInvoice inv;
            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                inv = await Db.InvoiceInvoices.FirstOrDefaultAsync(x => x.InvoiceCode == code)
                    ?? throw new MgBizException(MgErr.Qinvoice_Invoice_NotFound, $"Không tìm thấy hóa đơn '{code}'.");

                inv.FlagPushOutSite = "1";
                inv.LogLUDTimeUTC = now;
                inv.LogLUBy = actor;
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                throw;
            }

            return ServiceSuccess(new MgRT_OS3A_TVAN_Invoice_Invoice
            {
                c_K_DT_Sys = BuildSysInfo(tid, code),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_Invoice_Invoice = new List<MgOS3A_TVAN_Invoice_Invoice>
                {
                    new()
                    {
                        InvoiceCode = inv.InvoiceCode,
                        InvoiceNo = inv.InvoiceNo,
                        InvoiceStatus = inv.InvoiceStatus,
                        Sign = inv.Sign,
                        TotalValPmt = inv.TotalValPmt
                    }
                }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS3A_TVAN_Invoice_Invoice(), CtrlName, nameof(WA_OS3A_Invoice_Invoice_Issued_UpdFlagPushOutSite), tid); }
    }
}
