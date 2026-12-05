using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 OSSysController.cs (1 POST action) — Đồng bộ xóa hóa đơn sang hệ thống ngoài 3A.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/OSSysController.cs &amp; OS.Sys.cs
/// </summary>
public class OSSysController : MgApiControllerBase
{
    private const string CtrlName = "OSSys";

    public OSSysController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.InvoiceInvoices.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = Wave12Helper.EscapeLikePattern(q);
            qry = qry.Where(x => EF.Functions.Like(x.InvoiceCode, pat, "\\") || EF.Functions.Like(x.MST, pat, "\\") || EF.Functions.Like(x.InvoiceNo, pat, "\\"));
        }

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Items = await qry.OrderByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_OS_Sys_AT_3A_Invoice_Delete(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_Invoice);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = rq.Invoice_Invoice?.InvoiceCode?.Trim() ?? rq.invoiceCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(MgErrW12.WAS_OS_Sys_AT_3A_Invoice_Delete, "Thiếu InvoiceCode cần xóa đồng bộ 3A.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();

            InvoiceInvoice? inv;
            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                inv = await Db.InvoiceInvoices.FirstOrDefaultAsync(x => x.InvoiceCode == code);
                if (inv == null)
                    throw new MgBizException(MgErr.Qinvoice_Invoice_NotFound, $"Không tìm thấy hóa đơn '{code}'.");

                inv.FlagDeleteOutSite = "1";
                inv.InvoiceStatus = "DELETED";
                inv.DeleteDTimeUTC = now;
                inv.DeleteBy = actor;
                inv.LogLUDTimeUTC = now;
                inv.LogLUBy = actor;

                var tempInv = await Db.OSInvoiceInvoiceTemps.FirstOrDefaultAsync(x => x.InvoiceCode == code);
                if (tempInv != null)
                {
                    tempInv.FlagDeleteOutSite = "1";
                    tempInv.InvoiceStatus = "DELETED";
                    tempInv.DeleteDTimeUTC = now;
                    tempInv.DeleteBy = actor;
                    tempInv.LogLUDTimeUTC = now;
                    tempInv.LogLUBy = actor;
                }

                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                throw;
            }

            return ServiceSuccess(new MgRT_Invoice_Invoice
            {
                c_K_DT_Sys = BuildSysInfo(tid, code),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_Invoice_Invoice = new List<InvoiceInvoice> { inv }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_Invoice(), CtrlName, nameof(WA_OS_Sys_AT_3A_Invoice_Delete), tid); }
    }
}
